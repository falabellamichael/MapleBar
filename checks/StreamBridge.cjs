'use strict';
// Test the installed adapter with in-memory protocol fixtures. No startup,
// credential store, model requests, network access or CLI processes.
const assert = require('node:assert/strict');
const { test } = require('node:test');
const { readFileSync } = require('node:fs');
const { PassThrough, Readable } = require('node:stream');
const { EventEmitter } = require('node:events');
const vm = require('node:vm');

const source = readFileSync(process.argv[2] || process.env.LOCALAPPDATA + '/Vivaldi-AI-Chat/bridge/server.js', 'utf8');
const start = source.indexOf('async function parseWebStreamLines(');
const end = source.indexOf('async function modelCatalog(', start);
assert.ok(start >= 0 && end > start);
function adapter(deltas, spawn) {
  const context = {
    crypto: require('node:crypto'), readline: require('node:readline'), AbortController, TextDecoder,
    WORKSPACE_DIR: '.', CODEX_RESPONSES: 'fixture', store: { codex: { accessToken: 'test' } },
    executablePath: () => 'fixture', codexToken: async () => ({ accessToken: 'test' }), spawn,
    fetch: async (_, options) => {
      assert.equal(JSON.parse(options.body).stream, true);
      const bytes = Buffer.from(deltas.map(event => 'data: ' + JSON.stringify(event) + '\r\n\r\n').join(''));
      const split = bytes.indexOf('🍁') + 1;
      return { ok: true, body: Readable.toWeb(Readable.from([bytes.subarray(0, split), bytes.subarray(split)])) };
    },
  };
  vm.runInNewContext(source.slice(start, end), context);
  return context;
}

const delta = { type: 'response.output_text.delta', delta: '🍁' };
const complete = { type: 'response.completed', response: { usage: { output_tokens: 2 }, instructions: 'private' } };

async function direct(events) {
  const res = new PassThrough();
  res.writeHead = () => {};
  let wire = '';
  res.on('data', b => { wire += b; });
  let attempts = 0;
  const bridge = adapter(events, () => { attempts++; throw new Error('Unexpected fallback'); });
  await bridge.handleChat(null, res, { provider: 'codex', client: 'maple', model: 'test', messages: [{ role: 'user', content: 'test' }] });
  assert.equal(attempts, 0);
  assert.doesNotMatch(wire, /private/);
  return wire.trim().split('\n').map(line => JSON.parse(line));
}

test('Responses preserves repeated deltas split across UTF-8 packets and filters metadata', async () => {
  const out = await direct([delta, delta, complete]);
  assert.deepEqual(out.map(e => e.type), ['delta', 'delta', 'metadata', 'done']);
  assert.equal(out.map(e => e.delta).join(''), '🍁🍁');
  assert.equal(out[2].usage.output_tokens, 2);
});

test('A partial response never restarts on another route or reports success', async () => {
  for (const tail of [[], [{ type: 'response.incomplete', response: {} }], [{ type: 'error' }]]) {
    const out = await direct([delta, ...tail]);
    assert.equal(out[0].delta, '🍁');
    assert.equal(out.at(-1).type, 'error');
  }
});

test('A terminal-only response keeps visible content and excludes reasoning', async () => {
  const out = await direct([{ type: 'response.completed', response: { output: [
    { type: 'reasoning', content: [{ type: 'output_text', text: 'private' }] },
    { type: 'message', role: 'assistant', content: [{ type: 'output_text', text: 'visible' }] },
  ] } }]);
  assert.deepEqual(out.map(e => e.delta).filter(Boolean), ['visible']);
});

test('Codex CLI emits before turn completion, rejects tools and counts each item once', { timeout: 3000 }, async () => {
  const child = new EventEmitter();
  child.stdout = new PassThrough();
  child.stdin = new PassThrough();
  child.kill = () => { child.stdout.end(); };
  const out = [];
  // Match subprocess pipes, where the response arrives after the write returns.
  const reply = msg => queueMicrotask(() => child.stdout.write(JSON.stringify(msg) + '\n'));
  const event = (method, params) => reply({ method, params: { threadId: 'a', turnId: 'b', ...params } });
  child.stdin.on('data', line => {
    const { id, method, params, error } = JSON.parse(line);
    if (method === 'initialize') reply({ id, result: {} });
    if (method === 'thread/start') {
      assert.equal(params.ephemeral, true);
      assert.equal(params.sandbox, 'read-only');
      reply({ id, result: { thread: { id: 'a' }, model: params.model } });
    }
    if (method === 'turn/start') {
      reply({ id, result: { turn: { id: 'b' } } });
      event('item/agentMessage/delta', { threadId: 'foreign', itemId: 't', delta: 'private' });
      event('item/agentMessage/delta', { itemId: 'one', delta: 'word' });
      event('item/agentMessage/delta', { itemId: 'one', delta: 'word' });
      reply({ id: 90, method: 'item/commandExecution/requestApproval' });
    }
    if (id === 90) {
      assert.equal(error.code, -32601);
      assert.equal(out.map(x => x.delta).join(''), 'wordword');
      event('item/completed', { item: { id: 'one', type: 'agentMessage', text: 'wordword' } });
      event('thread/tokenUsage/updated', { tokenUsage: { last: { outputTokens: 5, reasoningOutputTokens: 2 } } });
      event('turn/completed', { turn: { id: 'b', status: 'completed' } });
    }
  });
  const bridge = adapter([], (_, args) => { assert.equal(args[0], 'app-server');return child; });
  const body = await bridge.runCodexCli('test', 'test', 'sample', e => out.push(e), undefined, true);
  assert.equal(body, 'wordword');
  assert.equal(out.at(-1).usage.output_tokens, 5);
  assert.equal(out.at(-1).usage.reasoning_output_tokens, 2);
});
