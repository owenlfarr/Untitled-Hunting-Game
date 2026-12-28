# Verification

## Executed here

- Compiled the Unity runtime source in Assets/Ridge against .NET Standard 2.1 and UnityEngine module reference assemblies from version 2021.3.33. The compiler reported zero warnings and errors. This checks C# type usage against that reference surface. The project targets Unity 6 and still requires Editor import and a player build.
- Compiled the .NET 8 desktop client, ran the test harness and reviewed the rendered menu, forest, flashlight, inventory, building, map and encounter views with a software OpenGL display. Tests/verified.txt contains the actual 119-check report.
- Tested LAN logic using one in-process host and three separate TCP clients on loopback. A fourth guest was rejected. Rejoining, item ownership, voice packet transport, guest actions, downing, revival, party wipe and single score creation were exercised. A synthetic OpenXR pose and finger value were replicated to the host and a second guest. Tests also covered movement between snapshots, ordered equip and flashlight commands, out-of-range voice exclusion and reconnecting. No microphone device or external network was tested.
- Ran 38,420 fixed simulation steps with periodically replenished player health and supplies to isolate the day boundary and director scheduling. This was a time progression check, not a difficulty or endurance playtest.
- Published a self-contained x64 Windows package. Windows execution remains untested. The short encounter preview uses the desktop renderer with a controlled camera, staged Hollow Deer, accelerated daylight and a mix of the game's own audio. It does not represent measured Quest performance.

## Repeat the desktop checks

Install the .NET 8 SDK. Run from the project root.

    dotnet run --project Desktop -- --test\n    dotnet run --project Desktop -- --network-test
    dotnet run --project Desktop

Use the following command to build a Windows folder.

    dotnet publish Desktop/HushRidge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o Builds/Companion

The desktop renderer uses raylib-cs. Keep Print.png, the shaders and all WAV files next to the executable. Optional diagnostics include --review for automated screenshots, --film followed by an empty output directory for the staged sequence, and --models followed by a new directory for rest-pose exports.

## Unity checks still required

1. Import the project, open the expedition scene, run Hush Ridge > Check project, and inspect the console. The editor command checks scenes, model imports, shaders, audio references, a revive and a serialized dawn.
2. Enter Play. Start solo, chop a tree, place a campfire and cook. Verify a door opens and closes. Save and leave. Continue and check the structure and bag. Verify the first nighttime encounter and a new dawn.
3. Build Windows desktop. Test joining from a second installation on a private LAN. Confirm both players see one shared item claim, that the downed player can be revived and that a full wipe resets the run.
4. Configure OpenXR. Inspect Project Validation, including input backends and active controller profiles, before building. Verify the controller ray, name entry, handedness, seated height, recentering, axe swing, physical bow release, inventory and both eyes of the HUD.
5. Test the Quest ARM64 build with microphone permission denied first, then granted. Compare a four-player sunset, rainfall, creature crowd and large base in the Unity profiler. Record frame times, thermal behavior, memory and allocations before choosing final device settings. Measure frame time on a guest and host together while crossing terrain detail boundaries. Verify VR ladder pulls, grip-and-lower construction and the physical door and chest gestures.
6. Test consent by speaking with mimic replay off, then on, then off again. Confirm the buffered sample leaves session memory. Validate player muting and proximity on real headsets.
