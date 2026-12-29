'use strict'
const net = require('node:net')
const code = process.argv[2]
const port = Number(process.argv[3])
const server = net.createServer(socket => {
  socket.setNoDelay(true)
  socket.on('error', () => socket.destroy())
  try { require('./lobby.cjs')(socket, socket, code) } catch (error) {
    console.error('Lobby startup failed', error.message)
    socket.end(JSON.stringify({type:'startupError',name:'modules'})+'\n')
  }
})
server.maxConnections = 8
server.listen(port, '127.0.0.1')
