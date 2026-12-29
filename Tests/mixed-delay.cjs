'use strict'
// Run against real Photon rooms. Delay targeted gameplay events in order
// inside test workers only. No proxy, changes to production or TLS interception.
const fs = require('node:fs')
const path = require('node:path')

if (require.main === module) {
  const { spawnSync } = require('node:child_process')
  const root = fs.mkdtempSync(path.join(require('node:os').tmpdir(), 'ridge-delay-'))
  const log = path.join(root,'stalls')
  try {
    const result = spawnSync('dotnet', ['run','--project','Tests/Interop','-c','Release','--','relay'], {
      windowsHide:true, stdio:'inherit',
      env:{ ...process.env, HUSH_DELAY_LOG:log, NODE_OPTIONS:'--require="' + __filename.split(path.sep).join('/') + '"' }
    })
    const stalls = fs.existsSync(log) ? fs.statSync(log).size : 0
    console.log('Injected Photon stalls', stalls)
    if (result.status !== 0 || !stalls) process.exitCode = 1
  } finally {
    if (fs.existsSync(log)) fs.unlinkSync(log)
    fs.rmdirSync(root)
  }
} else if (process.env.HUSH_DELAY_LOG && process.env.HUSH_TEST_GROUP &&
    /^(quest|lobby)\.cjs$/.test(path.basename(process.argv[1] || ''))) {
  const Photon = require('node:module').createRequire(path.resolve(process.argv[1]))('photon-realtime')
  const proto = Photon.LoadBalancing.LoadBalancingClient.prototype
  const send = proto.raiseEvent
  let frames = 0
  const deadlines = new WeakMap()
  proto.raiseEvent = function (...args) {
    const stall = ++frames % 35 === 0
    if (stall) fs.appendFileSync(process.env.HUSH_DELAY_LOG, '+')
    const now = Date.now()
    const due = Math.max(deadlines.get(this) || now, now + 24 + (frames*13)%37 + (stall ? 170 : 0))
    deadlines.set(this, due)
    setTimeout(() => send.apply(this, args), due - now)
  }
}
