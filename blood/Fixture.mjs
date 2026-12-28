// Build an isolated browser fixture with Node 22+ built-in SQLite.
import { DatabaseSync } from 'node:sqlite'
import { copyFileSync, mkdirSync, writeFileSync } from 'node:fs'
import { join } from 'node:path'
const dir = process.argv[2]
if (!dir) throw Error('Supply an unused test directory')
mkdirSync(dir, {recursive: false})
// Match the published per-user connector layout without touching installed accounts.
const profile = join(dir, 'Local App Data 🍁')
const adapter = join(profile, 'Vivaldi-AI-Chat', 'bridge')
const player = join(profile, 'opencode-spotify')
mkdirSync(adapter, {recursive:true})
mkdirSync(player, {recursive:true})
writeFileSync(join(adapter, 'package.json'), '{"type":"module"}', {flag:'wx'})
copyFileSync(new URL('TestAdapter.mjs', import.meta.url), join(adapter, 'server.js'))
copyFileSync(new URL('TestSpotify.mjs', import.meta.url), join(player, 'server.mjs'))
const db = new DatabaseSync(join(dir,'Calendar'))
try {
  db.exec(`
    CREATE TABLE calendar(id INTEGER, active INTEGER, hidden INTEGER);
    CREATE TABLE events(id INTEGER, calendar_id INTEGER, title TEXT, description TEXT, start INTEGER, end INTEGER,
      all_day INTEGER, timezone TEXT, complete INTEGER, due INTEGER, location TEXT, trash INTEGER,
      delete_pending INTEGER, is_template INTEGER, status TEXT, task INTEGER, last_modified INTEGER);
    INSERT INTO calendar VALUES (1,1,0),(2,1,1),(3,0,0);
  `)
  const row = db.prepare('INSERT INTO events VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)')
  const t = BigInt(Date.UTC(2024,1,29)+11644473600000)*1000n
  const hour = 3600000000n
  const add = (id,title,{start=t,end=t+24n*hour,cal=1,task=0,all=1,trash=0,status='',done=0,due=0}={}) =>
    row.run(id,cal,title,'Test item',start,end,all,'X-VIVALDI-FLOATING',done,due,'Studio',trash,0,0,status,task,t)
  add(1,'Leap day 🍁')
  add(2,'Cancelled',{status:'CANCELED'})
  add(3,'Trash',{trash:1})
  add(4,'Hidden',{cal:2})
  add(5,'Disabled',{cal:3})
  add(6,'Previous month',{start:t-60n*24n*hour,end:t-59n*24n*hour})
  add(7,'Lunch',{start:t+12n*hour,end:t+13n*hour,all:0})
  add(8,'Open',{task:1,due:t+10n*hour})
  add(9,'Done',{task:1,done:1})
} finally { db.close() }
writeFileSync(join(dir,'Notes'),JSON.stringify({type:'root',children:[
  {type:'folder',children:[{type:'note',content:'First line\nNext line',last_modified:'13353638400000000'}]},
  {type:'trash',children:[{type:'note',content:'Never display'}]},
  {type:'note',subject:'日本語 🍁',content:'Note text'}
]}), {flag:'wx'})
