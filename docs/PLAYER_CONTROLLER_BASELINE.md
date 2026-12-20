# Player Controller — GoldSrc Reference Baseline

## Scope and status

The initial arbitrary movement values have been replaced with a source-informed GoldSrc movement model. The implementation is intended to reproduce the standard CS 1.6 knife/pistol movement baseline before weapon-specific speed modifiers are added.

**Implemented in source; not yet verified in Unity Editor or against a running CS 1.6 reference.** Unity's CharacterController is being used as a practical first collision layer. Its stair, slope, collision and skin-width behavior is not identical to GoldSrc's custom player hull tracing and step-slide code, so matching the reference still requires in-engine testing and tuning.

## World scale

- One Unity world unit represents one metre.
- One GoldSrc unit is treated as one inch: 1 GU = 0.0254 m.
- Conversion: 39.3700787 GU = 1 m.
- Keep player dimensions, camera height, movement speeds and future map measurements in this same scale. Do not mix metres and GoldSrc units in gameplay code.

The inch convention is documented by the Half-Life world gravity comment and the published GoldSrc movement reference analysis. See the references below.

## Reference values used

| Parameter | GoldSrc value | Unity equivalent | Basis |
|---|---:|---:|---|
| Standard max movement speed | 250 GU/s | 6.35 m/s | CS 1.6 knife/pistol baseline; weapon-specific speeds will override later |
| Walk modifier (Shift) | 0.52 | 130 GU/s / 3.302 m/s | cl_movespeedkey default |
| Crouch movement input scale | 0.333 | 33.3% input | GoldSrc movement code |
| Ground acceleration | 10 | Engine movement default | GoldSrc movement model |
| Air acceleration | 10 | Engine movement default | GoldSrc air movement uses the acceleration value; directional wish speed is capped at 30 GU/s |
| Ground friction | 4 | Engine movement default | GoldSrc engine movement default |
| Stop speed | 100 GU/s | 2.54 m/s | GoldSrc engine movement default |
| Gravity | 800 GU/s² | 20.32 m/s² | Set by the Half-Life game DLL |
| Jump impulse | 270 GU/s | 6.858 m/s | GoldSrc PM_Jump |
| Standing hull height | 72 GU | 1.8288 m | GoldSrc player hull |
| Crouching hull height | 36 GU | 0.9144 m | GoldSrc duck hull |
| Standing eye height from feet | 64 GU | 1.6256 m | Hull centre + 28 GU view offset |
| Crouched eye height from feet | 30 GU | 0.762 m | Duck hull centre + 12 GU view offset |
| Maximum step height | 18 GU | 0.4572 m | Half-Life game DLL step size |
| Player hull half-width | 16 GU | 0.4064 m | GoldSrc player hull bounds |
| Duck transition | 0.4 s | 0.4 s | GoldSrc duck transition |

Engine cvars such as sv_maxspeed, sv_accelerate, sv_airaccelerate, sv_friction and sv_stopspeed are engine-provided rather than defined by the public SDK. The acceleration/friction values above are the standard engine defaults documented by the reference analysis; server configuration and weapon state can alter effective limits.

The 250 GU/s value is the normal CS 1.6 movement cap for a knife or pistol, not the engine-wide sv_maxspeed ceiling. The engine ceiling is commonly 320 GU/s; weapon-specific movement speeds are added with the weapon framework.

## Movement behavior implemented

- Ground acceleration and ground friction, using GoldSrc-style projection onto the requested direction.
- Air acceleration with the 30 GU/s directional wish-speed cap and the original uncapped wish-speed acceleration term.
- Jump impulse of 270 GU/s and held-jump lockout until the key is released. Holding jump after a jump does not repeatedly trigger a new jump; a jump first pressed while airborne can trigger on landing, matching GoldSrc button-state handling.
- Gravity of 800 GU/s².
- Standard running by default; Left Shift applies the 0.52 walk modifier.
- Left Ctrl crouch applies the 0.333 movement-input multiplier, changes the player hull and eye height over 0.4 seconds, and checks overhead clearance before standing.
- 72 GU standing hull, 36 GU crouched hull, 16 GU half-width, 64 GU standing eye height, 30 GU crouched eye height, and 18 GU step height.
- Wall collision response removes velocity into a wall plane. Unity still handles the actual capsule sweep, slopes and step traversal.

## Controls

- WASD — move.
- Left Shift — walk (0.52 speed modifier); normal movement is running.
- Space — jump.
- Left Ctrl — crouch.
- Mouse — look.
- Left mouse button — lock cursor.
- Escape — release cursor.

The Legacy Input Manager axes are explicitly included in ProjectSettings/InputManager.asset.

## Test scene

The Editor utility creates Assets/_Project/Scenes/MovementPrototype.unity if it is missing, using an additive scene so an already-open scene is not replaced. It creates:
- a long flat runway with 250 GU distance markers;
- a single 18 GU step and a six-step staircase with 18 GU risers;
- jump-height platforms at 24, 36 and 45.56 GU (the theoretical jump apex);
- a 40 GU-high crouch tunnel;
- a 128 GU-wide corridor;
- the player capsule and camera using the same reference dimensions.

Manual command: Counter-Strike Memories > Build Movement Prototype Scene.

## Verification still required

- Open with Unity Editor 6000.6.12f1 and confirm the project imports and all scripts compile.
- Confirm the generated scene and materials are created without errors.
- Test acceleration, stopping distance, air strafing, held-jump behavior, jump apex, crouch transition and overhead clearance.
- Test step height, stairs, slopes, wall sliding and frame-rate variation.
- Compare movement and mouse response against a clean CS 1.6 reference with known weapon, server and client settings.
- Build and run Windows x64.

No Unity Editor compilation, Play Mode test, Windows player build, or direct CS 1.6 comparison is claimed yet.

## References

- Valve/GoldSrc-derived movement implementation, PM_AirAccelerate, PM_Friction, PM_WalkMove, and PM_Jump: https://github.com/headcrab-junkyard/OGS/blob/master/goldsrc/pm_shared/pm_shared.c
- GoldSrc engine defaults, unit scale and distinctions between DLL constants and engine-provided movement cvars: https://bearlikelion.github.io/SUCC/explanation/engine-accuracy/
- CS 1.6 weapon movement speeds: https://cs-love.net/articles/4659-kak-bystro-begat-v-cs-16.html
- cl_movespeedkey default 0.52: https://txdv.github.io/cstrike-cvarlist/
