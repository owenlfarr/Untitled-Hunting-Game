'use strict'
const fs = require('node:fs')
const path = require('node:path')
const { execFileSync } = require('node:child_process')
const { join } = path

function compile (work, sdk, jdk) {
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
  for (const name of ['udx','sodium']) {
    const binding = join(work,'bundle','node_modules',name+'-native','binding.js')
    fs.writeFileSync(binding, "const file = 'lib"+name+"ridge.so'\nconst path = require('path').join(process.env.RIDGE_LIBDIR || '', file)\nprocess.dlopen(module, require('fs').existsSync(path) ? path : file)\n")
  }
}
module.exports = compile
if (require.main === module) compile(...process.argv.slice(2))
