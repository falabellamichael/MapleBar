// This server never imports credentials or contacts a player. The optional
// integration uses the installed server's factory with a synthetic executor.
import { createInterface } from 'node:readline';
import { pathToFileURL } from 'node:url';
import { createRequire } from 'node:module';
import assert from 'node:assert/strict';

globalThis.fetch = () => { throw Error('No network in the player fixture'); };
const uri = 'spotify:track:CaseTest123';
let searches = 0;
let writes = 0;
const active = {device_id:'local', name:'Sample PC', device_type:'computer', is_active:true, volume:35};
async function simulate(args) {
  if (args.action === 'search') {
    assert.equal(++searches, 1);
    assert.equal(args.query, 'Example 🍁');
    assert.equal(args.type, 'track');
    assert.equal(args.limit, 1);
    return JSON.stringify({tracks:[{name:'Example',uri}]});
  }
  if (args.action === 'play') {
    assert.equal(++writes, 1);
    assert.equal(searches, 1);
    assert.equal(args.uri, uri);
    return '{}';
  }
  if (args.action === 'devices') return JSON.stringify({devices:[active]});
  if (args.action === 'now_playing') {
    assert.equal(writes, 1);
    return JSON.stringify({currently_playing:{uri, description:'Example 🍁',is_playing:true}});
  }
  throw Error('Unexpected simulated operation');
}

if (process.env.MAPLE_TEST_FACTORY === 'yes') {
  const path = 'D:/mcp/opencode-spotify/server.mjs';
  const module = pathToFileURL(path);
  const {createServer} = await import(module);
  const require = createRequire(module);
  const transport = require.resolve('@modelcontextprotocol/sdk/server/stdio.js');
  const {StdioServerTransport} = await import(pathToFileURL(transport).href);
  await createServer(simulate, {delay:async()=>{}, lookup:async()=>[]}).connect(new StdioServerTransport());
} else {
  const lines = createInterface({input:process.stdin, crlfDelay:Infinity});
  let ready = false;
  let id = 0;
  for await (const line of lines) {
    const req = JSON.parse(line);
    if (req.method === 'notifications/initialized') { ready = true; continue; }
    assert.equal(req.id, ++id);
    let result;
    if (req.method === 'initialize') {
      assert.equal(req.params.protocolVersion, '2025-11-25');
      result = {protocolVersion:'2025-11-25'};
    } else {
      assert.ok(ready);
      assert.equal(req.method,'tools/call');
      const {name, arguments:args} = req.params;
      let data;
      if (name === 'search') {
        data = JSON.parse(await simulate({...args,action:'search'})).tracks;
      } else if (name === 'playback') {
        if (args.action === 'play') {
          assert.deepEqual(args,{action:'play',uri});
          await simulate(args);
          data = {verified:true,is_playing:true,device:active.name,description:'Example 🍁'};
        } else if (args.action === 'pause') data = {};
        else if (args.action === 'volume') {
          assert.equal(args.level,99);
          data = {actual_volume:100, verified_after_write:true};
        } else {
          assert.deepEqual(args,{action:'queue_move',queue_position:3,destination_position:0});
          data = {moved:true};
        }
      } else if (name === 'devices') data = [active];
      else throw Error('Unsupported fixture request');
      result = {content:[{type:'text', text:JSON.stringify(data)}], isError:false};
    }
    const reply = Buffer.from(JSON.stringify({jsonrpc:'2.0',id,result})+'\n');
    process.stdout.write('{"jsonrpc":"2.0","id":-1,"result":{}}\n');
    const split = Math.max(3, reply.indexOf('🍁') + 1);
    process.stdout.write(reply.subarray(0,split));
    await new Promise(resolve=>setTimeout(resolve,10));
    process.stdout.write(reply.subarray(split));
  }
}
