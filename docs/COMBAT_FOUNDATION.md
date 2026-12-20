# Combat Foundation — Stage 3

## Scope

Data-driven hitscan weapons, two weapon slots, single/automatic fire, ammunition and reloads, pickup/drop, source-shaped movement-state spread and accuracy recovery, KickBack-style recoil profiles, hit regions, health, armor, helmet, death/respawn, and optional surface impact prefabs.

This is an offline foundation. The initial optional first-person presentation adapter is documented below; the complete weapon roster, converted models/rigs, verified animation clips, world models, HUD, grenades, and round rules remain separate work.

## Setup

1. Create a weapon asset using Assets > Create > Counter-Strike Memories > Weapon Definition.
2. Configure weapon identity, slot, fire mode, RPM, damage, range in GoldSrc units, spread, recoil, magazine, reserve, and reload time.
3. Add CSMWeaponController to the player root. Assign its camera, root transform, and starting primary/secondary definitions.
4. Optionally add CSMWeaponViewModel to the player root. Assign the same player camera used by CSMWeaponController and an AudioSource for presentation audio. Configure each weapon definition's first-person prefab, local position/rotation/scale, and optional fire/reload/draw clips. The prefab should contain an Animator whose controller uses the configurable Draw, Fire, Reload, ReloadFinished, and ReloadCancelled trigger names (or change those names on CSMWeaponViewModel). Leave the prefab unset until its source model has been correctly identified and converted.
5. Add CSMHealthArmor to damageable player or bot roots. Set health, armor, helmet, and auto-respawn.
6. Add CSMHitbox to individual colliders when a distinct hit region or multiplier is needed.
7. Add CSMWeaponPickup to a pickup prefab with a collider and weapon definition. Its collider is configured as a trigger.
8. Add CSMBulletImpactSurface to a collider or its parent to spawn an optional impact prefab.

## Controls

- Mouse 1: fire (hold for automatic; press for semi-automatic).
- R: reload.
- 1 / 2: select primary / secondary.
- E: pick up the weapon targeted by the camera.
- G: drop active weapon (requires a pickup prefab).

## Behavior

- Shot interval is 60 divided by RPM. Each shot consumes one magazine round.
- Reload transfers only the ammunition needed to fill the magazine.
- Weapon state is retained while switching slots. Replacing a slot drops the old weapon if a pickup prefab is configured.
- Spread uses GoldSrc FireBullets3 spread coefficients directly (not degree conversions), with distinct standing, moving, airborne, and crouched profiles. Weapon accuracy can be fixed, increase with consecutive shots, or recover from time between shots.
- Weapon range modifiers reduce damage progressively using the CS-style 500 GU falloff interval. Weapon-specific maximum movement speed is applied when switching primary/secondary slots.
- Recoil uses the ReGameDLL KickBack model: base kick, per-shot increase, vertical/horizontal limits, and randomized left/right direction changes. The view kick recovers over time.
- Hitscan resolves the nearest non-player collider within the configured range.
- Hitboxes identify body regions and scale damage. Head hits receive a 4x hitgroup multiplier; a helmet allows armor to absorb the headshot, while armor without a helmet does not protect the head.
- Armor uses the 0.5 health-damage / 0.5 armor-ratio calculation with a 0.5 armor bonus and cannot absorb beyond remaining armor.
- Death invokes an event and disables local movement/weapon control. Optional timed respawn restores the original spawn transform, health, armor, and controllers.
- Impact prefabs are optional.

## Initial source-derived weapon presets

The Editor menu Counter-Strike Memories > Create CS 1.6 Weapon Reference Presets creates four editable ScriptableObject definitions in Assets/_Project/Data/Weapons. Existing assets are not overwritten.

| Weapon | Damage | RPM derived from source fire cycle | Reload | Range modifier | Max speed |
|---|---:|---:|---:|---:|---:|
| AK-47 | 36 | 628.27 | 2.45 s | 0.98 | 221 GU/s |
| M4A1 (unsilenced) | 32 | 685.71 | 3.05 s | 0.97 | 230 GU/s |
| Desert Eagle | 54 | 266.67 | 2.20 s | 0.81 | 250 GU/s |
| Glock 18 (semi-auto) | 25 | 400 | 2.20 s | 0.75 | 250 GU/s |

The presets also encode the source spread branches, accuracy progression/recovery, movement speed, range modifier, and separate standing/moving/airborne/crouched KickBack profiles for these weapons. The AK-47 uses the 0.0955 s attack interval and M4A1 0.0875 s. Deagle's 0.3 s source parameter is reduced by 0.075 s inside DEAGLEFire, producing a 0.225 s interval; Glock's 0.2 s source parameter is reduced by 0.05 s inside GLOCK18Fire, producing a 0.15 s semi-auto interval. Rifle accuracy growth and pistol timed accuracy recovery are represented separately. These values are extracted from ReGameDLL source; they are not yet runtime-calibrated against the user's original CS 1.6 configuration.

## Reference policy

Weapon values remain editable data assets, not hidden constants. The four initial presets contain values and firing branches extracted from the cited ReGameDLL source. They are source-informed baselines, not runtime-calibrated replicas; other weapons, server/client configuration effects, and differences from the original client still require separate research and later owner-requested gameplay comparison.

References:
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/weapons.h
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/weapons.cpp (KickBack implementation)
- https://github.com/rehlds/ReGameDLL_CS/tree/master/regamedll/dlls/wpn_shared
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_ak47.cpp
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_m4a1.cpp
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_deagle.cpp
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_glock18.cpp

No proprietary game assets are included. Unity compilation, Play Mode, and live comparison are not claimed.


## First-person weapon presentation

`CSMWeaponViewModel` is a presentation-only component. It subscribes to notifications from `CSMWeaponController` and creates the selected definition's optional prefab as a child of the player camera. It reacts to weapon changes, successful shots, reload starts, and reload completion/cancellation. The controller remains authoritative for weapon identity, ammunition, fire cadence, reload completion/cancellation, hit resolution, and recoil.

Presentation fields are optional, so existing weapon definitions and combat-only setups continue to work without view-model assets. The view-model component does not parse GoldSrc MDL files at runtime. Imported prefabs and animation clips must be produced by the asset pipeline after the source model identity has been verified. No friend-supplied proprietary model or audio files are stored in this repository.

The notification API is intended for additional presentation listeners (HUD, animation, and audio); listeners must not write back or duplicate weapon state.
