# Player Controller — GoldSrc Reference Baseline

## Scope and status

The initial arbitrary movement values have been replaced with a source-informed CS 1.6 movement model. The implementation uses the standard knife/pistol speed baseline and includes CS-specific jump stamina and the bunny-hop speed limiter.

**Source implementation includes two collision paths; neither has yet been verified in Unity Editor or against a running CS 1.6 reference.** The movement prototype retains Unity CharacterController as a fallback. When a source-hash-verified `CSMGoldSrcBspCollisionWorld` is present (the local Dust2 scene path), the controller disables that fallback and resolves movement through GoldSrc standing/crouched clipnode hulls. The Unity Editor and Play Mode have not been run, so compilation and runtime behavior remain unverified.

## World scale

- One Unity world unit represents one metre.
- One GoldSrc unit is treated as one inch: 1 GU = 0.0254 m.
- Conversion: 39.3700787 GU = 1 m.
- Keep player dimensions, camera height, movement speeds and future map measurements in this same scale. Do not mix metres and GoldSrc units in gameplay code.

## Transform origin and map spawn conversion

The Unity player transform is the bottom of the CharacterController capsule; the capsule center is 36 GU above that root while standing. GoldSrc's player origin is the hull center. ReGameDLL places a spawned player at the map spawn entity origin +1 GU, then applies the standing hull whose lower bound is -36 GU. Therefore, a Unity feet-root must be placed 35 GU below the measured GoldSrc spawn entity origin. The Dust2 gameplay-layout builder applies this offset while the reference JSON retains the unmodified source coordinates. The controller exposes its current collision center for gameplay checks that correspond to GoldSrc player-origin checks. Grounded crouching keeps the feet fixed and lowers the capsule center to 18 GU above the root.

Do not assign a GoldSrc spawn entity origin directly to the Unity feet-root; that would place the player approximately 35 GU too high.

The inch convention is documented by the Half-Life world gravity comment and the published GoldSrc movement reference analysis. See the references below.

## Reference values used

| Parameter | GoldSrc value | Unity equivalent | Basis |
|---|---:|---:|---|
| Standard max movement speed | 250 GU/s | 6.35 m/s | CS 1.6 knife/pistol baseline; weapon-specific speeds will override later |
| Mouse sensitivity default | 3.0 | 3.0 | GoldSrc sensitivity multiplier; configurable in the controller Inspector |
| Mouse yaw / pitch | 0.022 / 0.022 | degrees per mouse count × sensitivity | GoldSrc `m_yaw` / `m_pitch` defaults; runtime calibration against CS 1.6 remains required |
| Walk modifier (Shift) | 0.52 | 130 GU/s / 3.302 m/s | cl_movespeedkey default |
| Crouch movement input scale | 0.333 | 33.3% input | GoldSrc movement code |
| Ground acceleration | 10 | Engine movement default | GoldSrc movement model |
| Air acceleration | 10 | Engine movement default | `sv_airaccelerate`; directional wish speed is capped at 30 GU/s |
| Ground friction | 4 | Engine movement default | GoldSrc engine movement default |
| Stop speed | 100 GU/s | 2.54 m/s | GoldSrc engine movement default |
| Gravity | 800 GU/s² | 20.32 m/s² | Set by the Half-Life game DLL |
| First jump impulse | 268.3282 GU/s | 6.8175 m/s | sqrt(2 × 800 × 45); 45 GU theoretical apex |
| Standing hull height | 72 GU | 1.8288 m | GoldSrc player hull |
| Crouching hull height | 36 GU | 0.9144 m | GoldSrc duck hull |
| Standing eye height from feet | 53 GU | 1.3462 m | CS-specific ReGameDLL `PM_VEC_HULL_MIN = -36` plus `PM_VEC_VIEW = 17` |
| Crouched eye height from feet | 30 GU | 0.762 m | Duck hull centre + 12 GU view offset |
| Maximum step height | 18 GU | 0.4572 m | Half-Life game DLL step size |
| Walkable ground threshold | normal Z ≥ 0.7 | slope ≤ 45.573° | GoldSrc `PM_GroundTrace` / `PM_FlyMove` floor-plane threshold |
| Player hull half-width | 16 GU | 0.4064 m | GoldSrc player hull bounds |
| Duck transition | 0.4 s | 0.4 s | GoldSrc duck transition |
| Jump stamina timer after jump | 1315.789429 ms | 1.3158 s | CS 1.6 fuser2 |
| Bunny-hop speed threshold | 1.2 × current maxspeed | 300 GU/s with knife/pistol | CS 1.6 PM_PreventMegaBunnyJumping |
| Bunny-hop speed after threshold | 80% of threshold | 240 GU/s with knife/pistol | CS 1.6 PM_PreventMegaBunnyJumping |

Engine cvars such as sv_maxspeed, sv_accelerate, sv_airaccelerate, sv_friction and sv_stopspeed are engine-provided rather than defined by the public SDK. The acceleration/friction values above are the standard engine defaults documented by the reference analysis; server configuration and weapon state can alter effective limits.

The 250 GU/s value is the normal CS 1.6 movement cap for a knife or pistol, not the engine-wide sv_maxspeed ceiling. Weapon-specific movement speeds will be supplied by the weapon framework.

## Movement behavior implemented

- Ground acceleration and ground friction, using GoldSrc-style projection onto the requested direction; friction doubles when the 16 GU forward ground probe finds no floor within 34 GU below.
- Air acceleration with the 30 GU/s directional wish-speed cap and the original uncapped wish-speed acceleration term.
- Jump input is edge-triggered: holding Space does not auto-bunnyhop, and pressing it while airborne does not queue a jump for landing.
- First jump impulse is 268.3282 GU/s, producing a theoretical 45 GU (1.143 m) apex at 800 GU/s² gravity.
- CS 1.6 jump stamina (fuser2): resets to 1315.789429 ms on a successful jump and decays by simulated command time. While grounded, `PM_WalkMove` multiplies horizontal velocity by `(100 - fuser2 * 0.001 * 19) * 0.01` before ground acceleration; `PM_Jump` applies the same factor to the next vertical jump impulse. `PM_AirMove` does not apply this grounded horizontal penalty. The controller applies the ground penalty after friction and before acceleration, using the same 10 ms-or-smaller simulation substeps.
- CS 1.6 bunny-hop limiter: before assigning the new jump impulse, the complete 3D velocity is checked with the half-frame gravity correction's small downward component; if it exceeds 1.2 × current maxspeed, all components are scaled to 80% of that threshold. The jump impulse and fuser2 vertical multiplier are applied afterwards.
- Standard running by default; Left Shift applies the 0.52 walk modifier.
- Left Ctrl crouch applies the 0.333 movement-input multiplier while held or while the crouch hull remains active. GoldSrc's 0.4-second duck transition smoothsteps the absolute eye height from 53 GU to 30 GU while retaining the standing collision hull. In GoldSrc coordinates this is the standing hull centre plus the interpolated view offset; at completion, the crouched hull is selected and the grounded player origin shifts down 18 GU, keeping the eye position continuous at 30 GU from the feet. Entering duck while airborne switches the hull immediately and preserves the hull origin/center. Releasing during an unfinished transition cancels it immediately; a fully crouched player returns to standing immediately when the standing hull is clear.
- 72 GU standing hull, 36 GU crouched hull, 16 GU half-width, 53 GU standing eye height, 30 GU crouched eye height, and 18 GU step height.
- Movement is integrated across the full Unity frame delta in substeps no larger than 10 ms (100 Hz ceiling), avoiding the previous 100 ms frame-time truncation and reducing acceleration/gravity variation between render frame rates. Each substep reduces stamina by its own elapsed milliseconds.
- Gravity uses a split half-frame integration around movement, matching GoldSrc’s gravity correction order more closely than applying the full frame acceleration before displacement.
- **GoldSrc BSP collision path:** when a verified collision world is present, player-center sweeps use original BSP clipnode hull 1 (standing) or hull 3 (crouched). Movement uses up to four slide bumps and five clipping planes, tries the original 18 GU step-up/slide/down route when grounded movement is blocked, and categorizes ground with the GoldSrc 2 GU downward hull trace and 0.7 walkable-plane threshold. The player CharacterController is disabled on this path to prevent duplicate Unity collision resolution. The controller searches once on initialization and rebinds when a scene loads; it does not scan the scene hierarchy every frame. This is a source-informed C# implementation based on ReGameDLL's `PM_FlyMove`, `PM_WalkMove`, and `PM_CategorizePosition`; it is not yet a runtime-verified bit-for-bit port.
- The CharacterController path remains available as a fallback for scenes without the local GoldSrc collision component.
- The standing eye height uses the CS-specific `PM_VEC_VIEW = 17` offset with the 36 GU standing hull half-height, giving 53 GU from the feet. This deliberately differs from the generic Half-Life SDK `VEC_VIEW = 28` value; Counter-Strike-specific movement code is the reference.
- The CharacterController slope limit is derived from GoldSrc’s ground-plane normal threshold (`normal.z >= 0.7`), approximately 45.573°, rather than using an arbitrary 45° limit. The prototype includes a 46° steep-slope rejection test.
- A small downward velocity is applied only by the CharacterController fallback as a Unity grounding aid; the GoldSrc clipnode path instead uses the original 2 GU ground categorization trace.
- When the GoldSrc collision world is active, ladder volumes are detected by overlap queries because the fallback CharacterController is disabled. BSP `CONTENTS_LADDER` extraction and automatic Dust2 ladder-volume generation are still outstanding.
- Edge friction still uses the scene's Unity world MeshCollider raycast; the core player movement collision itself uses GoldSrc clipnodes. A dedicated point-hull trace for the edge-friction probe is not yet exported.

## Ladder behavior

- Ladder contact is represented by a `CSMLadderVolume` trigger volume. This is the Unity-side equivalent of GoldSrc detecting a brush entity with `CONTENTS_LADDER`; it is not an automatic conversion of BSP ladder contents.
- While inside the volume, movement is projected relative to the ladder face. Climb speed is capped at 200 GU/s and by the current player max speed; crouching applies the GoldSrc 0.333 movement multiplier.
- The ladder volume's forward axis is the outward ladder-plane normal. The test scene points it toward the approach side, matching GoldSrc's `trace.plane.normal`.
- The approved de_dust2 BSP has no inline brush entity with `skin=CONTENTS_LADDER (-16)` and no BSP leaf with `contents=-16`; there is no Dust2 ladder brush to auto-convert. The generic `CSMLadderVolume` path remains for future maps and manually authored ladder references.
- `IN_JUMP` is handled as a held button while on a ladder, and ladder movement is resolved before normal walking/jump physics, matching `PM_LadderMove` ordering.
- While grounded and moving away from the ladder, the controller adds the 200 GU/s outward impulse used by GoldSrc's `onFloor && normal > 0` branch.
- Jumping from a ladder launches the player away from the ladder face at 270 GU/s, following `PM_LadderMove`'s jump-off impulse.
- The movement prototype scene builder includes a ladder volume and visible test geometry. Runtime behavior and contact edge cases still require Unity Play Mode verification.

## Controls

- WASD — move.
- Left Shift — walk (0.52 speed modifier); normal movement is running.
- Space — jump.
- Left Ctrl — crouch.
- Mouse — look. Default mapping uses GoldSrc `sensitivity 3`, `m_yaw 0.022`, and `m_pitch 0.022`; sensitivity and yaw/pitch multipliers are independently configurable on the controller. Unity mouse-axis sensitivity is 1 to prevent a hidden second multiplier.
- Left mouse button — lock cursor.
- Escape — release cursor.

The Legacy Input Manager axes are explicitly included in ProjectSettings/InputManager.asset.

## Test scene

The Editor utility creates Assets/_Project/Scenes/MovementPrototype.unity if it is missing, using an additive scene so an already-open scene is not replaced. It creates:
- a long flat runway with 250 GU distance markers;
- an edge-friction platform crossing the ground boundary;
- a single 18 GU step and a six-step staircase with 18 GU risers;
- 30-degree, 45-degree, and 46-degree slope tests;
- a 74-degree vertical camera FOV, corresponding approximately to a 90-degree horizontal FOV at 4:3;
- jump-height platforms at 24, 36 and 45 GU;
- a 40 GU-high crouch tunnel;
- a 128 GU-wide corridor;
- the player capsule and camera using the same reference dimensions.

Manual command: Counter-Strike Memories > Build Movement Prototype Scene.

## Verification still required

- Open with Unity Editor 6000.6.12f1 and confirm the project imports and all scripts compile.
- Confirm the generated scene and materials are created without errors.
- Test acceleration, stopping distance, air strafing, edge friction, pre-impulse full-vector bunny-hop limiter, grounded fuser2 horizontal penalty and vertical jump-impulse scaling, jump apex, smoothstep crouch transition, immediate uncrouch and overhead clearance.
- Test step height, stairs, 30/45/46-degree slopes, wall sliding and frame-rate variation on the CharacterController fallback.
- Test GoldSrc clipnode wall sliding, multi-plane corners, standing/crouched clearance, 18 GU step traversal, 2 GU grounding, slopes and breakable collision toggling in the imported Dust2 scene.
- Confirm camera FOV, CS-specific standing/crouched eye heights, and mouse sensitivity against the reference client at the target display aspect ratio. The code now exposes the GoldSrc sensitivity, yaw, and pitch multipliers explicitly, but the effective hardware-to-game response is not yet calibrated in Play Mode.
- Compare movement and mouse response against a clean CS 1.6 reference with known weapon, server and client settings.
- Build and run Windows x64.

No Unity Editor compilation, Play Mode test, Windows player build, or direct CS 1.6 comparison is claimed yet.

## References

- CS 1.6-specific movement and stamina analysis using ReGameDLL: https://kz-rush.com/ru/page/bhop-physics
- CS 1.6 fuser2 stamina behavior: https://www.jwchong.com/blog/posts/counter-strike-stamina/
- CS-specific GoldSrc hull and view offsets (`PM_VEC_VIEW`, `PM_VEC_DUCK_VIEW`, and hull mins): https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/pm_shared/pm_shared.h
- ReGameDLL CS 1.6 movement implementation, including PM_FlyMove, PM_WalkMove, PM_CategorizePosition, PM_Duck and PM_UnDuck: https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/pm_shared/pm_shared.cpp
- GoldSrc movement implementation, PM_AirAccelerate, PM_Friction, PM_WalkMove and PM_Jump: https://github.com/headcrab-junkyard/OGS/blob/master/goldsrc/pm_shared/pm_shared.c
- GoldSrc engine defaults, unit scale and distinctions between DLL constants and engine-provided movement cvars: https://bearlikelion.github.io/SUCC/explanation/engine-accuracy/
- CS 1.6 weapon movement speeds: https://cs-love.net/articles/4659-kak-bystro-begat-v-cs-16.html
- cl_movespeedkey default 0.52: https://txdv.github.io/cstrike-cvarlist/
