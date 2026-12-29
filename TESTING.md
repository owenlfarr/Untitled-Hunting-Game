## Multiplayer release checks

Use the same revision on all devices. Run `dotnet run --project Desktop -c Release -- --lobby-test` on LAN. Set HUSH_CHECK_TRANSPORT=relay and run `dotnet run --project Desktop -c Release -- --internet-test` to force Photon over WSS (also the default Internet test). Use HUSH_CHECK_TRANSPORT=dht for the direct transport diagnostic. Use `node Tests/quest-lobby.cjs --relay` and repeat with `--both-mobile` for two mobile worker processes. These tests use isolated discovery groups. They exercise the actual relay and do not test headset hardware. Repeat public join, private code, leave, rejoin and day change on separate headset and Windows networks. Check the remote hand poses and verify the same character inventory after resume.

## 4.1.1 build 13 checks

Build 13 uses the same protocol 8 rooms as PC revision 61e872e. The Android service starts Node with native add-ons disabled. Its staged worker uses sodium-universal’s JavaScript backend with the missing Ed25519 operation provided by libsodium. The Windows worker retains native sodium.

Run the mixed test below with the new Android bundle. The startup probe drops a control socket, reconnects and checks the engine diagnostic before the live session. On a headset, check a cold launch, Retry, return to title, repeated joins and application restart. If startup fails, record the second line and collect the HushRidgeLobby and Unity entries from logcat.

## 4.1.1 build 12 checks

The three-player test uses a unique Photon room prefix per run in the shipping app version. The mixed test runs the Quest service entry point and Android C# client on Windows with a substitute Java launcher. Run `dotnet run --project Tests/Interop -c Release -- relay` with HUSH_QUEST_NODE and HUSH_QUEST_BUNDLE pointing to the compatible runtime and staged mobile bundle. Repeat with `node Tests/mixed-delay.cjs` for ordered message stalls. This cannot certify native Android startup or headset frame timing.

## 4.1.1 build 11 results

The published Windows executable passed 443 gameplay checks and 58 review frames. The night 10 sample with seven creatures recorded 0.062 ms per tick and 0.542 ms per CPU scene submission, with 476 calls. It does not measure Quest frame time. The local manifest suite passed 10 tests. The actual APK passed apksigner, zipalign, the correct signing certificate check, SDK 34, landscape launcher, explicit auto installation, Quest 2/Pro/3/3S, ARM64 libraries and isolated service checks.

For the mixed harness set HUSH_PC_LOBBY to the packaged Windows Lobby directory, HUSH_QUEST_NODE to a compatible desktop Node executable, HUSH_QUEST_BUNDLE to the directory extracted from assets/ridge-worker.zip and RIDGE_LIBDIR to the directory with matching host-platform native modules named libudxridge.so and libsodiumridge.so. Run `dotnet run --project Tests/Interop -c Release -- auto`, then repeat with `relay`. This builds the Android C# path and the Windows game side by side. It substitutes a local process for the Android Java service, feeds simulated controller poses and uses the real worker scripts. Check both private and public modes separately using two mobile workers. Do not infer hardware support or store approval from these checks.

The APK-extracted worker matched the shipped PC scripts. Live relay tests passed both public and private exchanges for two mobile workers and for both PC/mobile hosting directions. The three-seat harness passed automatic routing and forced relay with each host type, including a second simulated VR guest, independent hand poses, a glider, disconnect, seat recovery and a new code after resume. Two VR game instances in the harness use separate control connections to the same simulated Android service. The JavaScript two-worker test launches independent processes.

To repeat the impaired network check, use the same environment and run `node Tests/mixed-delay.cjs` after installing the Lobby dependencies. The local bridge forwards to the configured live relay and holds ordered frames for 24–60 ms each way with an extra 170 ms every 50th frame. The first implementation could reorder frames and disconnected a client. The FIFO version passed with 1,877 frames, 1,403,210 payload bytes across both legs and 37 artificial stalls over 34.7 seconds. This tests jitter and simulated retransmission delays. Test actual packet loss, sustained play and hardware separately.

# Verification

## Version 4.1

The shared desktop simulation passed 343 automated checks on Linux. Coverage includes balcony heights and footprints, middle rails, gate collision, axe salvage, older inventories, edible crops, habitat restrictions, portrait generation, the regional map, trader payment and betrayal, and looking away during a Hollow reveal. The desktop LAN suite and the mobile lobby JavaScript test ran locally. Staged scenes were rendered with the desktop client to inspect the map, book, optics, building menu, balcony, trader and transformation.

Quest build 8 passed 363 shared gameplay and rendering checks on Windows. The tests compare nearby resource submissions between the two render paths, cover each construction blueprint, and check that floors survive walking out of range, returning and resuming. They also exercise the camp board, wrist pages, tracked hand updates between simulation ticks, explicit axe salvage and separation of the scene from the held optics.

The LAN and HyperDHT suites passed on one PC. The mobile JavaScript worker exchanged gameplay data with the desktop client and reopened a private room. Android runs that worker in the private `:ridge_lobby` process. The nine package tests cover the four Meta manifest issues, native libraries, version and worker packaging. The compiled APK was checked with aapt, apksigner and zipalign.

Before release, test the Windows package and the APK together on separate devices. Confirm that the camp sign stays in the clearing when turning, the watch follows either off-hand wrist, the journal controls line up with the ray, and raising the optics only magnifies the view through the lenses. Open and close multiplayer, host and join from each platform, then reconnect after a save. Check voice, Internet co-op, VR comfort, frame rates and axe gestures on target hardware. Back up a 4.0 save and verify the upgrade on a copy.

## Version 4.0

The extracted Windows x64 package passed 279 checks. The new scenarios cover older inventory saves, map pins, VR pose and clothing replication, smelting, food, all five new attack patterns and weather damage. The separate lobby suites exercise a host and two clients via LAN and the live HyperDHT network using a random test group. They check public join, night arrival, daybreak, reserved seats, reconnect, private resume, wrong-code rejection and host shutdown. The game instances run on one Windows PC. The networking checks use real TCP connections on one Windows machine. They cover a host with two guests crossing dusk and dawn, a night arrival, guest movement beneath a raised deck, a four-person party, a rejected extra guest, ownership, reconnect, synthetic voice and pose data, revival and a wipe.

The fixed-step test runs a variable-length cycle with replenished supplies and health. The night 10 profile times simulation and CPU render submission with a dummy draw callback. Neither measures player difficulty or GPU frame rate. The Windows --review run rendered 49 staged frames including a moving camera, new tools, the cave and night encounters. The exact reported texture issue needs confirmation on the affected PC.

Unity 6000.0.32f1 compiled the Android ARM64 IL2CPP player in a project copy. The mobile worker test runs the JavaScript entry point on desktop, exchanges data with a desktop lobby, and opens a second room on the same worker. A real Quest is still needed to test the Android native loader, OpenXR tracking, comfort, network discovery and voice. Test Windows as both host and guest, a late join at night, and a reconnect after saving a party in a cave.

Before public distribution, check one uninterrupted co-op night on separate PCs, reconnect while inside the cave, try voice with real microphones and assess frame time and encounter difficulty on target hardware.

## Repeat the desktop checks

Install the .NET 8 SDK and Node.js 24. Run from the project root.

    npm ci --prefix Lobby --ignore-scripts
    node Tests/quest-lobby.cjs
    dotnet run --project Desktop -- --lobby-test
    dotnet run --project Desktop -- --internet-test

    dotnet run --project Desktop -- --test
    dotnet run --project Desktop -- --network-test
    dotnet run --project Desktop

Use the following command to build a Windows folder.

    dotnet publish Desktop/HushRidge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o Builds/Companion
    node Lobby/package.cjs Builds/Companion

The desktop renderer uses raylib-cs. Keep Print.png, the shaders and all WAV files next to the executable. For the 25 HUD-free screenshots, run `dotnet run --project Desktop -c Release -- --store Builds/StoreShots`. This creates staged scenes with the game renderer in a temporary profile. Optional diagnostics include --review for automated screenshots, --film followed by an empty output directory for the staged sequence, and --models followed by a new directory for rest-pose exports.

## Unity checks still required

1. Import the project, open the expedition scene, run Hush Ridge > Check project, and inspect the console. The editor command checks scenes, model imports, shaders, audio references, a revive and a serialized dawn.
2. Enter Play. Start solo, chop a tree, place a campfire and cook. Verify a door opens and closes. Save and leave. Continue and check the structure and bag. Verify the first nighttime encounter and a new dawn.
3. Build Windows desktop. Test joining from a second installation on a private LAN. Confirm both players see one shared item claim, that the downed player can be revived and that a full wipe resets the run.
4. Configure OpenXR. Inspect Project Validation, including input backends and active controller profiles, before building. Verify the controller ray, name entry, handedness, seated height, recentering, axe swing, physical bow release, inventory and both eyes of the HUD.
5. Test the Quest ARM64 build with microphone permission denied first, then granted. Compare a four-player sunset, rainfall, creature crowd and large base in the Unity profiler. Record frame times, thermal behavior, memory and allocations before choosing final device settings. Measure frame time on a guest and host together while crossing terrain detail boundaries. Verify VR ladder pulls, grip-and-lower construction and the physical door and chest gestures.
6. Test consent by speaking with mimic replay off, then on, then off again. Confirm the buffered sample leaves session memory. Validate player muting and proximity on real headsets.
