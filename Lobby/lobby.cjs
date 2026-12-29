'use strict'

// One process per game. Discovery never exposes the game's TCP listener.
// Photon hosts Internet rooms. Local discovery also works offline, and
// HUSH_TRANSPORT=dht is reserved for direct-transport diagnostics.
const crypto = require('node:crypto')
const net = require('node:net')
const udp = require('node:dgram')
const SecretStream = require('@hyperswarm/secret-stream')
const { createInterface } = require('node:readline')
const loopback = '127.0.0.1'
const group = '239.255.39.81'
const port = 39482
const scope = 'hush-ridge/4.1.1/7-photon/' + (process.env.HUSH_TEST_GROUP || 'live') + '/'
const mode = process.env.HUSH_TRANSPORT
function lobby (input, output, authorize = null) {
let dht = null
if (mode === 'dht') {
  try {
    const DHT = require('hyperdht')
    dht = new DHT({ ephemeral: true })
  } catch (error) {
    console.warn('Internet discovery unavailable', error.message)
  }
}
const send = (type, data = {}) => output.write(JSON.stringify({ type, ...data }) + '\n')
let relay = null
try { relay = require('./rendezvous.cjs')(mode,send) }
catch (error) { console.warn('Relay unavailable', error.message) }
const topic = code => crypto.createHash('sha256').update(scope + code).digest()
const key = buf => buf.toString('hex')
const validKey = id => typeof id === 'string' && /^[a-f0-9]{64}$/.test(id)
let advertiser, proxy, hosting, info, search, joined, listener, lan, lanServer, peerKeys, closing = false
const routes = new Map()
const active = new Set()
const probing = new Set()
const proof = (socket, code, kind) => crypto.createHmac('sha256', code)
  .update(socket.handshakeHash).update(scope + kind).digest('hex')

function agrees (socket, code, kind, received) {
  return validKey(received) && crypto.timingSafeEqual(Buffer.from(proof(socket, code, kind)), Buffer.from(received))
}

function watch (socket, ms) {
  active.add(socket)
  socket.setTimeout(ms)
  socket.on('error', () => socket.destroy())
  socket.on('close', () => active.delete(socket))
  return socket
}

// Keep backpressure in both directions when bridging streamx and Node TCP.
function bridge (socket, local) {
  socket.setTimeout(20000)
  local.setNoDelay(true)
  local.on('error', () => socket.destroy())
  local.on('close', () => socket.destroy())
  socket.on('close', () => local.destroy())
  socket.on('end', () => local.end())
  local.on('end', () => socket.end())
  socket.on('data', buf => { if (!local.write(buf)) socket.pause() })
  local.on('drain', () => socket.resume())
  local.on('data', buf => { if (!socket.write(buf)) local.pause() })
  socket.on('drain', () => local.resume())
  socket.resume()
}

// SecretStream preserves message boundaries. The first frame is always a
// small handshake and the rest is the existing binary game protocol.
function first (socket, callback) {
  socket.once('data', b => {
    socket.pause()
    if (b.length > 512) return socket.destroy()
    let msg
    try { msg = JSON.parse(b.toString()) } catch { return socket.destroy() }
    if (!msg || typeof msg !== 'object') return socket.destroy()
    callback(msg)
  })
}

function accept (socket) {
  watch(socket, 5000)
  if (!hosting || active.size > 24 || closing) return socket.destroy()
  first(socket, msg => {
    const kind = msg.kind
    if ((kind !== 'info' && kind !== 'play') || !agrees(socket, hosting.code, kind, msg.proof)) return socket.destroy()
    const response = { proof: proof(socket, hosting.code, 'reply/' + kind) }
    if (kind === 'info') {
      if (hosting.code !== 'PUBLIC') return socket.destroy()
      socket.end(Buffer.from(JSON.stringify({ ...response, ...info })))
      socket.resume()
      return
    }
    socket.write(Buffer.from(JSON.stringify(response)))
    bridge(socket, net.connect(hosting.port, loopback))
  })
}

async function advertise () {
  if (!dht || closing) return
  try {
    if (!listener) {
      const next = dht.createServer(accept)
      try { await next.listen(peerKeys) } catch (e) { await next.close().catch(()=>{}); throw e }
      listener = next
    }
    const stream = dht.announce(topic(hosting.code), peerKeys, listener.relayAddresses)
    await stream.finished()
    if (dht.nodes.toArray().length === 0) throw Error('offline')
    if (!closing) { send('online'); setTimeout(advertise, 60000).unref() }
  } catch {
    if (!closing) { send('offline'); setTimeout(advertise, 8000).unref() }
  }
}

function host (cmd) {
  hosting = cmd
  search = null
  peerKeys = SecretStream.keyPair(Buffer.from(cmd.seed, 'hex'))
  info = cmd.info
  if (relay) relay.host(key(topic(cmd.code)),key(peerKeys.publicKey),raw=>{
    if (closing || active.size>=24) return raw.destroy()
    accept(new SecretStream(false,raw,{keyPair:peerKeys}))
  },info,cmd.code === 'PUBLIC')
  if (!mode || mode === 'lan') {
    lanServer = net.createServer(tcp => {
      if (active.size >= 24) return tcp.destroy()
      tcp.setNoDelay(true)
      accept(new SecretStream(false, tcp, { keyPair: peerKeys }))
    })
    lanServer.maxConnections = 32
    lanServer.on('error', () => send('lanError'))
    lanServer.listen(0, '0.0.0.0', () => {
      const server = advertiser = udp.createSocket({ type: 'udp4', reuseAddr: true })
      const request = key(topic(cmd.code))
      const response = Buffer.from([request, key(peerKeys.publicKey), lanServer.address().port].join(' '))
      server.on('error', () => send('lanError'))
      server.on('message', (b, remote) => {
        if (b.length === 64 && b.toString() === request) server.send(response, remote.port, remote.address)
      })
      server.bind(port, () => {
        try { server.addMembership(group) } catch { send('lanError') }
        send('lan')
      })
    })
  }
  advertise()
}

function attach (socket, id, viaPhoton) {
  if (joined || socket.destroyed) return socket.destroy()
  joined = true
  if (!viaPhoton) relay?.close()
  search = null
  const local = proxy = net.createServer(tcp => {
    local.close()
    bridge(socket, tcp)
  })
  local.maxConnections = 1
  local.once('error', () => send('failed'))
  local.listen(0, loopback, () => send('connect', { port: local.address().port, id }))
  socket.once('close', () => { if (local.listening) local.close() })
}

function request (id, route, target) {
  const kind = target.join ? 'play' : 'info'
  const index = kind + id + (route.host ? 'lan' : route.relay ? 'relay' : 'dht')
  if (joined || closing || target !== search || probing.has(index) || probing.size >= 16) return
  probing.add(index)
  const remotePublicKey = Buffer.from(id, 'hex')
  const start = Date.now()
  // Reuse the authenticated Noise stream over the relay. Only the two
  // players see the join proof and the game connection inside it.
  if (route.relay) {
    if (!relay) return probing.delete(index)
    if (!relay.dial(raw=>{
      if (closing || search!==target || joined) { probing.delete(index); return raw.destroy() }
      authenticate(new SecretStream(true,raw,{remotePublicKey}))
    })) probing.delete(index)
    return
  }
  let socket
  try {
    if (route.host) {
      const tcp = net.connect(route.port, route.host)
      tcp.setNoDelay(true)
      socket = new SecretStream(true, tcp, { remotePublicKey })
    } else {
      socket = dht.connect(remotePublicKey, { relayAddresses: route.relayAddresses || [] })
    }
  } catch { probing.delete(index); return }
  authenticate(socket)

  function authenticate(socket) {
    watch(socket, target.join ? 11000 : 6500)
    socket.once('close', () => probing.delete(index))
    socket.opened.then(ok=>{
      if (!ok || socket.destroyed || !socket.remotePublicKey?.equals(remotePublicKey) || target !== search) return socket.destroy()
      socket.write(Buffer.from(JSON.stringify({ kind, proof: proof(socket, target.code, kind) })))
    }).catch(()=>socket.destroy())
    first(socket, msg => {
      if (target !== search || !agrees(socket, target.code, 'reply/' + kind, msg.proof)) return socket.destroy()
      if (target.join) return attach(socket, id, route.relay)
      socket.end()
      socket.resume()
      if (!/^[A-Za-z0-9_-]{1,15}$/.test(msg.name) || !Number.isInteger(msg.day) ||
          !Number.isInteger(msg.used) || !Number.isInteger(msg.online) || msg.day < 1 ||
          msg.used < 0 || msg.used > 4 || msg.online < 0 || msg.online > msg.used) return
      if (routes.size >= 128 && !routes.has(id)) return
      const old = routes.get(id)
      if (old && Date.now()-old.seen < 4000 && (old.host && !route.host || route.relay && !old.relay)) return
      routes.set(id, { ...route, seen: Date.now() })
      send('room', { id, name: msg.name, day: msg.day, used: msg.used, online: msg.online, ms: Date.now() - start, lan: !!route.host, relay: !!route.relay })
    })
  }
}

function localQuery (target) {
  if (mode && mode !== 'lan') return
  if (!lan) {
    lan = udp.createSocket('udp4')
    lan.on('error', () => send('lanError'))
    lan.on('message', (b, remote) => {
      if (!search || b.length > 140) return
      const [token, id, p] = b.toString().split(' ')
      if (token !== key(topic(search.code)) || !validKey(id) || !/^\d{4,5}$/.test(p) ||
          +p < 1024 || +p > 65535 || (search.id && search.id !== id)) return
      request(id, { host: remote.address, port: +p }, search)
    })
    lan.bind(0, () => {
      try { lan.setMulticastTTL(1); lan.setBroadcast(true) } catch { send('lanError') }
      if (search) localQuery(search)
    })
    return
  }
  const data = Buffer.from(key(topic(target.code)))
  lan.send(data, port, group)
  lan.send(data, port, loopback)
  // Some access points drop multicast even between devices on the same Wi-Fi.
  lan.send(data, port, '255.255.255.255',()=>{})
}

async function query (target) {
  if (target !== search || joined || closing) return
  for (const [id, route] of routes) if (Date.now() - route.seen > 30000) routes.delete(id)
  localQuery(target)
  if (target.id && routes.has(target.id)) request(target.id, routes.get(target.id), target)
  if (relay && target.join) {
    if (!target.queued) {
      target.queued = true
      // Let a direct LAN handshake win first on the same network.
      setTimeout(() => {
        if (target !== search || joined || closing) return
        relay.join(key(topic(target.code)), target.id, id => request(id, {relay:true}, target))
      }, mode ? 0 : 250).unref()
    }
  } else if (relay) relay.list((id, msg) => {
    if (target !== search || joined || closing || !msg || !/^[A-Za-z0-9_-]{1,15}$/.test(msg.name) ||
        !Number.isInteger(msg.day) || msg.day < 1 || !Number.isInteger(msg.used) || msg.used < 0 || msg.used > 4 ||
        !Number.isInteger(msg.online) || msg.online < 0 || msg.online > msg.used) return
    const other = routes.get(id)
    if (other?.host && Date.now()-other.seen < 12000) return
    send('room', {id, name:msg.name, day:msg.day, used:msg.used, online:msg.online, lan:false, relay:true})
  })
  if (dht && !target.pending) {
    target.pending = true
    try {
      if (target.id) request(target.id, {}, target)
      else {
        const seen = new Set()
        for await (const { peers } of dht.lookup(topic(target.code))) {
          if (target !== search || closing) break
          for (const peer of peers) {
            const id = key(peer.publicKey)
            if (seen.has(id) || !validKey(id)) continue
            seen.add(id)
            if (routes.get(id)?.host && Date.now() - routes.get(id).seen < 2500) continue
            request(id, peer, target)
          }
        }
      }
      if (target === search && !target.id) send(dht.nodes.toArray().length ? 'online' : 'offline')
    } catch { if (target === search) send('offline') }
    finally { target.pending = false }
  }
}

function discover (cmd) {
  const target = search = { ...cmd, code: cmd.code || 'PUBLIC', join: cmd.type === 'join' }
  query(target)
  if (!target.join) setTimeout(() => { if (!routes.size) query(target) }, 4000)
  const interval = setInterval(() => {
    if (search !== target) clearInterval(interval)
    else query(target)
  }, target.join ? 1700 : 8500)
  if (target.join) setTimeout(() => {
    if (search === target) { search = null; send('failed') }
  }, 22000)
}

async function stop () {
  if (closing) return
  closing = true
  relay?.close()
  search = null
  for (const socket of active) socket.destroy()
  for (const item of [advertiser, proxy, lan, lanServer]) {
    if (item) { try { item.close() } catch {} }
  }
  if (hosting && dht) {
    try { await Promise.race([dht.unannounce(topic(hosting.code), peerKeys), new Promise(resolve => setTimeout(resolve, 1200))]) } catch {}
  }
  if (dht) { try { await dht.destroy({ force: true }) } catch {} }
  if (output === process.stdout) process.exit(0)
  else output.destroy()
}

output.on('error', stop)
createInterface({ input }).on('line', line => {
  if (closing) return
  if (authorize) {
    if (line !== authorize) return stop()
    authorize = null
    send('ready')
    return
  }
  let cmd
  try { cmd = JSON.parse(line) } catch { return stop() }
  if (cmd.type === 'host' && !hosting) host(cmd)
  if (cmd.type === 'state') { info = cmd.info; relay?.publish(info) }
  if (cmd.type === 'refresh' && search) query(search)
  if (!hosting && (cmd.type === 'join' || cmd.type === 'browse')) discover(cmd)
}).on('close', stop)
}
if (require.main === module) lobby(process.stdin, process.stdout)
module.exports = lobby
