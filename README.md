# Untitled Hunting Game 4.1.1 for Quest and Windows

Use version 4.1.1 on every device in a party. The Windows x64 game runs as a standalone .NET desktop client. The Android build uses Unity OpenXR. Both share the world, game rules and lobby protocol. Back up existing saves before upgrading. Version 4.1 upgrades old inventories in place. Hammers and machetes become scrap. On Windows back up `%LOCALAPPDATA%\NorthFork\HushRidge` first.

This folder is the Unity project. You can recognize the root by the three folders named Assets, Packages and ProjectSettings. The game generates the forest, camera, interface and visible characters in Play mode. An empty-looking Scene view before pressing Play is expected.

## Open the game

1. Extract the entire archive. In Unity Hub, use Add from disk and choose the Untitled-Hunting-Game folder.
2. The project targets Unity 6.0, editor 6000.0.40f1, and the built-in render pipeline. Let Package Manager finish downloading the packages in Packages/manifest.json. Keep both input backends enabled for desktop testing.
3. Open Assets/Scenes/HushRidge.unity. Use Untitled Hunting Game > Check project for import checks. Press Play and click New solo run.
4. Use Untitled Hunting Game > Inspect models in a new scene for a separate model gallery. Return with Untitled Hunting Game > Open expedition. The gallery is a disposable scene.

Quest 4.1.1 targets Android build 14 and runs the multiplayer worker in a private Android service. The project targets 6000.0.40f1. The APK uses an Android debug signature for sideloading. Check TESTING.md for hardware checks before distribution.

## Building indoors

Aim down at an existing floor to fit a ramp between walls. Keep the tile above it open and put the upper landing beside its high end. Aim the lantern preview at a solid wall to hang it or down at the floor to stand it up. Blue marks on a rain barrel show the number of full servings.

## Try the first night

Start with the hatchet. Walk up to a tree, face its trunk, and hold the left mouse button through six hits. Look at a small rock and press E. Open B, select Campfire, click Place, aim at clear ground, and click when the preview turns green. Put the fire close to where you plan to spend the night. Use E to add timber. Daylight lasts six minutes. Each night lasts six to eight minutes. Every tenth night brings an eight-minute Blood Moon. The Hollow King hunts by sight and sound until dawn. Prepare extra food and reinforce walls before the warning ends. After the two scrap upgrades, stone costs 12 rock and iron plating costs five bars.

Climb the southwest relay marked G to claim the tower glider, or craft one at a workbench. Equip it and step off a high ledge to glide automatically. Use A/D to bank and W/S to dive or flare. On Quest, move the left stick sideways to bank, forward to dive or back to flare. For optional hand steering, hold both grips apart and lower the hand on the side you want to turn toward. The glider stays in your pack after landing.

Campfire requires 3 timber and 2 stone. Workbench requires 5 timber and 2 stone. Both are in Build. Stand near the bench and press C. Select the longbow to see 3 sticks and 3 fiber. Select arrows to make three from 3 sticks, 2 stone and 1 fiber. The button under a locked recipe takes you directly to the workbench blueprint. Open Tab to equip items. A green bar indicates a ready recipe. Red counts indicate a shortage.

Look at the chest beside the tent north of spawn and press E. Select a supply and take one. Switch to Backpack while near the chest to store something. Face the paper on the floor to read it. Orange trail flags mark more caches. Look for the chapel northeast, the lookout northwest, the old graves southeast and the relay southwest of camp.

Feed the fire for warmth. Aim up to place a floor across the top of your walls. Leave the ramp opening clear. A roof near the fire gives the crew a healing area. Walls slow attackers, stakes hurt them and a door leaves a usable entrance.

Equip a bow with 3 or from the pack. Hold the left mouse button to draw and release to fire. Harvest with E. Use E at a lit fire to roast meat or boil creek water. The creek winds west of spawn. The map shows a local area with north at the top.

If somebody goes down, stand beside them and press E before they bleed out. Spectators return at dawn if a teammate stays alive. Every completed night adds one dawn to the result. A full wipe ends the expedition, deletes its active save and leaves the record behind.

## Fieldcraft and exploration

Open **B** to build half floors (3 × 1.5 m), quarter floors (1.5 × 1.5 m), short fences and short gates. Aim up to extend a balcony from an upper floor. Rotate with R. Aim down to position railings on the 1.5 m grid, including the middle of a full floor. Press E to swing gates. With a hatchet, iron axe or steel axe, aim and left-click once to dismantle a piece. Each material refunds half its cost rounded down. Empty caches and collect smelted iron first.

Choose a corn, bean or squash bed. Equip a sickle to plant, water or harvest. Press E to plant. Press E again with creek water to speed growth or wait for rain. Harvest the ripe crop with E. Beans restore extra stamina and squash restores water. Blackberries still grow wild. Hunt farther from camp for meat and pelts. Select **C → More** near a workbench for fishing and upgraded tools. Cast near open water and click at the bite.

Travellers with lanterns approach hunters and make offers. Face one and press E to exchange timber, stone, scrap, pelts or cloth for bars, ammunition, trauma kits, stew or a steel axe. One hunter can accept the deal.

Explore a mill, spring, apiary, kiln, infirmary, fishery and shrine. Enter the cave at E 39 / N -31 from the south. Follow either side of the underground loop to reach the deep cairn. Watch for movement behind the support posts.

### Monster territories

Press **M → Regions** and select a region for its illustrated monster entries. **Esc → Monster book** starts with the creatures native to your location. A Watcher freezes when any hunter keeps it in sight. A Hollow only changes while at least one active hunter has a clear view and is looking directly at it. Scoping in quickens its change. Looking away stalls it until someone looks back.

The world seed determines the size, shape and placement of each region. Laurel Hollow surrounds your starting point. The same habitat can appear in several places. Use the regional map for nearby examples and the local map for distant boundaries.

| Region | Local monsters and earliest night |
| --- | --- |
| Laurel Hollow | Watcher (1), Hollow (1), Mimic (2) |
| Frostcap | Wendigo (6), Wechuge (10) |
| Coal Run | Burrower (1), Raker (3), Warden (9) |
| The Lowlands | Whistler (1), Mothman (4), Widow (7) |
| Chapel Ridge | El Silbon (1), Bellwether (5), Tempest (12) |

Monsters gain health with the night count and party size. A floor overhead shields you from hail and hurricane gusts. Crouch in strong winds. Leave caves during quakes.

- Choose a numbered slot on the map and click the terrain. Follow the bearing and distance above the compass. The three pins are saved locally for the current world seed.
- A hide coat and plate vest are worn automatically while in the pack. Other hunters see them. Use the sickle on berries and fiber, or cook trout, venison and fowl at a campfire. Combine seared venison, water and berries at a bench for stew.
- Mine stone with a pickaxe for ore and sulfur. A furnace needs 16 stone, 5 scrap and 6 timber. Feed it 2 ore and 2 timber, then collect a bar after 23 seconds. Iron is used for weapons and upgraded axes. Ammunition requires sulfur.

## Desktop controls

| Input | Action |
| --- | --- |
| WASD, mouse | Move and look |
| Left Shift, left Ctrl, Space | Sprint, crouch, jump |
| E | Gather, loot, harvest, revive, use or grab a ladder. Walk forward into a ladder to climb automatically. S backs down and Space releases. |
| Left mouse, right mouse | Use tool or attack, aim with optics or firearms |
| 1–8, mouse wheel | Equip hatchet, knife, bow, rifle, shotgun, binoculars, flashlight, torch. The wheel also cycles all owned tools. |
| F, R | Toggle light, reload |
| Tab, C, B, M | Pack, craft, build, map |
| R or right click, left click, Esc | Rotate, place, cancel building |
| G, T, H | Eat, drink, use bandage |
| J, U, Delete | Repair, reinforce, dismantle targeted piece with axe |
| Q in the pack | Drop one selected item |
| V | Push to talk when enabled |
| Esc | Back or pause. A multiplayer session continues in menus. |

## Multiplayer on Windows and Quest

Open **Multiplayer** and choose a call sign. Choose **Private** or **Public**, then **Host new** or **Resume as host**. Private is the default. Each private start generates a new 12-character invite on the HUD and pause screen. Friends can type or paste it. Public rooms appear with the host, day, player count and connection time. Join directly from the list. Keep the same local profile to reclaim a reserved seat. The host must stay connected.

Install the matching Photon builds on every device. On Windows, extract the whole ZIP and keep the Lobby folder beside UntitledHuntingGame.exe. On Quest, install the updated APK, then select the call sign or invite field to open the controller keyboard.

Windows and Quest share the Photon Realtime 4.4 SDK in a bundled Node.js worker. Both use the same Photon app and the `us` region so friends can find each other across platforms. The app supports 20 concurrent users across all rooms. Each expedition still has up to four players. LAN discovery runs automatically and works without internet access. Direct peers can see each other’s network addresses. Display names are unverified.

Solo and hosted scores stay local. For a dedicated public host run `UntitledHuntingGame.exe --server PUBLIC`. For a private invite run `UntitledHuntingGame.exe --server`.

For a source build, install .NET 8 and Node.js 24, then run `npm ci --prefix Lobby --ignore-scripts` to install the locked SDK and worker dependencies. Leave `HUSH_TRANSPORT` unset for automatic Photon and LAN discovery. For testing, `HUSH_TRANSPORT=relay` forces Photon, `HUSH_TRANSPORT=lan` isolates the local network and `HUSH_TRANSPORT=dht` runs the direct HyperDHT diagnostic only.

Options contains separate switches for push-to-talk, incoming voice mute and mimic replay. Mic and replay are opt-in. On PC hold V, or on Quest hold the off-hand trigger. In internet games the host relays speech over Photon Realtime. Voices are directional, fade with distance and cut off at 28 metres. With replay enabled, the host keeps up to 15 recent 40 ms packets from that speaker in session memory. Turning replay off clears the host buffer for that player. Disconnect also clears it. Other participants can hear and potentially capture transmitted speech.

## OpenXR and builds

Use the Unity Hub Android Build Support module with SDK, NDK, and OpenJDK for Quest. Install Windows build support for Windows players. Switch the active Unity build profile to the intended platform before building. Use Untitled Hunting Game > Configure OpenXR for Quest and PCVR, then review XR Plug-in Management > Project Validation for that platform. This configures OpenXR, the Touch controller profile, Meta Quest support, Vulkan, Android ARM64 and IL2CPP. Build using the Untitled Hunting Game > Build menu. Windows desktop disables automatic XR startup for that build. Reconfigure VR to enable XR again.

### Building the Quest APK on Windows

Install the Android Build Support, SDK & NDK Tools and OpenJDK modules for Unity 6000.0.40f1 in Hub. Use a licensed editor, Git and Node.js 24. For a custom installation set the UNITY_EDITOR environment variable to the full path to Unity.exe.

From a clean project folder in Windows PowerShell, run `./Quest.bat` for a local APK or `./Quest.bat --publish` to build and share the latest main. The script builds a temporary copy of the committed project. It stages the ARM64 multiplayer libraries, then verifies the package name, version, signature and required native libraries.

The sideload package is `Builds/Quest/Untitled-Hunting-Game-Quest-4.1.1.apk`. The build log is `Builds/Quest/Unity.log`. Publishing creates a public prerelease with an authenticated GitHub CLI. With Git alone, builds below 100 MiB go into a separate download tag outside main. The script prints the partner URL and saves it to `Builds/Quest/Partner-link.txt`. Keep using the same signing machine for upgrades. Store distribution needs a release key.

### Touch controller gestures

- Point the dominant hand at a menu, then press the trigger. Move with the left stick and turn with the right. Flick the right stick vertically to cycle gear. Both stick clicks together recenter the view. Use Options for left-handed, seated, smooth-turn and comfort settings.
- Raise your off-hand wrist, look at the watch and press A to cycle between vitals, compass with active map pin, and equipment with party status. Away from the watch, A toggles the flashlight. Adjust hand pitch in Options.
- B opens the pack. You can also reach behind your shoulder and grip with your other hand. X opens construction, Y opens recipes. To build, aim the preview, tap A to rotate, then tap your dominant hand’s trigger once per piece. B exits placement.
- Face a resource, chest or door, close the main grip and pull about 10 cm. Hold the grip by a downed friend to revive them. Use the main grip near a ladder to attach. Grip and pull either controller down in repeated strokes to lift yourself. Pull up to descend. Click the right stick to let go.
- Raise and swing the axe for each strike. Thrust with the knife or spear. Bring the other hand to the bow, grip, pull away and release. Grip a magazine or shell at your support-side waist. Hold the grip and bring it under the gun until you feel a click. Load shotgun shells individually. Release before insertion to return ammo without spending it. Hold the fore-end with your other hand to steady the barrel. Use the trigger to fire.
- Bring the other hand near your mouth and squeeze its grip to drink. Hold the other trigger as you grip to eat. When voice is enabled, the off-hand trigger is also push-to-talk.
- Open the pause menu for the map. Aim your axe at a built piece and hold the trigger without gripping for 0.85 seconds to dismantle. With the axe aimed at the piece, hold the main grip and press the trigger to repair, or hold both grips and press the trigger to reinforce.
- Raise the binoculars or rifle to your eye and align the tool with your view for lens magnification.
- The physical controls require headset verification. Start in an unobstructed play area.

## Included files

- Assets/Ridge/Core contains the shared rules, controls, UI, models, world and network code.
- Assets/Ridge/Client contains the Unity renderer, XR controller, camera and audio bridge.
- Assets/Art/Models contains 88 Unity model definitions. The scripted importer builds native meshes from the same recipes used by the game. The generated model gallery is for inspection. Editing it does not change the underlying runtime geometry.
- ArtSource/Models includes 86 Wavefront OBJ files with matching material libraries for editing outside Unity. See ARCHITECTURE.md for runtime art changes.
- Desktop contains a second .NET 8 rendering host for PCs. Its Windows package can run without installing Unity. It compiles the C# gameplay files in Assets/Ridge/Core directly.
- Tests contains the automated checks and a test report. The original design brief is in GAME_DESIGN.md.
- Tools contains the UI typography and sound-effect source scripts. The game already includes their outputs.
- Licenses contains notices for redistributed dependencies and typography.
