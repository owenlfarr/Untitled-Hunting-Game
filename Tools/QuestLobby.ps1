param([Parameter(Mandatory)] [string] $EditorData, [Parameter(Mandatory)] [string] $Project, [Parameter(Mandatory)] [string] $NodeMobile)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$projectRoot=(Resolve-Path $Project).Path
$tools=(Resolve-Path "$EditorData/PlaybackEngines/AndroidPlayer/NDK/toolchains/llvm/prebuilt/windows-x86_64").Path
$work=Join-Path (Split-Path $projectRoot) 'QuestLibraries'
$arm="$work/android/jni/arm64-v8a"
$plugin="$projectRoot/Assets/Plugins/Android"
New-Item -Force -ItemType Directory $arm,$plugin,"$projectRoot/Assets/Resources","$work/bundle" | Out-Null
Copy-Item "$NodeMobile/android/libnode/bin/arm64-v8a/libnode.so" $arm
Copy-Item "$tools/sysroot/usr/lib/aarch64-linux-android/libc++_shared.so" $arm
Copy-Item "Lobby/node_modules/sodium-native/prebuilds/android-arm64/sodium-native.node" "$arm/libsodiumridge.so"
Copy-Item "Lobby/node_modules/udx-native/prebuilds/android-arm64/udx-native.node" "$arm/libudxridge.so"
& "$tools/bin/clang.exe" "--target=aarch64-linux-android29" -fPIC -O2 -shared Lobby/quest.c -ldl -o "$arm/libridge.so"
if($LASTEXITCODE){throw 'Native bridge compilation failed'}
Set-Content "$work/android/AndroidManifest.xml" '<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="com.northfork.ridgelobby"><uses-sdk android:minSdkVersion="29" android:targetSdkVersion="35"/><uses-permission android:name="android.permission.INTERNET"/><uses-permission android:name="android.permission.ACCESS_NETWORK_STATE"/><uses-permission android:name="android.permission.CHANGE_WIFI_MULTICAST_STATE"/></manifest>' -Encoding utf8
Copy-Item Lobby/quest.cjs,Lobby/lobby.cjs,Lobby/Node-LICENSE.txt "$work/bundle"
robocopy Lobby/node_modules "$work/bundle/node_modules" /E /NFL /NDL /NJH /NJS /NP /XD prebuilds .bin node-win-x64 /XF .package-lock.json | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Cannot stage mobile lobby dependencies' }
Set-Content "$work/bundle/node_modules/udx-native/binding.js" "process.dlopen(module,'libudxridge.so')" -Encoding utf8
Set-Content "$work/bundle/node_modules/sodium-native/binding.js" "process.dlopen(module,'libsodiumridge.so')" -Encoding utf8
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
Write-QuestArchive "$work/android" "$plugin/RidgeQuest.aar"
Write-QuestArchive "$work/bundle" "$projectRoot/Assets/Resources/RidgeLobby.bytes"
