'use strict'
const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const { checkPackage, libs } = require('../Tools/Quest.cjs')
const manifest = [
  "package: name='com.northfork.hushridge' versionCode='14' versionName='4.1.1'",
  "targetSdkVersion:'34'",
  "uses-permission: name='android.permission.INTERNET'",
  "launchable-activity: name='com.unity3d.player.UnityPlayerActivity'"
].join('\r\n')
const xml = [
  '  E: manifest (line=2)',
  '    A: android:installLocation(0x010102b7)=(type 0x10)0x0',
  '    E: application (line=58)',
  '      E: service (line=59)',
  '        A: android:name="com.northfork.ridgelobby.LobbyService"',
  '        A: android:process=":ridge_lobby"',
  '      E: activity (line=88)',
  '        A: android:name(0x01010003)="com.unity3d.player.UnityPlayerActivity"',
  '        A: android:screenOrientation(0x0101001e)=(type 0x10)0x0',
  '      E: meta-data (line=123)',
  '        A: android:name(0x01010003)="com.oculus.supportedDevices"',
  '        A: android:value(0x01010024)="quest2|questpro|quest3|quest3s"'
].join('\r\n')
const contents = ['classes.dex','assets/ridge-worker.zip','AndroidManifest.xml',...libs.map(x=>'lib/arm64-v8a/'+x)].join('\r\n')
test('Quest lobby loads without native transport add-ons',()=>{
  const {checkBridge}=require('../Lobby/quest-android.cjs')
  const needed='(NEEDED) [libnode.so]'
  checkBridge(needed)
  assert.throws(()=>checkBridge(''),/libnode/)
  for (const lib of ['libsodiumridge.so','libudxridge.so']) {
    assert.throws(()=>checkBridge(needed+'\n(NEEDED) ['+lib+']'),/addon/)
    assert.throws(()=>checkPackage(manifest,contents+'\nlib/arm64-v8a/'+lib,xml),/addon/)
  }
  const pc = require('../Lobby/package.json')
  const quest = require('../Lobby/QuestDeps/package.json')
  for(const [name,version] of Object.entries(pc.dependencies))
    if (name!=='hyperdht') assert.equal(quest.dependencies[name],version)
  assert.ok(quest.dependencies['sodium-javascript'])
  assert.ok(quest.dependencies['libsodium-wrappers-sumo'])
})
test('expected player layout',()=>checkPackage(manifest,contents,xml))
test('reject older versions and a missing permission',()=>{
  for (const invalid of [manifest.replace('4.1.1','4.0.0'),manifest.replace("'14'","'13'"),manifest.replace('INTERNET','')])
    assert.throws(()=>checkPackage(invalid,contents,xml))
})
test('reject a missing ARM64 component',()=>{
  for (const lib of libs) assert.throws(()=>checkPackage(manifest,contents.replace(lib,'missing'),xml), /APK missing/)
  assert.throws(()=>checkPackage(manifest,contents.replaceAll('arm64-v8a','x86_64'),xml), /APK missing/)
})
test('require isolated lobby process and bundle',()=>{
  assert.throws(()=>checkPackage(manifest,contents,xml.replace(':ridge_lobby','')), /worker/)
  assert.throws(()=>checkPackage(manifest,contents.replace('ridge-worker.zip',''),xml), /worker/)
})
test('reject SDK 35',()=>assert.throws(()=>checkPackage(manifest.replace("'34'","'35'"),contents,xml), /SDK 34/))
test('require explicit auto installation',()=>{
  for (const bad of [xml.replace('0x10)0x0','0x10)0x2'),xml.replace('installLocation','missing')])
    assert.throws(()=>checkPackage(manifest,contents,bad), /installLocation/)
})
test('require landscape on the launcher itself',()=>{
  const other = '\n  E: activity (line=99)\n    A: android:screenOrientation(0x0101001e)=(type 0x10)0x0'
  assert.throws(()=>checkPackage(manifest,contents,xml.replace('0x0101001e)=(type 0x10)0x0','0x0101001e)=(type 0x10)0xd')+other), /landscape/)
})
test('reject a Quest 1 entry or missing supported device list',()=>{
  for (const bad of [xml.replace('quest2|','quest|quest2|'),xml.replace('supportedDevices','missing')])
    assert.throws(()=>checkPackage(manifest,contents,bad), /device list/)
})
test('Unity uses the same version in project and batch settings',()=>{
  const read = file=>fs.readFileSync(path.join(__dirname,'..',file),'utf8')
  const player = read('ProjectSettings/ProjectSettings.asset')
  const editor = read('Assets/Editor/RidgeBuild.cs')
  assert.match(player,/bundleVersion: 4\.1\.1\s/)
  assert.match(player,/AndroidBundleVersionCode: 14\s/)
  assert.match(editor,/bundleVersion = "4\.1\.1";/)
  assert.match(editor,/bundleVersionCode = 14;/)
})
