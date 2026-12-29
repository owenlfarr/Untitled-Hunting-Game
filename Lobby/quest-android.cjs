'use strict'
const fs = require('node:fs')
const path = require('node:path')
const { execFileSync } = require('node:child_process')
const { join } = path

// Android must be able to boot and accept a connection without any
// dynamically linked Node add-ons. The PC helper still uses native sodium.
function checkBridge (dynamic) {
  if (!/\(NEEDED\).*\[libnode\.so\]/.test(dynamic)) throw Error('Missing libnode.so')
  if (/\(NEEDED\).*\[lib(sodium|udx)ridge\.so\]/.test(dynamic)) throw Error('Native addon loaded at startup')
}

function compile (work, sdk, jdk, ndkBin) {
  const arm = join(work,'android/jni/arm64-v8a')
  const bridge = join(arm,'libridge.so')
  const tool = name => join(ndkBin,name+(process.platform==='win32'?'.exe':''))
  execFileSync(tool('clang'),['--target=aarch64-linux-android29','-fPIC','-O2','-shared',
    join(__dirname,'quest.c'),'-L'+arm,'-Wl,--no-as-needed','-lnode',
    '-Wl,-soname,libridge.so','-Wl,-z,defs','-o',bridge],{stdio:'inherit',windowsHide:true})
  checkBridge(execFileSync(tool('llvm-readelf'),['-d',bridge],{encoding:'utf8',windowsHide:true}))
  const aar = join(work, 'android')
  const classes = join(work, 'service-classes')
  const versions = fs.readdirSync(join(sdk, 'platforms')).filter(n => /^android-\d+$/.test(n) && +n.slice(8) >= 34)
    .sort((a, b) => +a.slice(8) - +b.slice(8))
  if (!versions.length) throw Error('Android SDK platform 34 or newer required')
  const android = join(sdk, 'platforms', versions[0], 'android.jar')
  const run = (name, args) => execFileSync(jdk ? join(jdk, 'bin', name + (process.platform === 'win32' ? '.exe' : '')) : name,
    args, { stdio:'inherit', windowsHide:true })
  fs.mkdirSync(classes, {recursive:true})
  fs.mkdirSync(join(aar, 'assets'), {recursive:true})
  run('javac', ['--release','8','-encoding','UTF-8','-classpath',android,'-d',classes,join(__dirname,'LobbyService.java')])
  run('jar', ['cf',join(aar,'classes.jar'),'-C',classes,'.'])
  fs.writeFileSync(join(aar,'proguard.txt'),'-keep class com.northfork.ridgelobby.LobbyService { *; }\n')
  fs.writeFileSync(join(aar,'AndroidManifest.xml'),
    '<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="com.northfork.ridgelobby">'+
    '<uses-sdk android:minSdkVersion="29" android:targetSdkVersion="34"/>'+
    ['INTERNET','ACCESS_NETWORK_STATE','ACCESS_WIFI_STATE','CHANGE_WIFI_MULTICAST_STATE'].map(p=>'<uses-permission android:name="android.permission.'+p+'"/>').join('')+
    '<application><service android:name="com.northfork.ridgelobby.LobbyService" android:process=":ridge_lobby" android:exported="false" android:stopWithTask="true"/></application></manifest>')
  const bundle = join(work, 'bundle')
  fs.copyFileSync(join(__dirname, 'quest-sodium.cjs'), join(bundle, 'quest-sodium.cjs'))
  fs.writeFileSync(join(bundle,'node_modules/sodium-universal/index.js'),
    "module.exports = require('../../quest-sodium.cjs')\n")
  // Run a headless handshake import on every Android build with native
  // addons disabled. No dependency may silently fall back to a host .node.
  execFileSync(process.execPath,['--no-addons','-e',
    "require('libsodium-wrappers-sumo').ready.then(()=>{require('./lobby.cjs');require('@hyperswarm/secret-stream').keyPair()})"
  ],{cwd:bundle,stdio:'inherit',windowsHide:true})
}
module.exports = compile
module.exports.checkBridge = checkBridge
if (require.main === module) compile(...process.argv.slice(2))
