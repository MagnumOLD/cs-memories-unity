# Classic CS 1.6 HUD runtime

## Runtime renderer

`CSMClassicHud` is a lightweight runtime component that renders the imported GoldSrc sprite assets directly through Unity's immediate-mode GUI. It does not add a dependency on the UGUI package or create a large Canvas hierarchy.

The renderer reads existing gameplay state:
- health, armor, helmet: `CSMHealthArmor`;
- money and team-independent player state: `CSMMatchPlayer`;
- active weapon, magazine and reserve ammunition: `CSMWeaponController`;
- round clock and team scores: `CSMMatchManager`.

The HUD also shows the original C4 and buy-zone indicators when the existing match/player state says they apply. The component caches a small snapshot in `Update` and only draws during GUI repaint. The HUD uses the original 640-scale number, status, timer and weapon sprites from the imported library. Its virtual layout is 640x480 and scales by screen height; edge elements remain anchored to the corresponding screen edges, including wider aspect ratios.

## Installation

1. Run `Counter-Strike Memories > Import Classic HUD Sprites` once in the Unity Editor.
2. Select the local player GameObject containing `CSMMatchPlayer`.
3. Optionally run `Counter-Strike Memories > Create Classic HUD Prefab` to generate a reusable prefab.\n4. Select the local player GameObject containing `CSMMatchPlayer` and run `Counter-Strike Memories > Add Classic HUD to Selected Player`.

The component also attempts to resolve the local player and match manager automatically when references are not assigned. In a future multiplayer implementation, the owning local player must be assigned explicitly; the first-found fallback is intended only for the current offline prototype.

## Current limitations

- The HUD component and editor installer are source-implemented; Unity Editor compilation, sprite import, GUI rendering, and Play Mode have not been executed in this environment.
- The current production de_dust2 scene builder creates the map and match entities but does not yet create a playable local player. The HUD therefore cannot appear in that scene until the player bootstrap is added.
- The current weapon definitions expose magazine/reserve counts but do not expose grenade inventory, so grenade counters are not fabricated.
- A true radar with live player/team markers requires map-coordinate and visibility data that the current player/match APIs do not expose. The source radar sprite is preserved, but this pass does not pretend it is a functional radar.
- Text labels and exact original HUD offsets still need visual comparison in Unity against CS 1.6. This first runtime pass prioritizes correct live data and original sprites over inventing missing artwork.
