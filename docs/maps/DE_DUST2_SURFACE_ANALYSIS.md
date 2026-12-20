# de_dust2 — World-model stair and ramp surface inventory

## Regenerated result — plane-aware standing collision hull (schema 4)

The approved GoldSrc BSP v30 was re-read directly and its SHA-256 verified:

`15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286`

The world-model analyzer uses the actual standing-player collision hull (hull 1). For each source-face normal, it derives the standing hull center's vertical support height from the GoldSrc hull-1 extents (X/Y ±16 GU, Z ±36 GU), then probes the collision clip hull. All nine candidate positions follow the source face plane and use this normal-dependent support height. Output schema 4 supersedes schema 3 and earlier point-hull probes.

| World-model inventory | Count |
|---|---:|
| Upward-facing render polygons | 1,680 |
| Centers supported by standing hull within 18 GU | 619 |
| Surfaces passing all nine standing-hull center probes | 480 |
| Horizontal tread candidates | 799 |
| Tread centers supported by standing hull | 506 |
| Treads passing all nine standing-hull center probes | 395 |
| Flat-surface patches from center-supported treads | 49 |
| Faces in those flat-surface patches | 277 |
| Inclined ramp-face candidates | 158 |
| Ramp centers supported by standing hull | 108 |
| Ramps passing all nine standing-hull center probes | 81 |
| Ramp clusters requiring all nine probes | 9 |
| Faces in those ramp clusters | 24 |
| Geometric stair candidate groups | 6 |
| Center-supported faces in those stair groups | 24 |

The six stair-like groups are candidates, not confirmed playable stairs. They are assembled from individually center-supported horizontal faces; they are deliberately not required to pass the nine-position filter because that filter tests a broader patch of candidate player-center positions and can reject legitimate narrow stair treads. No GoldSrc step-up traversal is simulated by this inventory.

Candidate groups, in GoldSrc coordinates:

| Group | Faces | Center elevation range | Bounds (X, Y, Z) |
|---|---:|---:|---|
| 1 | 9 | -112 to 16 GU | X -1248…-1024, Y 1024…1280, Z -112…16 |
| 2 | 3 | 128 to 145.87 GU | X -1136…-960, Y -512…-272, Z 128…158 |
| 3 | 3 | -32 to 0 GU | X -960…-832, Y 2432…2560, Z -32…0 |
| 4 | 3 | 0 to 16 GU | X -240…-64, Y 1408…1600, Z 0…16 |
| 5 | 3 | 0 to 16 GU | X 192…384, Y 320…480, Z 0…16 |
| 6 | 3 | 64 to 80 GU | X 1632…1808, Y 416…624, Z 64…80 |

## Inline func_breakable top-surface support (schema 3)

A separate analyzer checks the ten inline `func_breakable` models using their actual GoldSrc standing collision hull (hull 1). The source contains 42 inline brush entities; all 42 model origin vectors are zero and all 42 entities omit `origin`, `angles`, and `angle`, so identity placement is verified for this BSP.

The scan found **19 upward-facing face candidates** across the ten breakable models. Ten face centers pass the standing-hull support check, and **all ten pass all nine standing-player hull-center probes** at 15 GU offsets using the normal-dependent hull support height. Each supported position has a 1 GU support gap. Lower faces and surfaces obstructed by stacked geometry fail the support test.

The inline analyzer writes schema-version-4 detailed face coordinates and per-probe support gaps to a local-only JSON file. Its code and tests are committed; the generated source-derived geometry remains local-only.

## Reproduction

Keep the original BSP and detailed output local-only:

```bash
python tools/analyze_dust2_walkable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_WalkableSurfaceReference.schema4.json
python tools/test_dust2_walkable_surfaces.py
python tools/analyze_dust2_inline_breakable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_InlineBreakableSurfaceReference.schema4.json
python tools/test_dust2_inline_breakable_surfaces.py
```

The generated JSON files include exact source-derived polygon coordinates, bounds, normals, texture names, candidate clusters, and standing-hull support gaps. They must not be committed to the public repository. Use them as local measurement references, then cross-check stair and ramp candidates against GoldSrc step movement before creating project-owned geometry and collision.

These inventories improve world-model and breakable-top collision references but do not complete the full route, choke-point, stair, ramp, and clearance task. GoldSrc movement-level traversal validation and Unity runtime verification remain outstanding.