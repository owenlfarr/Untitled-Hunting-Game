'use strict'
const net = require('node:net')
const code = process.argv[2]
const port = Number(process.argv[3])
const lobby = require('./lobby.cjs')
const server = net.createServer(socket => {
  socket.setNoDelay(true)
  socket.on('error', () => socket.destroy())
  try { lobby(socket, socket, code) } catch (error) {
    console.error('Lobby startup failed', error.message)
    socket.destroy()
  }
})
server.maxConnections = 8
server.listen(port, '127.0.0.1')
