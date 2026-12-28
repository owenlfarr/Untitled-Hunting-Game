# Hush Ridge — supplied design brief

This is the original target specification. Implementation status and limitations are recorded separately in IMPLEMENTATION_PROGRESS.md.

You are a senior Unity game developer, technical artist, multiplayer networking engineer, and horror game designer. Your objective is to develop a complete, original cooperative VR and PC wilderness survival horror game.

Treat the following specification as the main Game Design Document. Create a maintainable, modular codebase that can support future expansion. Do not make a simple proof of concept and stop. Work through development in phases, implementing and testing functional systems.

# 1. GAME CONCEPT

Create a cooperative wilderness survival horror game set in the remote Appalachian Mountains.

The game initially feels like a peaceful, retro hunting simulator. Players hunt wildlife, chop wood, cook food, explore, collect equipment, build shelters, and survive together.

However, supernatural creatures inhabit the forest. As players survive more days, strange events gradually become more frequent, dangerous, unpredictable, and terrifying.

The main objective is to survive as many days as possible.

The game should support:
- 1–4 players per session.
- Standalone Meta Quest VR.
- PCVR.
- Traditional non-VR PC gameplay.
- Cross-platform multiplayer.

Use Unity and C#.

# 2. ART DIRECTION

Create a distinctive retro 3D visual style inspired by early-2000s hunting simulators, particularly the general atmosphere and graphical limitations of games like Carnivores: Dinosaur Hunter.

Do not copy existing models, textures, interfaces, maps, or other proprietary assets.

Visual characteristics:
- Low-poly 3D models.
- Low-resolution, pixelated textures.
- Retro environmental rendering.
- Nearest-neighbor texture filtering where appropriate.
- Muted, natural colors.
- Atmospheric distance fog.
- Dense forests.
- Simple but convincing animal animations.
- Dark, unsettling nighttime lighting.
- Optional subtle vertex jitter and texture distortion.
- Nostalgic early-2000s graphical presentation.

The environment should feel immersive and believable rather than cartoonish.

Avoid modern photorealistic graphics, voxel landscapes, overly saturated colors, and excessive visual effects.

Prioritize standalone Quest performance while allowing improved graphical settings on PC.

# 3. WORLD GENERATION

Create a large procedurally generated Appalachian wilderness.

Each new survival run generates a different world from a seed. All multiplayer clients must experience the same world.

Include:
- Dense Appalachian forests.
- Mountain ridges.
- Valleys.
- Creeks and rivers.
- Lakes and ponds.
- Cliffs.
- Rock formations.
- Caves.
- Clearings.
- Dirt roads and abandoned trails.
- Abandoned hunting huts.
- Remote cabins.
- Fire lookout towers.
- Abandoned campsites.
- Mysterious landmarks.

Use terrain chunks, distance-based loading, LODs, object pooling, and deterministic procedural generation.

The environment should encourage exploration without feeling randomly scattered or artificial.

Generate wildlife habitats, appropriate vegetation, and points of interest according to terrain and biome conditions.

# 4. DAY AND NIGHT SYSTEM

A complete cycle consists of:
- Daytime: approximately 5–7 real-world minutes.
- Nighttime: approximately 10 real-world minutes.

Synchronize time of day across all multiplayer clients.

DAYTIME:
- Peaceful forest ambience.
- Wildlife roaming naturally.
- Hunting.
- Chopping wood.
- Gathering resources.
- Cooking food.
- Exploring.
- Crafting.
- Constructing and repairing shelters.
- Preparing defenses for the upcoming night.

Daytime should usually be peaceful, especially during early days. Very occasional supernatural abnormalities may foreshadow future danger.

NIGHTTIME:
- Extremely dark forests.
- Reduced visibility.
- Unsettling whistles.
- Distant screams.
- Unexplained footsteps.
- Creatures stalking players.
- Animals behaving unnaturally.
- Mimicked player voices.
- Monsters attacking camps.

Transition naturally between sunrise, daytime, sunset, and nighttime.

# 5. SURVIVAL PROGRESSION

Implement an escalating horror director that controls the frequency, intensity, and variety of supernatural encounters.

Suggested progression:

Days 1–3:
- Mostly peaceful.
- Occasional distant whistles.
- Strange animal behavior.
- Rare unexplained silhouettes.

Days 4–7:
- Creatures begin watching players.
- Unexplained footsteps.
- Occasional nighttime encounters.
- Unnatural animal movements.

Days 8–14:
- Active stalking.
- Monster attacks.
- Voice mimicry.
- Greater pressure on player resources.

Days 15–25:
- More aggressive creatures.
- Attacks from multiple directions.
- Camps become less secure.
- More dangerous environmental events.

Days 26–50:
- Multiple simultaneous supernatural threats.
- Coordinated creature behavior.
- Severe resource pressure.

Days 50+:
- Extremely dangerous nights.
- Rare powerful creatures.
- Unpredictable combinations of encounters.

These ranges are guidelines. Use randomized encounter scheduling and controlled difficulty scaling rather than fully scripted events.

Avoid constantly spawning monsters. Silence, anticipation, uncertainty, and occasional relief are essential to the horror experience.

# 6. MULTIPLAYER

Support up to four players in one survival world.

Implement:
- Private lobbies.
- Invite codes or friend invitations.
- Cross-platform multiplayer.
- Synchronized world state.
- Synchronized inventory and item interactions.
- Shared building systems.
- Synchronized wildlife and monster behavior.
- Proximity voice chat.
- Player revival.
- Persistent run saves.
- Reconnecting to active sessions.

Use an authoritative multiplayer architecture for important gameplay state.

Prevent duplication of items, inconsistent loot, and client-side leaderboard manipulation.

# 7. DEATH AND REVIVAL

When a player loses all health, they enter a downed state.

Other players can revive them through an interaction.

If a player dies completely, they become a spectator until an appropriate revival opportunity or until the run ends.

If all players die or are incapacitated without any possibility of recovery:
- End the survival run.
- Display the number of days survived.
- Record eligible leaderboard results.
- Reset the day counter.
- Allow players to start a new procedurally generated run.

There should be no gameplay advantages, permanent equipment unlocks, skill upgrades, or resource progression carried between runs.

# 8. LEADERBOARDS

Create global and friends-only leaderboards.

Track:
- Maximum days survived.
- Solo survival records.
- Two-player records.
- Three-player records.
- Four-player records.

Ensure leaderboard scores are validated by a trustworthy backend rather than accepted directly from game clients.

Track records separately by player count for fair competition.

Focus the game around replayability and attempting to beat previous survival records.

# 9. SURVIVAL SYSTEMS

Implement the following player attributes:
- Health.
- Hunger.
- Thirst.
- Stamina.
- Body temperature.

HUNGER:
Restore by eating hunted meat, cooked meals, berries, and discovered food.

THIRST:
Restore using water collected from natural sources or stored in containers. Include simple water purification mechanics.

STAMINA:
Consumed by sprinting, chopping wood, climbing, and other physically demanding actions.

TEMPERATURE:
Affected by weather, altitude, time of day, clothing, shelter, and campfires.

HEALTH:
Affected by creature attacks, wildlife attacks, falls, starvation, dehydration, extreme cold, and environmental hazards.

Balance survival mechanics so players must prepare and cooperate without constantly managing unnecessary meters.

# 10. WEATHER AND SEASONS

Implement dynamic environmental conditions:
- Rain.
- Thunderstorms.
- Fog.
- Wind.
- Snow.
- Clear skies.
- Temperature fluctuations.
- Seasonal environmental changes.

Weather should affect visibility, temperature, wildlife behavior, exploration, and supernatural encounters.

Storms and fog can create particularly dangerous nighttime conditions.

# 11. WILDLIFE AND HUNTING

Create realistic wildlife appropriate to the setting, including:
- White-tailed deer.
- Elk.
- Black bears.
- Coyotes.
- Wild turkeys.
- Rabbits.
- Squirrels.
- Other appropriate regional wildlife.

Each animal should have behavioral states such as:
- Idle.
- Grazing.
- Roaming.
- Drinking.
- Alert.
- Investigating sounds.
- Fleeing.
- Defensive or aggressive behavior where appropriate.

Implement:
- Animal tracks.
- Blood trails.
- Directional animal sounds.
- Player noise detection.
- Basic scent and wind mechanics.
- Hunting and harvesting.
- Meat collection.
- Cooking.

Make hunting enjoyable enough that the game would still be interesting without its supernatural elements.

# 12. MONSTERS

Design original Appalachian-inspired creepypasta creatures.

Avoid relying on constant jumpscares. Monsters should have distinct appearances, behaviors, weaknesses, audio signatures, and encounter patterns.

Include creatures such as:

THE HOLLOW DEER:
- Appears to be a normal deer from a distance.
- Occasionally stands completely still and watches players.
- Can move unnaturally or stand upright.
- May stalk players before attacking.

THE WHISTLER:
- A creature identified by distant, unnatural whistling.
- Attempts to lure players away from their camp.
- Becomes more dangerous when investigated.

THE MIMIC:
- Produces sounds resembling player voices.
- Attempts to separate teammates.
- Can imitate calls for help.
- Uses prerecorded or appropriately authorized voice-mimicry sounds without storing player recordings indefinitely.

THE WATCHER:
- Remains partially hidden behind trees or rocks.
- Observes players from a distance.
- Repositions when not being watched.
- Becomes more aggressive during later nights.

THE LONGMAN:
- A tall, unnaturally proportioned humanoid.
- Silently navigates wooded areas.
- Appears primarily during later survival days.

THE BURROWER:
- A territorial creature inhabiting caves and underground areas.
- Creates unsettling scraping and digging sounds.
- Makes underground exploration increasingly dangerous.

Creatures can be killed, but their deaths do not permanently eliminate their species from the world. They may return during later encounters.

Every monster should have its own AI implementation built on a shared, expandable creature framework.

# 13. BUILDING

Implement a grid-based, predefined modular building system rather than completely free-form construction.

Building should be intuitive in both VR and PC.

Include:
- Foundations.
- Floors.
- Walls.
- Windowed walls.
- Doorways.
- Doors.
- Roofs.
- Ramps.
- Fences.
- Campfires.
- Storage containers.
- Hunting stands.
- Defensive barriers.
- Crafting stations.
- Water collectors.

Display transparent placement previews.

Support:
- Piece snapping.
- Rotation.
- Placement validation.
- Resource costs.
- Structural health.
- Repairs.
- Upgrades.
- Creature damage.

Players should gradually transform basic camps into increasingly fortified shelters.

Create an original interface and building presentation rather than copying the UI or visual design of another game.

# 14. RESOURCE GATHERING AND CRAFTING

Gatherable resources:
- Wood.
- Stones.
- Sticks.
- Plant fibers.
- Berries.
- Animal hides.
- Meat.
- Scrap metal.
- Cloth.

Craftable equipment:
- Axes.
- Bows.
- Arrows.
- Hunting traps.
- Torches.
- Campfires.
- Water containers.
- Basic clothing.
- Medicine.
- Building components.
- Defensive structures.

Use a traditional inventory-based crafting system with recipes, resource requirements, and crafting stations where necessary.

Make all items and recipes data-driven so additional content can be added easily.

# 15. WEAPONS AND TOOLS

Include:
- Bows.
- Axes.
- Hunting knives.
- Traps.
- Hunting rifles.
- Shotguns.
- Flashlights.
- Binoculars.

Firearms and ammunition should be relatively rare and primarily discovered through exploration.

Implement fictional gameplay-oriented weapon statistics, ammunition management, reloading animations, and interactions.

Weapons should be balanced to remain useful without removing the threat posed by monsters.

# 16. LOOT AND EXPLORATION

Populate the wilderness with rare abandoned structures and points of interest.

Possible locations:
- Hunting huts.
- Abandoned cabins.
- Firewatch towers.
- Forgotten campsites.
- Caves.
- Ranger outposts.
- Remote storage sheds.

Possible loot:
- Firearms.
- Ammunition.
- Food.
- Water.
- Medical supplies.
- Flashlights.
- Batteries.
- Clothing.
- Tools.
- Crafting materials.
- Journals.
- Maps.

Use weighted loot tables.

Rare equipment should feel rewarding to discover. Do not place abundant loot everywhere.

# 17. INVENTORY

Use a slot-based inventory system with item stacking and capacity limitations.

Include:
- Equipment slots.
- Quick-access slots.
- Item transfers.
- Dropping items.
- Shared storage containers.
- Backpack capacity.

In VR, provide a physical, visible backpack that players can grab and open to access their inventory.

The backpack should feel naturally integrated into the player's body and world rather than simply opening an unrelated floating menu.

PC players access their inventory through a conventional keyboard-driven interface.

# 18. VR INTERACTIONS

Make VR gameplay as physical and hands-on as possible.

Implement:
- Animated hands.
- Finger and grip animations where supported.
- Physical grabbing.
- Two-handed object interaction.
- Physical bow drawing.
- Interactive weapon reloading.
- Physical axe swinging.
- Chopping trees through repeated physical strikes.
- Picking up resources.
- Preparing and cooking food.
- Drinking from containers.
- Using binoculars.
- Holding and operating flashlights.
- Opening doors.
- Interacting with storage containers.
- Physical backpack access.
- Reviving teammates through physical interaction.
- Climbing where practical.

Use tracked head and hand positions with full-body inverse kinematics.

Create a convincing VR player body with physics-assisted legs, foot placement, and procedural movement. Do not assume the headset tracks the player's real legs; use inferred movement and stable IK.

Prioritize comfort, stability, and performance over unstable full-body physics.

Include:
- Smooth locomotion.
- Snap turning.
- Smooth turning.
- Optional comfort vignette.
- Seated and standing modes.
- Adjustable height and handedness.
- Recenter functionality.

# 19. PC GAMEPLAY

PC players should experience the same world, survival mechanics, progression, equipment, and multiplayer functionality.

Use traditional:
- Keyboard and mouse controls.
- First-person camera.
- Animated hands and weapons.
- Standard character animations.
- Contextual interaction prompts.
- Inventory menus.
- Building placement controls.

Unlike VR, PC character movement and interactions should primarily use conventional animations rather than physics-driven body interactions.

Ensure VR and PC players remain reasonably balanced when playing together.

# 20. AUDIO

Audio is essential to the gameplay.

Implement immersive spatial audio for:
- Animal calls.
- Wind.
- Rustling leaves.
- Flowing water.
- Footsteps.
- Rain and thunder.
- Swings and impacts.
- Distant whistles.
- Creature movement.
- Unexplained screams.
- Branches snapping.
- Mimicked voices.

During daytime, maintain a peaceful natural soundscape.

During nighttime, introduce unsettling sounds gradually.

Use silence strategically. For example, natural forest ambience may suddenly stop before a supernatural encounter.

Avoid excessive music and repeated jumpscare sound effects.

Use original or appropriately licensed audio assets.

# 21. VOICE CHAT

Implement proximity-based multiplayer voice chat with distance attenuation.

Players should need to stay reasonably close to communicate clearly.

For creature mimicry, provide an original system that uses authorized voice clips or generated generic phrases. If live player voice sampling is implemented, make it clearly disclosed, opt-in, session-limited, and avoid retaining recordings after the session.

Provide mute, volume, and privacy controls.

# 22. LORE

Tell the story primarily through environmental storytelling.

Include:
- Abandoned journals.
- Ranger reports.
- Missing-person posters.
- Unexplained markings.
- Strange structures.
- Recorded messages.
- Evidence of previous inhabitants.

Do not force players through a linear storyline or extensive cutscenes.

The wilderness should feel like a place with a mysterious history that players can gradually piece together.

Use original fictional mythology inspired by Appalachian atmosphere and folklore rather than directly misrepresenting living cultural traditions.

# 23. USER INTERFACE

Create an original retro-styled interface.

Include:
- Main menu.
- Play menu.
- Multiplayer lobby.
- Settings.
- Inventory.
- Crafting.
- Building menu.
- Leaderboards.
- Day counter.
- Survival indicators.
- Death and results screen.

Keep the in-game HUD minimal and immersive.

Where possible, use diegetic interfaces in VR, including a wristwatch or physical items displaying relevant information.

# 24. PERFORMANCE

Standalone Meta Quest performance is a major priority.

Use:
- Appropriate render pipelines and XR configurations.
- GPU instancing.
- Object pooling.
- Terrain chunk loading.
- LOD groups.
- Occlusion and distance culling.
- Optimized shaders.
- Efficient lighting.
- Limited active AI simulation distances.
- Optimized networking.
- Asset compression.

Provide separate PC and Quest graphics quality profiles.

Avoid expensive features that compromise VR comfort or performance.

# 25. CODE ARCHITECTURE

Use a modular, data-driven architecture.

Separate major systems into logical modules:
- WorldGeneration
- Networking
- Player
- VR
- PC
- Inventory
- Crafting
- Building
- Survival
- Wildlife
- Creatures
- HorrorDirector
- Weather
- DayNight
- Audio
- Loot
- Progression
- Leaderboards
- SaveSystem
- UI

Use ScriptableObjects or appropriate configuration assets for:
- Items.
- Recipes.
- Building pieces.
- Creatures.
- Animals.
- Loot tables.
- Biomes.
- Weather.
- Difficulty settings.

Avoid hardcoding content wherever possible.

# 26. DEVELOPMENT PHASES

Do not attempt to implement every system simultaneously.

Phase 1: Foundation
- Inspect the existing project.
- Configure Unity, XR, and project architecture.
- Implement PC and VR player controllers.
- Implement procedural terrain and basic multiplayer.
- Create the initial retro visual style.

Phase 2: Survival
- Inventory.
- Resource gathering.
- Hunting.
- Wildlife AI.
- Cooking.
- Survival statistics.
- Day/night cycle.

Phase 3: Construction
- Building placement.
- Crafting.
- Campfires.
- Storage.
- Shelter construction.

Phase 4: Horror
- Creature AI framework.
- Initial monsters.
- Horror director.
- Nighttime encounters.
- Spatial horror audio.
- Difficulty progression.

Phase 5: Expansion
- Procedural structures.
- Loot.
- Weather and seasons.
- Additional creatures.
- Environmental storytelling.

Phase 6: Multiplayer completion
- Revival.
- Voice chat.
- Lobbies.
- Save synchronization.
- Reconnection.
- Leaderboards.

Phase 7: Optimization and polish
- Quest optimization.
- PC optimization.
- Animation improvements.
- Audio improvements.
- Gameplay balancing.
- Comprehensive testing.

# 27. DEVELOPMENT INSTRUCTIONS

Before writing code, inspect the existing repository and determine what is already implemented.

Preserve working systems and existing user-created assets.

Create and maintain:
- GAME_DESIGN.md
- ARCHITECTURE.md
- DEVELOPMENT_PLAN.md
- IMPLEMENTATION_PROGRESS.md
- TESTING.md

Work autonomously through the development phases when possible.

Make reasonable implementation decisions without repeatedly asking for clarification. Document important assumptions and decisions.

Test systems as they are implemented. Fix compilation errors, integration problems, and regressions before advancing.

Do not create nonfunctional buttons, fake multiplayer, fake leaderboards, or placeholder systems presented as complete.

If a system requires external credentials, paid services, unavailable assets, hardware testing, or manual Unity configuration, clearly document what is missing and continue implementing everything else possible.

Use original temporary assets when necessary, organizing them so they can easily be replaced with polished production assets.

The final objective is a playable, expandable cooperative wilderness survival horror game with an unmistakable retro Appalachian creepypasta atmosphere.
