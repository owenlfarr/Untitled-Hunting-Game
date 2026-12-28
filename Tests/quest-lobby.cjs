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
const env = { ...process.env, HUSH_TRANSPORT: 'lan', HUSH_TEST_GROUP: token }
const address = '127.0.0.1'
const game = net.createServer(socket => socket.pipe(socket))
const children = []
const sockets = []

function launch (file, ...args) {
  const child = spawn(process.execPath, [path.join(__dirname, '../Lobby', file), ...args], {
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
  const probe = net.createServer().listen(0, address)
  await once(probe, 'listening')
  const port = probe.address().port
  await new Promise(resolve => probe.close(resolve))
  game.listen(0, address)
  await once(game, 'listening')
  launch('quest.cjs', token, String(port))
  const first = await connect(port)
  first.write(token + '\n')
  const host = control(first, first)
  host.send({ type: 'host', port: game.address().port, seed: randomBytes(32).toString('hex'),
    code: 'PUBLIC', info: { name: 'Mountain', day: 9, online: 1, used: 1 } })
  await host.wait('lan')
  const desktop = launch('lobby.cjs')
  const guest = control(desktop.stdout, desktop.stdin)
  guest.send({ type: 'browse' })
  const room = await guest.wait('room')
  assert.equal(room.name, 'Mountain')
  guest.send({ type: 'join', id: room.id, code: 'PUBLIC' })
  const proxy = await guest.wait('connect')
  const stream = await connect(proxy.port)
  const echo = once(stream, 'data')
  stream.write('ridge')
  assert.equal((await echo)[0].toString(), 'ridge')
  console.log('PASS  desktop finds and joins mobile JS host, game data round trip')
  stream.destroy()
  desktop.stdin.end()
  first.destroy()
  const second = await connect(port)
  second.write(token + '\n')
  const resumed = control(second, second)
  resumed.send({ type: 'host', port: game.address().port, seed: randomBytes(32).toString('hex'),
    code: 'ABCDEFGH2345', info: { name: 'Snow', day: 10, online: 1, used: 2 } })
  await resumed.wait('lan')
  console.log('PASS  same worker opens a new private session after disconnect')
}
const timer = setTimeout(() => { throw Error('Mobile lobby test timeout') }, 30000)
check().catch(error => { console.error(error); process.exitCode = 1 }).finally(() => {
  clearTimeout(timer)
  for (const socket of sockets) socket.destroy()
  for (const child of children) child.kill()
  game.close()
})
