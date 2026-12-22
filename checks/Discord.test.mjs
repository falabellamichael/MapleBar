import test from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { mkdir, mkdtemp, writeFile, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';
import { incoming, mailbox, control } from '../native/MapleDiscord.mjs';
import { checkUrl, web } from '../native/MapleWeb.mjs';

const owner='123456789012345678', bot='222222222222222222', id='333333333333333333';
const channel='444444444444444444', guild='555555555555555555';
const dm={ id, type:0, author:{id:owner}, channel_id:channel, timestamp:new Date().toISOString(),content:'Hello' };
const mention={...dm, guild_id:guild, mentions:[{id:bot}], content:'<@!'+bot+'> Hello'};

test('stdio listener accepts a reply, closes with Maple and refuses a second Studio listener', {timeout:10000},async t=>{
  const folder=await mkdtemp(join(tmpdir(),'maple-discord-'));
  t.after(()=>rm(folder,{recursive:true,force:true}));
  const service=join(folder,'SignalREACH/accounts-service/service');
  const config=join(folder,'SignalREACH/accounts-private');
  const settings=join(folder,'Reach Studio/settings.json');
  for(const dir of [service,config,join(folder,'Reach Studio')])await mkdir(dir,{recursive:true});
  await writeFile(join(config,'connections-oauth.json'),JSON.stringify({discord:{clientId:bot,botToken:'fixture'}}));
  await writeFile(join(service,'discord-chat.mjs'),[
    "export function createDiscordGateway({onMessage}){",
    "const message="+JSON.stringify(dm)+";",
    "globalThis.fetch=async(url,opts)=>{",
    "if(url!=='https://discord.com/api/v10/channels/'+message.channel_id+'/messages'||JSON.parse(opts.body).content!=='answer')throw Error();",
    "return Response.json(message);};",
    "return {start:()=>onMessage(message),status:()=>'online',close(){}};}"
  ].join('\n'));
  for(const chatEnabled of [false,true]){
    await writeFile(settings,JSON.stringify({plugins:{discord:{clientId:bot,chatEnabled}}}));
    const child=spawn(process.execPath,[fileURLToPath(new URL('../native/MapleDiscord.mjs',import.meta.url)),'listen'],{
      windowsHide:true,env:{...process.env,LOCALAPPDATA:folder,APPDATA:folder}
    });
    const exit=once(child,'exit');
    const timeout=setTimeout(()=>child.kill(),4000);
    try{
      const lines=createInterface({input:child.stdout})[Symbol.asyncIterator]();
      const get=async()=>JSON.parse((await lines.next()).value);
      child.stdin.write(JSON.stringify({owner,bot})+'\n');
      if(chatEnabled)assert.equal((await get()).code,'studio');
      else {
        assert.equal((await get()).type,'request');
        child.stdin.write(JSON.stringify({id,text:'answer'})+'\n');
        assert.equal((await get()).type,'delivered');
        assert.equal((await get()).state,'online');
      }
      child.stdin.end();
      const [code]=await exit;
      assert.ok(code===0||chatEnabled&&code===1);
    }finally{clearTimeout(timeout);child.kill();}
  }
});

test('verified owner DM or explicit mention only',()=>{
  assert.deepEqual(incoming(dm,owner,bot),{ id,channel,dm:true,text:'Hello' });
  assert.deepEqual(incoming(mention,owner,bot),{ id,channel,dm:false,text:'Hello' });
  assert.equal(incoming({...mention,type:19,content:'Hey <@'+bot+'>'},owner,bot).text,'Hey');
  for (const patch of [{author:{id:channel}},{author:{id:owner,bot:true}},{type:7},{webhook_id:id},
    {application_id:id},{mentions:[]},{content:'ordinary chat'},{type:19,content:'reply ping'},
    {content:'<@'+bot+'>'},{timestamp:'2021-01-01T00:00:00Z'},{timestamp:null},{channel_id:'bad'}])
    assert.equal(incoming({...mention,...patch},owner,bot),undefined);
  assert.equal(incoming({...dm,author:{id:channel}},owner,bot),undefined);
});
test('one response for a repeated event and no model-controlled destination or pings',async()=>{
  const output=[], posts=[];
  const box=mailbox({owner,bot,ready:async()=>{},notify:e=>output.push(e),send:async(route,body)=>{
    posts.push({route,body}); return {id,channel_id:channel};
  }});
  box.receive(mention);box.receive(mention);box.receive({...dm,id:bot});
  assert.equal(output.length,1);
  await box.reply({id:bot,text:'not this message'});
  assert.equal(posts.length,0);
  await Promise.all([box.reply({id,text:'@everyone',channel:guild}),box.reply({id,text:'duplicate'})]);
  assert.equal(posts.length,1);
  const {route,body}=posts[0];
  assert.equal(route,'channels/'+channel+'/messages');
  assert.deepEqual(body.allowed_mentions,{parse:[],replied_user:false});
  assert.equal(body.nonce,id);assert.equal(body.enforce_nonce,true);
  assert.deepEqual(body.message_reference,{message_id:id,fail_if_not_exists:true});
  assert.equal(output[1].type,'delivered');assert.equal(output[2].id,bot);
  await box.reply({id:bot,text:'x'.repeat(1901)});
  assert.equal(output[3].type,'failed');assert.equal(posts.length,1);
});
test('a Studio conflict before delivery cancels the post', async()=>{
  const output=[]; let posts=0;
  const box=mailbox({owner,bot,ready:async()=>{throw Object.assign(Error(),{maple:'studio'});},
    notify:e=>output.push(e),send:async()=>{posts++}});
  box.receive(dm);await box.reply({id,text:'Test'});await box.reply({id,text:'Test'});
  assert.equal(posts,0);assert.equal(output[1].code,'studio');
});
test('only verified, named channel operations can send or read',async()=>{
  const calls=[];
  const execute=async args=>{
    calls.push(args);
    return JSON.stringify({bot:{id:bot,username:'Bot',bot:true},guilds:[{id:guild,name:'Group'}],
      guild:{name:'Group',id:guild},channel:{name:'chat',id:channel},channels:[{name:'chat'}],sent:true,message:{id},messages:[]});
  };
  const lookup=JSON.parse(await control({action:'resolve',bot,channel,content:'private draft'},execute));
  assert.deepEqual(lookup,{server:'Group',name:'chat',guild,channel});
  assert.deepEqual(calls.at(-1),{action:'resolve_channel',guild:'',channel});
  assert.match(await control({action:'channels',bot},execute),/#chat/);
  assert.equal(calls.at(-1).guild_id,guild);
  await control({action:'read',bot,channel:'#chat',limit:3},execute);
  assert.equal(calls.at(-1).action,'read_messages_named');
  assert.equal(calls.at(-1).limit,3);
  await control({action:'send',bot,channel:'#chat',content:'Hello!'},execute);
  assert.deepEqual(calls.at(-1),{action:'send_message_named',guild:'',channel:'#chat',content:'Hello!'});
  for(const patch of [{action:'send_message'},{bot:id},{channel:''},{content:''},{action:'read',limit:999}])
    await assert.rejects(control({bot,action:'send',channel,content:'X',...patch},execute));
  assert.equal(calls.filter(c=>c.action.startsWith('send')).length,1);
});
test('public web restrictions cover local addresses, tailnet, credentials and redirects',async()=>{
  for (const link of ['file:///a','http://localhost','http://127.0.0.1/','http://127.1/','http://10.0.1.1/',
    'http://192.168.1.1','http://100.100.100.100/','http://169.254.169.254','http://[::1]/',
    'http://[::ffff:7f00:1]','http://host.ts.net','https://user@example.org/','https://example.org:8080/',
    'https://example.org/?access_token=placeholder']) assert.throws(()=>checkUrl(link));
  const fromWeb=async(args,{fetchImpl})=>{
    await assert.rejects(fetchImpl(new URL('http://192.168.1.1/'),{}));
    return JSON.stringify({url:args.url,text:'Public text'});
  };
  assert.match(await web({action:'web_fetch',url:'https://example.org/'},fromWeb),/Public text/);
  await assert.rejects(web({action:'pc_powershell'},fromWeb));
  const results=await web({action:'web_search',query:'docs'},async()=>JSON.stringify({results:[
    {url:'https://example.org/',title:'Good'},{url:'http://localhost/',title:'Bad'}]}));
  assert.equal(results,'Good\n<https://example.org/>');
});
