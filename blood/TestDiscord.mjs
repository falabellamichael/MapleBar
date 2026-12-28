// Exercise the actual helper over stdio with an isolated local gateway.
// The fixture implements its own fetch. No Discord, provider or web traffic.
import { mkdtemp, mkdir, writeFile, readFile, rm } from 'node:fs/promises';
import { spawnSync } from 'node:child_process';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import assert from 'node:assert/strict';

const root = await mkdtemp(join(tmpdir(), 'maple-blood-discord-'));
const service = join(root, 'SignalREACH/accounts-service/service');
const config = join(root, 'SignalREACH/accounts-private');
const studio = join(root, 'Reach Studio');
const bot = '222222222222222222';

function gatewayModule() {
  return `
import { writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import assert from 'node:assert/strict';
const root = process.env.LOCALAPPDATA;
const channel = '444444444444444444';
const bot = '222222222222222222';
const owner = '123456789012345678';
const prompts = ['!status', '!help', 'hi 🍁', '!search maple', '!fetch https://example.org/', '!new', '/ps anything', 'look it up'];
const expected = ['Maple AI · API · Fixture', 'Maple AI · !status', 'Synthetic reply',
  'Maple result', '<https://example.org/>', 'Maple AI · Fresh conversation', 'Maple AI can only use public web tools', 'Source <https://example.org/>'];
export function createDiscordGateway({onMessage,token}) {
  assert.equal(token, 'fixture');
  assert.equal(process.env.MAPLE_API_KEY, undefined);
  let index = 0;
  const id = () => '33333333333333333' + index;
  async function submit() {
    const message = { id:id(), type:0, author:{id:owner}, channel_id:channel,
      timestamp:new Date().toISOString(), content:prompts[index] };
    await onMessage({...message, author:{id:channel}});
    await onMessage(message);
    await onMessage(message);
  }
  globalThis.fetch = async (url, options) => {
    assert.equal(url, 'https://discord.com/api/v10/channels/' + channel + '/messages');
    const body = JSON.parse(options.body);
    assert.equal(body.message_reference.message_id, id());
    assert.equal(body.nonce, id());
    assert.deepEqual(body.allowed_mentions, {parse:[],replied_user:false});
    assert.ok(body.content.startsWith(expected[index]));
    index++;
    if (index === prompts.length) {
      await writeFile(join(root,'Reach Studio/settings.json'),JSON.stringify({plugins:{discord:{clientId:bot,chatEnabled:true}}}));
      await writeFile(join(root, 'complete'), 'eight replies');
    } else setTimeout(submit, 30);
    return Response.json({id:'555555555555555555',channel_id:channel});
  };
  return {start(){setTimeout(submit,450)},status(){return 'online'},close(){}};
}
`;
}

try {
  for (const path of [service, config, studio]) await mkdir(path, { recursive:true });
  await writeFile(join(root,'maple-fixture'), 'isolated');
  await writeFile(join(config, 'connections-oauth.json'), JSON.stringify({discord:{clientId:bot,botToken:'fixture'}}));
  await writeFile(join(studio, 'settings.json'), JSON.stringify({plugins:{discord:{clientId:bot,chatEnabled:false}}}));
  await writeFile(join(service,'discord-chat.mjs'), gatewayModule());
  await writeFile(join(service,'discord-tool.mjs'), `
    import assert from 'node:assert/strict';
    export async function executeDiscordTool(args) {
      const guild = {id:'333333333333', name:'Test'};
      const channel = {id:'444444444444', name:'sample'};
      if (args.action === 'status') return JSON.stringify({bot:{id:'222222222222222222',bot:true,username:'Fixture'}});
      if (args.action === 'resolve_channel') {
        assert.deepEqual(args, {action:'resolve_channel',guild:'',channel:'#sample'});
        return JSON.stringify({guild, channel});
      }
      assert.deepEqual(args, {action:'send_message_named',guild:guild.id,channel:channel.id,content:'fixture only'});
      return JSON.stringify({sent:true,message:{id:'555555555555'},guild,channel});
    }`);
  await writeFile(join(service,'web-tool.mjs'), `
    export async function executeWebTool(input) {
      if (input.action === 'web_search' && input.query === 'maple')
        return JSON.stringify({results:[{title:'Maple result',url:'https://example.org/'}]});
      if (input.action === 'web_fetch' && input.url === 'https://example.org/')
        return JSON.stringify({url:input.url,text:'Synthetic page'});
      throw Error('unexpected input');
    }`);
  const child = spawnSync(process.argv[2], ['--test-discord',root], {
    windowsHide:true, timeout:22000, stdio:'inherit',
    env:{ ...process.env, APPDATA:root, LOCALAPPDATA:root, MAPLE_API_KEY:'synthetic-only' }
  });
  if (child.error) throw child.error;
  assert.equal(child.status, 0, 'offline Discord integration');
  assert.equal(await readFile(join(root,'complete'),'utf8'), 'eight replies');
  console.log('Blood Discord passed with 8 synthetic replies, verified channel IDs, public web, PC tool refusal, stop, restart and Studio conflict.');
} finally {
  await rm(root, {recursive:true, force:true, maxRetries:4});
}
