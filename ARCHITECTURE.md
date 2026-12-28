# Architecture

## Scene and data

Expedition is the startup MonoBehaviour. Awake creates the main camera and listener, restores preferences, and constructs Game, RidgeRenderer and WoodsAudio. Update reads desktop or XR controls, advances the session and submits world and HUD meshes. Core uses System.Numerics coordinates in metres with Y up and north along positive Z. No external art packs, online accounts or API keys are needed for solo play.

Simulation advances in 25 ms steps. Controls carries movement plus one action. Hands and head are local offsets relative to the player's base. Run holds serializable gameplay state, including the campsite, loot, animal states, event timers, injuries, tracks and resources. Wilderness reconstructs landscape from a seed, streams 24 m tiles and derives site IDs. Catalog provides type definitions and costs. Wildlife implements the director and behavior branches. A server-side damage path and a shared inventory transaction prevent two clients from keeping the same pickup.

View produces draw calls shared with the desktop host. Geo provides flat-shaded sweeps, faceted surfaces and tube meshes. Geometry, Characters and Forestry contain the art recipes. The landscape renderer switches between coarse and detailed tiles, reuses plant geometry and discards old terrain meshes. The Unity renderer batches repeated meshes with instancing where supported. Set the draw distance profile in Options. The HUD uses a single texture atlas and a world-space quad mesh attached to the camera.

## Model workflow

Open the Unity model gallery to inspect silhouettes. Art.Animal returns separate body, head, left and right forelimbs and hindlimbs, with an optional reveal mesh. Rig.neck, shoulder and hip hold attachment points. View.Creature composes the animated parts. The hollow deer's reveal rotates the spine about its pelvis and compensates at the head. Art.Tool, Plant, Site and Building control the other assets.

For procedural changes, edit the corresponding C# recipe, then reimport the affected .ridge assets. The importer generates meshes based on each asset's filename. Tree definitions expose season, variant and LOD. Wavefront exports are independent rest-pose references for artists. They use model-local coordinates before the runtime species scale. To replace a runtime model with a hand-edited mesh, adapt RidgeRenderer.Queue or convert the edited mesh to Geo at the relevant factory. Regenerating Wavefront exports is possible with the desktop --models option. Keep edited copies separate from its output folder.

## Authority and persistence

The host or dedicated process owns the simulation. Guests send movement, aim, input actions and optional speech through bounded framed TCP messages. The host checks action range, quantities, cooldowns and placement. World snapshots use Deflate at a target of 20 per second. Only the most recent unsent snapshot is kept for each peer. Action edges are queued per seat with their original aim and draw values. The guest predicts collision-constrained movement each rendered frame. It stores the last 64 sequence positions, uses the host's last processed sequence to spread small corrections across frames and snaps after larger discontinuities. Remote transforms interpolate between updates. The host still owns all physical outcomes. TCP loss, heavy scene loads and distant connections can introduce stalls. There is no host migration.

Session stores an opaque reconnect identifier per installation. The host writes the run checkpoint and seat mapping, while players retain their local identities. The identity is personal to that installation. Do not distribute a save directory with a build. A wipe writes the completed dawn count from the simulation. No score submission endpoint is exposed to clients. Dedicated mode keeps ranked saves and standings separate from ordinary saves. A trusted public service and identity provider would be needed to combine records securely across independent servers.

Unity data lives in Application.persistentDataPath/HushRidge. The separate desktop client uses LocalApplicationData/NorthFork/HushRidge. They have separate saves. The files include options.json, ranger.id, expedition-v2.json and records-v2.json. A new expedition replaces the local active run.
