# Counter-Strike: Memories — Approved Project Decisions

This document is the persistent reference for decisions explicitly approved by the project owner. It is intended to keep work consistent across ChatGPT conversations and contributors.

## Development execution and communication

- Work in complete, meaningful stages rather than exposing or reporting every small implementation step.
- Once a stage or scope has been explicitly approved, independently execute all routine subtasks, integrations, fixes, and checks that belong to it. Do not request repeated approval for steps already included in the approved scope.
- Do not send progress messages for individual files, edits, commits, or routine checks. Provide one consolidated report after the stage is complete, or contact the project owner earlier only when a genuine blocker or material change of direction requires a decision.
- The consolidated report must distinguish implemented, verified, partially verified, and unverified results, and identify remaining blockers and the next meaningful stage.
- Optimize for verified gameplay progress, not the number of updates, tasks, or commits.

## Git workflow — main only

- Work directly in the repository's `main` branch. Do not create or use feature/development branches for routine project work.
- Commit approved changes directly to `main` in coherent, clearly named commits. Do not create pull requests as the normal delivery path.
- Keep `main` usable by completing and validating each approved stage before moving on. If a change cannot safely be committed directly, stop and explain the blocker rather than silently creating a branch.

## Source of truth and handoff rule

- The GitHub repository `MagnumOLD/cs-memories-unity` is the primary source of truth for approved project decisions, development rules, and roadmap.
- At the start of every new work session or conversation about this project, read this file, `DEVELOPMENT_RULES.md`, and `docs/PROJECT_ROADMAP.md` from the repository's current default branch before proposing or changing project direction.
- Also inspect the current repository state and relevant code/files before continuing an implementation. Do not assume that remembered chat context is newer than GitHub.
- If chat history and repository documents conflict, treat the latest explicitly approved and committed GitHub decision as authoritative. If the conflict is unclear, stop and ask the project owner rather than silently choosing.
- When a new decision is approved, update the appropriate GitHub document and verify the committed result. Do not rely on a chat message as the only record.
- Keep this document concise and update it when a foundational decision changes. Detailed implementation tasks remain in the roadmap.

## Approved artistic and asset direction

### Import-first asset workflow, guided by Counter-Strike 1.6
- Prefer importing suitable existing CS 1.6 reference assets over manually recreating content that can be imported reliably. This applies to maps (including GoldSrc BSP), weapon models, player models, textures, skeletons, animations, sounds, and related content.
- Adapt imported content to Unity with repeatable, maintainable import tooling. Preserve original geometry, scale, proportions, UVs, texture alignment, model structure, skeletons, animations, recognizable silhouettes, and gameplay identity wherever the source format supports them.
- Modernize the technical presentation and integration (materials, rendering, lighting, collision, runtime systems, and asset organization) without changing the recognizable CS 1.6 identity or gameplay-critical dimensions.
- Do not assume a direct import is automatically complete: validate coordinate systems, pivots, entity transforms, collision, animation rigs, material assignments, sound formats, and runtime behavior as applicable.
- Keep proprietary original files and extracted reference assets local-only and out of the public GitHub repository. Use them only where lawfully obtained and permitted.
- Importing, converting, modifying, or locally using an asset does not grant redistribution rights. Before public release, verify rights and permissions for every reference and final asset; obtain permission or replace anything that cannot lawfully be distributed.
- Where original content cannot be lawfully redistributed, create or commission project-owned replacements using verified reference measurements and preserve provenance records.

### Map production order
- The first map to produce is **de_dust2**.
- Complete and bring de_dust2 to the agreed quality before starting work on any other map.
- Use the original CS 1.6 de_dust2 layout and spatial relationships as the reference. Do not replace it with a new layout, a derivative map, or a guessed blockout presented as faithful recreation.
- Record which dimensions and placements are directly verified from a lawful original reference and which remain provisional.
- Keep original proprietary map files and extracted assets out of the public repository; independently create distributable project geometry and content.

### de_dust2 environment lighting and sky
- Keep the sun/directional light static; do not animate its position or direction.
- Derive its fixed direction from the original de_dust2 lighting reference so the map's characteristic shadow direction is preserved.
- The project owner has a separate, predefined concept for the sky and clouds. Do not invent, select, or implement a sky/cloud design until the owner provides it.
- Keep the environment implementation compatible with the fixed sunlight and the later owner-defined sky/cloud presentation.

### Geometry and proportions must match CS 1.6
This is a mandatory fidelity requirement, not an optional art preference.

- **Maps:** Preserve the original scale and verified spatial dimensions: room sizes, corridor widths, ceiling heights, door/window openings, stairs, ramps, cover dimensions, sightlines, distances, chokepoints, bombsites/hostage areas, and gameplay-critical object placement.
- Do not arbitrarily scale, widen, narrow, raise, lower, move, or redesign map geometry or gameplay spaces for visual convenience. A deviation requires a demonstrated technical necessity and explicit approval.
- **Characters:** Preserve original CS 1.6 proportions, including overall height, body proportions, shoulder width, head size, limb lengths and thickness, stance, silhouette, and recognizable model-specific features. Do not modernize anatomy in a way that changes these proportions or silhouette.
- **Weapons and held equipment:** Preserve original dimensions, proportions, silhouette, and recognizable shape.
- Establish a consistent Unity world-unit scale and validate dimensions against trustworthy CS 1.6 measurements and in-game comparisons. Clearly distinguish verified measurements from provisional estimates.
- Keep collision geometry, player capsule dimensions, camera/eye height, weapon scale, and map measurements consistent with the chosen reference scale.
- Improve polygon quality, topology, texture resolution, materials, lighting, shadows, and environmental detail only when these changes do not alter the required geometry, proportions, gameplay spaces, or visual identity.
- Maintain reference screenshots, measurement notes, and comparison tests for recreated maps and models.

## Other foundational decisions

- Build on a clean Unity project, not an unrelated ready-made FPS game.
- Target Windows 64-bit initially.
- **Offline First; multiplayer last.** Do not add networking SDKs, RPCs, replication, or speculative networking abstractions before the final multiplayer stage.
- The intended later multiplayer target is a player-hosted Listen Server for up to 10 players (host + 9); networking technology is not selected until a practical proof of concept is tested.
- A successful compile alone does not prove gameplay works. Reports must distinguish implemented, tested, partially tested, and unverified work.
- Follow `DEVELOPMENT_RULES.md`: plan significant work, obtain explicit approval before implementation, work in complete stages, avoid unrelated changes, and report honestly.

## Testing schedule and implementation simplicity

- Only runtime gameplay testing in Unity Play Mode and live side-by-side gameplay comparison against a running CS 1.6 client are performed when the project owner explicitly asks for them. Source-code research, GoldSrc/ReGameDLL analysis, documentation study, reference-value verification, and implementing matching CS 1.6 behavior are normal ongoing development work and must continue without waiting for that request. Do not pause or interrupt implementation merely because those tests have not yet been requested.
- Until the owner requests gameplay testing, continue all useful development that can be completed through code, source-based analysis, static checks, and automated tests. Keep test status transparent; never claim an unrun test passed.
- Do not over-engineer tasks or make solutions more complicated than the project's actual needs. Prefer the simplest reliable implementation that meets the approved requirements.
- Avoid speculative architecture, unnecessary abstractions, extra dependencies, redundant validation layers, excessive documentation, and infrastructure that does not directly accelerate the current work.
- Keep scope focused and move forward. Raise a complexity or scope trade-off only when it materially affects correctness, maintainability, or the owner's approved direction.

## Approved Unity architecture — five responsibility areas

The project uses five coordinated logical responsibility areas. This is the approved architecture for implementation in Unity 6.7 LTS. These are not five separate Unity projects or mandatory assemblies; they are boundaries for ownership, dependencies, and change isolation.

1. **Gameplay Core** — authoritative fundamental gameplay behavior: CS 1.6 movement and physics, collision queries, weapon simulation, shooting and hit resolution, damage/armor calculations, ballistics, and core player/weapon state. Unity components may provide lifecycle and engine integration, but must not make presentation the authority for gameplay.
2. **Game Systems** — match and round flow, teams, economy, purchasing, inventory coordination, bomb/hostage objectives, win conditions, scoring, and later bot behavior. These systems own game rules and authoritative match state; they must not depend on UI layout or visual objects.
3. **World & Content** — maps and their geometry, collision data, entities, gameplay volumes, materials, textures, lighting, environment, player/weapon models, rigs, animations, audio assets, and navigation data. Unity scenes, prefabs, meshes, materials, and imported assets are organized here as authored world/content, not as owners of match rules.
4. **Presentation** — HUD, menus, camera presentation, animation presentation, visual effects, audio playback, and player-facing feedback. It reads authoritative state and reacts to events; it does not calculate gameplay outcomes or own duplicate authoritative state.
5. **Infrastructure** — settings/configuration, resource and asset loading, persistence where required, local session lifecycle, diagnostics/logging, and future technical networking integration. It provides services without becoming a central game manager or owning gameplay rules. Networking remains deferred to the final multiplayer stage.

### Unity implementation rule

- **Unity-first tool selection:** Before writing a custom system, inspect the capabilities already provided by Unity, its official packages, and compatible maintained tools already available to the project. Prefer an existing solution when it meets the project's functional, quality, performance, compatibility, and licensing requirements. Configure and integrate it rather than duplicating it with custom code. Write or extend custom code only when existing tools are insufficient, unsuitable, or would compromise Counter-Strike 1.6 fidelity; keep any custom implementation focused on the missing requirement.
Use Unity features according to their actual strengths: MonoBehaviours for scene-bound lifecycle and engine adapters; ScriptableObjects and existing JSON data for suitable definitions/configuration; scenes and prefabs for world composition and presentation; Unity rendering/audio/animation systems for presentation; and focused runtime services for technical infrastructure. Keep authoritative gameplay state and CS 1.6 rules independent of visual presentation wherever practical. Do not introduce ECS/DOTS, Addressables, extra assemblies, service frameworks, or abstraction layers by default—adopt them only when a demonstrated project requirement justifies them.

The five areas are a responsibility map, not a rigid one-class-per-area rule or a mandatory frame-by-frame call chain. Existing code should be aligned incrementally, preserving working behavior and avoiding wholesale rewrites. The architecture must respect Unity lifecycle, serialization, scene/prefab ownership, physics/rendering boundaries, and performance characteristics without surrendering the original CS 1.6 gameplay behavior.
