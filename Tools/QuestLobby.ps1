param([Parameter(Mandatory)] [string] $EditorData, [Parameter(Mandatory)] [string] $Project, [Parameter(Mandatory)] [string] $NodeMobile)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$projectRoot=(Resolve-Path $Project).Path
$tools=(Resolve-Path "$EditorData/PlaybackEngines/AndroidPlayer/NDK/toolchains/llvm/prebuilt/windows-x86_64").Path
$work=Join-Path (Split-Path $projectRoot) 'QuestLibraries9'
$deps=Join-Path $work 'QuestDeps'
New-Item -Force -ItemType Directory $deps | Out-Null
Copy-Item Lobby/QuestDeps/package.json,Lobby/QuestDeps/package-lock.json $deps
npm ci --prefix $deps --omit=optional --ignore-scripts --no-fund --no-audit
if ($LASTEXITCODE) { throw 'Mobile lobby dependency install failed' }
$arm="$work/android/jni/arm64-v8a"
$plugin="$projectRoot/Assets/Plugins/Android"
New-Item -Force -ItemType Directory $arm,$plugin,"$projectRoot/Assets/Resources","$work/bundle" | Out-Null
Copy-Item "$NodeMobile/android/libnode/bin/arm64-v8a/libnode.so" $arm
Copy-Item "$tools/sysroot/usr/lib/aarch64-linux-android/libc++_shared.so" $arm
Copy-Item "$deps/node_modules/sodium-native/prebuilds/android-arm64/sodium-native.node" "$arm/libsodiumridge.so"
Copy-Item "$deps/node_modules/udx-native/prebuilds/android-arm64/udx-native.node" "$arm/libudxridge.so"
& "$tools/bin/clang.exe" "--target=aarch64-linux-android29" -fPIC -O2 -shared Lobby/quest.c -ldl -o "$arm/libridge.so"
if($LASTEXITCODE){throw 'Native bridge compilation failed'}
Copy-Item Lobby/quest.cjs,Lobby/lobby.cjs,Lobby/rendezvous.cjs,Lobby/relay.json,Lobby/Node-LICENSE.txt "$work/bundle"
robocopy "$deps/node_modules" "$work/bundle/node_modules" /E /NFL /NDL /NJH /NJS /NP /XD prebuilds .bin node-win-x64 /XF .package-lock.json | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Cannot stage mobile lobby dependencies' }
function Write-QuestArchive($from,$to) {
    $file=[IO.File]::Open($to,[IO.FileMode]::Create)
    $zip=[IO.Compression.ZipArchive]::new($file,[IO.Compression.ZipArchiveMode]::Create)
    try {
        Get-ChildItem $from -File -Recurse | ForEach-Object {
            $name=$_.FullName.Substring($from.Length+1).Replace('\','/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$_.FullName,$name) | Out-Null
        }
    } finally { $zip.Dispose(); $file.Dispose() }
}
$android=(Resolve-Path "$EditorData/PlaybackEngines/AndroidPlayer").Path
node Lobby/quest-android.cjs $work "$android/SDK" "$android/OpenJDK" "$tools/bin" "$NodeMobile/android/libnode/include/node/node_version.h"
if ($LASTEXITCODE) { throw 'Android service compilation failed' }
Write-QuestArchive "$work/bundle" "$work/android/assets/ridge-worker.zip"
Write-QuestArchive "$work/android" "$plugin/RidgeQuest.aar"
