# de_dust2 local player bootstrap

The local-player builder adds one offline Counter-Terrorist player to the already-built, local production scene. It refuses to modify any other scene and refuses to create a duplicate player.

## Build

During the first `Counter-Strike Memories > Build de_dust2 Production Scene` operation, the production-scene builder creates the local player automatically after map/gameplay-entity validation. It also imports the bundled original AK-47 and GIGN conversion packages into fixed project folders when those assets are absent. For an existing production scene, open it and run `Counter-Strike Memories > Build de_dust2 Local Player`; this also repairs the bindings on an existing local player instead of creating a duplicate.

The builder creates the CS 1.6 weapon reference presets without overwriting existing assets, imports the committed original AK-47 and GIGN conversion packages when needed, assigns the AK-47 primary definition, creates the GoldSrc-scaled player controller and camera, and wires match, health, combat, viewmodel, and HUD components. It saves the generated production scene automatically. If a local player already exists, the builder repairs the imported asset bindings and validates that player instead of creating a duplicate.

## Asset binding

- Import the original classic GIGN player model through `Counter-Strike Memories > Import Classic Player Model (GIGN)...`. If it is imported after the player was built, run `Counter-Strike Memories > Bind Imported GIGN Model to Local Player`.
- Import the approved original modcs AK-47 first-person package through `Counter-Strike Memories > Import modcs AK-47 ViewModel from Package...`. If it is imported after the player was built, run `Counter-Strike Memories > Bind Imported AK-47 ViewModel`.
- Run `Counter-Strike Memories > Validate de_dust2 Local Player` after binding both assets.

The importers pass the exact generated prefab paths into the binding step (`GIGN.prefab` and `v_ak47.prefab`), so an unrelated duplicate asset cannot be selected accidentally. Manual binding searches only when exactly one matching prefab exists; ambiguous duplicates are rejected. The GIGN binding saves the modified production scene after assignment. The AK-47 binding only assigns the prefab reference. It deliberately does not guess camera-relative position, rotation, or scale; those require visual inspection in Unity.

The local GIGN model is assigned to a dedicated layer excluded from the local first-person camera, so the body does not obstruct the view; other cameras retain visibility.

## Verification boundary

The builder and its source checks do not execute Unity Editor compilation or Play Mode. The production scene and imported original-derived assets are local-only, so GitHub CI cannot validate their actual Unity object references, visual result, weapon alignment, or runtime movement. Those checks must be run in the target Unity project.

## Round reset and collision lifecycle

At every new round, the player is moved to the selected source-measured spawn and the movement state is reset: velocity, jump stamina, recoil, pitch, crouch hull, ladder state, and camera height/rotation return to their spawn defaults. Mouse capture is restored.

The GoldSrc BSP clipnode collision solver remains authoritative after spawn placement and health reset. The Unity CharacterController is kept disabled when that solver is active; it is enabled only for the fallback Unity-collision path. A player who died and lost their inventory receives the configured starting loadout on the next round, while a player who survived keeps their existing inventory.
