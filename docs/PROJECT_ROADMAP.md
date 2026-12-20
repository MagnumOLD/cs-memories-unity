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

### Temporary use of original Counter-Strike 1.6 assets
- Legally obtained original game files may be used locally as temporary development/reference assets to accelerate prototyping and compare fidelity.
- Owning a legitimate game copy does not automatically grant redistribution rights for its assets.
- Do not commit copyrighted game assets, extracted content, or unlicensed derivatives to the public GitHub repository.
- Keep temporary proprietary assets outside the public source repository; document local import requirements without including the files.
- Replace temporary assets with original project assets or assets whose licenses explicitly permit intended use and distribution.
- Before any public release, audit every included asset and dependency for ownership, license, attribution, modification, and redistribution permissions.
- Modifying or converting an original asset does not automatically make it freely redistributable.

## Work roadmap

### Stage 1 — Project foundation
- [ ] Create and configure the clean Unity project.
- [ ] Pin the Unity editor version and required modules.
- [ ] Compare URP and Built-in Render Pipeline with a small technical test; choose based on measured needs.
- [ ] Establish project folder conventions and scene structure.
- [ ] Configure Git, .gitignore, and a clean public repository workflow.
- [ ] Add GitHub Actions for appropriate automated validation.
- [ ] Document local-only asset import rules.

### Stage 2 — Player controller and core feel
- [ ] First-person camera.
- [ ] Forward/backward/left/right movement.
- [ ] Walking and running.
- [ ] Jumping and air control.
- [ ] Crouching.
- [ ] Acceleration, deceleration, and friction.
- [ ] Collision handling, slopes, stairs, and ladders as required.
- [ ] Mouse input, sensitivity, and configuration.
- [ ] Compare movement and mouse response against Counter-Strike 1.6 and tune accordingly.

### Stage 3 — Combat foundation
- [ ] Weapon framework and explicit weapon state.
- [ ] Single-shot and automatic firing.
- [ ] Recoil and spread patterns.
- [ ] Accuracy changes while moving, jumping, and crouching.
- [ ] Reloading, magazines, reserve ammunition, and weapon switching.
- [ ] Weapon pickup and dropping.
- [ ] Hit detection and hitboxes.
- [ ] Damage, armor, helmet, health, death, and respawn.
- [ ] Bullet impacts and surface interaction.
- [ ] Validate weapon behavior against the original game.

### Stage 4 — Offline match and game rules
- [ ] Terrorist and Counter-Terrorist teams.
- [ ] Spawn points and team assignment.
- [ ] Round flow, freeze/buy time, round timer, and end conditions.
- [ ] Bomb planting, defusing, and explosion.
- [ ] Hostage rescue rules.
- [ ] Money and economy.
- [ ] Buy system and buy zones.
- [ ] Scoreboard and match results.
- [ ] Offline match restart and side switching.

### Stage 5 — Maps and content
- [ ] Map loading and scene/content organization.
- [ ] Map geometry, collision, navigation, lighting, sky, and environment.
- [ ] Spawn points, bomb sites, and hostage areas.
- [ ] Recreate or import maps only where asset rights permit.
- [ ] Implement classic weapon roster: pistols, shotguns, SMGs, rifles, sniper rifles, machine gun, and knife.
- [ ] Implement HE, flashbang, and smoke grenades.
- [ ] Player models, weapon models, animations, and third-person presentation.
- [ ] Audio: weapons, footsteps, reloads, impacts, radio, voice lines, music, and environment.
- [ ] Maintain clear asset provenance and license records.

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
