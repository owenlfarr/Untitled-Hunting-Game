'use strict'
const test = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const { checkPackage, libs } = require('../Tools/Quest.cjs')
const manifest = "package: name='com.northfork.hushridge' versionCode='5' versionName='4.1.0'\nuses-permission: name='android.permission.INTERNET'"
const contents = ['classes.dex','AndroidManifest.xml',...libs.map(x=>'lib/arm64-v8a/'+x)].join('\r\n')
test('expected player layout',()=>checkPackage(manifest,contents))
test('reject older versions and a missing permission',()=>{
  for (const invalid of [manifest.replace('4.1.0','4.0.0'),manifest.replace("'5'","'4'"),manifest.split('\n')[0]])
    assert.throws(()=>checkPackage(invalid,contents))
})
test('reject a missing ARM64 component',()=>{
  for (const lib of libs) assert.throws(()=>checkPackage(manifest,contents.replace(lib,'missing')))
  assert.throws(()=>checkPackage(manifest,contents.replaceAll('arm64-v8a','x86_64')))
})
test('Unity uses the same version in project and batch settings',()=>{
  const read = file=>fs.readFileSync(path.join(__dirname,'..',file),'utf8')
  const player = read('ProjectSettings/ProjectSettings.asset')
  const editor = read('Assets/Editor/RidgeBuild.cs')
  assert.match(player,/bundleVersion: 4\.1\.0\s/)
  assert.match(player,/AndroidBundleVersionCode: 5\s/)
  assert.match(editor,/bundleVersion = "4\.1\.0";/)
  assert.match(editor,/bundleVersionCode = 5;/)
})
