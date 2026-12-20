# de_dust2 — World-model stair and ramp surface inventory

## Regenerated result — plane-aware hull support and GoldSrc step traversal (schema 5)

The approved GoldSrc BSP v30 was re-read directly and its SHA-256 verified:

`15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286`

The world-model analyzer uses the actual standing-player collision hull (hull 1). For each source-face normal, it derives the standing hull center's vertical support height from the GoldSrc hull-1 extents (X/Y ±16 GU, Z ±36 GU), then probes the collision clip hull. All nine candidate positions follow the source face plane and use this normal-dependent support height. Output schema 5 supersedes schema 4 and earlier point-hull probes. The same analyzer now checks adjacent stair-tread transitions with the GoldSrc PM_WalkMove step/slide selection and PM_FlyMove clip-plane movement sequence.

| World-model inventory | Count |
|---|---:|
| Upward-facing render polygons | 1,680 |
| Centers supported by standing hull within 18 GU | 621 |
| Surfaces passing all nine standing-hull center probes | 480 |
| Horizontal tread candidates | 799 |
| Tread centers supported by standing hull | 506 |
| Treads passing all nine standing-hull center probes | 395 |
| Flat-surface patches from center-supported treads | 49 |
| Faces in those flat-surface patches | 277 |
| Inclined ramp-face candidates | 158 |
| Ramp centers supported by standing hull | 109 |
| Ramps passing all nine standing-hull center probes | 81 |
| Ramp clusters requiring all nine probes | 9 |
| Faces in those ramp clusters | 24 |
| Geometric stair candidate groups | 6 |
| Center-supported faces in those stair groups | 24 |

The six geometric groups contain 18 adjacent tread-to-tread transitions. A static GoldSrc step-movement probe tested each transition with an 18 GU step height and a fixed 2.5 GU horizontal displacement per probe frame. It includes the world collision hull and all ten inline `func_breakable` models. **15 of 18 transitions reached the upper tread**.

| Candidate group | Tested transitions | Reached upper tread |
|---|---:|---:|
| 1 | 8 | 8 |
| 2 | 2 | 0 |
| 3 | 2 | 1 |
| 4 | 2 | 2 |
| 5 | 2 | 2 |
| 6 | 2 | 2 |
| **Total** | **18** | **15** |

Groups 1, 4, 5 and 6 passed every tested transition. Group 3 passed one 8 GU transition; its other candidate jump is 24 GU and failed the 18 GU step test. Group 2 failed both tests: one lower candidate did not produce a valid ground contact with the combined collision world, and the other did not finish within the upper-tread height tolerance. Those two groups are not confirmed stairways.

The probe follows the PM_WalkMove direct/slide/step choice and PM_FlyMove collision-plane clipping, using 2.5 GU of fixed horizontal displacement per probe frame. It does not simulate acceleration, gravity, jumping, water, full command timing, or every possible approach point. These are source-collision traversal checks, not Unity Play Mode or live gameplay tests.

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

## Movement source reference

The step/slide probe follows Valve's original `PM_WalkMove` and `PM_FlyMove` routines in [ValveSoftware/halflife `pm_shared.c`](https://github.com/ValveSoftware/halflife/blob/master/pm_shared/pm_shared.c). The probe supplies fixed horizontal displacements and therefore does not reproduce the full input-acceleration and frame-time pipeline.

## Reproduction

Keep the original BSP and detailed output local-only:

```bash
python tools/analyze_dust2_walkable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_WalkableSurfaceReference.schema5.json
python tools/test_dust2_walkable_surfaces.py
python tools/analyze_dust2_inline_breakable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_InlineBreakableSurfaceReference.schema4.json
python tools/test_dust2_inline_breakable_surfaces.py
```

The generated JSON files include exact source-derived polygon coordinates, bounds, normals, texture names, candidate clusters, standing-hull support gaps, and per-transition step traversal results. They must not be committed to the public repository. Use them as local measurement references when creating project-owned geometry and collision. The fixed-displacement GoldSrc step probe is a static collision check; live movement and Unity runtime validation remain pending.

These inventories improve world-model and breakable-top collision references but do not complete the full route, choke-point, stair, ramp, and clearance task. GoldSrc movement-level traversal validation and Unity runtime verification remain outstanding.