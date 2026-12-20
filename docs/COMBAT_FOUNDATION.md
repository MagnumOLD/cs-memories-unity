# Combat Foundation — Stage 3

## Scope

Data-driven hitscan weapons, two weapon slots, single/automatic fire, ammunition and reloads, pickup/drop, movement-state spread, recoil, hit regions, health, armor, helmet, death/respawn, and optional surface impact prefabs.

This is an offline foundation. Full weapon roster, view/world models, animation, audio, HUD, grenades, and round rules remain outside this stage.

## Setup

1. Create a weapon asset using Assets > Create > Counter-Strike Memories > Weapon Definition.
2. Configure weapon identity, slot, fire mode, RPM, damage, range in GoldSrc units, spread, recoil, magazine, reserve, and reload time.
3. Add CSMWeaponController to the player root. Assign its camera, root transform, and starting primary/secondary definitions.
4. Add CSMHealthArmor to damageable player or bot roots. Set health, armor, helmet, and auto-respawn.
5. Add CSMHitbox to individual colliders when a distinct hit region or multiplier is needed.
6. Add CSMWeaponPickup to a pickup prefab with a collider and weapon definition. Its collider is configured as a trigger.
7. Add CSMBulletImpactSurface to a collider or its parent to spawn an optional impact prefab.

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
- Spread selects standing, moving, or airborne values; crouched stationary fire applies its configured multiplier.
- Recoil applies a camera pitch impulse and random horizontal yaw impulse.
- Hitscan resolves the nearest non-player collider within the configured range.
- Hitboxes identify body regions and scale damage. Head hits receive a 4x hitgroup multiplier; a helmet allows armor to absorb the headshot, while armor without a helmet does not protect the head.
- Armor uses the 0.5 health-damage / 0.5 armor-ratio calculation with a 0.5 armor bonus and cannot absorb beyond remaining armor.
- Death invokes an event and disables local movement/weapon control. Optional timed respawn restores the original spawn transform, health, armor, and controllers.
- Impact prefabs are optional.

## Reference policy

Weapon values remain data assets, not hidden constants. Framework parameters support CS 1.6 behavior, but final weapon-specific values and recoil/spread curves require extraction from the matching ReGameDLL weapon code and configuration. Do not treat generic asset defaults as calibrated CS 1.6 values.

References:
- https://github.com/rehlds/ReGameDLL_CS/tree/master/regamedll/dlls/wpn_shared
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_ak47.cpp
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_m4a1.cpp
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_deagle.cpp
- https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/wpn_shared/wpn_glock18.cpp

No proprietary game assets are included. Unity compilation, Play Mode, and live comparison are not claimed.
