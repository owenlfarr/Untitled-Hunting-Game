'use strict'
const net = require('node:net')
const path = require('node:path')
const code = process.argv[2]
const port = Number(process.argv[3])
// Start the control endpoint before loading optional network code. The
// unbundled PC harness uses the normal desktop sodium implementation.
const mobile = require('node:fs').existsSync(path.join(__dirname, 'quest-sodium.cjs'))
let boot
function initialize () {
  if (!boot) boot = (async () => {
    if (mobile) await require('libsodium-wrappers-sumo').ready
    return require('./lobby.cjs')
  })()
  return boot
}
const server = net.createServer(async socket => {
  socket.setNoDelay(true)
  socket.on('error', () => socket.destroy())
  // Leave the socket paused. The initial token must reach readline even if
  // Unity wrote it while the runtime was loading.
  try {
    const lobby = await initialize()
    if (!socket.destroyed) lobby(socket, socket, code)
  } catch (error) {
    console.error('Lobby startup failed', error.message)
    boot = null
    socket.end(JSON.stringify({type:'startupError',name:'modules'})+'\n')
  }
})
server.maxConnections = 8
server.listen(port, '127.0.0.1')
