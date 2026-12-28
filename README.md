# Hush Ridge • Windows release candidate 3

All party members need version 3. This revision starts a separate world and keeps previous saves untouched. The Windows download runs the same game logic in a standalone .NET desktop client. Use this project for Unity editing, PCVR or Quest builds.

This folder is the Unity project. You can recognize the root by the three folders named Assets, Packages and ProjectSettings. The game generates the forest, camera, interface and visible characters in Play mode. An empty-looking Scene view before pressing Play is expected.

## Open the game

1. Extract the entire archive. In Unity Hub, use Add from disk and choose the HushRidge folder.
2. The project targets Unity 6.0, editor 6000.0.40f1, and the built-in render pipeline. Let Package Manager finish downloading the packages in Packages/manifest.json. Keep both input backends enabled for desktop testing.
3. Open Assets/Scenes/HushRidge.unity. Use Hush Ridge > Check project for import checks. Press Play and click New solo run.
4. Use Hush Ridge > Inspect models in a new scene for a separate model gallery. Return with Hush Ridge > Open expedition. The gallery is a disposable scene.

This is a development build. The runtime C# was compiled against Unity reference assemblies. Unity Editor import, shader compilation on Unity targets, OpenXR startup and real devices still require testing. See TESTING.md and IMPLEMENTATION_PROGRESS.md for the exact boundary.

## Try the first night

Start with the hatchet. Walk up to a tree, face its trunk, and hold the left mouse button through six hits. Look at a small rock and press E. Open B, select Campfire, click Place, aim at clear ground, and click when the preview turns green. Put the fire close to where you plan to spend the night. Use E to add timber. Six minutes of daylight are followed by seven minutes of night.

Campfire requires 3 timber and 2 stone. Workbench requires 5 timber and 2 stone. Both are in Build. Stand near the bench and press C. Select the longbow to see 3 sticks and 3 fiber. Select arrows to make six from 2 sticks and 1 stone. The button under a locked recipe takes you directly to the workbench blueprint. Open Tab to equip items. A green bar indicates a ready recipe. Red counts indicate a shortage.

Look at the chest beside the tent north of spawn and press E. Select a supply and take one. Switch to Backpack while near the chest to store something. Face the paper on the floor to read it. Orange trail flags mark more caches. Look for the chapel northeast, the lookout northwest, the old graves southeast and the relay southwest of camp.

Feed the fire for warmth. The third nearby roof and larger spans require scavenged scrap. A roof near the fire gives the crew a healing area. Walls slow attackers, stakes hurt them and a door leaves a usable entrance.

Equip a bow with 3 or from the pack. Hold the left mouse button to draw and release to fire. Harvest with E. Use E at a lit fire to roast meat or boil creek water. The creek winds west of spawn. The map shows a local area with north at the top.

If somebody goes down, stand beside them and press E before they bleed out. Spectators return at dawn if a teammate stays alive. Every completed night adds one dawn to the result. A full wipe ends the expedition, deletes its active save and leaves the record behind.

## Fieldcraft and exploration

At a workbench choose **C → More** for the claw hammer, fishing rod, iron axe and steel axe. Aim a hammer at a built piece and left-click to salvage it. Empty storage first. Look down for closer placement of deployables. Use E to operate gates and lanterns, plant a blackberry, water the bed with creek water and harvest. Cast near open water and click again at the bite. Trout yields two portions for the campfire.

Explore a mill, spring, apiary, kiln, infirmary, fishery and shrine. Enter the cave at E 39 / N -31 from the south. Follow either side of the underground loop to reach the deep cairn. Watch for movement behind the support posts.

The new threats first appear on nights 2, 4, 6 and 10. El Silbon throws his voice, Mothman dives from above, the Wendigo follows noise and the Wechuge throws ice. Later encounters vary. Back away from a moose, give brown bears space and watch the mountain lion's leap.

## Desktop controls

| Input | Action |
| --- | --- |
| WASD, mouse | Move and look |
| Left Shift, left Ctrl, Space | Sprint, crouch, jump |
| E | Gather, loot, harvest, revive, use or grab a ladder. Hold W or S to climb or descend. Space releases. |
| Left mouse, right mouse | Use tool or attack, aim with optics or firearms |
| 1–8, mouse wheel | Equip hatchet, knife, bow, rifle, shotgun, binoculars, flashlight, torch. The wheel also cycles all owned tools. |
| F, R | Toggle light, reload |
| Tab, C, B, M | Pack, craft, build, map |
| R or right click, left click, Esc | Rotate, place, cancel building |
| G, T, H | Eat, drink, use bandage |
| J, U, Delete | Repair, reinforce, dismantle targeted piece |
| Q in the pack | Drop one selected item |
| V | Push to talk when enabled |
| Esc | Back or pause. A multiplayer session continues in menus. |

## Co-op on a trusted local network

On the first computer, click Host co-op, set your call sign and select Host new or Resume as host. The game shows the invite code and a local IPv4 address when it can find one. With multiple network adapters, check the address on the adapter you are using. On each other computer select Join co-op. Enter your own call sign, the host computer's LAN IPv4 address and that code. Use a separate local profile on each machine. On Windows, ipconfig shows the LAN address. The default 127.0.0.1 only refers to the same computer. The port is TCP 39481. The host must stay connected. Rejoin with the same device profile for the reserved seat.

There is no public relay, account service or hosted leaderboard. Solo and hosted games write local records. A session on the dedicated server uses standings from that server. Friends are filtered by comma-separated display names without identity verification. Treat names and codes as convenience features. This development transport has no encryption and is meant for trusted private networks. Never expose this build to the public internet.

Options contains separate switches for push-to-talk, incoming voice mute and mimic replay. Mic and replay are opt-in. The host relays nearby speech. With replay enabled, the host keeps up to three recent packets from that speaker in session memory. Turning replay off clears the host buffer for that player. Disconnect also clears it. Other participants can hear and potentially capture transmitted speech.

## OpenXR and builds

Use the Unity Hub Android Build Support module with SDK, NDK, and OpenJDK for Quest. Install Windows build support for Windows players. Switch the active Unity build profile to the intended platform before building. Use Hush Ridge > Configure OpenXR for Quest and PCVR, then review XR Plug-in Management > Project Validation for that platform. This configures OpenXR, the Touch controller profile, Meta Quest support, Vulkan, Android ARM64 and IL2CPP. Build using the Hush Ridge > Build menu. Windows desktop disables automatic XR startup for that build. Reconfigure VR to enable XR again.

### Touch controller gestures

- Point the dominant hand at a menu, then press the trigger. Move with the left stick and turn with the right. Flick the right stick vertically to cycle gear. Both stick clicks together recenter the view. Use Options for left-handed, seated, smooth-turn and comfort settings.
- B opens the pack. You can also reach behind your shoulder and grip with your other hand. X opens construction, Y opens recipes and A toggles the light. To build, aim the preview, tap A to rotate, then grip with your dominant hand and lower it by about 11 cm. B exits placement.
- Face a resource, chest or door, close the main grip and pull about 10 cm. Hold the grip by a downed friend to revive them. Use the main grip near a ladder to attach. Grip and pull either controller down in repeated strokes to lift yourself. Pull up to descend. Click the right stick to let go.
- Raise and swing the axe for each strike. Thrust with the knife or spear. Bring the other hand to the bow, grip, pull away and release. To reload, grip near the gun and slide the support hand away. Hold the fore-end with your other hand to steady the barrel. Use the trigger to fire.
- Bring the other hand near your mouth and squeeze its grip to drink. Hold the other trigger as you grip to eat. When voice is enabled, the off-hand trigger is also push-to-talk.
- The physical controls require headset verification. Start in an unobstructed play area.

## Included files

- Assets/Ridge/Core contains the shared rules, controls, UI, models, world and network code.
- Assets/Ridge/Client contains the Unity renderer, XR controller, camera and audio bridge.
- Assets/Art/Models contains 85 Unity model definitions. The scripted importer builds native meshes from the same recipes used by the game. The generated model gallery is for inspection. Editing it does not change the underlying runtime geometry.
- ArtSource/Models includes 86 Wavefront OBJ files with matching material libraries for editing outside Unity. See ARCHITECTURE.md for runtime art changes.
- Desktop contains a second .NET 8 rendering host for PCs. Its Windows package can run without installing Unity. It compiles the C# gameplay files in Assets/Ridge/Core directly.
- Tests contains the automated checks and a test report. The original design brief is in GAME_DESIGN.md.
- Tools contains the UI typography and sound-effect source scripts. The game already includes their outputs.
- Licenses contains notices for redistributed dependencies and typography.
