# de_dust2 — Reference Baseline

## Purpose and status

This is the first map for Counter-Strike: Memories. No other map is to enter production until de_dust2 is complete and has reached the agreed quality.

The original working BSP has been recovered from the previously supplied project artifact and freshly re-read by the current BSP parser. Its SHA-256 matches the approved reference exactly. The baseline identity, map extents, spawn/objective entities, and collision-hull data are now verified directly from that file.

The BSP, WADs, extracted geometry, detailed entity coordinates, and analysis exports remain local-only. Nothing proprietary or derived from the original BSP is committed to the public repository.

## Verified source identity

| Property | Verified value |
|---|---:|
| Source | `de_dust2.bsp` |
| File size | 2,057,288 bytes |
| SHA-256 | `15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286` |
| BSP version | 30 (GoldSrc) |
| BSP models | 43 (world model + 42 inline brush models) |
| Vertices | 6,555 |
| Faces | 5,383 |
| Texture slots | 44 |
| Entities | 101 |
| CT spawns | 20 |
| T spawns | 20 |
| Bomb target brushes | 2 |
| Buy-zone brushes | 2 |
| Collision planes | 9,582 |
| Collision clipnodes | 8,321 |

## Verified bounds and coordinate system

The project scale remains `1 GoldSrc unit = 0.0254 metres` and Unity uses metres.

Two different BSP measurements must be retained; they are not interchangeable:

**World-model bounds** (the bounds stored in BSP model 0):

| Axis | Minimum (GU) | Maximum (GU) | Extent (GU) | Extent (m) |
|---|---:|---:|---:|---:|
| X | -2816 | 2048 | 4864 | 123.5456 |
| Y | -1664 | 3936 | 5600 | 142.2400 |
| Z | -320 | 640 | 960 | 24.3840 |

**Render-vertex bounds** (the actual bounds of the extracted BSP vertices):

| Axis | Minimum (GU) | Maximum (GU) | Extent (GU) | Extent (m) |
|---|---:|---:|---:|---:|
| X | -2816 | 2048 | 4864 | 123.5456 |
| Y | -1664 | 3904 | 5568 | 141.4272 |
| Z | -192 | 640 | 832 | 21.1328 |

The world-model bounds are broader than the render-vertex bounds. Keep both source measurements and do not silently substitute one for the other. The exact coordinate origin is offset; do not center the map or apply a guessed translation.

## Material and environment reference

- The BSP contains 44 texture slots: 15 embedded entries and 29 external WAD references.
- All 29 external texture entries were matched in the local archive audit; their 5,226 face references were resolved.
- The referenced WAD archives are `halflife.wad`, `decals.wad`, and `cs_dust.wad`.
- The original worldspawn uses sky name `des`; the BSP contains one `light_environment` and 11 `light` entities.
- Texture names, dimensions, face-use counts, WAD provenance, and original lighting entity values are recorded in the local reference package. No original texture pixels, WADs, or skybox images are included in the repository.
- The final map must use project-owned materials, textures, and sky assets; the source metadata is a reference checklist only.

## Player-scale baseline for map clearance

The current project controller uses the following GoldSrc-scale dimensions. These are the project's controller reference values; live calibration against CS 1.6 remains owner-controlled.

| Measurement | GoldSrc units | Metres |
|---|---:|---:|
| Standing collision capsule height | 72 | 1.8288 |
| Crouched collision capsule height | 36 | 0.9144 |
| Player collision radius | 16 | 0.4064 |
| Full player width | 32 | 0.8128 |
| Step height | 18 | 0.4572 |
| Standing camera view offset | 53 | 1.3462 |
| Crouched camera view offset | 30 | 0.7620 |

The Unity controller places the CharacterController capsule bottom at the player transform origin, while its collision center is 36 GU above the root when standing. The GoldSrc spawn entity origin is the player-hull origin, not the feet: ReGameDLL sets the player origin to the spawn entity origin plus 1 GU, and the standing player hull extends 36 GU downward. The gameplay-layout builder therefore places the Unity root 35 GU below the measured entity origin; the raw source coordinates in the layout JSON remain unchanged. The player's collision center then aligns with the GoldSrc spawn origin. During grounded crouching, the Unity capsule center lowers with the 36 GU crouch hull while the feet remain fixed. This is source-derived positioning; in-engine spawn verification remains owner-controlled. The capsule is not a rectangular GoldSrc hull and still requires runtime comparison.

GoldSrc coordinates are Z-up. The established conversion for reference inspection is:

`Unity(x, y, z) = GoldSrc(x, z, y) × 0.0254`

## Gameplay-critical entities and collision

- All 40 spawn origins and their original angles were extracted.
- Both bomb target entities and their inline brush-model bounds were extracted.
- Both buy-zone entities and their inline brush-model bounds were extracted.
- The 42 inline brush models are identified by their entity references. Their entity transforms are preserved in the local manifest; the OBJ exporter does not apply brush-entity pivots or rotations.
- Collision data contains 9,582 planes and 8,321 clipnodes. The clipnode lump SHA-256 matches the recovered baseline.
- Collision-hull graph validation passed for hulls 1, 2, and 3: 2,671 / 2,492 / 3,158 reachable nodes, with maximum depths 30 / 31 / 37.
- A static point-in-hull check found all 40 spawn origins outside solid contents for hulls 1, 2, and 3. This is a placement diagnostic, not a substitute for in-game spawn or movement tests.

Full entity tables, all face/UV data, all 42 inline brush-model records, and full collision records remain in the local analysis package. The project-owned `Assets/_Project/Data/Maps/de_dust2_ReferenceLayout.json` contains only the 40 spawn positions/angles and the two bombsite/two buy-zone bounds needed for match integration; it is numeric reference data, not extracted geometry.

## Provisional collision-hull route analysis

A static route estimate was generated from the approved BSP collision hull 1:

- 16 GU horizontal sampling, 8 GU vertical sampling, and an 18 GU maximum step between adjacent samples.
- 34,566 candidate floor nodes and 125,579 undirected graph edges.
- All 20 CT and 20 T spawn points snap to the largest connected navigable component in this sampled graph.
- Representative routes are simplified only when every straight segment remains clear in hull 1, with samples no farther than 4 GU apart; solid `func_breakable` inline models are also treated as obstacles.

| Team | Destination | Shortest | Median | Longest |
|---|---|---:|---:|---:|
| CT | A | 37.6 m | 44.9 m | 54.2 m |
| CT | B | 43.1 m | 54.3 m | 59.1 m |
| T | A | 122.0 m | 130.4 m | 138.9 m |
| T | B | 124.2 m | 132.5 m | 141.0 m |

The route reference file `Assets/_Project/Data/Maps/de_dust2_RouteReference.json` stores representative median spawn-to-site centerlines as GoldSrc coordinates and shortest/longest distance bounds. These are coarse static graph estimates, not measured player paths, round timings, original bot navigation, or proof of exact route equivalence. The graph does not model jump arcs, ladder traversal, dynamic doors, player acceleration, weapon use, or bot decisions. The values are useful for locating and checking broad map corridors during independent geometry authoring; exact clearances, stairs, ramps, sightlines, and runtime traversal remain to be verified.

## Sampled route corridor clearances

The provisional median routes were sampled again against the original world-model clip hulls to identify likely narrow cross-sections and confirm that the sampled centerlines accommodate the reference player dimensions.

GoldSrc hull roles are not interchangeable: **hull 1 is the standing player**, **hull 2 is the large-monster hull**, and **hull 3 is the crouching player**. The clearance pass therefore compares hulls 1 and 3; hull 2 is deliberately excluded. See the [GoldSrc hull reference](https://gamer-lab.com/eng/lesson_goldsrc/Metod_borbi_s_oshibkoy_utechki) and [Valve shared movement source](https://github.com/ValveSoftware/halflife/blob/master/ricochet/pm_shared/pm_shared.c).

Method:
- Sample each representative median route at no more than 16 GU intervals.
- At each sample, probe laterally in 4 GU increments against the standing-player clip hull.
- Report an equivalent corridor width: 32 GU standing-player hull width plus the contiguous left/right travel available to the player-hull center.
- Check each route centerline sample against both standing hull 1 and crouching hull 3.
- Source identity remains bound to the approved BSP SHA-256. The original BSP is not included in the repository.

| Team | Site | Samples | Standing clear | Crouched clear | Minimum equivalent width |
|---|---|---:|---:|---:|---:|
| CT | A | 111 | 111 | 111 | 72 GU (1.8288 m) |
| CT | B | 133 | 133 | 133 | 80 GU (2.0320 m) |
| T | A | 319 | 319 | 319 | 72 GU (1.8288 m) |
| T | B | 321 | 321 | 321 | 80 GU (2.0320 m) |

The narrowest sampled cross-sections occur near GoldSrc coordinates:
- CT/T route to A: (1304, 2744, 152)
- CT/T route to B: approximately (-1301, 2178, 40)

These are **bottleneck candidates**, not claims that the route centerlines or the listed widths are exact map-wide measurements. The width is inferred from sampled player-center movement through the hull-expanded collision tree, not measured directly between render polygons. The analysis does not include dynamic `func_breakable` inline models, jump arcs, ladders, floor-following corrections, or player acceleration. It also does not prove that no narrower alternate path exists away from the four sampled median routes.

The machine-readable summary is `Assets/_Project/Data/Maps/de_dust2_CorridorClearanceReference.json`; the reproducible local-only-BSP tool is `tools/analyze_dust2_route_clearance.py`. The tool rejects a BSP whose SHA-256 differs from the approved source. Neither file contains original BSP geometry or proprietary textures.

## Sampled route corridor clearances

The provisional median routes were sampled again against the original world-model clip hulls to identify likely narrow cross-sections and estimate available headroom.

GoldSrc hull roles are not interchangeable: **hull 1 is the standing player**, **hull 2 is the large-monster hull**, and **hull 3 is the crouching player**. This pass compares hulls 1 and 3; hull 2 is deliberately excluded. See the [GoldSrc hull reference](https://gamer-lab.com/eng/lesson_goldsrc/Metod_borbi_s_oshibkoy_utechki) and [Valve shared movement source](https://github.com/ValveSoftware/halflife/blob/master/ricochet/pm_shared/pm_shared.c).

Method:
- Sample each representative median route at no more than 16 GU intervals.
- At each sample, probe laterally in 4 GU increments against the standing-player clip hull.
- Report equivalent corridor width: 32 GU standing-player hull width plus the contiguous left/right travel available to the player-hull center.
- Check each route centerline sample against both standing hull 1 and crouching hull 3.
- Estimate headroom by translating the standing hull upward in 4 GU increments; add its 72 GU height to the last safe translation.
- Source identity remains bound to the approved BSP SHA-256. The original BSP is not included in the repository.

| Team | Site | Samples | Standing clear | Crouched clear | Min. equivalent width | Min. headroom |
|---|---|---:|---:|---:|---:|---:|
| CT | A | 111 | 111 | 111 | 72 GU (1.8288 m) | 96 GU (2.4384 m) |
| CT | B | 133 | 133 | 133 | 80 GU (2.0320 m) | 104 GU (2.6416 m) |
| T | A | 319 | 319 | 319 | 72 GU (1.8288 m) | 116 GU (2.9464 m) |
| T | B | 321 | 321 | 321 | 80 GU (2.0320 m) | 148 GU (3.7592 m) |

The narrowest sampled cross-sections occur near GoldSrc coordinates:
- CT/T route to A: (1304, 2744, 152)
- CT/T route to B: approximately (-1301, 2178, 40)

The lowest headroom samples are at different points:
- CT route to A: approximately (546, 2250, -39)
- CT route to B: (-226, 2134, -40)
- T route to A: (712, 792, 40)
- T route to B: (-1352, 2152, 40)

These are **bottleneck candidates**, not claims that the route centerlines or listed widths/heights are exact map-wide measurements. Width is inferred from sampled player-center movement through the hull-expanded collision tree, not measured directly between render polygons. Headroom is inferred by moving a standing hull vertically; it is not a direct ceiling-surface measurement. The analysis does not include dynamic `func_breakable` inline models, jump arcs, ladders, floor-following corrections, or player acceleration. It also does not prove that no narrower alternate path exists away from the four sampled median routes.

The machine-readable summary is `Assets/_Project/Data/Maps/de_dust2_CorridorClearanceReference.json`; the reproducible local-only-BSP tool is `tools/analyze_dust2_route_clearance.py`. The tool rejects a BSP whose SHA-256 differs from the approved source. Neither file contains original BSP geometry or proprietary textures.

## Static route sightline windows

A second source-level pass traces rays through the original **render BSP node/leaf tree** from the four provisional median routes to five target points inside each bombsite. It is separate from the collision-hull route graph.

Method:
- Route samples are spaced at 32 GU; the sampled route point is treated as the GoldSrc player origin and the eye is placed 17 GU above it.
- Each bombsite target set uses the center and four quarter-span offsets, at 53 GU above the site's measured floor.
- A recursive BSP segment traversal marks a ray blocked when it enters a solid world leaf.
- The report records contiguous route-sample windows from which at least one target point is visible, plus the subset with a clear ray to the site center.

| Route | Route samples | Any site point visible | Site center visible | First visible route point (GoldSrc GU) |
|---|---:|---:|---:|---|
| CT → A | 57 | 14 | 12 | (1343, 2511, 92) |
| CT → B | 69 | 14 | 14 | (-1352, 2152, 40) |
| T → A | 163 | 30 | 25 | (1336, 1999, 85) |
| T → B | 167 | 14 | 14 | (-1352, 2152, 40) |

All four current routes produce one contiguous visibility window in the sampled path. The exact first/last sample indices and endpoint coordinates are stored in `Assets/_Project/Data/Maps/de_dust2_SightlineReference.json`.

This is a **static geometric ray result**, not a rendered screenshot or a full gameplay visibility test. Transparent world surfaces, dynamic brush entities such as `func_breakable`, players, weapons, smoke, and other dynamic occluders are not modeled. Five target points can miss narrow visible slivers, and the underlying route centerlines remain provisional. These results identify where sightlines begin along the estimated routes; they do not establish final choke-point balance or visual fidelity.

The reproducible tool is `tools/analyze_dust2_route_sightlines.py`. It reads the approved local BSP and refuses a different source hash; the original BSP remains excluded from the repository.

## Local reference extraction

The approved source was revalidated with:

```bash
python tools/analyze_goldsrc_bsp.py /path/to/de_dust2.bsp --expected-sha256 15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286
python tools/validate_dust2_reference.py /path/to/de_dust2.bsp
python tools/export_goldsrc_bsp_obj.py /path/to/de_dust2.analysis.json -o Assets/_Project/Art/Maps/de_dust2/ReferenceLocal
```

The local export contains 43 OBJ/MTL model pairs. World model 0 contains 5,130 faces and 6,217 referenced vertices. Materials are neutral placeholders; no original texture pixels are exported. The extracted geometry and the temporary `de_dust2_REFERENCE_PREVIEW` scene are reference-only and ignored by Git.

The Unity Editor preview builder and gameplay-layout builder have not yet been executed in this environment. No claim is made that either scene workflow has been compiled or run in Unity, or that Unity colliders reproduce GoldSrc player hulls. The gameplay-layout builder requires a saved production scene with a configured CSMMatchManager and CSMMatchRules asset. It creates the measured spawn points, team-restricted buy-zone triggers, bombsite triggers, and an empty C4 objective component, then wires them into the manager. It does not create or alter map geometry or provide a bomb visual.

## Production requirements

1. Complete route, sightline, choke-point, stair, ramp, and player-scale measurements using the verified source and local reference.
2. Independently author the playable de_dust2 geometry, collision, project-owned materials, textures, lighting, sky, and environment. Do not ship the original BSP, WADs, extracted OBJ/MTL, or converted proprietary assets.
3. In the saved production scene, use `Counter-Strike Memories/Build de_dust2 Gameplay Entities In Open Scene` to create the measured team spawns, buy zones, bombsites, and wire their arrays into CSMMatchManager. The yaw conversion remains subject to later runtime validation.
4. Validate the authored map against the verified measurements and local reference. Runtime gameplay testing remains owner-controlled.

No guessed or generic blockout may be described as a faithful de_dust2 recreation. Do not start another map before de_dust2 reaches the agreed quality.
