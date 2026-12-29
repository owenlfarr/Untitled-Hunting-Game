'use strict'
// Run the Android worker's JS entrypoint on the development machine. The
// native Android loader and actual wireless transport still require a Quest.
const assert = require('node:assert/strict')
const net = require('node:net')
const { spawn } = require('node:child_process')
const { once } = require('node:events')
const { createInterface } = require('node:readline')
const { randomBytes } = require('node:crypto')
const { setTimeout: delay } = require('node:timers/promises')
const path = require('node:path')
const token = randomBytes(16).toString('hex')
const internet = process.argv.includes('--internet')
const env = { ...process.env, HUSH_TRANSPORT: process.argv.includes('--relay') ? 'relay' : internet ? 'dht' : 'lan', HUSH_TEST_GROUP: token }
const source = path.join(__dirname,'../Lobby')
const mobile = process.env.HUSH_QUEST_BUNDLE || source
const pc = process.env.HUSH_PC_LOBBY || source
const address = '127.0.0.1'
const game = net.createServer(socket => {
  socket.on('error',err=>{ if(err.code!=='ECONNRESET') throw err })
  socket.pipe(socket)
})
const children = []
const sockets = []

function launch (file, ...args) {
  const quest = file === 'quest.cjs'
  const node = (quest ? process.env.HUSH_QUEST_NODE : process.env.HUSH_PC_NODE) || process.execPath
  const child = spawn(node, [path.join(quest ? mobile : pc, file), ...args], {
    env, windowsHide: true, stdio: ['pipe', 'pipe', 'inherit']
  })
  children.push(child)
  return child
}

async function connect (port) {
  for (let attempt = 0; attempt < 100; attempt++) {
    const socket = net.connect(port, address)
    try {
      await once(socket, 'connect')
      sockets.push(socket)
      return socket
    } catch (e) {
      socket.destroy()
      if (e.code !== 'ECONNREFUSED') throw e
      await delay(50)
    }
  }
  throw Error('No lobby worker')
}

function control (input, output) {
  const messages = createInterface({ input })[Symbol.asyncIterator]()
  return {
    send (cmd) { output.write(JSON.stringify(cmd) + '\n') },
    async wait (type) {
      while (true) {
        const { done, value } = await messages.next()
        assert(!done, 'Worker stopped before ' + type)
        const msg = JSON.parse(value)
        if (msg.type === type) return msg
        assert.notEqual(msg.type, 'failed')
      }
    }
  }
}

async function check () {
  const both = process.argv.includes('--both-mobile')
  const reserve = () => net.createServer().listen(0, address)
  const probes = both ? [reserve(),reserve()] : [reserve()]
  await Promise.all(probes.map(probe => once(probe,'listening')))
  const ports = probes.map(probe => probe.address().port)
  await Promise.all(probes.map(probe => new Promise(resolve => probe.close(resolve))))
  game.listen(0, address)
  await once(game, 'listening')
  for (const port of ports) launch('quest.cjs', token, String(port))
  async function mobileControl (index = 0) {
    const socket = await connect(ports[index])
    socket.write(token+'\n')
    const client = control(socket,socket)
    await client.wait('ready')
    return { ...client, close:()=>socket.destroy() }
  }
  function desktopControl () {
    const desktop = launch('lobby.cjs')
    return { ...control(desktop.stdout, desktop.stdin), close:()=>desktop.stdin.end() }
  }
  async function exchange (mobileHosts, code, name) {
    const headset = await mobileControl()
    const windows = both ? await mobileControl(1) : desktopControl()
    const [host, guest] = mobileHosts ? [headset,windows] : [windows,headset]
    host.send({type:'browse'})
    host.send({type:'host',port:game.address().port,seed:randomBytes(32).toString('hex'),
      code,info:{name,day:9,online:1,used:1}})
    await host.wait(internet ? 'online' : env.HUSH_TRANSPORT)
    guest.send({type:'browse'})
    let id = null
    if (code === 'PUBLIC') {
      const room = await guest.wait('room')
      assert.equal(room.name,name)
      assert.equal(room.online,1)
      assert.equal(room.lan,env.HUSH_TRANSPORT==='lan')
      assert.equal(!!room.relay,env.HUSH_TRANSPORT==='relay')
      id = room.id
    }
    guest.send({type:'join',code,id})
    const proxy = await guest.wait('connect')
    const stream = await connect(proxy.port)
    const payload = randomBytes(16384)
    const echo = new Promise((resolve,reject)=>{
      let size=0
      const parts=[]
      stream.on('data',bytes=>{
        parts.push(bytes)
        size+=bytes.length
        if (size>=payload.length) resolve(Buffer.concat(parts))
      })
      stream.once('error',reject)
      stream.once('end',()=>reject(Error('Disconnected during game data transfer')))
    })
    stream.write(payload)
    assert.deepEqual(await echo,payload)
    stream.end()
    await once(stream,'close')
    guest.close()
    host.close()
    console.log('PASS',env.HUSH_TRANSPORT,both?'Quest host / Quest guest':mobileHosts?'Quest host / PC guest':'PC host / Quest guest',
      code==='PUBLIC'?'public listing':'private code','and binary round trip')
    await delay(300)
  }
  await exchange(false,'PUBLIC','Oak')
  await exchange(true,'ABCDEFGH2345','Snow')
  await exchange(true,'PUBLIC','Mountain')
  await exchange(false,'MNPQRSTU6789','Maple')
}
const timer = setTimeout(() => { throw Error('Mobile lobby test timeout') }, env.HUSH_TRANSPORT==='lan' ? 30000 : 150000)
check().catch(error => { console.error(error); process.exitCode = 1 }).finally(() => {
  clearTimeout(timer)
  for (const socket of sockets) socket.destroy()
  for (const child of children) child.kill()
  game.close()
})
