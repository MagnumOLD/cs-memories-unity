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

### Import-first asset workflow guided by Counter-Strike 1.6
The approved default is to import suitable existing reference content and adapt it to Unity, rather than manually rebuilding content that can be imported reliably. This includes GoldSrc BSP maps, weapon and player models, textures, skeletons, animations, sounds, and related assets.

- Build repeatable import tools/pipelines for the source formats actually used. Preserve source geometry, scale, proportions, UVs, texture alignment, model structure, skeletons, animations, and recognizable visual identity wherever technically supported.
- Adapt imported content for Unity: coordinate conversion, pivots and entity transforms, materials, lighting, collision, animation/runtime integration, sound formats, and content organization.
- Import does not mean blindly treating source files as production-ready. Validate each format and each imported asset, and retain source-based analyzers and measurements as independent fidelity checks.
- Keep proprietary original files and extracted reference assets local-only and outside the public GitHub repository. Use them only where lawfully obtained and permitted.
- Conversion, modification, or local import does not grant redistribution rights. Before public release, verify rights and permissions for every reference and final asset; obtain permission or replace anything that cannot lawfully be distributed.
- Where content cannot lawfully be redistributed, create or commission project-owned replacements guided by verified reference measurements. Keep clear asset provenance and license/permission records.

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
- [x] Add an optional camera-relative first-person weapon presentation adapter with per-weapon prefab transforms, Animator triggers, and optional fire/reload/draw audio; presentation consumes controller events without owning combat state.
- [x] Add a local-only GoldSrc MDL v10 and ZIP/WAV inspector with SHA-256 inventory, geometry/sequence/texture counts, triangle-command and skin-reference validation, filename/internal-name mismatch warnings, and synthetic CI regression tests.
- [x] Recover and freshly audit the supplied friends' weapon archive locally: 15 MDL v10 models, 126 sequences, 12 PCM WAV sounds, hash inventory, structural geometry/skin/animation-table checks; source files remain unchanged and local-only.
- [x] Extract the AK-47 candidate locally to SMD/BMP interchange: both hands and weapon body parts, 54-bone skeleton, 1,674 triangles, 12 indexed textures, six animation sequences (299 frames), event metadata, and attachment records; validate all material references and source hashes. No source assets were committed.
- [ ] Compare the extracted AK-47 with the original CS 1.6 reference, then import it into Unity with correct GoldSrc-to-Unity coordinates, skinning, materials, animation clips, and camera-relative prefab. The MDL header says `v_galil.mdl`, while the weapon body model is named `v_ak47_ref`; StudioMDL compilation and Unity Editor import remain unverified.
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
- [x] Run standing/crouched clearance and static world-BSP sightline probes along the rebuilt grounded centerlines; document sampling and dynamic-occluder limits.
- [x] Replace collision-clear but airborne simplified polylines with continuous ground-supported graph paths and regenerate route, clearance, and sightline references.
- [x] Generate source-hash-bound world-model stair/ramp candidates with nine standing-hull center probes following each face plane and the normal-dependent support height of GoldSrc hull 1; separately analyze all 10 inline `func_breakable` models with the same checks. Detailed source-derived geometry remains local-only.
- [x] Apply the GoldSrc PM_WalkMove step/slide and PM_FlyMove collision sequence to all 18 adjacent tread transitions, including inline `func_breakable` obstacles; 15 transitions pass the static probe. Full gameplay and Unity runtime validation remain pending.
- [x] Cross-check the current static route-clearance samples and stair/ramp collision candidates against the GoldSrc standing hull; run fixed-displacement PM_WalkMove step/slide probes for all 18 adjacent tread transitions (15 pass).
- [ ] Build and validate a local-only GoldSrc BSP-to-Unity import pipeline for de_dust2, preserving world geometry, UVs, texture assignments, brush submodels, entity transforms, and source scale; keep proprietary imported content out of the public repository.
- [x] Add tested local extraction of embedded BSP/WAD3 miptextures to TGA, including masked transparency, source hashes, and a texture provenance manifest; Unity material integration remains pending.
- [x] Run the approved de_dust2 BSP through the local conversion pipeline: all 43 BSP models, 5,383 faces, 6,555 vertices, exact world bounds, and all 44 referenced textures resolved (15 embedded + 29 WAD; zero missing); generated assets remain local-only.
- [x] Extend the guarded local preview builder to instantiate all 42 inline brush submodels, verify zero BSP pivots/no entity origin-angle transforms before using identity placement, and hide the 4 bombsite/buy-zone trigger renderers; Unity Editor execution remains pending.
- [x] Add a local import-package validator for source-hash agreement, model/face/vertex totals, identity transforms, TGA dimensions/alpha, MTL texture paths, collision binary/header/model roots, and generated-file SHA-256 manifest; synthetic regression tests run in CI.
- [x] Export source-hash-bound GoldSrc clipnode data for standing hull 1 and crouched hull 3, including worldspawn and all 10 solid func_breakable models; add a Unity runtime trace-query component and static reference tracer.
- [x] Validate all 40 Dust2 player spawns against standing and crouched clipnode hulls: all 40 are clear and have floor hits in both modes (crouch center lowered by 18 GU). Unity Editor execution and Play Mode movement validation remain pending.
- [x] Integrate CSMGoldSrcBspCollisionWorld into CSMPlayerController source movement: standing/crouched hull traces, multi-plane sliding, 18 GU step-up/slide/down, and 2 GU ground categorization; source-structure checks run in CI. Unity compilation and runtime behavior remain unverified.
- [ ] Validate slide/step/grounding against the imported Dust2 scene and compare behavior with GoldSrc when the owner requests gameplay testing.
- [x] Audit de_dust2 for GoldSrc ladder contents: no inline brush entity has `skin=CONTENTS_LADDER (-16)` and no BSP leaf has `contents=-16`; no Dust2 ladder volumes are required. Keep the generic ladder-volume implementation for maps that actually contain ladder brushes.
- [ ] Connect source-defined trigger-only breakable target events to SetEntityCollisionEnabled only after the original CS 1.6 bomb-target trigger behavior is verified (ReGameDLL's bomb-target firing path is conditional on REGAMEDLL_FIXES).
- [ ] Adapt imported Dust2 content to Unity materials, collision, navigation, and runtime gameplay systems; retain the existing BSP analyzers and source-measured references as fidelity checks.
- [x] Add a guarded static directional sun builder driven by the original BSP `light_environment` angle, pitch, and color/intensity; preserve its source hash and direction metadata. Do not animate the sun. Unity Editor execution and visual verification remain pending.
- [ ] Implement the sky and cloud presentation only after the project owner supplies the approved concept.

- [x] Convert measured spawn entity origins into Unity CharacterController feet-root positions using the source-derived +1 GU spawn lift and 36 GU hull half-height; preserve raw BSP origins in the reference data.
- [x] Add source-measured gameplay layout data and a guarded Editor builder for 40 spawns, two bombsite triggers, two team-restricted buy zones, C4 objective creation, and CSMMatchManager wiring; no original map geometry is imported.
- [ ] Execute the gameplay-layout builder in the saved production scene and validate all generated entities and manager references.
- [ ] Refine imported Dust2 materials, textures, environment presentation, and any necessary project-owned replacement assets while preserving the original spatial identity.
- [ ] Establish repeatable map scene loading and content organization.
- [ ] After de_dust2 is complete, apply the validated process to the remaining classic maps.
- [ ] Implement classic weapon roster: pistols, shotguns, SMGs, rifles, sniper rifles, machine gun, and knife.
- [ ] Implement HE, flashbang, and smoke grenades.
- [x] Build a QC-driven Unity Editor importer for all nine classic player models: reference/bodygroup meshes, per-model skeletons, full sequence catalogues, 1D directional blend trees, attachments, hitboxes, bone-controller metadata, and runtime model/animation adapters. Offline source-contract validation is in CI; Unity Editor import, visual fidelity, and Play Mode checks remain pending.
  - Approved validation order: GIGN first, Urban second, then the remaining seven models.
- [x] Implement the QC-driven importer and runtime animation adapter for the 15 supplied friend-made first-person weapon models. Source conversion/structure is verified; Unity Editor import, camera alignment, and Play Mode validation remain pending.
  - The third-person weapon models remain a separate pending input; do not substitute the original `p_*.mdl` models while the user's intended third-person set has not been supplied.
- [ ] Establish repeatable import and Unity-adaptation workflows for the supplied CS 1.6 weapon and player models, including textures, materials, skeletons, animations, pivots, and third-person presentation; preserve verified original proportions and validate redistribution rights.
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


## de_dust2 production acceleration
- A pinned, reproducible local reference pipeline now regenerates BSP analysis, all model OBJ/MTL references, face-level material/lightmap audit, and output integrity manifest in one command. See `docs/maps/DE_DUST2_ACCELERATED_PIPELINE.md`.
- Geometry/entity extraction, lighting/material analysis, and gameplay/collision reference analysis remain separate work packages with a shared approved BSP hash; this allows independent work without conflicting outputs.
- The pipeline is reference preparation only. It does not claim a finished Unity production scene, final Unity LightmapSettings/render integration, visual fidelity, or runtime validation.
- [x] Add a deterministic source-lightmap atlas exporter, all-model Unity mesh-package importer, and Xash3D-reference lightmap decoder. Preserve raw RGB samples, face-corner UV2, original UV0, winding, material slots, per-face `TEX_SPECIAL` flags, original texture names/families, and source-hash provenance across all 43 BSP models; decoded output uses the documented gamma/style-0 formula and raw samples remain available for comparison. Unity Editor material/scene execution and visual validation remain pending.


### Production-scene integration tooling
- [x] Add `CSMDust2ProductionSceneBuilder`: a guarded local production-scene builder that promotes the validated BSP reference preview, creates/loads match rules, and reuses the source-measured gameplay-layout builder for 40 spawns, two bombsites, two buy zones, C4 objective, and manager wiring. The generated scene remains local-only because it references original-derived local assets.
- [ ] Run the production-scene builder and its structural validator in Unity Editor; verify all imported geometry, entities, collision data, and scene references. Unity Editor execution is not available in the current automation environment.
