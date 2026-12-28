// Disposable subprocess protocol fixture for Maple's Blood verification suite.
// This module never loads ADLX, clpeak, a shell or a hardware library.
import {writeFileSync} from 'node:fs'
import {dirname, basename, resolve} from 'node:path'
import assert from 'node:assert/strict'

const [op, ...args] = process.argv.slice(2)
const snapshot = 'GPU AMD Radeon RX 6750 XT\nMinimum setting 500 MHz\nMaximum setting 2614 MHz\nVoltage setting 1165 mV\nMaximum VRAM 2264 MHz\nPower limit 15 %\nVRAM timing fast, options default fast\n'
const mode = process.env.MAPLE_TEST_GPU
if (op === '--list-devices') {
  assert.deepEqual(args, ['--vulkan'])
  console.log('   vulkan:12   AMD Radeon RX 6750 XT   [Discrete GPU]')
} else if (op === 'monitor') {
  assert.equal(args.length, 0)
  let stamp = 100
  process.stdout.write(snapshot + 'Temperature 40 C\nHotspot 43 C\nSample time 100 ms\n.\n')
  process.stdin.on('data', bytes => {
    for (const byte of bytes) {
      assert.equal(byte, 115)
      if (mode === 'timeout') continue
      stamp += 100
      const hot = mode === 'hot' ? 90 : 61
      process.stdout.write('Hotspot ' + hot + ' C\nTemperature 41 C\nSample time ' + stamp +
        ' ms\nLoad 95%\nLive core clock 2600 MHz\nLive VRAM clock unavailable\nLive core voltage 1090 mV\nGPU power 174 W\nFan 0 RPM\nVRAM used 3200 MB\n.\n')
    }
  })
} else if (op === '--devices') {
  assert.deepEqual(args.slice(0, -1), ['vulkan:12', '--single-precision-compute', '--global-memory-bandwidth',
    '--max-time-gpu', '150', '--warmup', '1', '--output'])
  const dest = resolve(args.at(-1))
  assert.equal(dirname(dest).toLowerCase(), process.cwd().toLowerCase())
  assert.match(basename(dest), /^RX6750XT-\d{8}-\d{6}-\d{3}\.running\.json$/)
  const series = (id,unit,x) => ({id, unit, duration_s: 0.25, metrics: ['float','float2','float4'].map((id,i) => ({id,value:x*(i+1)}))})
  const score = {schema:'clpeak/run', format_version:3, clpeak_version:'3.1.1',
    generated_at:'2026-12-23T01:26:11Z', duration_s:0.65, log:[],
    devices:[{name:'AMD Radeon RX 6750 XT',backend:'Vulkan',tests:[
      series('single_precision_compute','FLOPS',4e12),series('global_memory_bandwidth','B/s',130e9)]}]}
  if (mode === 'bad') score.devices[0].tests[0].metrics.pop()
  await new Promise(done => setTimeout(done, mode === 'bad' ? 30 : mode ? 2300 : 650))
  writeFileSync(dest, JSON.stringify(score), {flag:'wx'})
} else if (op === 'set_reset') {
  assert.deepEqual(args, ['factory'])
  console.log(snapshot + 'Factory tuning no\nVerified reset factory after write.')
} else if (op === 'status') {
  assert.equal(args.length, 0)
  console.log(snapshot + 'Factory tuning ' + (mode === 'refused' ? 'no' : 'yes'))
} else if (op === 'check_voltage' || op === 'set_voltage') {
  assert.deepEqual(args, ['1110'])
  console.log(op === 'check_voltage' ? 'Validated voltage 1110. No change.' : 'Verified voltage 1110 after write.')
} else {
  throw Error('Unexpected simulated operation')
}
