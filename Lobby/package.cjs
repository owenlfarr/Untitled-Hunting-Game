'use strict'
// Stage only the Windows runtime and its dependencies, including license files.
// npm ci --prefix Lobby --ignore-scripts --os=win32 --cpu=x64
// node Lobby/package.cjs <published game directory>
const fs = require('node:fs')
const path = require('node:path')
const dest = path.resolve(process.argv[2])
if (!fs.existsSync(path.join(dest, 'HushRidge.exe'))) throw Error('Publish the Windows game first')
const output = path.join(dest, 'Lobby')
const modules = path.join(__dirname, 'node_modules')
fs.mkdirSync(output, { recursive: true })
for (const name of ['lobby.cjs', 'rendezvous.cjs', 'relay.json', 'package.json', 'package-lock.json', 'Node-LICENSE.txt']) {
  fs.copyFileSync(path.join(__dirname, name), path.join(output, name))
}
fs.copyFileSync(path.join(modules, 'node-win-x64/bin/node.exe'), path.join(output, 'node.exe'))
fs.cpSync(modules, path.join(output, 'node_modules'), {
  recursive: true,
  filter (source) {
    const parts = path.relative(modules, source).split(path.sep)
    if (parts[0] === 'node-win-x64' || parts.includes('.bin') || parts.includes('.package-lock.json')) return false
    const i = parts.indexOf('prebuilds')
    return i === -1 || parts.length === i + 1 || parts[i + 1] === 'win32-x64'
  }
})
for (const name of ['sodium-native', 'udx-native']) {
  const native = path.join(output, 'node_modules', name, 'prebuilds/win32-x64', name + '.node')
  if (!fs.existsSync(native)) throw Error('Missing native dependency ' + name)
}
