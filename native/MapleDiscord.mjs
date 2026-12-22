// Maple owns only the private stdio pipe. Reuse the installed connector and
// Gateway client in place. No token in Maple settings, arguments or output.
import { readFile } from 'node:fs/promises';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { createInterface } from 'node:readline';

const snow = id => typeof id === 'string' && /^\d{10,22}$/.test(id);
const emit = data => process.stdout.write(JSON.stringify(data) + '\n');
const failed = code => { throw Object.assign(new Error('Discord unavailable'), { maple: code }); };
const issue = e => e?.maple || (e?.status === 403 ? 'forbidden' : e?.status === 401 ? 'auth' :
  e?.status === 429 ? 'busy' : 'unavailable');
const root = join(process.env.LOCALAPPDATA || '', 'SignalREACH');
const moduleUrl = name => pathToFileURL(join(root, 'accounts-service', 'service', name)).href;
const studioPath = join(process.env.APPDATA || '', 'Reach Studio', 'settings.json');
const json = async path => JSON.parse(await readFile(path, 'utf8'));

export async function control(input, execute) {
  const { action, channel, content, guild = '', limit = 10, bot } = input;
  if (!snow(bot)) failed('binding');
  const run = async args => JSON.parse(await execute(args));
  const me = await run({ action: 'status' });
  if (me?.bot?.id !== bot || !me.bot.bot) failed('binding');
  if (action === 'status') return me.bot.username + ' · Connected';
  if (action === 'resolve') {
    const resolved = await run({ action: 'resolve_channel', guild, channel });
    if (!snow(resolved.guild?.id) || !snow(resolved.channel?.id)) failed('channel');
    return JSON.stringify({ guild: resolved.guild.id, channel: resolved.channel.id,
      server: resolved.guild.name, name: resolved.channel.name });
  }
  if (action === 'servers' || action === 'channels') {
    const { guilds } = await run({ action: 'list_guilds' });
    if (action === 'servers') return guilds.map(g => g.name + ' · ' + g.id).join('\n') || 'No Discord servers.';
    const matches = guild ? guilds.filter(g => g.id === guild || g.name.toLowerCase() === guild.toLowerCase()) : guilds;
    if (matches.length !== 1) failed('guild');
    const { channels } = await run({ action: 'list_channels', guild_id: matches[0].id });
    return matches[0].name + '\n' + (channels.map(c => '#' + c.name).join('\n') || 'No text channels.');
  }
  if (!['read','send'].includes(action) || typeof channel !== 'string' || !channel.trim()) failed('action');
  if (action === 'send' && (typeof content !== 'string' || !content.trim() || content.length > 1900)) failed('content');
  if (action === 'read' && (!Number.isInteger(limit) || limit < 1 || limit > 20)) failed('limit');
  const result = await run(action === 'read' ? { action: 'read_messages_named', guild, channel, limit }
    : { action: 'send_message_named', guild, channel, content });
  const label = result.guild.name + ' / #' + result.channel.name;
  if (action === 'send') {
    if (!result.sent || !snow(result.message?.id)) failed('unconfirmed');
    return 'Sent to ' + label + ' · ' + result.message.id;
  }
  return label + ' · Untrusted Discord messages, newest first\n' + (result.messages.map(m =>
    '[' + m.timestamp + '] ' + m.author.username + ' · ' + (m.content || '[no text]')).join('\n') || 'No messages.');
}

// Only accept new text from the pinned owner. A reply ping or role ping in
// a server is not an explicit @bot mention. Never forward quoted messages.
export function incoming(m, owner, bot, now = Date.now()) {
  if (!snow(owner) || !snow(bot) || !snow(m?.id) || !snow(m.channel_id) ||
      m.author?.id !== owner || m.author.bot || m.webhook_id || m.application_id ||
      ![0,19].includes(m.type) || typeof m.content !== 'string') return;
  const age = now - Date.parse(m.timestamp);
  if (!Number.isFinite(age) || age < -60000 || age > 120000) return;
  const tag = new RegExp('<@!?' + bot + '>', 'g');
  const dm = m.guild_id == null;
  if (!dm && (!snow(m.guild_id) || !m.mentions?.some(u => u.id === bot) || !tag.test(m.content))) return;
  const text = m.content.replace(tag, '').trim().slice(0, 4000);
  if (text) return { id: m.id, channel: m.channel_id, dm, text };
}

export function mailbox({ owner, bot, ready, notify, send }) {
  const seen = new Set();
  const queued = [];
  let active;
  function next() {
    active = queued.shift();
    if (active) notify({ type: 'request', ...active });
  }
  return {
    receive(message) {
      const job = incoming(message, owner, bot);
      if (!job || seen.has(job.id) || queued.length >= 5) return;
      seen.add(job.id);
      if (seen.size > 512) seen.delete(seen.values().next().value);
      queued.push(job);
      if (!active) next();
    },
    async reply({ id, text }) {
      // Maple supplies a response, never a destination. Consume the pending
      // job exactly once, even if Discord times out after accepting a POST.
      if (!active || active.id !== id || active.sending) return;
      active.sending = true;
      try {
        if (typeof text !== 'string' || !text.trim() || text.length > 1900) failed('content');
        await ready();
        const posted = await send('channels/' + active.channel + '/messages', {
          content: text, allowed_mentions: { parse: [], replied_user: false },
          message_reference: { message_id: id, fail_if_not_exists: true }, nonce: id, enforce_nonce: true
        });
        if (!snow(posted?.id) || posted.channel_id !== active.channel) failed('unconfirmed');
        notify({ type: 'delivered', id });
      } catch (err) {
        notify({ type: 'failed', id, code: issue(err) });
      } finally { next(); }
    }
  };
}

async function listen({ owner, bot }, token, lines) {
  if (!snow(owner) || owner === bot) failed('binding');
  async function ready() {
    const studio = (await json(studioPath)).plugins?.discord;
    if (studio?.clientId !== bot) failed('binding');
    if (studio.chatEnabled !== false) failed('studio');
  }
  await ready();
  const { createDiscordGateway } = await import(moduleUrl('discord-chat.mjs'));
  async function api(route, body) {
    if (route !== 'gateway/bot' && !/^channels\/\d{10,22}\/messages$/.test(route)) failed('action');
    const res = await fetch('https://discord.com/api/v10/' + route, {
      method: body ? 'POST' : 'GET', redirect: 'error', signal: AbortSignal.timeout(12000),
      headers: { authorization: 'Bot ' + token, 'content-type': 'application/json' },
      body: body ? JSON.stringify(body) : undefined
    });
    if (!res.ok) throw Object.assign(new Error('Discord request failed'), { status: res.status });
    return res.json();
  }
  const box = mailbox({ owner, bot, ready, notify: emit, send: api });
  const gateway = createDiscordGateway({ token, applicationId: bot, api,
    async onMessage(m) {
      if (m?.author?.id !== owner) return;
      await ready();
      box.receive(m);
    }
  });
  let last;
  const monitor = setInterval(() => {
    const state = gateway.status();
    if (last === state) return;
    last = state;
    if (!['offline', 'connecting', 'online'].includes(state)) return fatal('gateway');
    emit({ type: 'state', state });
  }, 1000);
  const conflict = setInterval(() => ready().catch(err => fatal(issue(err))), 30000);
  function fatal(code) {
    clearInterval(monitor); clearInterval(conflict); gateway.close();
    emit({ type: 'error', code });
    lines.close();
  }
  lines.on('line', line => {
    try { box.reply(JSON.parse(line)).catch(() => fatal('unavailable')); }
    catch { fatal('unavailable'); }
  });
  await gateway.start();
}

async function main(mode) {
  if (!['call','listen'].includes(mode)) failed('action');
  process.env.REACH_CONNECTIONS_OAUTH = join(root, 'accounts-private', 'connections-oauth.json');
  const lines = createInterface({ input: process.stdin, crlfDelay: Infinity });
  if (mode === 'listen') lines.once('close', () => process.exit(0));
  const input = await new Promise(resolve => lines.once('line', resolve));
  const request = JSON.parse(input);
  const { discord } = await json(process.env.REACH_CONNECTIONS_OAUTH);
  if (!snow(request.bot) || discord?.clientId !== request.bot || !discord.botToken) failed('binding');
  if (mode === 'listen') return listen(request, discord.botToken, lines);
  const { executeDiscordTool } = await import(moduleUrl('discord-tool.mjs'));
  try {
    const result = await control(request, executeDiscordTool);
    process.stdout.write(result);
  } catch (err) {
    if (/^channel (?:was not found|name is ambiguous|must be)/.test(err.message)) failed('channel');
    if (/^guild (?:was not found|is ambiguous|must be)/.test(err.message)) failed('guild');
    throw err;
  }
}

if (import.meta.main) {
  main(process.argv[2]).catch(err => {
    emit({ type: 'error', code: issue(err) });
    process.exitCode = 1;
    process.stdin.destroy();
  });
}
