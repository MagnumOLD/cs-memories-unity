# de_dust2 — World-model stair and ramp surface inventory

## Regenerated result

The approved, unchanged GoldSrc BSP v30 was scanned directly. Its SHA-256 was verified as:

`15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286`

The analyzer now applies a nine-point standing-player footprint support filter in addition to the standing collision-hull center support check. The following counts are from the regenerated local-only JSON:

| Inventory | Count |
|---|---:|
| Upward-facing world-model render polygons | 1,680 |
| Centers clear and supported by standing collision hull within 18 GU | 619 |
| Surfaces passing all nine footprint support probes | 464 |
| Horizontal tread candidates | 799 |
| Tread centers clear and supported by standing collision hull | 506 |
| Horizontal treads passing all nine footprint probes | 366 |
| Connected flat-surface patches after footprint filtering | 38 |
| Faces in those flat-surface patches | 218 |
| Inclined ramp-face candidates | 158 |
| Ramp centers clear and supported by standing collision hull | 108 |
| Ramp faces passing all nine footprint probes | 98 |
| Coplanar/adjacent supported ramp surface clusters | 22 |
| Faces in those ramp clusters | 56 |
| Geometric stair candidate groups after footprint filtering | 1 |
| Faces in that stair candidate | 3 |

The single retained stair candidate consists of three horizontal faces with center elevations from 128.00 to 145.87 GU (17.87 GU total rise). Its bounds are X -1136 to -960 GU, Y -512 to -272 GU, Z 128 to 158 GU. This is a geometric candidate only; it is not proof of a confirmed playable staircase.

The earlier center-only inventory (14 stair-like clusters / 87 faces, 49 flat patches / 277 faces, 22 ramp patches / 59 faces) is superseded for footprint-qualified counts. Center-only counts remain useful diagnostics but should not be presented as full-player-footprint support.

## Method

- Read GoldSrc BSP v30 planes, vertices, edges, surfedges, faces, texinfo, textures, and the world-model face range directly.
- Verify the source SHA-256 before parsing.
- Calculate each polygon's outward-facing normal, area, centroid, and bounds in original GoldSrc coordinates.
- Keep upward-facing world-model polygons with normal Z at least 0.55 and area at least 16 GU².
- For each eligible polygon center, require the standing GoldSrc collision hull to be clear at 36 GU above the surface and to encounter solid support within 18 GU below it.
- Then sample the 32×32 GU standing-player footprint at nine XY positions: center, four edge midpoints, and four corners (15 GU radius). Each point must have an upward render-BSP support surface within 18 GU and support normal Z at least 0.55.
- Ramp-face candidates have normal Z from 0.70 to below 0.985, area at least 128 GU², and a non-sky texture. Ramp clusters are formed only from full-footprint-supported faces with near-identical normals/planes and nearby bounds/centers.
- Stair candidates are connected groups of full-footprint-supported horizontal faces. Adjacent tread centers must differ by 4–24 GU in elevation, projected bounds must be within 3 GU, and centers within 96 GU. A group needs at least three faces and 12 GU total elevation range.
- Flat-surface patches group full-footprint-supported horizontal faces at matching elevation with nearby projected bounds and centers.

## Inline func_breakable top-surface support

A separate source-hash-bound pass analyzes the ten inline `func_breakable` models using their actual GoldSrc standing-player collision hull (hull 1), rather than treating visible render polygons as walkable support. The approved BSP contains 42 inline brush entities; all 42 model origin vectors are zero and all 42 entities omit `origin`, `angles`, and `angle`, so identity placement is source-verified for this map.

The scan found **19 upward-facing face candidates** across the ten breakable models. Ten face centers pass the standing-hull support check. **Nine faces pass all nine standing-player hull-center probes** (center, four axis offsets and four diagonal offsets at 15 GU). Eight of those faces have a support gap of 1 GU at every probe; one additional face has six of nine probes supported and is not classified as full-footprint-supported. The remaining candidates are lower faces or surfaces obstructed by stacked geometry and do not pass the support test.

The analyzer uses the standing collision hull at each candidate player-center position, starting 36 GU above the face and searching downward in 1 GU increments for up to 18 GU. This is a more appropriate test for these inline solid brushes than probing the render-BSP point hull. The generated JSON contains per-face source coordinates and per-probe support gaps and must remain local-only. Reproduce it with:

```bash
python tools/analyze_dust2_inline_breakable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_InlineBreakableSurfaceReference.json
python tools/test_dust2_inline_breakable_surfaces.py
```

This is a discrete source-collision candidate inventory, not a continuous proof that every player position is supported, not a simulation of breakable state/trigger behavior, and not a Unity or live CS 1.6 traversal test.

## Important limitations

- Render polygons are not the GoldSrc player collision clip hull. An upward-facing render surface may be decorative, obstructed, or otherwise non-walkable.
- The nine footprint probes are discrete samples, not continuous coverage of the entire 32×32 GU support polygon. They are a stronger candidate filter, not proof of full-footprint clearance.
- The center support test uses the standing collision hull, while the nine offset footprint probes use the render BSP point hull and upward-facing render surfaces. This combination is a candidate filter, not a complete collision simulation.
- Inline brush-model faces are excluded because their entity origins and angles must be applied before world-space analysis. Their local geometry needs a separate transform-aware pass.
- Stair clusters are geometric candidates. Broad landings, ledges, and nearby stepped geometry can create false positives. The one retained footprint-qualified candidate is small and must be inspected against the original map before being treated as a staircase.
- Ramp candidates include sloped terrain and other inclined upward-facing surfaces; they are not yet classified by GoldSrc's actual movement rules.
- The analysis does not measure rendered visibility, live player traversal, or gameplay timing.

## Reproduction

Keep the original BSP and detailed output local-only:

```bash
python tools/analyze_dust2_walkable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_WalkableSurfaceReference.json
python tools/test_dust2_walkable_surfaces.py
```

The generated JSON includes exact source-derived polygon coordinates, bounds, normals, texture names, and candidate clusters. It must not be committed to the public repository. Use it as a local measurement reference, then cross-check candidate stairs and ramps against the original collision hull before creating project-owned geometry and collision.

This inventory improves the floor/stair/ramp reference but does not complete the full route, choke-point, stair, ramp, and clearance task. Inline brush-model transforms and GoldSrc movement-level traversal validation remain outstanding.