# Counter-Strike: Memories — Project Roadmap

## Project objective
Create a modern, technically maintained game that faithfully preserves the recognizable gameplay, controls, weapons, maps, audiovisual identity, and atmosphere of Counter-Strike 1.6. Modernize the technical foundation without turning the project into a different shooter.

## Core development decisions

### Clean Unity foundation
- Start from a clean Unity project; do not base the game on an unrelated ready-made FPS project.
- Reuse proven components when compatible, maintained, appropriately licensed, and genuinely time-saving.
- Target Windows 64-bit initially.

### Offline First; multiplayer last
- Complete and validate the offline game before implementing multiplayer.
- Multiplayer is the final major development stage, after the offline foundation and gameplay are working.
- Select the networking technology at that later stage by testing practical options against the actual game.
- Until then, do not add networking SDKs, RPCs, replication code, or speculative networking abstractions.
- Keep gameplay boundaries sensible so a later player-hosted Listen Server can be added without rewriting the game. Intended target: up to 10 players (host + 9), without requiring our own dedicated-server infrastructure.
- Do not promise free relay, automatic NAT traversal, or reliable connectivity until verified.

### Original project assets guided by Counter-Strike 1.6
The approved artistic and asset-production direction is to create our own Counter-Strike: Memories assets, using the original Counter-Strike 1.6 content as a visual and gameplay reference—not simply importing the original assets as the finished project content.

- **Characters:** Study the original player models as references for proportions, silhouette, recognizable design features, clothing layout, and overall visual identity. Build new character meshes and details independently; create our own textures and materials.
- **Weapons:** Apply the same approach to weapon models: preserve the recognizable shape, proportions, and defining visual details while independently producing the project geometry, textures, and materials.
- **Maps:** Use classic maps as references for their recognizable layout, routes, spatial relationships, gameplay positions, and atmosphere. Rebuild the environment with independently created geometry, textures, materials, lighting, and presentation rather than treating extracted original map files as distributable project assets.
- The goal is for players to immediately recognize the visual identity and feel of Counter-Strike 1.6, while the actual project assets are independently created and maintained by Counter-Strike: Memories.
- Original game files may be inspected or used locally as references only where they have been lawfully obtained and their use is permitted. Keep proprietary source files and extracted assets outside the public GitHub repository.
- Do not assume that recreating, modifying, converting, or closely matching an original asset automatically makes the result legally independent or freely redistributable. Copyright and other applicable rights can also affect highly similar reproductions, designs, maps, and distinctive content.
- Before public release, review the provenance and legal status of all references and final assets. Obtain permission where required, or revise/replace anything that cannot lawfully be distributed. Keep records of asset authorship, source references, licenses, and permissions.

### Geometry and proportion fidelity — mandatory
Modernize rendering quality, not the underlying spatial identity of Counter-Strike 1.6. Faithfulness to the original geometry, dimensions, and proportions is a core project requirement.

- **Maps must retain original scale and spatial dimensions:** room sizes, corridor widths, ceiling heights, door and window openings, stairs, ramps, cover dimensions, sightlines, distances, chokepoints, bombsite/hostage-area layouts, and the relative placement of gameplay-critical objects.
- Do not arbitrarily scale, widen, narrow, raise, lower, move, or redesign map geometry or gameplay spaces for visual convenience. Any deviation must be explicitly justified by a demonstrated technical necessity and approved as a deliberate project decision.
- **Characters must retain CS 1.6 proportions:** overall height, body proportions, shoulder width, head size, limb lengths and thickness, stance, silhouette, and recognizable model-specific features. Do not modernize anatomy in a way that changes the original proportions or silhouette.
- **Weapons and held equipment** must preserve original dimensions, proportions, silhouette, and recognizable shape.
- Establish a consistent world-unit scale in Unity and validate recreated dimensions against trustworthy CS 1.6 reference measurements and in-game comparisons. Do not rely on visual guesswork alone.
- Keep collision geometry, player capsule dimensions, eye/camera height, weapon scale, and map measurements consistent with the chosen reference scale so the game retains the original spatial feel.
- Improve polygon quality, topology, texture resolution, material response, lighting, shadows, and environmental detail only where these improvements do not alter the required geometry, proportions, gameplay spaces, or visual identity.
- Maintain reference screenshots, measurement notes, and comparison tests for each recreated map and character. Mark measurements as verified or provisional; never present estimates as exact source dimensions.

## Work roadmap

### Stage 1 — Project foundation
- [x] Create and configure the clean Unity project.
- [x] Pin the Unity editor version and required modules.
- [ ] Compare URP and Built-in Render Pipeline with a small technical test; choose based on measured needs.
- [ ] Establish project folder conventions and scene structure.
- [x] Configure Git, .gitignore, and a clean public repository workflow.
- [x] Add and verify GitHub Actions for repository-level validation (Unity Editor compilation and Play Mode remain separate checks).
- [ ] Document local-only reference asset handling and original asset production rules.
- [x] Establish the Unity world-unit conversion: 1 Unity unit = 1 metre; 1 GoldSrc unit = 0.0254 metres. Actual map-by-map measurement validation remains pending.

### Stage 2 — Player controller and core feel
- [x] Implement the first-person controller using a source-informed CS 1.6 movement model, including jump stamina and the bunny-hop limiter (Unity Editor and in-game validation pending).
- [x] Forward/backward/left/right movement (source implementation; runtime verification pending).
- [x] Walking and running (source implementation; runtime verification pending).
- [x] Jumping and air control (source implementation; runtime verification pending).
- [x] Crouching (source implementation; runtime verification pending).
- [x] Acceleration, deceleration, and friction (source implementation; runtime verification pending).
- [x] Initial collision handling, slopes, stairs, and ladder movement implementation (Unity runtime verification and fidelity tuning pending).
- [x] Mouse input and explicit GoldSrc sensitivity / yaw / pitch configuration (runtime calibration pending).
- [x] Configure player dimensions, collision capsule, and camera height from the documented CS 1.6 reference values (in-engine verification pending).
- [ ] Compare movement and mouse response against Counter-Strike 1.6 and tune accordingly (requires Unity Play Mode and a running reference client).

### Stage 3 — Combat foundation
- [x] Data-driven weapon definitions and explicit per-slot weapon/ammunition state (source implementation; Unity setup and runtime verification pending).
- [x] Single-shot and automatic hitscan firing (source implementation; runtime verification pending).
- [x] Configurable recoil and spread, including standing, moving, airborne, and crouched states (source implementation; CS 1.6 tuning and runtime verification pending).
- [x] Reloading, magazines, reserve ammunition, and primary/secondary switching.
- [x] Weapon pickup and dropping with ammunition state preservation.
- [x] Hitscan hit detection and configurable body-region hitboxes.
- [x] Health, armor, helmet, damage, death, and optional timed respawn.
- [x] Optional bullet impact prefabs for configured surfaces.
- [ ] Extract and calibrate weapon-specific CS 1.6 damage, fire cadence, spread, recoil, range modifiers, and armor interactions against ReGameDLL and the original game.
- [ ] Validate weapon behavior against the original game in owner-requested runtime tests.

Implementation notes: see docs/COMBAT_FOUNDATION.md. Source implementation and static checks do not establish Unity compilation or gameplay correctness.

### Stage 4 — Offline match and game rules
- [x] Terrorist and Counter-Terrorist teams with automatic balancing and explicit team assignment.
- [x] Team spawn points and round-start spawning.
- [x] Round flow, freeze time, buy timer, round timer, restart delay, and end conditions.
- [x] Bomb carrier assignment, planting at bombsites, defuse progress, defuse kits, and explosion timer.
- [x] Hostage escort and rescue-zone rules.
- [x] Player money, kill/round/objective rewards, loss bonus progression, and money cap.
- [x] Data-driven buy items, team restrictions, buy zones, weapons, armor, helmet, ammunition, and defuse kits.
- [x] Match score, player kill/death counters (assist attribution remains deferred), round results, and match completion state (visual scoreboard remains Stage 7).
- [x] Offline match restart and side switching after 15 rounds.

Implementation notes: see docs/MATCH_FOUNDATION.md. Source implementation and automated static checks do not establish Unity compilation or runtime gameplay correctness; owner-requested runtime verification remains pending.

### Stage 5 — Maps and content
**Map order: de_dust2 first. Do not start another map until de_dust2 is complete and validated to the agreed quality.**

- [x] Recover and verify the original de_dust2 GoldSrc BSP v30 reference by its approved SHA-256; keep proprietary source files local-only.
- [x] Extract and verify world-model bounds, render-vertex bounds, all 40 spawn origins, both bombsite and buy-zone brush bounds, and the original collision-hull structure from the approved BSP.
- [x] Record the project's standing/crouched player dimensions, collision radius, step height, and view offsets in the de_dust2 reference baseline; runtime calibration remains owner-controlled.
- [x] Inventory the original texture slots, WAD provenance, face-use counts, sky name, and lighting entity metadata; keep original pixels and archives local-only.
- [x] Generate CT/T spawn-to-A/B grounded route centerlines and distance ranges from the original BSP standing-player collision hull; validate path support and label distances as static estimates, not gameplay timing.
- [x] Run standing/crouched clearance and static world-BSP sightline probes along the rebuilt grounded centerlines; document sampling and dynamic-occluder limits.\n- [x] Replace collision-clear but airborne simplified polylines with continuous ground-supported graph paths and regenerate route, clearance, and sightline references.
- [x] Generate a source-hash-bound, read-only world-model surface inventory for upward faces, stair-tread clusters, and ramp candidates; sample candidate centers against the standing collision hull and keep detailed source-derived geometry local-only. Full player-footprint verification remains pending.
- [ ] Measure and cross-check exact route lengths, sightlines, choke points, stairs, ramps, and map clearances against the player collision dimensions. Record provisional versus verified values.
- [ ] Build an independently authored de_dust2 Unity scene with matching geometry, collision, navigation, lighting, sky, and environment.

- [x] Convert measured spawn entity origins into Unity CharacterController feet-root positions using the source-derived +1 GU spawn lift and 36 GU hull half-height; preserve raw BSP origins in the reference data.
- [x] Add source-measured gameplay layout data and a guarded Editor builder for 40 spawns, two bombsite triggers, two team-restricted buy zones, C4 objective creation, and CSMMatchManager wiring; no original map geometry is imported.
- [ ] Execute the gameplay-layout builder in the saved production scene and validate all generated entities and manager references.
- [ ] Create and refine project-owned Dust2 materials, textures, environment meshes, and decorative assets while preserving the original spatial identity.
- [ ] Establish repeatable map scene loading and content organization.
- [ ] After de_dust2 is complete, apply the validated process to the remaining classic maps.
- [ ] Implement classic weapon roster: pistols, shotguns, SMGs, rifles, sniper rifles, machine gun, and knife.
- [ ] Implement HE, flashbang, and smoke grenades.
- [ ] Original project character and weapon models, textures, materials, animations, and third-person presentation, guided by CS 1.6 visual references and preserving verified original proportions.
- [ ] Audio: weapons, footsteps, reloads, impacts, radio, voice lines, music, and environment.
- [ ] Maintain clear asset provenance and license/permission records.
- [ ] Validate recreated maps and models against reference measurements and comparison captures.

### Stage 6 — Bots and offline modes
- [ ] Bot navigation and pathfinding.
- [ ] Enemy detection and decision-making.
- [ ] Bot movement, combat, and difficulty settings.
- [ ] Bomb and hostage objectives for bots.
- [ ] Classic Bomb Defusal.
- [ ] Hostage Rescue.
- [ ] Optional modes such as Deathmatch and Team Deathmatch.

### Stage 7 — Interface and player experience
- [ ] HUD: health, armor, money, ammunition, timer, and crosshair.
- [ ] Team and character selection.
- [ ] Buy menu.
- [ ] Scoreboard.
- [ ] Main menu and settings.
- [ ] Resolution, graphics, audio, and input settings.
- [ ] Configuration persistence and sensible defaults.

### Stage 8 — Offline completion and quality
- [ ] Full offline match testing.
- [ ] Verify movement, mouse feel, weapons, damage, economy, objectives, bots, and maps.
- [ ] Performance profiling and optimization.
- [ ] Memory and loading optimization.
- [ ] Regression tests and bug fixing.
- [ ] Windows 64-bit release build.
- [ ] Confirm the distributable contains only assets and dependencies that may legally be distributed.

### Stage 9 — Multiplayer (final major stage)
- [ ] Re-evaluate networking options against the completed offline game.
- [ ] Build and test a practical networking proof of concept before choosing the stack.
- [ ] Implement player-hosted Listen Server for up to 10 players.
- [ ] Connection flow, invites/joining, and connectivity/NAT strategy.
- [ ] Host-authoritative match and gameplay state.
- [ ] Synchronize movement, weapons, damage, rounds, and objectives.
- [ ] Prediction/reconciliation and lag compensation where needed.
- [ ] Test latency, packet loss, disconnects, and host exit behavior.
- [ ] Validate real internet play with the intended group.

## Delivery principle
Each stage must produce a working, verifiable result. A successful compile alone is not proof that gameplay works. Reports must distinguish implemented, tested, partially tested, and unverified work.

The discussed two-day target for the initial prototype is a short-term milestone, not a promise that the full game can be completed in two days. Multiplayer is explicitly excluded from that initial offline prototype target.
