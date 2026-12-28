// Mirror the private stdin/stdout contract with deterministic synthetic data.
import assert from 'node:assert/strict'
assert.deepEqual(process.argv.slice(2), ['--maple-chat','--loopback'])
let input = ''
process.stdin.setEncoding('utf8')
for await (const chunk of process.stdin) input += chunk
assert.deepEqual(JSON.parse(input), {provider:'codex', model:'test', messages:[{role:'user',content:'synthetic 🍁'}]})
console.error('Ignored adapter diagnostics')
console.log(JSON.stringify({type:'delta',delta:'reply '}))
await new Promise(done => setTimeout(done,260))
console.log(JSON.stringify({type:'delta',delta:'🍁'}))
console.log(JSON.stringify({type:'done', usage:{inputTokens:7,outputTokens:2,output_tokens_per_second:25}}))
