// Hush Ridge. A single in-memory service pairs two outbound WebSockets.
// The game authenticates and encrypts inside the tunnel. No world state, invite
// text, player identity, voice or session keys are stored here.
const hosts = new Map()
const pending = new Map()
const key = s => typeof s === 'string' && /^[a-f0-9]{64}$/.test(s)
const send = (s,obj) => s.send(JSON.stringify(obj))
let sockets = 0
function stop (s) {
  const d=s.data
  if(d.closed) return
  d.closed=true
  sockets--
  clearTimeout(d.timer)
  if(d.key && hosts.get(d.key)===s) hosts.delete(d.key)
  if(d.token) pending.delete(d.token)
  if(d.owner) d.owner.data.waiting--
  if(d.peer) {
    const peer=d.peer
    peer.data.peer=null
    d.peer=null
    peer.close()
  }
}
Bun.serve({
  port:Number(Bun.env.PORT||3184),
  hostname:Bun.env.PORT?'0.0.0.0':'127.0.0.1',
  fetch(req,server) {
    const path=new URL(req.url).pathname
    if(path==='/health') return new Response('Hush Ridge relay v1')
    if(path!=='/ridge/v1') return new Response('Not found',{status:404})
    if(sockets>=256) return new Response('Busy',{status:503})
    if(!server.upgrade(req,{data:{waiting:0,closed:false}})) return new Response('WebSocket required',{status:426})
  },
  websocket:{
    maxPayloadLength:262144, backpressureLimit:1048576, closeOnBackpressureLimit:true,
    sendPings:true, idleTimeout:60, perMessageDeflate:false,
    open(s) {
      sockets++
      s.data.timer=setTimeout(()=>s.close(),12000)
    },
    close:stop,
    message(s,raw) {
      const d=s.data
      if(d.closed)return
      if(d.peer) {
        if(typeof raw==='string'||d.peer.send(raw)===0)s.close()
        return
      }
      if(typeof raw!=='string'||raw.length>512||d.used)return s.close()
      d.used=true
      let cmd
      try{cmd=JSON.parse(raw)}catch{return s.close()}
      if(!cmd)return s.close()
      if(cmd.type==='accept') {
        const a=pending.get(cmd.token)
        if(!a || a.readyState!==1)return s.close()
        pending.delete(cmd.token)
        clearTimeout(a.data.timer)
        clearTimeout(d.timer)
        a.data.peer=s
        d.peer=a
        send(a,{type:'paired'})
        send(s,{type:'paired'})
        return
      }
      if(!key(cmd.topic))return s.close()
      if(cmd.type==='list') {
        const ids=[]
        for(const h of hosts.values())if(h.data.topic===cmd.topic)ids.push(h.data.id)
        send(s,{type:'rooms',ids})
        return s.close()
      }
      if(!key(cmd.id))return s.close()
      const index=cmd.topic+cmd.id
      if(cmd.type==='host' && hosts.size<128 && !hosts.has(index)) {
        d.topic=cmd.topic
        d.id=cmd.id
        d.key=index
        hosts.set(index,s)
        clearTimeout(d.timer)
        send(s,{type:'registered'})
        return
      }
      const host=hosts.get(index)
      if(cmd.type!=='dial'||!host||host.data.waiting>=16||pending.size>=64)return s.close()
      d.token=crypto.randomUUID().replaceAll('-','')+crypto.randomUUID().replaceAll('-','').slice(0,16)
      d.owner=host
      host.data.waiting++
      pending.set(d.token,s)
      send(host,{type:'incoming',token:d.token})
    }
  }
})
