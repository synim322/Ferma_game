// Private Island Jam server. Run on loopback behind an HTTPS reverse proxy.
import { createServer } from 'node:http'
import { createHash, randomUUID } from 'node:crypto'
import { DatabaseSync } from 'node:sqlite'
import { fileURLToPath } from 'node:url'

const db = new DatabaseSync(process.env.ISLAND_DB || fileURLToPath(new URL('./islands.sqlite', import.meta.url)))
db.exec('PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;')
db.exec([
  'CREATE TABLE IF NOT EXISTS artists(id TEXT PRIMARY KEY, credential TEXT UNIQUE, name TEXT, island TEXT, scene TEXT)',
  'CREATE TABLE IF NOT EXISTS links(a TEXT REFERENCES artists, b TEXT REFERENCES artists, sender TEXT, PRIMARY KEY(a,b))',
  'CREATE TABLE IF NOT EXISTS songs(id TEXT PRIMARY KEY, lead TEXT REFERENCES artists, guest TEXT REFERENCES artists, score TEXT, UNIQUE(lead,score))'
].join(';'))
const one = (sql, ...args) => db.prepare(sql).get(...args)
const run = (sql, ...args) => db.prepare(sql).run(...args)
const all = (sql, ...args) => db.prepare(sql).all(...args)
const uuid = () => randomUUID().replaceAll('-', '')
const hash = text => createHash('sha256').update(text).digest('hex')
const live = new Map(), sessions = new Map()
const capacity = 12 // Always reserve one place for the owner.
const guests = host => [...live].filter(([,p])=>p.place===host)
const online = id => Date.now() - live.get(id)?.time < 12000
const home = id => online(id) && !live.get(id).place
const artist = id => one('SELECT id,name,island FROM artists WHERE id=?', id)
const pair = (a,b) => [a,b].sort()
const link = (a,b) => one('SELECT sender FROM links WHERE a=? AND b=?', ...pair(a,b))
const friends = (a,b) => link(a,b)?.sender === null

function check(ok, error='invalid') {
  if (!ok) throw new RangeError(error)
}
function integer(n, low, high) {
  check(Number.isInteger(n) && n >= low && n <= high)
  return n
}
function label(s, length=24) {
  check(typeof s === 'string' && s.trim() && s.length <= length && !/[<>\x00-\x1f]/u.test(s))
  return s.trim()
}
function numbers(items, length, max, min=0) {
  check(Array.isArray(items) && items.length === length)
  return items.map(x => integer(x, min, max))
}
function scene(v) {
  const size = integer(v.plots?.length, 1, 1000)
  return {plots:numbers(v.plots,size,108), deadlines:numbers(v.deadlines,size,2147483647,-1),
    grades:numbers(v.grades,size,4), bench:integer(v.bench,0,size), gear:numbers(v.gear,3,3),
    house:integer(v.house,0,2147483647), legacy:v.legacy===true}
}
function voice(v) {
  if (!v) return null
  const mode = integer(v.mode,0,1)
  check(!mode || /^[0-4]{8}$/.test(v.notes))
  return {mode, notes:mode?v.notes:'', chorus:mode && /^[0-4]{8}$/.test(v.chorus)?v.chorus:'',
    singer:integer(v.singer,0,3), chorusSinger:integer(v.chorusSinger,0,3), backingSinger:integer(v.backingSinger,0,3),
    beat:integer(v.beat,0,3), layerBeat:v.layerBeat===true, voiceDb:integer(v.voiceDb,-18,6),
    beatDb:integer(v.beatDb,-18,0), pan:integer(v.pan,-4,4), shift:integer(v.shift,-150,150)}
}
function score(s) {
  const data = {title:label(s.title), bpm:integer(s.bpm,60,180), pattern:integer(s.pattern,0,134217727),
    soundVersion:integer(s.soundVersion,0,2), steps:numbers(s.steps,75,65535),
    tones:numbers(s.tones,15,5), mix:numbers(s.mix,15,511), verse:voice(s.verse)}
  check(data.tones.every((t,i)=>t!==5 || [0,3,4].includes(i)))
  check(data.mix.every(x => [0,3,6].every(i => ((x >> i) & 7) <= 4)))
  check(data.pattern || data.steps.some(Boolean) || data.verse?.beat || data.verse?.mode)
  return data
}
function release(lead, guest, song) {
  const data=JSON.stringify(score(song))
  check(!one('SELECT id FROM songs WHERE lead=? AND score=?', lead,data),'duplicate')
  run('INSERT INTO songs VALUES(?,?,?,?)',uuid(),lead,guest,data)
}
function graph(me, op, to) {
  check(typeof to==='string' && to!==me && artist(to))
  const edge=link(me,to)
  if (op==='invite') {
    check(!edge && one('SELECT id FROM songs WHERE lead=? OR guest=?',to,to),'changed')
    run('INSERT INTO links VALUES(?,?,?)',...pair(me,to),me)
  } else if (op==='accept') {
    check(edge?.sender===to,'changed')
    run('UPDATE links SET sender=NULL WHERE a=? AND b=?',...pair(me,to))
  } else {
    run('DELETE FROM links WHERE a=? AND b=?',...pair(me,to))
    if (sessions.get(me) && sessions.get(me)===sessions.get(to)) finish(sessions.get(me))
  }
}

function finish(jam) {
  sessions.delete(jam.host)
  sessions.delete(jam.guest)
}
function cleanup() {
  for (const [id] of live) if (!online(id)) live.delete(id)
  for (const jam of new Set(sessions.values())) {
    if (!home(jam.host) || live.get(jam.guest)?.place!==jam.host ||
        !live.get(jam.host).studio || (!jam.active && Date.now()>jam.expires)) finish(jam)
  }
}
setInterval(cleanup,5000).unref()

// Local island data is never modified by a session. Each musician controls two parts.
function collaborate(me, cmd) {
  const jam=sessions.get(me)
  if (cmd.op==='ask') {
    const host=live.get(me).place
    check(host && home(host) && friends(me,host) && live.get(host).studio,'away')
    check(!jam && !sessions.has(host),'busy')
    const request={id:uuid(),host,guest:me,active:false,expires:Date.now()+90000,
      version:1,title:'Над островами',bpm:96,votes:[false,false],
      rows:Array.from({length:4},()=>({pad:-1,bits:0,tone:0}))}
    sessions.set(host,request)
    sessions.set(me,request)
    return
  }
  check(jam && cmd.session===jam.id,'changed')
  const mine=jam.host===me?0:1
  if (cmd.op==='end') return finish(jam)
  if (cmd.op==='allow') {
    check(!mine && !jam.active)
    jam.active=true
    return
  }
  check(jam.active && jam.version===cmd.version,'changed')
  if (cmd.op==='vote') {
    check(jam.rows.slice(0,2).some(r=>r.bits) && jam.rows.slice(2).some(r=>r.bits),'empty')
    if (jam.votes[1-mine] && !jam.votes[mine]) {
      const steps=Array(75).fill(0), tones=Array(15).fill(0)
      for (const r of jam.rows) if (r.bits) {
        steps[r.pad] |= r.bits
        tones[Math.floor(r.pad/5)]=r.tone
      }
      release(jam.host,jam.guest,{title:jam.title,bpm:jam.bpm,soundVersion:2,steps,tones,mix:Array(15).fill(0),pattern:0})
      return finish(jam)
    }
    jam.votes[mine]=!jam.votes[mine]
    return
  }
  if (cmd.op==='part') {
    const index=integer(cmd.index,2*mine,2*mine+1)
    const row={pad:integer(cmd.pad,0,74),bits:integer(cmd.bits,0,65535),tone:integer(cmd.tone,0,5)}
    check(row.tone!==5 || [0,3,4].includes(Math.floor(row.pad/5)))
    check(!jam.rows.some((r,i)=>i!==index && r.bits && row.bits &&
      Math.floor(r.pad/5)===Math.floor(row.pad/5) && (r.pad===row.pad || r.tone!==row.tone)), 'clash')
    jam.rows[index]=row
  } else {
    check(!mine && cmd.op==='title')
    const title=label(cmd.title)
    jam.bpm=integer(cmd.bpm,60,180)
    jam.title=title
  }
  jam.version++
  jam.votes=[false,false]
}

function sync(credential, cmd) {
  const {name,island,op}=cmd
  if (!cmd.push) cmd.view=null
  const who=label(name), where=label(island)
  let me=one('SELECT id FROM artists WHERE credential=?',credential)?.id
  if (!me) {
    check(cmd.view && op==='poll','login')
    me=uuid()
    run('INSERT INTO artists VALUES(?,?,?,?,?)',me,credential,who,where,JSON.stringify(scene(cmd.view)))
  }
  if (cmd.view) {
    const data=JSON.stringify(scene(cmd.view))
    run('UPDATE artists SET name=?,island=?,scene=? WHERE id=? AND (name<>? OR island<>? OR scene<>?)',
      who,where,data,me,who,where,data)
  }
  const place=typeof cmd.place==='string' && cmd.place && friends(me,cmd.place)?cmd.place:''
  const pos={id:me,name:who,x:integer(cmd.x,-10000,10000),z:integer(cmd.z,-10000,10000),
    look:integer(cmd.look,0,2147483647),dance:cmd.dance===true}
  cleanup()
  if (place && live.get(me)?.place!==place) check(guests(place).length<capacity-1,'full')
  const studio=cmd.view?cmd.view.gear[0]>0 && cmd.view.plots.some(x=>x>=105):live.get(me)?.studio
  live.set(me,{time:Date.now(),place,pos,studio})
  cleanup()
  if (op==='bye') {live.delete(me);cleanup();return {}}
  if (['invite','accept','remove'].includes(op)) {
    check(!place)
    graph(me,op,cmd.to)
    if (op==='remove' && live.get(cmd.to)?.place===me) live.delete(cmd.to)
    cleanup()
  }
  else if (op==='publish') release(me,null,cmd.song)
  else if (op!=='poll') collaborate(me,cmd)

  const links=all('SELECT id,name,island,sender FROM artists JOIN links ON id=CASE WHEN a=? THEN b ELSE a END WHERE a=? OR b=? ORDER BY name,id',me,me,me)
  const counts=new Map()
  for (const {place} of live.values()) if (place) counts.set(place,(counts.get(place) || 0)+1)
  for (const f of links) {
    f.status=!f.sender?3:f.sender===me?1:2
    f.online=f.status===3 && home(f.id)
    const visiting=counts.get(f.id) || 0
    f.count=f.status===3?visiting+(f.online?1:0):0
    f.full=f.status===3 && visiting>=capacity-1
    delete f.sender
  }
  const result={me,links,place,jam:sessions.get(me)}
  const host=place || me
  if (place) {
    const data=one('SELECT scene FROM artists WHERE id=?',place).scene
    result.sceneId=hash(data)
    if (result.sceneId!==cmd.sceneId) result.view=JSON.parse(data)
  }
  result.peers=guests(host).filter(([id])=>id!==me).map(([,p])=>p.pos)
  if (place && home(host)) result.peers.unshift(live.get(host).pos)
  const newest=one('SELECT id FROM songs ORDER BY rowid DESC LIMIT 1')?.id || '-'
  result.catalog=newest
  if (cmd.catalog!==newest) {
    result.songs=all('SELECT s.id,s.lead,s.guest,s.score,a.name artist,b.name partner FROM songs s JOIN artists a ON s.lead=a.id LEFT JOIN artists b ON s.guest=b.id ORDER BY s.rowid DESC LIMIT 60')
    for (const s of result.songs) {s.song=JSON.parse(s.score);delete s.score}
  }
  return result
}

createServer(async (req,res)=>{
  res.setHeader('Content-Type','application/json; charset=utf-8')
  res.setHeader('Cache-Control','no-store')
  try {
    check(req.method==='POST' && req.url==='/wave')
    const match=/^Bearer ([a-f0-9]{64})$/.exec(req.headers.authorization || '')
    check(match)
    let size=0
    const chunks=[]
    for await (const chunk of req) {
      size+=chunk.length
      check(size<=65536)
      chunks.push(chunk)
    }
    const cmd=JSON.parse(Buffer.concat(chunks).toString())
    res.end(JSON.stringify(sync(hash(match[1]),cmd)))
  } catch (e) {
    res.statusCode=400
    res.end(JSON.stringify({error:e instanceof RangeError?e.message:'invalid'}))
  }
}).listen(Number(process.env.ISLAND_PORT || 39850),'127.0.0.1',()=>console.log('Island Jam /wave ready'))
