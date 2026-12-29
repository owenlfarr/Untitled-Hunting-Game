'use strict'
// Exercise the shipped encrypted stream with latency and jitter. A delayed
// ordered frame models a TCP retransmission stall, not actual IP packet loss.
// Launch from the repo root after setting the same paths as Tests/Interop.
const { spawn } = require('node:child_process')
const { once } = require('node:events')
const WebSocket = require('../Lobby/node_modules/ws')
const relay = require('../Lobby/relay.json').url
const bridge = new WebSocket.WebSocketServer({host:'127.0.0.1',port:0,path:'/ridge/v1',
  perMessageDeflate:false,maxPayload:262144})
let bytes=0, frames=0, stalls=0
bridge.on('connection',local=>{
  const remote=new WebSocket(relay,{perMessageDeflate:false,handshakeTimeout:8000})
  const forward=(from,to)=>{
    const queue=[]
    let busy=false
    function flush(){
      if(busy || !queue.length || to.readyState===WebSocket.CONNECTING) return
      busy=true
      setTimeout(()=>{
        while(queue.length && queue[0].due<=Date.now()){
          const frame=queue.shift()
          if(to.readyState!==WebSocket.OPEN)continue
          if(frame.close)to.close()
          else to.send(frame.data,{binary:frame.binary})
        }
        busy=false
        flush()
      },Math.max(0,queue[0].due-Date.now()))
    }
    to.once('open',flush)
    from.on('error',()=>{to.terminate()})
    from.on('message',(data,binary)=>{
      frames++
      bytes+=data.length
      const delay=frames%50===0 ? 170 : 0
      if(delay)stalls++
      queue.push({data,binary,due:Date.now()+24+frames*13%37+delay})
      flush()
    })
    from.on('close',()=>{
      queue.push({close:true,due:Date.now()+20})
      flush()
    })
  }
  forward(local,remote)
  forward(remote,local)
})
async function main(){
  await once(bridge,'listening')
  const url='ws://127.0.0.1:'+bridge.address().port+'/ridge/v1'
  const start=Date.now()
  const child=spawn('dotnet',['run','--project','Tests/Interop','-c','Release','--','relay'],{
    windowsHide:true,stdio:'inherit',env:{...process.env,HUSH_RELAY_URL:url}})
  const [code]=await once(child,'exit')
  console.log({frames,bytes,stalls,seconds:(Date.now()-start)/1000})
  if(code!==0 || !stalls) process.exitCode=1
}
main().catch(error=>{console.error(error);process.exitCode=1}).finally(()=>{
  for(const client of bridge.clients)client.terminate()
  bridge.close()
})
