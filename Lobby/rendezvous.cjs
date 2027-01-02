'use strict'

// One Photon actor per running client. Listing a public lobby requires no
// extra joins. The room transports the same Noise handshake and encrypted
// stream as a LAN connection. Never send an invite or a host seed to Photon.
const Photon = require('photon-realtime')
const { Duplex } = require('node:stream')
const { createHash } = require('node:crypto')
const { appId, region, version } = require('./relay.json')
const Client = Photon.LoadBalancing.LoadBalancingClient
const Errors = Photon.LoadBalancing.Constants.ErrorCode
const DATA = 1, END = 2, CLOSE = 3
const chunk = 16384
const isKey = id => typeof id === 'string' && /^[a-f0-9]{64}$/.test(id)
const test = process.env.HUSH_TEST_GROUP
// Photon limits concurrently active app versions. Isolate automated tests
// by room name within the same version as the shipping client.
const prefix = test ? 't-' + createHash('sha256').update(test).digest('hex').slice(0,16) + '-' : ''
const publicRoom = prefix + 'dlc12-pub-'
const privateRoom = prefix + 'dlc12-priv-'

module.exports = function photonLobby (mode, send) {
  if (mode === 'lan' || mode === 'dht') return null
  const peers = new Map()
  let client, host, target, pending, closed, retry, listed, browsing
  let attempts = 0, misses = 0

  function stream (actor) {
    const socket = new Duplex({
      read () {},
      write (buf, encoding, done) {
        if (closed || !client.isJoinedToRoom()) return done(Error('Photon disconnected'))
        try {
          for (let i = 0; i < buf.length; i += chunk) {
            client.raiseEvent(DATA, buf.toString('base64', i, i + chunk), { targetActors: [actor] })
          }
        } catch (e) { return done(e) }
        done()
      },
      final (done) {
        if (!closed && client.isJoinedToRoom()) client.raiseEvent(END, '', { targetActors: [actor] })
        done()
      },
      destroy (error, done) {
        if (peers.delete(actor) && !closed && client.isJoinedToRoom()) {
          client.raiseEvent(CLOSE, '', { targetActors: [actor] })
        }
        done(error)
      }
    })
    peers.set(actor, socket)
    return socket
  }

  function drop (actor) {
    const socket = peers.get(actor)
    peers.delete(actor)
    socket?.destroy()
  }

  function rooms () {
    if (!browsing || !client?.isInLobby() || host || target) return
    for (const room of client.availableRooms()) {
      if (!room.name.startsWith(publicRoom) || !room.isOpen || room.removed) continue
      const id = room.name.slice(publicRoom.length)
      if (!isKey(id)) continue
      const details = room.getCustomProperty('ridge')
      if (typeof details !== 'string' || details.length > 256) continue
      try { browsing(id, JSON.parse(details)) } catch {}
    }
  }

  function publish () {
    if (!host || !listed || !host.visible) return
    client.myRoom().setCustomProperty('ridge', JSON.stringify(host.info))
  }

  function dispatch () {
    if (closed || pending || retry || !client?.isInLobby()) return
    if (host) {
      pending = true
      client.createRoom(host.name, {
        isVisible: host.visible, isOpen: true, maxPlayers: 5,
        customGameProperties: { key: host.id, ridge: JSON.stringify(host.info) },
        propsListedInLobby: host.visible ? ['ridge'] : []
      })
    } else if (target) {
      pending = true
      client.joinRoom(target.name)
    } else {
      send('relay')
      rooms()
    }
  }

  function reconnect (c) {
    if (closed || client !== c) return
    client = null
    listed = pending = false
    for (const actor of peers.keys()) drop(actor)
    send('relayLost')
    try { c.disconnect() } catch {}
    clearTimeout(retry)
    retry = setTimeout(() => { retry = null; connect() }, Math.min(8000, 1000 * ++attempts))
  }

  function connect () {
    if (closed || client) return
    const c = client = new Client(Photon.ConnectionProtocol.Wss, appId, version)
    c.setLogLevel(Photon.LogLevel.OFF)
    c.onStateChange = state => {
      if (closed || c !== client) return
      if (state === Client.State.JoinedLobby) dispatch()
      if (state === Client.State.Error || state === Client.State.Disconnected) reconnect(c)
    }
    c.onRoomList = c.onRoomListUpdate = () => { if (c === client) rooms() }
    c.onOperationResponse = (code, msg, op) => {
      if (!code || closed || c !== client) return
      if (code === Errors.MaxCcuReached) send('capacity')
      if (process.env.HUSH_TEST_GROUP) console.warn('Photon operation', op, code)
      // A guest may start joining before the host's create has finished.
      if (code === Errors.GameDoesNotExist && target && c.isInLobby()) {
        if (++misses >= 6) { send('failed'); api.close(); return }
        pending = false
        clearTimeout(retry)
        retry = setTimeout(() => { retry = null; dispatch() }, 1200)
      } else reconnect(c)
    }
    c.onError = (code, detail) => {
      if (closed || c !== client) return
      if (String(detail).includes(String(Errors.MaxCcuReached))) send('capacity')
      if (process.env.HUSH_TEST_GROUP) console.warn('Photon error', code)
      reconnect(c)
    }
    c.onJoinRoom = created => {
      if (closed || c !== client) return
      pending = false
      attempts = 0
      const room = c.myRoom()
      // This game is host authoritative. Never hand the session to the next
      // Photon master if the original host has left.
      if (host && created && c.myActor().actorNr === 1) {
        listed = true
        send('relay')
        publish()
        return
      }
      const id = room.getCustomProperty('key')
      if (!target || created || room.masterClientId !== 1 || !isKey(id) ||
          target.id && id !== target.id) return reconnect(c)
      target.ready(id)
    }
    c.onActorLeave = actor => {
      if (closed || c !== client) return
      drop(actor.actorNr)
      if (!host && actor.actorNr === 1) api.close()
    }
    c.onEvent = (code, payload, actor) => {
      if (closed || c !== client || !c.isJoinedToRoom() || actor < 1 ||
          actor === c.myActor().actorNr || (!host && actor !== 1)) return
      if (code === CLOSE) return drop(actor)
      let socket = peers.get(actor)
      if (code === END) { socket?.push(null); return }
      if (code !== DATA || typeof payload !== 'string' || payload.length > 21848) return
      if (!socket && host && listed && peers.size < 4) host.accept(socket = stream(actor))
      if (!socket || socket.destroyed) return
      if (socket.readableEnded || socket.readableLength > 1048576) return drop(actor)
      socket.push(Buffer.from(payload, 'base64'))
    }
    c.connectToRegionMaster(region)
  }

  const api = {
    host (topic, id, accept, info, visible) {
      host = { id, accept, info, visible, name: visible ? publicRoom + id : privateRoom + topic }
      browsing = null
      dispatch()
    },
    publish (info) { if (host) { host.info = info; publish() } },
    list (callback) { browsing = callback; rooms() },
    join (topic, id, ready) {
      if (target || closed) return
      target = { name: id ? publicRoom + id : privateRoom + topic, id, ready }
      dispatch()
    },
    dial (paired) {
      if (!client?.isJoinedToRoom() || !target || peers.has(1)) return false
      paired(stream(1))
      return true
    },
    close () {
      if (closed) return
      closed = true
      clearTimeout(retry)
      for (const actor of peers.keys()) drop(actor)
      client?.disconnect()
    }
  }
  // Initialize after the caller has installed the input and shutdown handlers.
  Photon.setOnLoad(() => queueMicrotask(connect))
  return api
}
