// Isolated transport check. Listen on an ephemeral loopback port for one child.
import { createServer } from 'node:http'
import { spawn } from 'node:child_process'
import { once } from 'node:events'
import assert from 'node:assert/strict'
import { resolve } from 'node:path'
const exe = resolve(process.argv[2])
const seen = []
let route = 0
const server = createServer(async (req, res) => {
  seen.push(req.url)
  if (req.url === '/health' || req.url === '/wrong/health') {
    assert.equal(req.headers.authorization, undefined)
    assert.equal(req.headers['x-reach-token'], undefined)
    res.end(JSON.stringify({service:req.url === '/health' ? 'vivaldi-ai-panel-bridge' : 'unrelated',ok:true}))
  } else if (req.url === '/api/reach/models') {
    assert.equal(req.headers.authorization, 'Bearer test')
    res.end(JSON.stringify({models:['test-model','embed-v3']}))
  } else if (req.url === '/api/reach/chat') {
    assert.equal(req.headers.authorization, 'Bearer test')
    assert.equal(req.headers['x-reach-token'], 'test-reach')
    assert.equal(req.headers.accept, 'text/event-stream')
    let input = ''
    for await (const chunk of req) input += chunk.toString('utf8')
    assert.deepEqual(JSON.parse(input), {model:'test-model',messages:[{role:'user',content:'test request'}],stream:true,stream_options:{include_usage:true},tool_choice:'none'})
    res.writeHead(200, {'Content-Type':'text/event-stream'})
    const body = Buffer.from('data: {"choices":[{"delta":{"content":"Hi 🍁"}}]}\r\n' +
      'data: {"usage":{"prompt_tokens":12,"completion_tokens":3},"timings":{"predicted_ms":150}}\r\ndata: [DONE]\r\n')
    const at = body.indexOf('🍁') + 1
    res.write(body.subarray(0,at))
    setTimeout(() => res.end(body.subarray(at)), 40)
  } else if (req.url === '/sample/route') {
    assert.equal(req.headers.authorization, 'Bearer test')
    assert.equal(req.headers['x-reach-token'], 'test-reach')
    let input = ''
    for await (const chunk of req) input += chunk.toString()
    const body = JSON.parse(input)
    assert.equal(body.model, 'nemotron-cascade-3-30b-a3b')
    assert.equal(body.parallel_tool_calls, false)
    assert.equal(body.stream_options.include_usage, true)
    const offered = body.tools?.map(tool => tool.function.name) ?? []
    const turn = ++route
    const frame = (delta, finish_reason=null) => 'data: ' + JSON.stringify({choices:[{index:0,delta,finish_reason}]}) + '\n\n'
    const text = content => frame({content}, 'stop')
    const call = (id, name, args) =>
      frame({tool_calls:[{index:0,id,type:'function',function:{name,arguments:args.slice(0,1)}}]}) +
      frame({tool_calls:[{index:0,function:{arguments:args.slice(1)}}]}, 'tool_calls')
    res.writeHead(200, {'Content-Type':'text/event-stream'})
    let wire = ''
    if (turn === 1) {
      assert.equal(body.tool_choice,'none')
      wire = text('MAPLE_TOOLS')
    } else if (turn === 2) {
      assert.deepEqual(offered, ['search_tools'])
      assert.equal(body.tool_choice.function.name,'search_tools')
      wire = call('r1','search_tools','{"query":"vivaldi_list_tabs"}')
    } else if (turn === 3) {
      assert.deepEqual(offered, ['vivaldi_list_tabs'])
      assert.equal(body.tools[0].function.parameters.properties.window.type,'integer')
      assert.equal(body.messages.length,2)
      assert.equal(body.messages[1].content,'synthetic request')
      wire = call('r2','vivaldi_list_tabs','{"window":3}')
    } else if (turn === 4) {
      assert.deepEqual(offered, [])
      assert.equal(body.messages[2].tool_calls[0].id,'r2')
      assert.equal(body.messages[3].tool_call_id,'r2')
      assert.equal(body.messages[3].role,'tool')
      assert.equal(body.messages[3].content,'Sample tab')
      wire = text('One sample tab.')
    } else {
      assert.ok(turn <= 7)
      assert.equal(body.tool_choice.function.name, 'pc_status')
      wire = turn === 5 ? text('Done.') : call('r3','pc_status','{}')
    }
    const usage = {prompt_tokens: turn * 10, completion_tokens: turn * 2}
    wire += 'data: ' + JSON.stringify({choices: [], usage}) + '\n\n'
    res.end(wire + (turn === 7 ? '' : 'data: [DONE]\n\n'))
  } else if (req.url === '/api/mcp') {
    assert.equal(req.headers.authorization, 'Bearer test')
    let input = ''
    for await (const chunk of req) input += chunk.toString()
    const {method,params} = JSON.parse(input)
    if (method === 'tools/list') {
      assert.deepEqual(params,{})
      res.end(JSON.stringify({result:{tools:[
        {name:'pc_status'}, {name:'other_command'},
        {name:'vivaldi_list_tabs',inputSchema:{type:'object',properties:{window:{type:'integer'}}}}
      ]}}))
      return
    }
    assert.equal(method,'tools/call')
    if (params.name === 'vivaldi_list_tabs') {
      assert.deepEqual(params.arguments,{window:3})
      res.end(JSON.stringify({result:{content:[{text:'Synthetic tab list'}]}}))
      return
    }
    assert.equal(params.name,'vivaldi_create_event')
    assert.deepEqual(params.arguments, {calendar:'primary',title:'Test event',description:'',location:'',
      start:'2024-02-29',end:'2024-03-01',allow_conflict:false})
    res.end(JSON.stringify({result:{content:[{text:JSON.stringify({success:true,created:true,event:{event_id:'fixture'}})}]}}))
  } else if (req.url.endsWith('/models')) {
    assert.equal(req.method, 'GET')
    assert.equal(req.headers.authorization, 'Bearer sample-only')
    assert.equal(req.headers['x-reach-token'], undefined)
    assert.equal(req.headers.cookie, undefined)
    if (req.url === '/sample/models') res.end(JSON.stringify({data:[{id:'fixture-chat'},{id:'embed-v3'}]}))
    else if (req.url === '/empty/models') res.end(JSON.stringify({data:[]}))
    else if (req.url === '/redirect/models') { res.writeHead(302, {Location:'/unexpected'}); res.end() }
    else { res.writeHead(401); res.end('ignored sample-only') }
  } else if (req.url === '/redirect') {
    res.writeHead(302, {Location:'/unexpected'})
    res.end()
  } else {
    res.writeHead(401)
    res.end('ignored diagnostic')
  }
})
server.listen(0,'127.0.0.1')
await once(server,'listening')
try {
  const child = spawn(exe,['--test-bridge',String(server.address().port)],{windowsHide:true,timeout:20000,stdio:'inherit'})
  const [code] = await once(child,'exit')
  assert.equal(code,0,'Transport fixture failed at '+code+' after '+seen.join(', '))
  assert.deepEqual(seen,['/health','/wrong/health','/api/reach/models','/api/reach/chat','/redirect','/denied','/api/mcp','/api/mcp', ...Array(7).fill('/sample/route'), '/api/mcp',
    '/sample/models','/denied/models','/empty/models','/redirect/models'])
  console.log('Loopback models, streaming, redirects, API verification, calendar creation, native discovery, per-call usage, recovery, result pairing and interruption checks passed.')
} finally { server.close() }
