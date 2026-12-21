# de_dust2 local player bootstrap

The local-player builder adds one offline Counter-Terrorist player to the already-built, local production scene. It refuses to modify any other scene and refuses to create a duplicate player.

## Build

During the first `Counter-Strike Memories > Build de_dust2 Production Scene` operation, the production-scene builder now creates the local player automatically after map/gameplay-entity validation. For an already existing production scene, open it and run `Counter-Strike Memories > Build de_dust2 Local Player`.
3. The builder creates the existing CS 1.6 weapon reference presets (without overwriting existing assets), assigns the AK-47 primary definition, creates the GoldSrc-scaled player controller and camera, wires match/health/combat/viewmodel/HUD components, and assigns the imported GIGN prefab if present.
4. Run `Counter-Strike Memories > Validate de_dust2 Local Player`.

The player is placed at the first source-measured CT spawn. The match manager remains the authority for round preparation, team state, freezing and respawn placement.

## Model handling

If the imported classic GIGN prefab exists, it is attached through `CSMPlayerModelPresenter`. The local model is assigned to a dedicated layer excluded from the local first-person camera, so the body does not obstruct the view; other cameras retain visibility. The AK-47 viewmodel is assigned only when its approved converted prefab is connected to the weapon definition. No guessed weapon offsets are applied.

## Verification boundary

The builder and its source checks do not execute Unity Editor compilation or Play Mode. The production scene and imported original-derived assets are local-only, so GitHub CI cannot validate their actual Unity object references, visual result, or runtime movement. Those checks must be run in the target Unity project.
