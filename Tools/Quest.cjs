// Windows: node Tools/Quest.cjs [--publish]. Build only the committed revision.
// The CI staging and verification modes also run on the Linux Android runner.
'use strict'
const fs = require('node:fs')
const os = require('node:os')
const path = require('node:path')
const { spawnSync } = require('node:child_process')
const { createHash } = require('node:crypto')
const { join, resolve, dirname } = path
const root = resolve(__dirname, '..')
const win = process.platform === 'win32'
const exe = win ? '.exe' : ''
const repo = 'owenlfarr/Untitled-Hunting-Game'
const homepage = 'https://github.com/' + repo
const version = '4.1.1'
const mobile = 'nodejs-mobile-react-native-18.20.4.tgz'
const integrity = 'Lba5nYNwEbw+K9WQnxcyY/9Beagw+NIVbyrCU6burCJZ1p1iKxSXTp5rctgvRxzQb4ARY0r9Uy1k7Dseb1FhVw=='
const apkName = 'HushRidge-Quest-' + version + '.apk'
const output = join(root, 'Builds', 'Quest')
const apk = join(output, apkName)
const libs = ['libunity.so','libil2cpp.so','libopenxr_loader.so','libUnityOpenXR.so',
  'libridge.so','libnode.so','libsodiumridge.so','libudxridge.so','libc++_shared.so']
function ensure(ok, message) { if (!ok) throw new Error(message) }
function mkdir(p) { fs.mkdirSync(p, {recursive:true}); return p }
function list(p) { return p && fs.existsSync(p) ? fs.readdirSync(p) : [] }
function run(cmd, args, cwd=root, capture=false) {
  const r = spawnSync(cmd, args, {cwd, encoding:'utf8', windowsHide:true,
    stdio: capture ? ['ignore','pipe','inherit'] : 'inherit', maxBuffer: 16*1024*1024})
  if (r.error) throw r.error
  ensure(r.status === 0, path.basename(cmd) + ' exited with ' + (r.signal || r.status))
  return capture ? r.stdout.trim() : ''
}
function npm(args, dir) {
  // npm.cmd is a batch file on Windows. The argument list is fixed by this script.
  if (win) run('cmd.exe', ['/d','/c','npm.cmd',...args],dir)
  else run('npm',args,dir)
}
function git(args, cwd=root) { return run('git', args, cwd, true) }
function hash(file,algorithm='sha256',encoding='hex') {
  return createHash(algorithm).update(fs.readFileSync(file)).digest(encoding)
}
function findUnity() {
  const requested = fs.readFileSync(join(root,'ProjectSettings/ProjectVersion.txt'),'utf8').split(':')[1].trim()
  const base = join(process.env.ProgramFiles || 'C:/Program Files','Unity','Hub','Editor')
  const versions = [requested, ...list(base).filter(v=>/^6000\.0\.\d+f\d+$/.test(v)).sort((a,b)=>b.localeCompare(a,'en',{numeric:true}))]
  const candidates = [process.env.UNITY_EDITOR,...versions.map(v=>join(base,v,'Editor','Unity.exe'))]
  for (const editor of candidates.filter(Boolean)) {
    const android = join(dirname(editor),'Data','PlaybackEngines','AndroidPlayer')
    if ([editor,join(android,'SDK/build-tools'),join(android,'OpenJDK/bin/java.exe'),
      join(android,'NDK/toolchains/llvm/prebuilt/windows-x86_64/bin/clang.exe')].every(p=>fs.existsSync(p))) {
      return {editor, ndk:join(android,'NDK'),sdk:join(android,'SDK'),jdk:join(android,'OpenJDK')}
    }
  }
  throw Error('Unity Hub > Installs > Unity ' + requested + ' > Add modules. Install Android Build Support, Android SDK & NDK Tools and OpenJDK. For a custom install set UNITY_EDITOR to the full path to Unity.exe.')
}
function arm64(file) {
  const header = Buffer.alloc(20)
  const fd = fs.openSync(file,'r')
  try { fs.readSync(fd,header,0,20,0) } finally { fs.closeSync(fd) }
  ensure(header.readUInt32BE(0)===0x7f454c46 && header[4]===2 && header.readUInt16LE(18)===183,
    'Expected an ARM64 library at ' + file)
}
function archive(from, to, jdk) {
  mkdir(dirname(to))
  fs.rmSync(to,{force:true})
  if (win) run(join(jdk,'bin/jar.exe'),['cfM',to,'-C',from,'.'])
  else run('zip',['-q','-r',to,'.'],from)
}
function stage(project, work, tools) {
  const host = win ? 'windows-x86_64':'linux-x86_64'
  ensure(tools.ndk,'No Android NDK found')
  const ndk = join(tools.ndk,'toolchains/llvm/prebuilt',host)
  const clang = join(ndk,'bin/clang'+exe)
  ensure(fs.existsSync(clang),'Missing NDK compiler at '+clang)
  const lobby = join(project,'Lobby')
  // Keep the PC dependency tree intact. Node Mobile 18 only supports Node-API 9.
  const mobileDeps = mkdir(join(work,'QuestDeps'))
  for (const file of ['package.json','package-lock.json'])
    fs.copyFileSync(join(lobby,'QuestDeps',file),join(mobileDeps,file))
  npm(['ci','--omit=optional','--ignore-scripts','--no-audit','--no-fund'],mobileDeps)
  const modules = join(mobileDeps,'node_modules')
  console.log('Preparing the Quest lobby and testing its desktop connection...')
  npm(['ci','--omit=optional','--ignore-scripts','--no-audit','--no-fund'],lobby)
  run(process.execPath,['Tests/quest-lobby.cjs'],project)
  const tarball = join(work,mobile)
  if (!fs.existsSync(tarball))
    npm(['pack','nodejs-mobile-react-native@18.20.4','--ignore-scripts','--silent'],work)
  ensure(hash(tarball,'sha512','base64')===integrity,'Unexpected mobile runtime package')
  const nodeLib='package/android/libnode/bin/arm64-v8a/libnode.so'
  const header='package/android/libnode/include/node/node_version.h'
  run('tar',['-xzf',mobile,nodeLib,header],work)
  const aar = mkdir(join(work,'android'))
  const arm = mkdir(join(aar,'jni/arm64-v8a'))
  const bundle = mkdir(join(work,'bundle'))
  fs.copyFileSync(join(work,nodeLib),join(arm,'libnode.so'))
  fs.copyFileSync(join(ndk,'sysroot/usr/lib/aarch64-linux-android/libc++_shared.so'),join(arm,'libc++_shared.so'))
  run(clang,['--target=aarch64-linux-android29','-fPIC','-O2','-shared',join(lobby,'quest.c'),'-ldl','-o',join(arm,'libridge.so')])
  for (const file of ['quest.cjs','lobby.cjs','rendezvous.cjs','relay.json','Node-LICENSE.txt'])
    fs.copyFileSync(join(lobby,file),join(bundle,file))
  fs.cpSync(modules,join(bundle,'node_modules'),{recursive:true,
    filter:p=>!['prebuilds','.bin','node-win-x64','.package-lock.json'].includes(path.basename(p))})
  for (const name of ['sodium','udx']) {
    const mod = name+'-native', lib = 'lib'+name+'ridge.so'
    fs.copyFileSync(join(modules,mod,'prebuilds/android-arm64',mod+'.node'),join(arm,lib))
  }
  for (const file of list(arm)) arm64(join(arm,file))
  require(join(lobby,'quest-android.cjs'))(work,tools.sdk,tools.jdk,join(ndk,'bin'),join(work,header))
  archive(bundle,join(aar,'assets/ridge-worker.zip'),tools.jdk)
  archive(aar,join(project,'Assets/Plugins/Android/RidgeQuest.aar'),tools.jdk)
  console.log('Quest lobby staged for ARM64.')
}
function checkPackage(badging, names, xml) {
  const line = badging.split(/\r?\n/).find(x=>x.startsWith("package: ")) || ''
  ensure(line.includes("name='com.northfork.hushridge'") && line.includes("versionCode='11'") &&
    line.includes("versionName='"+version+"'"),'Unexpected application ID or version: '+line)
  ensure(badging.includes("android.permission.INTERNET"), 'Missing Internet permission')
  ensure(/^targetSdkVersion:'34'$/m.test(badging), 'Quest must target SDK 34')
  // Inspect the compiled manifest after Unity, OpenXR and Gradle have merged it.
  // aapt prints both "auto" and "landscape" as integer enum value zero.
  const blocks = xml.split(/^\s*E: /m)
  const root = blocks.find(b=>b.startsWith('manifest ')) || ''
  ensure(/android:installLocation\([^)]+\)=\(type 0x10\)0x0+\b/.test(root),
    'Quest requires android:installLocation="auto"')
  const launch = badging.match(/^launchable-activity: name='([^']+)'/m)
  const activity = launch && blocks.find(b=>b.startsWith('activity ') && b.includes('="'+launch[1]+'"'))
  ensure(activity && /android:screenOrientation\([^)]+\)=\(type 0x10\)0x0+\b/.test(activity),
    'Quest launch activity must use landscape orientation')
  const meta = blocks.filter(b=>b.startsWith('meta-data ') && b.includes('="com.oculus.supportedDevices"'))
  const devices = meta.length === 1 && meta[0].match(/android:value\([^)]+\)="([^"]+)"/)
  ensure(devices && devices[1].split('|').sort().join('|') === 'quest2|quest3|quest3s|questpro',
    'Quest device list must contain only Quest 2, Pro, 3 and 3S')
  const entries = new Set(names.split(/\r?\n/))
  for (const lib of libs) ensure(entries.has('lib/arm64-v8a/'+lib),'APK missing '+lib)
  const service = blocks.find(b=>b.startsWith('service ') && b.includes('com.northfork.ridgelobby.LobbyService')) || ''
  ensure(service.includes(':ridge_lobby') && entries.has('assets/ridge-worker.zip'),'Missing isolated multiplayer worker')
  ensure(entries.has('classes.dex') && entries.has('AndroidManifest.xml'),'Missing Android player')
}
function verify(file,tools) {
  ensure(fs.existsSync(file),'Unity did not produce '+file)
  ensure(tools.sdk,'Missing Android SDK')
  const base = join(tools.sdk,'build-tools')
  const dir = list(base).sort((a,b)=>b.localeCompare(a,'en',{numeric:true})).map(v=>join(base,v))
    .find(d=>fs.existsSync(join(d,'aapt'+exe)) && fs.existsSync(join(d,'lib/apksigner.jar')))
  ensure(dir,'Missing aapt or apksigner in '+base)
  const java = tools.jdk ? join(tools.jdk,'bin/java'+exe) : 'java'
  run(java,['-jar',join(dir,'lib/apksigner.jar'),'verify','--verbose',file])
  const aapt = join(dir,'aapt'+exe)
  checkPackage(run(aapt,['dump','badging',file],root,true),run(aapt,['list',file],root,true),
    run(aapt,['dump','xmltree',file,'AndroidManifest.xml'],root,true))
  console.log('Verified signed Quest APK: '+file+'\nSHA-256: '+hash(file))
}
function onMain() {
  const origin = git(['remote','get-url','origin'])
  ensure([homepage,homepage+'.git','git@github.com:'+repo+'.git'].includes(origin),'Expected '+homepage+' as origin')
  const revision = git(['rev-parse','HEAD'])
  ensure(git(['ls-remote','origin','refs/heads/main']).split(/\s/)[0] === revision,
    'The checkout differs from GitHub main. Pull main before publishing.')
  return revision
}
function publish(revision, work) {
  ensure(onMain()===revision,'main changed during the build. The APK is saved locally.')
  const tag = 'quest-'+version+'-'+hash(apk).slice(0,12)
  const url = homepage+'/releases/download/'+tag+'/'+apkName
  if (spawnSync('gh',['auth','status','--hostname','github.com'],{stdio:'ignore'}).status===0) {
    run('gh',['release','create',tag,apk,'--repo',repo,'--target',revision,'--prerelease',
      '--title','Hush Ridge '+version+' for Quest','--notes','ARM64 OpenXR sideload build from '+revision+'. Use Windows 4.1.1 for co-op.'])
    return url
  }
  // Standalone tag, not a branch. Keep the binary outside the history pulled by PC players.
  ensure(fs.statSync(apk).size < 100*1024*1024,
    'This APK needs a GitHub release. Upload the saved APK at '+homepage+'/releases/new')
  const tagDir = mkdir(join(work,'download'))
  const target = git(['remote','get-url','origin'])
  git(['init','-q'],tagDir)
  fs.copyFileSync(apk,join(tagDir,apkName))
  fs.writeFileSync(join(tagDir,'SOURCE.txt'),homepage+'/commit/'+revision+'\nSHA-256 '+hash(apk)+'\n')
  git(['add','-f','--',apkName,'SOURCE.txt'],tagDir)
  git(['-c','user.name=Hush Ridge','-c','user.email=hushridge@users.noreply.github.com',
    'commit','-qm','Quest sideload build from '+revision],tagDir)
  git(['push',target,'HEAD:refs/tags/'+tag],tagDir)
  return homepage+'/raw/refs/tags/'+tag+'/'+apkName
}
function main(mode) {
  ensure(['--prepare','--verify','--publish','--build'].includes(mode),'Unknown build mode')
  const ci = mode==='--prepare' || mode==='--verify'
  ensure(ci || win,'Use Quest.bat on Windows with Unity Android Build Support.')
  const tools = ci ? {ndk:process.env.ANDROID_NDK_HOME || process.env.ANDROID_NDK_LATEST_HOME,
    sdk:process.env.ANDROID_HOME || process.env.ANDROID_SDK_ROOT,jdk:process.env.JAVA_HOME} : findUnity()
  if (mode==='--verify') return verify(join(output,'HushRidge.apk'),tools)
  const work = fs.mkdtempSync(join(os.tmpdir(),'HushQ-'))
  try {
    if (mode==='--prepare') return stage(root,work,tools)
    ensure(!git(['status','--porcelain','-uno']),'Commit or stash tracked changes before building.')
    const revision = mode==='--publish' ? onMain() : git(['rev-parse','HEAD'])
    mkdir(output)
    const project = mkdir(join(work,'game'))
    const source = join(work,'source.tar')
    run('git',['archive','--format=tar','-o',source,revision])
    run('tar',['-xf',source,'-C',project],work)
    stage(project,work,tools)
    const log = join(output,'Unity.log')
    console.log('Building with '+tools.editor+'. This may take several minutes.\nLog: '+log)
    run(tools.editor,['-batchmode','-quit','-projectPath',project,'-buildTarget','Android',
      '-executeMethod','Ridge.Editor.RidgeBuild.Quest','-logFile',log],project)
    const built = join(project,'Builds/Quest/HushRidge.apk')
    verify(built,tools)
    fs.copyFileSync(built,apk)
    console.log('Saved '+apk)
    if (mode==='--publish') {
      const link = publish(revision,work)
      console.log('\nSend your partner this download link:\n'+link)
      fs.writeFileSync(join(output,'Partner-link.txt'),link+'\n')
    }
  } finally { fs.rmSync(work,{recursive:true,force:true,maxRetries:3}) }
}
module.exports={arm64,checkPackage,verify,stage,publish,libs}
if (require.main===module) {
  try { main(process.argv[2] || '--build') }
  catch (error) { console.error('Quest build: '+error.message); process.exitCode=1 }
}
