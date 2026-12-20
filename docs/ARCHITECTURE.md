# Counter-Strike: Memories — Architecture

**Version:** 1.0  
**Status:** Initial architecture baseline  
**Engine:** Unity 6.7 LTS  
**Target platform:** Windows x64  
**Development model:** Offline First, Multiplayer Later

## 1. Purpose

This document defines the project's logical architecture, subsystem responsibilities, dependency boundaries, and rules for future development.

Counter-Strike: Memories aims to modernize the technical implementation of Counter-Strike 1.6 while preserving its gameplay feel, mechanics, proportions, maps, weapons, visual identity, and atmosphere.

The architecture must support:

- Independent development of gameplay systems.
- Clear ownership of game state and rules.
- Minimal duplication and unnecessary coupling.
- Reusable content and data-driven configuration.
- Incremental modernization without rewriting working systems.
- A future multiplayer transition without prematurely introducing networking infrastructure.

**Core principle:** architecture exists to make the game easier and more reliable to build. It must not become an end in itself.

## 2. Logical architecture

The project is organized into five responsibility areas. These are logical boundaries, not a requirement to create five separate Unity projects, assemblies, or layers of indirection.

### 2.1. Gameplay Core

Gameplay Core owns fundamental gameplay behavior and calculations.

Responsibilities:

- Player movement and physics.
- Gameplay collision and movement traces.
- Input interpretation at the gameplay boundary.
- Weapon simulation.
- Shooting and hit registration.
- Damage and armor calculations.
- Ballistics and penetration.
- Core player and weapon state.

The core determines what happens in the game, not how it is presented. For example, hit resolution is separate from impact effects, and health changes are separate from damage animations.

Where practical, critical gameplay rules should not depend directly on UI, animation, or presentation-only Unity components.

### 2.2. Game Systems

Game Systems own match rules and interactions between gameplay entities.

Responsibilities:

- Match and round management.
- Teams and player match state.
- Economy and purchasing.
- Weapon inventory.
- Bomb planting and defusal.
- Hostage rescue.
- Win conditions and score tracking.
- Bot behavior when introduced.

Each system has a defined responsibility. Match management owns match progression; economy owns money and rewards; purchasing validates purchases and requests inventory changes; objective systems own objective-specific rules.

Gameplay rules must not depend on the layout or implementation of UI elements.

### 2.3. World & Content

World & Content owns maps, game objects, and authored resources.

Responsibilities:

- Map geometry.
- Collision geometry.
- Map entities and gameplay volumes.
- Materials and textures.
- Lighting and environment.
- Player and weapon models.
- Animations and rigs.
- Audio assets.
- Navigation data.

A map is composed of cooperating parts: world geometry, collision, gameplay entities, materials, lighting, environment, and navigation. These parts must share consistent coordinates, scale, and object identity.

Map geometry should not own match rules. Gameplay systems should not depend on arbitrary Unity hierarchy names.

### 2.4. Presentation

Presentation displays game state to the player.

Responsibilities:

- HUD and menus.
- Buy menu and scoreboard.
- Camera presentation.
- Player and weapon animation presentation.
- Visual effects.
- Audio presentation.
- Other interface feedback.

Presentation reads game state and reacts to gameplay events. It does not independently calculate damage, change round rules, determine winners, or own authoritative player data.

Changing a weapon model must not change its damage or recoil. Changing the HUD must not change match state.

### 2.5. Infrastructure

Infrastructure provides technical services used by the rest of the project.

Responsibilities:

- Configuration and settings.
- Resource and asset loading.
- Save data where required.
- Local session lifecycle.
- Logging and diagnostics.
- Future networking integration.

Infrastructure must not become a central game manager or contain gameplay rules.

Networking infrastructure is deferred until the approved multiplayer stage.

## 3. Dependency direction

Dependencies should point toward gameplay rules and core behavior, not from the core toward presentation.

Conceptually:

```text
             Presentation
                  |
                  v
              Game Systems
                  |
                  v
              Gameplay Core

World & Content ---> Gameplay Systems
Infrastructure ----> Required Systems
```

This is a logical guide, not a mandatory call sequence for every frame.

Required boundaries:

- Gameplay Core does not depend on Presentation.
- Game rules do not depend on UI.
- UI does not contain duplicate game rules.
- Gameplay systems do not directly own visual effects.
- Maps expose geometry, collision, and gameplay data through clear contracts.
- Infrastructure does not own match progression.
- Unity components act as engine adapters where useful; avoid introducing adapters or interfaces without a concrete need.



## 3. Unity 6.7 implementation mapping

The five responsibility areas above are the approved logical architecture. Their implementation must account for Unity's engine model without turning the architecture into five separate projects or forcing every class into a separate assembly.

| Responsibility area | Appropriate Unity implementation | Authority and boundary |
|---|---|---|
| Gameplay Core | Focused C# gameplay logic, with MonoBehaviours used where scene lifecycle or engine queries are required; existing movement/collision/weapon systems remain the starting point | Owns authoritative movement, weapon simulation, hit resolution, damage, and core gameplay state. Must not depend on HUD or visual effects. |
| Game Systems | Focused match/objective/economy components and data definitions; scene-bound MonoBehaviours may coordinate lifecycle | Owns match, round, team, economy, purchase, and objective rules. Must not depend on UI hierarchy or presentation implementation. |
| World & Content | Unity scenes, prefabs, meshes, colliders, materials, textures, lights, environment assets, animation rigs, audio assets, and map data | Owns authored world/content and its import/assembly. Map objects expose stable data/contracts; they do not own global match rules. |
| Presentation | Canvas/UI, camera, Animator, VFX, audio playback, and presentation controllers | Reads authoritative state and reacts to events. No duplicate game-rule calculations or authoritative player/match state. |
| Infrastructure | Settings/configuration, loading, persistence, diagnostics, local session services, and later networking adapter | Provides technical services. Does not become a god object or own gameplay rules. Networking stays deferred. |

### 3.1. Unity-specific implementation principles

- **MonoBehaviour:** use for Unity lifecycle, scene references, and engine-facing adapters. Keep substantial gameplay calculations in focused methods/classes rather than accumulating unrelated responsibilities in Update or a central component.
- **ScriptableObject and JSON:** use existing data mechanisms for definitions and configuration that vary by weapon, map, or mode. Runtime mutable state must have one clear owner; do not treat shared definition assets as per-player runtime state.
- **Scenes and prefabs:** use them to compose world objects and presentation. Important runtime state and game rules must not exist only as incidental hierarchy structure or inspector wiring.
- **Unity physics and GoldSrc behavior:** use the collision/physics implementation that matches the required CS 1.6 behavior. Do not replace source-informed GoldSrc movement/collision with generic Unity physics merely for convenience. Unity physics may serve appropriate world interactions and presentation where it does not conflict with authoritative gameplay traces.
- **Rendering, animation, and audio:** keep URP/rendering, materials, animation playback, effects, and audio presentation outside authoritative combat/match calculations.
- **Lifecycle and references:** respect Awake/OnEnable/Start and teardown ordering, serialized references, scene loading, and object lifetime. Avoid repeated scene-wide searches in frame loops and guard against stale or missing references at real lifecycle boundaries.
- **Performance:** avoid per-frame allocations, redundant physics queries, repeated resource lookups, and unnecessary component discovery in hot paths. Profile before introducing optimization frameworks.
- **Scope discipline:** do not adopt ECS/DOTS, Addressables, dependency-injection frameworks, extra assemblies, or generalized service layers unless a concrete requirement and measurable benefit justify them.
- **Future multiplayer:** keep clear ownership and callable gameplay operations, but do not add networking SDKs, RPCs, replication, or speculative abstractions before the final multiplayer stage.

The five areas define responsibility and dependency direction; they do not prescribe a rigid call sequence or require a wholesale code reorganization. Align existing implementation incrementally, based on demonstrated coupling or correctness issues.

## 4. Shared gameplay contracts and state ownership

Systems must exchange clearly defined data and operations. Each important value must have one authoritative owner.

### 4.1. Player

Player state must remain consistent across:

- Movement and physics.
- Health and armor.
- Team and match state.
- Weapon inventory.
- Active weapon.
- Alive/dead state.

Avoid separate, contradictory copies of the same player state in different components. Presentation may cache display data, but it must not become an authority.

### 4.2. Weapon

Weapon definitions and runtime state must be clearly distinguished.

Weapon definition data includes:

- Damage and range.
- Fire mode and rate of fire.
- Spread and recoil parameters.
- Magazine and reserve capacity.
- Reload duration.
- Movement speed modifiers.
- Weapon-specific firing behavior.

Weapon parameters belong in data assets or an existing suitable configuration mechanism, not scattered duplicated constants.

Weapon models, animations, and sounds consume weapon identity and state; they do not define gameplay characteristics.

### 4.3. Match and round

Match and round state must have a single authoritative owner.

Other systems and Presentation obtain the information they need through defined APIs and events.

Examples of useful events:

- Round Started.
- Freeze Time Ended.
- Player Died.
- Bomb Planted.
- Bomb Defused.
- Round Ended.
- Match Ended.

Events notify interested systems; they do not replace the authoritative logic that decides whether an event is valid or what the resulting game state should be.

### 4.4. Map

A map provides or references:

- World geometry.
- Collision.
- Player spawn points.
- Buy zones.
- Objectives and objective volumes.
- Special map entities.
- Navigation data.
- Material and lighting data.

Gameplay systems should use consistent map contracts and data rather than hard-coded scene object names.

## 5. Implementation principles

### 5.1. Single source of truth

Every important parameter and state value has a defined owner. Do not independently store and calculate the same value in multiple systems.

For example, player money must not be separately authoritative in the HUD, Buy System, and Match Manager.

### 5.2. Data-driven configuration

Values that vary by weapon, map, game mode, or entity should be stored as data where appropriate.

Reuse existing ScriptableObject and JSON mechanisms when they fit. Do not create a separate configuration framework for every subsystem.

### 5.3. Logic and presentation separation

Visual changes should not require gameplay rewrites. Replacing a model, animation, HUD element, or sound must not silently change gameplay rules.

### 5.4. Minimize coupling

Components should know only what they need to perform their responsibility.

Avoid:

- One oversized GameManager.
- Circular dependencies.
- Direct control of unrelated subsystems.
- Scene-wide object searches every frame.
- Multiple authoritative copies of the same data.
- Duplicate components or tools with overlapping responsibilities.

### 5.5. Reuse existing systems

Before creating a new system, script, analyzer, generator, or validator, inspect the repository for existing functionality with the same responsibility.

If an existing implementation can reasonably support the requirement, extend and test it rather than creating a parallel implementation.

## 6. Map architecture

A map is a coordinated collection of content and gameplay data.

| Element | Responsibility |
|---|---|
| World Geometry | Visible map geometry |
| Collision World | Physical obstacles and movement traces |
| Map Entities | Interactive and special map objects |
| Gameplay Layout | Spawns, buy zones, objectives |
| Materials | Surface appearance and texture identity |
| Lighting | Lightmaps, direct light, and shadows |
| Environment | Sky and surrounding presentation |
| Navigation | Data used by bot movement |

Original CS 1.6 dimensions and spatial relationships are mandatory references. Verified measurements must be distinguished from provisional estimates.

For de_dust2, directional sunlight remains static and preserves the original shadow direction. The project owner's sky and cloud concept is intentionally left undefined until supplied by the owner.

Source map data, converted resources, and final Unity objects should retain traceable provenance. Proprietary source files and extracted reference assets must remain outside the public repository unless redistribution rights are explicitly established.

## 7. Weapon and combat architecture

The combat pipeline separates:

1. Player input.
2. Weapon state and firing rules.
3. Shot calculation.
4. Trajectory and hit resolution.
5. Ballistics and penetration.
6. Damage and armor calculation.
7. Visual and audio feedback.

Hitscan and ballistics belong to gameplay logic, not presentation.

Penetration must account for the original CS 1.6 behavior, including surface material, obstacle thickness, weapon characteristics, distance, and damage loss.

The penetration implementation is a later task. Map and material pipelines should preserve the source information needed to implement it without reconstructing surface identity from scratch.

## 8. Future multiplayer

The project follows **Offline First**.

Before the offline foundation is complete, do not add:

- Networking SDKs.
- RPC systems.
- State replication.
- Network managers.
- Speculative synchronization frameworks.

At the same time, avoid decisions that unnecessarily prevent the core gameplay rules from being hosted authoritatively later.

The intended future model is a player-hosted Listen Server for up to 10 players: one host and nine other players.

The future server-authoritative boundary is expected to cover:

- Match and round state.
- Player gameplay actions and movement validation.
- Weapon firing and hit validation.
- Health and damage.
- Economy and purchases.
- Objectives and win conditions.

Gameplay operations should have understandable inputs, outputs, and ownership boundaries. This does not justify adding networking abstractions before they are needed.

Choose the networking technology only after the offline foundation and a practical proof of concept.

## 9. Current implementation status

The following is a high-level snapshot of implementation at the time this document was created. It is not a claim that every system is complete or runtime-verified.

| Area | Current status |
|---|---|
| Player Controller | Source implementation of the initial movement system exists |
| GoldSrc Collision | BSP clipnode collision integration exists |
| Combat | Initial weapon, firing, and damage systems exist |
| Match Rules | Initial offline match foundation exists |
| Economy | Initial economy and purchasing logic exists |
| Objectives | Initial C4 and Hostage Rescue mechanics exist |
| BSP Tooling | BSP analyzer and exporter exist |
| Dust2 Layout | Source-measured gameplay layout data has been prepared |
| Dust2 Collision | Source collision hull data and runtime integration have been prepared |
| Dust2 Lighting | Lightmap export and Unity-side integration pipeline is in development |
| Production Scene | Guarded Unity Editor builder has been prepared |
| Presentation | Full player-facing game interface remains future work |
| Bots | Future work |
| Multiplayer | Deferred to the final major stage |

Source implementation, automated static validation, Unity compilation, scene generation, and gameplay runtime testing are separate verification levels.

A system must not be described as runtime-verified unless it has actually been tested in the runtime environment.

## 10. Architecture audit

Architecture decisions must be checked against the actual code, not inferred from folder names or class labels.

The audit should examine:

- Circular dependencies.
- Duplicate or conflicting state ownership.
- Multiple sources of truth for the same parameter.
- Gameplay Core dependencies on UI or presentation.
- Game rules embedded in visual components.
- Overloaded central managers.
- Duplicate components with overlapping responsibilities.
- Consistency of player, weapon, match, and map contracts.
- Hard-coded dependencies on specific scene hierarchies.
- Technical decisions that would unnecessarily obstruct the future Listen Server.

Fix demonstrated problems incrementally while preserving working systems.

Do not rewrite the project merely to make its folder structure match this document. A full architectural rewrite requires concrete evidence that incremental changes cannot solve the problem.

## 11. Rules for architectural changes

A significant architectural change must:

1. Have a concrete technical reason.
2. Be based on inspection of the current implementation.
3. Reuse existing systems where practical.
4. Preserve approved gameplay and artistic decisions.
5. Have a clear and limited scope.
6. Include relevant automated checks.
7. Be reported accurately, distinguishing implementation from verification.

Add abstractions, dependencies, and tools only when they solve an actual problem.

## 12. Guiding principle

Counter-Strike: Memories must remain straightforward to develop while being structurally sound.

Gameplay Core owns fundamental behavior. Game Systems own game rules. World & Content owns the game world and assets. Presentation owns player-facing feedback. Infrastructure provides technical services.

These areas must cooperate through clear boundaries, avoid duplicated responsibilities, and depend on one another only when necessary.

**The architecture must allow the game to evolve without repeatedly rewriting completed systems or losing the original identity of Counter-Strike 1.6.**
