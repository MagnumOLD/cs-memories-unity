# Player Controller — Initial Prototype Baseline

## Scope
An initial playable controller scaffold. This is not yet a verified reproduction of GoldSrc movement.

## Implemented in source
- First-person yaw/pitch, cursor lock and Escape release.
- CharacterController collision.
- Ground acceleration and friction; separate air acceleration.
- Walking, sprint modifier, jump, gravity and crouch.
- Legacy Input Manager axes: Horizontal, Vertical, Mouse X, Mouse Y.

## Provisional tuning values
| Parameter | Value | Status |
|---|---:|---|
| Walk speed | 2.50 Unity units/s | Provisional |
| Run speed | 3.20 Unity units/s | Provisional |
| Capsule height | 1.80 units | Provisional |
| Capsule radius | 0.35 units | Provisional |
| Camera height | 1.62 units | Provisional |
| Jump height | 0.45 units | Provisional |
| Gravity | -20 units/s² | Provisional |

These are scaffolding values, not verified CS 1.6 measurements. Validate world scale and movement against trustworthy references and in-game comparison.

## Prototype scene
On first Editor open, an Editor utility creates Assets/_Project/Scenes/MovementPrototype.unity if it does not exist. It creates a graybox floor, stairs, platforms, corridor and crouch-clearance test. It never overwrites an existing scene. Manual command: Counter-Strike Memories > Build Movement Prototype Scene.

## Controls
WASD move; Left Shift run; Space jump; Left Ctrl crouch; mouse look; left mouse locks cursor; Escape releases cursor.

## Verification still required
- Open with pinned Unity Editor and confirm compilation.
- Confirm legacy Input Manager is enabled in Player settings.
- Test Play Mode, collision, slopes, stairs, head clearance and frame-rate variation.
- Tune against CS 1.6 reference behavior.
- Produce and run Windows x64 build.

No Unity Editor compilation, Play Mode test or player build is claimed by this commit.