'use strict'
const WebSocket=require('ws')
const { createWebSocketStream }=WebSocket
const configured = require('./relay.json').url
module.exports = function rendezvous (mode, event) {
  const url=process.env.HUSH_RELAY_URL || configured
  if ((mode && mode!=='relay') || !url ||
      !/^(wss:\/\/[^/]+|ws:\/\/127\.0\.0\.1:\d+)\/ridge\/v1$/.test(url)) return null
  const sockets=new Set()
  let stopped=false, board, room, retry, last=0
  function open (hello,control,done) {
    if(stopped || sockets.size>=40)return
    const ws=new WebSocket(url,{perMessageDeflate:false,handshakeTimeout:7500,maxPayload:262144})
    sockets.add(ws)
    ws.on('error',()=>ws.terminate())
    ws.on('close',()=>{ sockets.delete(ws); if(!stopped && done)done() })
    ws.on('open',()=>ws.send(JSON.stringify(hello)))
    function read (buf,binary) {
      if(binary || buf.length>16384)return ws.terminate()
      try {
        const msg=JSON.parse(buf.toString())
        if(!control && msg.type==='paired') {
          ws.off('message',read)
          const stream=createWebSocketStream(ws)
          stream.on('error',()=>ws.terminate())
          hello.paired(stream)
          done=null
        } else if(control) control(msg)
        else ws.terminate()
      } catch { ws.terminate() }
    }
    ws.on('message',read)
    return ws
  }
  function host (topic,id,accept) {
    board?.terminate()
    room=open({type:'host',topic,id},msg=>{
      if(msg.type==='registered')event('relay')
      if(msg.type==='incoming' && typeof msg.token==='string' && /^[a-f0-9]{48}$/.test(msg.token))
        open({type:'accept',token:msg.token,paired:accept})
    },()=>{
      event('relayLost')
      retry=setTimeout(()=>host(topic,id,accept),3000)
    })
  }
  function list (topic,onrooms) {
    if(room || Date.now()-last<250)return
    last=Date.now()
    if(board) board.terminate()
    let received=false
    const current=board=open({type:'list',topic},msg=>{
      if(msg.type!=='rooms'||!Array.isArray(msg.ids)||current!==board)return
      event('relay')
      received=true
      onrooms(msg.ids.slice(0,128))
      current.close()
    },()=>{if(!received && board===current && !room)event('relayLost')})
  }
  return {host,list,dial(topic,id,paired,done){
    if(!open({type:'dial',topic,id,paired},null,done))done()
  },close(){
    stopped=true
    clearTimeout(retry)
    for(const ws of sockets)ws.terminate()
  }}
}
