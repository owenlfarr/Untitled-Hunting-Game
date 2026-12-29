# Hush Ridge 4.1.1 build 11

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
