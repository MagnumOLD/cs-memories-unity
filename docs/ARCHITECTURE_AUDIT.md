# Architecture Audit — Initial Baseline

**Date:** 2026-12-20  
**Repository baseline:** `4798c261f4613ad0bd820b6ee15da5ff5fcbea3e`  
**Scope:** runtime C# gameplay components, map integration, Editor builders, existing static tests, and current CI status.  
**Unity runtime testing:** not performed; owner-controlled.

This audit records observed implementation boundaries and concrete issues. It is not a request to restructure the entire project. Findings are prioritized by correctness and practical impact.

## Executive summary

The project has recognizable functional areas for Player, Combat, Match, and Maps. The current structure is workable for continued offline development, but it does not yet fully enforce the logical boundaries in `docs/ARCHITECTURE.md`.

The most important immediate defect found was a mismatch between the GoldSrc collision movement path and combat movement-state detection: the player controller disables Unity's `CharacterController` when the BSP clipnode collision world is active, while the weapon controller was still reading that disabled component's velocity and grounded state. This caused combat spread/recoil state to be evaluated as if the player were stationary and grounded on that path.

That integration defect has been corrected by exposing read-only movement state from the existing player controller and consuming it in the weapon controller. No parallel movement-state system was introduced.

## Findings

### A-01 — Combat read stale/disabled CharacterController state

**Severity:** High  
**Status:** Fixed in this audit

Evidence:

- `Assets/_Project/Scripts/Player/CSMPlayerController.cs` disables `CharacterController` when `CSMGoldSrcBspCollisionWorld` initializes.
- The GoldSrc movement implementation continues updating its own `planarVelocity`, `verticalVelocity`, grounded state, and crouch state.
- `Assets/_Project/Scripts/Combat/CSMWeaponController.cs` previously read `CharacterController.velocity` and `CharacterController.isGrounded` directly to choose moving/airborne spread and recoil profiles.

Impact:

The CharacterController is not the authoritative movement state when the GoldSrc clipnode path is active. Weapon spread and recoil could therefore select the wrong movement profile on the production map.

Correction:

- Exposed read-only `VelocityGoldSrcUnitsPerSecond`, `IsGroundedForGameplay`, and `IsCrouchedForGameplay` properties on the existing player controller.
- Updated the weapon controller to use those values when the player controller exists.
- Preserved the CharacterController fallback for scenes that do not use the project player controller.
- Extended the existing collision integration test to guard this contract.

This is a narrow integration correction, not a new abstraction layer.

### A-02 — Combat and Match have compile-time cross-dependencies

**Severity:** High  
**Status:** Open; planned incremental correction

Evidence:

- `CSMWeaponController` references `CSMMatchPlayer` and `CSMTeam` for friendly-fire checks.
- `CSMHealthArmor` exposes a death event whose attacker parameter is `CSMMatchPlayer`.
- Match components reference Combat components such as `CSMHealthArmor`, `CSMWeaponController`, and `CSMWeaponDefinition`.

Impact:

Combat and Match currently depend on each other's concrete types. This weakens the intended dependency direction and makes isolated testing or replacing either side harder.

Recommended correction:

Introduce a small, neutral combatant/team-affiliation contract at the point where it becomes necessary to extend combat or add bots. Keep team assignment and match rules owned by Match; Combat should consume only the minimum team/combatant information required for damage validation. Death reporting should expose a neutral attacker identity or event payload that Match can interpret.

Do not move team rules into Combat and do not introduce a general-purpose entity framework.

### A-03 — Unity input is polled independently by multiple gameplay components

**Severity:** Medium  
**Status:** Open; defer until the input/rebinding work package

Evidence:

- `CSMPlayerController` reads movement, jump, crouch, walk, mouse, and cursor input.
- `CSMWeaponController` reads fire, reload, weapon selection, pickup, and drop input.
- `CSMMatchPlayer` reads the interaction key.

Impact:

Input mapping and command ownership are distributed. This will complicate configurable controls and alternative command sources for bots or a future host-authoritative session.

Recommended correction:

When input configuration becomes an active task, centralize device polling into one small player-input component that produces gameplay commands. Existing movement, weapon, and interaction systems should consume those commands. Keep this simple; do not introduce a large input framework or networking abstractions now.

### A-04 — MatchManager currently owns several distinct responsibilities

**Severity:** Medium  
**Status:** Open; monitor and split only where growth requires it

Evidence:

`CSMMatchManager` currently handles player registration, team balancing, match start/end, round timing, side switching, economy rewards, buy-zone validation, objective coordination, elimination checks, and score progression.

Impact:

This is the most centralized gameplay coordinator. As bots and more match modes are added, changes in one responsibility can increase regression risk in others.

Recommended correction:

Keep one authoritative owner for match/round progression. Extract only responsibilities that become independently complex, such as economy calculations or objective-mode rules, behind narrow APIs. Do not split the manager into many tiny services pre-emptively.

### A-05 — WeaponController is a broad player-facing gameplay component

**Severity:** Medium  
**Status:** Open; incremental separation when required

Evidence:

`CSMWeaponController` currently polls weapon input, owns the inventory and ammunition state, handles firing cadence and accuracy, performs hit queries, applies friendly-fire checks and damage, triggers impact effects, applies recoil, and updates movement speed.

Impact:

The component has multiple reasons to change and is tightly integrated with both movement and match state.

Recommended correction:

Preserve the current component while the weapon foundation is small. As weapon models, HUD, bots, and additional weapon behaviors are introduced, separate only the responsibilities that need independent ownership (for example, inventory state versus firing simulation). Keep one authoritative weapon state and avoid parallel inventories.

### A-06 — PlayerController has an intentional concrete map-collision dependency

**Severity:** Low / accepted for current scope  
**Status:** Accepted temporarily

Evidence:

`CSMPlayerController` binds to `CSMGoldSrcBspCollisionWorld` and uses its clipnode traces for movement when available.

Impact:

The player controller knows the current GoldSrc map-collision implementation. This is a concrete dependency, but the project currently has one authoritative map collision path and no second implementation that would justify an abstraction.

Decision:

Keep this direct integration for now. Reconsider a narrow collision contract only if a second real collision implementation or a concrete testing requirement appears. Do not add a speculative physics abstraction.

## Additional observations

- The Player, Combat, Match, and Maps folders provide useful coarse organization, but folder names alone do not guarantee dependency boundaries.
- `CSMMatchPlayer` currently acts as a player/match facade and coordinates movement, health, weapons, purchasing, and team state. Avoid adding more unrelated responsibilities to it.
- `CSMGoldSrcBspCollisionWorld` is a concrete map collision adapter. Keep its source-data parsing/validation and gameplay query responsibilities documented and tested; do not duplicate it with another BSP collision system.
- Presentation is not yet a full layer. Current gameplay components still poll input directly and expose state for later UI use. This is acceptable for the current prototype stage, not the desired final UI boundary.
- The project has no networking SDK, RPC, replication, or premature network manager. This correctly respects Offline First.

## Verification and CI

At the time of this audit, the latest Project Validation run for the architecture-document commit failed at `tools/test_dust2_walkable_surfaces.py`. The analyzer correctly expects `standing_hull_footprint_supported` because its output records full player-footprint support; the synthetic ramp fixtures in the test supplied only `standing_hull_center_supported`.

Correction in this audit:

- Updated the existing synthetic ramp fixtures to include the full-footprint support field.
- Marked the two connected fixtures as fully supported and the isolated fixture as unsupported, preserving the intended clustering test.
- Did not weaken or remove the analyzer's requirement.

The relevant existing tests were extended rather than replaced. GitHub Actions Project Validation run [#50647872341](https://github.com/MagnumOLD/cs-memories-unity/actions/runs/50647872341) completed successfully on commit `e4df96c727beb6610a0a6dd05528a460092e29a7`; all 25 validation steps passed, including the walkable-surface fixture and the expanded player/combat integration check. Unity Editor compilation, production scene generation, Play Mode, and live CS 1.6 comparison remain unverified and are not claimed.

## Recommended order

1. Preserve the A-01 movement-state contract and its regression test.
2. Resolve the Combat/Match concrete-type cycle with a minimal team/combatant contract when the next combat integration work requires it.
3. Centralize input polling when configurable controls or bot command input is implemented.
4. Keep MatchManager authoritative, extracting only demonstrably complex responsibilities.
5. Split weapon inventory/firing/presentation responsibilities only when the next features need independent ownership.

**Conclusion:** the architecture is usable and should evolve incrementally. The current code does not yet fully match every desired boundary, but there is no justification for a wholesale rewrite. The immediate combat/movement integration defect is corrected; the remaining findings are recorded as focused follow-up work.
