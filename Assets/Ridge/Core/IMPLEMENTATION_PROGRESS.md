# Hush Ridge • Playtest 2

This revision uses separate expedition and record files. Keep the earlier builds if you want to return to their worlds. Each party member needs this revision.

## What changed

- Neighboring decks, foundations, walls and doors share a construction height. Piers extend to the slope. The preview rejects incompatible base heights and occupied space. Roof sections beyond the second in a local area need scrap. A roof and a burning fire together restore health and deter some attackers. Fires need refueling.
- The wilderness spans 9,216 metres per side. Coarse patches share their complete borders with fine patches. River corridors stay low before the hills rise. Steeper faces have exposed stone. Longer daytime visibility, sunset, a moon and star band, reduced night fill light, a graduated flashlight, tool trails and desktop color treatment change how the woods read.
- Chapels, old radio relays, graveyards and marked stashes join cabins, caves, camps and towers. A note and a chest have separate interaction targets. Supplies are shared and persist when someone leaves. Built doors swing and tower ladders support an ascent and descent.
- A 24-slot backpack separates carried gear from 24 bench recipes and 16 building plans. Each picture has a quantity or a readiness bar. Recipes show owned and required materials. Blackberries give four food each. New equipment includes a spear, war hammer, machete, plate vest, dried venison, berry cordial and trauma kit. Guns and ammunition can also be made at a bench.
- Ten wildlife types include wolves, foxes and boars. The six supernatural threats are the Hollow, Whistler, Watcher, Mimic, Burrower and Longman. The first decoy responds to observation, a hit or a close approach. It turns, unfolds and charges in bursts. A skull split, protruding ribs, claw extension and jaw reveal mark the change. Listen for impact, low health, movement, distant bells, broken branches and calls. There are 33 WAV clips. Original atmospheric clips and creature vocals from the first edition are joined by synthesized foley. No music is included.
- The desktop and OpenXR clients use the same simulation and network protocol. The host owns combat, inventories, structure placement, day count, revives and results. Guests predict their own movement, reconcile against acknowledged positions and interpolate other characters. The transport prioritizes the newest world state and carries button actions in order. Proximity voice and optional mimic playback are separate choices.
- OpenXR uses a tracked head, two controllers, procedural two-link limbs, planted foot contacts and damped springs. Trigger, grip and thumb touch drive different parts of the hand. The camera follows the HMD. Motion blur is limited to moving tools. See README.md for gestures.

## Release limits

This is a development build for private playtesting. The desktop renderer ran under Linux software OpenGL. The Windows x64 package was cross-compiled. The runtime C# compiled against UnityEngine reference assemblies. Unity 6 import, shader compilation in the Editor, Android IL2CPP, physical tracking, headset frame times, microphone quality, and play across real machines remain unverified. There is no signed store upload or Quest APK here.

The direct connection assumes a trusted local network. It has no encryption, relay, migration or authenticated world leaderboard. A local player can edit saves. Call signs and invite codes are convenience features. No formal scale, privacy, store certification or long-duration balance testing has been performed.

Legs are inferred with a contact and spring solver, without a walking animation in VR. The implementation has no separate tracked-foot hardware or full-body rigidbody collision system. Crafting, cooking, transferring items and several utility actions still use a controller selection or context action. The PC scope magnifies the view. The VR scope has a physical sight and reticle. Wildlife and building collisions use simplified shapes and steep routes can still be impassable. See TESTING.md for the remaining playtest matrix.
