# Verification

## Windows x64 3.1

The desktop suite passed 234 checks. The separate lobby suites exercise a host and two clients via LAN and the live HyperDHT network using a random test group. They check public join, night arrival, daybreak, reserved seats, reconnect, private resume, wrong-code rejection and host shutdown. The game instances run on one Windows PC. The networking checks use real TCP connections on one Windows machine. They cover a host with two guests crossing dusk and dawn, a night arrival, guest movement beneath a raised deck, a four-person party, a rejected extra guest, ownership, reconnect, synthetic voice and pose data, revival and a wipe.

The fixed-step test runs a 780-second cycle with replenished supplies and health. The night 10 profile times simulation and CPU render submission with a dummy draw callback. Neither measures player difficulty or GPU frame rate. The Windows --review run rendered 49 staged frames including a moving camera, new tools, the cave and night encounters. The exact reported texture issue needs confirmation on the affected PC.

The runtime C# compiled against local Unity 6000.0.32f1 reference assemblies. The compiler emitted CS1701 about the Newtonsoft.Json reference to .NET Standard 2.0 versus the 2.1 reference set. No Unity Editor import, headset run or Unity shader compilation was performed. The standalone Windows client uses its own renderer.

Before public distribution, check one uninterrupted co-op night on separate PCs, reconnect while inside the cave, try voice with real microphones and assess frame time and encounter difficulty on target hardware.

## Repeat the desktop checks

Install the .NET 8 SDK and Node.js 24. Run from the project root.

    npm ci --prefix Lobby --ignore-scripts
    dotnet run --project Desktop -- --lobby-test
    dotnet run --project Desktop -- --internet-test

    dotnet run --project Desktop -- --test
    dotnet run --project Desktop -- --network-test
    dotnet run --project Desktop

Use the following command to build a Windows folder.

    dotnet publish Desktop/HushRidge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o Builds/Companion
    node Lobby/package.cjs Builds/Companion

The desktop renderer uses raylib-cs. Keep Print.png, the shaders and all WAV files next to the executable. Optional diagnostics include --review for automated screenshots, --film followed by an empty output directory for the staged sequence, and --models followed by a new directory for rest-pose exports.

## Unity checks still required

1. Import the project, open the expedition scene, run Hush Ridge > Check project, and inspect the console. The editor command checks scenes, model imports, shaders, audio references, a revive and a serialized dawn.
2. Enter Play. Start solo, chop a tree, place a campfire and cook. Verify a door opens and closes. Save and leave. Continue and check the structure and bag. Verify the first nighttime encounter and a new dawn.
3. Build Windows desktop. Test joining from a second installation on a private LAN. Confirm both players see one shared item claim, that the downed player can be revived and that a full wipe resets the run.
4. Configure OpenXR. Inspect Project Validation, including input backends and active controller profiles, before building. Verify the controller ray, name entry, handedness, seated height, recentering, axe swing, physical bow release, inventory and both eyes of the HUD.
5. Test the Quest ARM64 build with microphone permission denied first, then granted. Compare a four-player sunset, rainfall, creature crowd and large base in the Unity profiler. Record frame times, thermal behavior, memory and allocations before choosing final device settings. Measure frame time on a guest and host together while crossing terrain detail boundaries. Verify VR ladder pulls, grip-and-lower construction and the physical door and chest gestures.
6. Test consent by speaking with mimic replay off, then on, then off again. Confirm the buffered sample leaves session memory. Validate player muting and proximity on real headsets.
