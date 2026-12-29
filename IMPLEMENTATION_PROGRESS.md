# Hush Ridge 4.1.1 build 12

The Windows and Quest workers now share Photon Realtime discovery and encrypted transport in the US region. Public listings use room properties. Private rooms use an unlisted invite hash and both paths verify the host key. LAN remains available. The previous Railway endpoint is no longer used by these builds.

Guest motion changes send immediately. Jump and camera prediction preserve local input across delayed acknowledgements. The regression suite passed 449 checks, with a separate three-player Photon test and a mixed Windows and simulated Quest run covering night changes, inventory and reconnects. Physical headset verification remains outstanding.

# Hush Ridge 4.1.1 build 11

## Gameplay and package checkpoint

- Main started from b2cf09b, backed up as backup/hush-before-release-20261228214548. The first networking checkpoint was 96cdde8. This checkpoint switches discovery and the wire version to protocol 6 because inventories, creatures and the clock changed. All players must upgrade together. Pre-glider inventory arrays expand on load.
- VR gloves now curl inward with separate trigger and grip poses. Local torso placement follows tracked height. Tool-head strokes use host-checked segments, resource bounds, cooldowns, debris and haptics. The PC and VR camera remain independent of the glider bank angle.
- Upgrades now include stone and iron plating. Reduced berry yield and hunger recovery. Added eight rare sites, the climbable southwest mast, a recoverable glider, grip steering, workbench recipe and flight simulation.
- Daylight stays at 360 seconds. Normal night lengths depend on the saved seed and day. Every tenth night lasts 480 seconds. Blood Moon shaders, fog, warnings, particles, threat budget and the Hollow King's pursuit and memory run in the shared world. The saved kingNight field prevents a second spawn.
- Windows self-contained publish passed 443 checks, three-player LAN and forced relay tests. Render review exported 58 frames. Local mixed gameplay with an additional PC seat passed ownership, hand replication, Blood Moon, King replication, daybreak, both hosting directions and private save resume. Verification details are in TESTING.md.
- Android IL2CPP build completed. APK SHA-256 1096c7061f70483c41b4931aa17fac14b19da36e4c1ea18885f8634b4664d6fc. Windows ZIP SHA-256 a9c01a233e080dec243c168c6668402455e8fb718de14f2b6e390a806e599dc9. These local builds are for sideload testing. The Quest package is signed with the existing development key.

- Final package checks at 70c6d00 matched 27 changed Unity assets to the build workspace and compared the three lobby scripts/configuration files in the APK and Windows package. Live relay checks passed with two mobile workers. The mixed gameplay harness passed with a second VR guest, inventory recovery on reconnect and 37 ordered simulated network stalls. See Tests/Interop, Tests/mixed-delay.cjs and TESTING.md for reproduction.

## Known limitations and next work

1. Test real Quest controllers, view comfort, tracking loss, physical swing tolerances, the Android service, voice, reconnect and performance on Wi-Fi between separate networks. Measure longer sessions and impaired networks. No physical headset was available. Relay availability depends on the free service allowance.
2. Finish tracked object weight, grabbing and throwing, weapon-specific reloads, physical inventory, full hand orientation replication and extended climbing. The glider stays deployed until landing for comfort. Add glider wear, repairs, wind cues and collision checks for the wings.
3. Continue the wildlife and ecology pass, cave expansion, environment and weather effects, psychological director, more creature behaviors and distinct sound assets. Current King sounds layer existing cues. Build and test the requested underground silo, mansion, passenger wreck and other large monuments. The new wreck site is a vehicle.
4. Run long mixed hardware sessions before store submission, profile GPU load, tune balance, validate release signing and check the store portal. This is a playable checkpoint and does not complete every goal in the continuation brief.

## Networking checkpoint

- Pulled b2cf09b into main and created a local backup branch before editing. This release adds an encrypted WSS route to LAN and HyperDHT. Public and private matchmaking share the Windows and Quest worker implementation. Updates include the browser status, worker packages, Android build settings and validation.
- Passed the Node manifest suite and live relay PC test with three seats, private codes, reconnect and day transitions. The mixed C# game harness passed discovery, hand poses, both hosting directions and save resume using the staged Android worker on Windows. The older cached Windows worker failed discovery in the harness. Replacing it with the packaged worker fixed it. Update the game folder on every PC.
- Railway runs the Bun service from Lobby/relay-server.cjs under the free allowance. No billing enabled. Exhausted allowance, service downtime or cold starts can impair connectivity. Direct connections remain available. Confirm on separate real devices and networks including restrictive Wi-Fi. Verify Android process lifecycle, headset controls, voice, frame pacing and long sessions with loss and jitter.
- The sections below are a historical record. They describe earlier builds.

# Build status

Hush Ridge is a playable development build with an original Unity project and a second Windows rendering host. The project was started from the supplied brief in a workspace that contained no previous Unity files. No existing repository, cloud Unity account or production service was modified.

## In this build

- Seeded Appalachian wilderness, creeks, a lake, trails, modular shelters, cabins, lookout towers, camps, caves and notes. The map spans 3,584 m per side. The immediate spawn area has a few deliberately repeatable landmarks.
- Six-minute days and ten-minute nights, weather, seasonal colors, survival meters, tracking, hunting, looting, food preparation, a 21-slot pack, workbench recipes and 16 building pieces.
- Seven wildlife types and six monsters with different behavior. The first nighttime event favors a sightline toward the Hollow Deer. Monsters can be killed. Later encounters replenish the threat. Difficulty and simultaneous encounters rise with survival days.
- Solo and four-seat direct TCP sessions, invite codes, shared construction and caches, remote actions, revives, dawn recovery, scorekeeping, checkpoints and rejoining. No persistent gear advantages.
- Original procedural meshes, a HUD atlas, stylized shading, 25 audio clips and positional gameplay sounds. Day forest, night forest and creature vocalization were generated with Sound. The remaining game effects are synthesized foley. No music is included.
- An OpenXR Unity input path for tracked hands, grip animation, reaching, hatchet swings, bow draw, support grip, reload, backpack access, turning, inferred knees and spring-assisted feet. Microphone and mimic replay settings default off.

## Remaining work before release

- No licensed Unity Editor or attached Quest was available in the build environment. Unity Editor scripts, custom importers, shaders, XR plug-in initialization, Android IL2CPP builds and hardware comfort/performance are unverified. No Quest APK or Unity-built player is included. The Windows executable was cross-compiled. The desktop renderer and game were exercised under Linux.
- The network implementation is designed for private LAN testing. The dedicated process maintains server records. A worldwide hosted leaderboard, platform friends, identity verification, NAT traversal and voice moderation are absent. The friends filter uses call signs. A host or device owner can edit local files. The host must remain connected.
- The physical interactions are a first pass. Cooking, collecting, opening doors, climbing, drinking and reviving use contextual actions. The inventory appears on an interactive panel when the backpack opens. There is no fully simulated backpack interior, tracked feet, finger tracking, continuous ladder climbing, physical ammunition loading or verified binocular magnification in VR. Character movement uses procedural articulation. A few functions such as structure maintenance currently have more complete shortcuts on desktop.
- The wildlife, steep terrain, structure collisions and perception use approximate shapes and procedural movement. Caves are rock shelters rather than a subterranean network. Wildlife can occasionally snag on scenery. Ranged combat uses simplified traces. Thermal and season balance, late waves, bandwidth on distant connections and multi-hour saves still need live playtesting. Lore uses written notes, without a narrated story. The mimic uses a nonverbal call if no player has opted into voice replay.
