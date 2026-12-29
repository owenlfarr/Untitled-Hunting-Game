'use strict'
const fs = require('node:fs')
const path = require('node:path')
const { execFileSync } = require('node:child_process')
const { join } = path

// Check the actual ARM64 add-ons against the headers shipped with the mobile
// runtime. An incompatible node-api registration can abort before JS can catch it.
function checkApi (header, disassembly, name) {
  const supported = header.match(/^#define\s+NAPI_VERSION\s+(\d+)\b/m)
  const required = disassembly.match(/\bmov\s+w0,\s*#(0x[\da-f]+|\d+)/i)
  if (!supported || !required) throw Error('Could not verify Node-API for ' + name)
  if (Number(required[1]) > Number(supported[1])) {
    throw Error(name + ' requires Node-API ' + required[1] + ', Quest supports ' + supported[1])
  }
  return Number(required[1])
}

function checkAddons (arm, ndkBin, headerFile) {
  const dump = join(ndkBin, process.platform === 'win32' ? 'llvm-objdump.exe' : 'llvm-objdump')
  const header = fs.readFileSync(headerFile,'utf8')
  for (const name of ['libudxridge.so','libsodiumridge.so']) {
    const output = execFileSync(dump,['-d','--disassemble-symbols=node_api_module_get_api_version_v1',join(arm,name)],
      {encoding:'utf8',windowsHide:true})
    console.log(name + ' verified at Node-API ' + checkApi(header,output,name))
  }
}

function checkBridge (dynamic) {
  for (const lib of ['libnode.so','libsodiumridge.so','libudxridge.so']) {
    if (!dynamic.split('\n').some(line=>line.includes('(NEEDED)') && line.includes('['+lib+']')))
      throw Error('Missing Android lobby dependency '+lib)
  }
}

function compile (work, sdk, jdk, ndkBin, headerFile) {
  // Load the engine and both addons in one Android linker group. The addons
  // import Node-API/uv symbols and were built without a DT_NEEDED for libnode.
  const arm = join(work,'android/jni/arm64-v8a')
  const bridge = join(arm,'libridge.so')
  const tool = name => join(ndkBin,name+(process.platform==='win32'?'.exe':''))
  execFileSync(tool('clang'),['--target=aarch64-linux-android29','-fPIC','-O2','-shared',
    join(__dirname,'quest.c'),'-L'+arm,'-Wl,--no-as-needed','-lnode','-lsodiumridge','-ludxridge',
    '-Wl,-soname,libridge.so','-Wl,-z,defs','-o',bridge],{stdio:'inherit',windowsHide:true})
  checkBridge(execFileSync(tool('llvm-readelf'),['-d',bridge],{encoding:'utf8',windowsHide:true}))
  checkAddons(join(work,'android/jni/arm64-v8a'), ndkBin, headerFile)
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
module.exports.checkBridge = checkBridge
module.exports.checkApi = checkApi
module.exports.checkAddons = checkAddons
if (require.main === module) compile(...process.argv.slice(2))
