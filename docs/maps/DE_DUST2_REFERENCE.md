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
- Source model bounds for all 10 trigger-only `func_breakable` brushes are preserved in their entity metadata and restored to the clipnode collision broadphase when the Unity scene initializes; this survives scene save/reopen and promotion from the local preview.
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

## Collision-hull grounded route graph

The route graph is rebuilt from the approved BSP using the standing-player clip hull (hull 1), not from guessed blockout geometry.

Method:
- 16 GU horizontal grid, offset 8 GU; 8 GU vertical sampling.
- Candidate nodes are floor transitions where the standing hull changes from solid to clear.
- Eight-connected horizontal neighbors; maximum vertical step 18 GU.
- Every candidate edge is checked for collision and floor support at 4 GU intervals; support may be at most 16 GU below the player-hull origin.
- The ten `func_breakable` inline models are treated as solid obstacles.
- Multi-source Dijkstra starts from every grounded node inside the source-measured A or B bombsite trigger volume, restricted to the largest connected component.
- Median graph paths are simplified only when every replacement segment remains collision-clear and ground-supported at 4 GU intervals. The exported waypoints retain stairs and ramps rather than cutting across open air.

Graph: **34,458 floor nodes, 124,730 undirected edges, 152 connected components**; largest component 23,545 nodes. All 20 CT and 20 T spawns connect to both sites. The A trigger contains 44 destination nodes in the main component; B contains 373. The largest spawn snap distance is 27.44 GU.

| Route | Shortest of 20 | Median graph path | Longest of 20 | Waypoints | Simplified polyline | Difference |
|---|---:|---:|---:|---:|---:|---:|
| CT → A | 39.73 m | 47.09 m | 56.35 m | 9 | 45.23 m | −3.95% |
| CT → B | 43.11 m | 54.28 m | 59.05 m | 7 | 53.20 m | −1.99% |
| T → A | 123.94 m | 132.28 m | 140.82 m | 16 | 128.11 m | −3.15% |
| T → B | 124.50 m | 132.84 m | 141.38 m | 19 | 127.29 m | −4.18% |
| T → B | 124.50 m | 132.84 m | 141.38 m | 19 |

Ground-support audit at 4 GU intervals, with a 1 GU downward probe:
- CT → A: 450/450 samples supported within 16 GU; 415 within 8 GU.
- CT → B: 528/528 samples supported within 16 GU; 360 within 8 GU.
- T → A: 1,268/1,268 samples supported within 16 GU; 1,127 within 8 GU.
- T → B: 1,259/1,259 samples supported within 16 GU; 1,091 within 8 GU.

Distances are 3D graph estimates from each snapped spawn node to the nearest grounded point inside the bombsite trigger. The simplified waypoint polyline is independently measured and compared with the median graph path; all four are within the 5% simplification guard (maximum absolute difference 4.18%). This cross-check measures geometric simplification, not a live traversal trace. They are not measured live traversal times. Jump arcs, ladders, dynamic doors, and player acceleration are not simulated. Route destinations are points inside the bombsite trigger, not the bombsite center. The route generator is `tools/build_dust2_grounded_routes.py`; it verifies the approved BSP SHA-256 and keeps the original BSP local-only. The generator requires NumPy and Numba (`python -m pip install numpy numba`) for the full BSP grid scan.

## Sampled collision clearance along grounded routes

Clearance probes use ground-supported samples of the rebuilt paths. Standing hull 1 and crouched-player hull 3 are checked at 8 GU intervals. Lateral clearance is sampled every 2 GU and each lateral sample must also have standing-hull ground support within 18 GU. Headroom is estimated by translating the standing hull upward in 2 GU increments and adding its 72 GU height. The support probe searches downward at 1 GU precision and accepts up to 18 GU. Width is the 32 GU standing-player hull width plus contiguous left/right travel available to the player-hull center.

| Route | Ground-supported clearance samples | Minimum equivalent width | Minimum estimated headroom |
|---|---:|---:|---:|
| CT → A | 251 / 251 | 76 GU (1.9304 m) | 132 GU (3.3528 m) |
| CT → B | 278 / 278 | 74 GU (1.8796 m) | 150 GU (3.8100 m) |
| T → A | 677 / 677 | 74 GU (1.8796 m) | 104 GU (2.6416 m) |
| T → B | 686 / 686 | 60 GU (1.5240 m) | 104 GU (2.6416 m) |

These are denser sampled collision-hull clearances, not direct render-polygon measurements. Lateral probes are capped at 256 GU per side, so broad open areas can hit the cap. The narrowest sample is 60 GU on the T → B representative route; this is a bottleneck candidate for inspection, not proof that no tighter unsampled section exists. The analyzer now emits relative 10th-percentile choke windows and absolute width windows at 64 GU (2× the 32 GU standing-player hull width) and 96 GU (3×). It reports the supported-sample count for each threshold and can optionally include every sampled cross-section with `--include-measurements`; detailed measurements are omitted by default to keep the reference output compact. The historical committed clearance JSON is schema version 1 and predates these additions. The reproducible local reference pipeline now regenerates a schema-version-2 clearance file from this route reference and the approved BSP, including choke windows. Its route/BSP hash and route-set validation rejects stale or mismatched inputs; use the regenerated local schema-2 output rather than historical summary numbers. Dynamic breakable models, ladders, jumps, and live player movement are not simulated in this clearance pass.

## Static route sightline windows

A geometric ray test traverses the original render-BSP node/leaf tree from route eye positions to five target points inside the corresponding bombsite. Route samples are spaced at 32 GU; eye position is route point +17 GU. Bombsite targets are at floor +53 GU. All listed route samples pass the standing-hull ground-support check (18 GU tolerance).

| Route | Grounded route samples | Samples with any site sightline | Samples seeing site center | Sightline windows |
|---|---:|---:|---:|---|
| CT → A | 62 | 17 | 15 | 45–61 |
| CT → B | 70 | 14 | 14 | 56–69 |
| T → A | 167 | 19 | 15 | 133–134; 150–166 |
| T → B | 167 | 14 | 14 | 153–166 |

The T → A route has a short two-sample window that sees an offset site target but not the center, followed by the main site-approach window. These are static geometric probes, not rendered screenshots or full gameplay visibility. Transparent surfaces, dynamic brush entities, players, weapons, smoke, and other dynamic occluders are not modeled. Five target points can miss narrow visible slivers.

The machine-readable summaries are `de_dust2_RouteReference.json`, the locally regenerated `de_dust2_CorridorClearanceReference.schema2.json`, and `de_dust2_SightlineReference.json`. Their tools reject a BSP whose SHA-256 differs from the approved source. Neither the original BSP nor proprietary textures are included in the repository.

## Local reference import and collision pipeline

The approved source was revalidated against SHA-256 `15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286`. The BSP entity/leaf audit also found no inline brush entity with `skin=CONTENTS_LADDER (-16)` and no leaf with `contents=-16`; Dust2 therefore has no GoldSrc ladder brush to convert into a runtime ladder volume. The local conversion run produced:

- 43 OBJ/MTL model pairs: world model 0 plus all 42 inline brush submodels.
- 5,383 exported faces and 6,555 exported vertices; world model 0 contains 5,130 faces and 6,217 referenced vertices.
- 44 required TGA textures: 15 embedded in the BSP and all 29 external WAD slots resolved; zero missing external texture names.
- 42 inline brush entities, 40 player spawn entities, and 2 bomb-target entities.
- A source-hash-bound collision binary with 9,582 planes, 8,321 clipnodes, and 11 solid collision models: worldspawn plus 10 `func_breakable` submodels.
- Standing hull 1 and crouched hull 3 roots for the world and solid breakable models.

The source audit confirms that all 43 BSP model pivots are zero and all 42 inline brush entities omit `origin`, `angles`, and `angle`. The local preview builder therefore uses identity placement for this approved Dust2 source only and refuses to build if those conditions change. It shows the 42 inline submodels separately and hides the two bomb-target and two buy-zone trigger renderers. The clipnode query includes the 10 `func_breakable` models and supports disabling collision by entity index; trigger and `func_illusionary` models are not solid.

A Python reference trace validated all 40 player spawns: 40/40 clear and floor-supported with standing hull 1, and 40/40 clear and floor-supported with crouched hull 3 after lowering the crouched hull center by 18 GU. This is static source-level validation, not a Unity movement test.

The local package is generated outside GitHub and contains OBJ/MTL/TGA reference assets, collision data, manifests, and validation reports. Original BSP/WAD files and derived proprietary assets remain local-only. The public repository contains the importer, analyzers, validators, and Unity integration code, not those assets.

The preview builder creates world geometry, all 42 inline brush submodels, world MeshColliders, and MeshColliders on the 10 trigger-only `func_breakable` entities for weapon-raycast obstruction. `func_illusionary` remains non-solid, while bombsite/buy-zone trigger renderers are hidden. The map root also carries `CSMGoldSrcBspCollisionWorld`; `CSMPlayerController` now selects standing/crouched clipnode hulls for source-level trace movement, including multi-plane sliding, 18 GU step attempts, and 2 GU ground categorization. The 2 GU probe matches Valve's original `PM_CategorizePosition`, which traces from the player origin down by 2 GU; the earlier suspicion that GoldSrc used 1 GU was incorrect. Unity compilation and runtime behavior remain unverified. Unity MeshColliders do not resolve player movement on this path.

The Unity Editor is unavailable in the current development environment. The preview scene builder and gameplay-layout builder have not been executed in Unity; no C# Unity compilation, scene inspection, or Play Mode movement test has been performed. The gameplay-layout builder still requires a saved production scene with a configured CSMMatchManager and CSMMatchRules asset.

For the reproducible commands and package validation, see `docs/maps/BSP_ANALYSIS_TOOL.md`.

## Production requirements

1. [x] Integrate the source-hash-bound clipnode tracer into `CSMPlayerController` source movement: standing/crouched hull selection, multi-plane sliding, 18 GU step attempts, and 2 GU ground categorization. Unity compilation and runtime behavior remain unverified.
2. Build the production Dust2 scene from the imported geometry and source-measured gameplay layout. Preserve original proportions, routes, sightlines, heights, and cover.
3. Adapt materials, lighting, sky, and environment to Unity while preserving the original visual identity. Keep proprietary source and derived assets local unless redistribution rights are established; commit only importer tooling and project-owned or authorized assets.
4. Validate the production scene against the approved BSP measurements and local reference. Runtime gameplay testing remains owner-controlled.

No guessed or generic blockout may be described as a faithful de_dust2 recreation. Do not start another map before de_dust2 reaches the agreed quality.

## World-model stair and ramp surface inventory

The approved BSP was re-read with the standing-player collision hull (hull 1), including its normal-dependent support height derived from extents X/Y ±16 GU and Z ±36 GU. The regenerated world and inline inventories use schema version 5; schema 4 and earlier outputs are superseded. Each candidate position follows the source face plane and uses the matching hull support height. The scan found **1,680 upward-facing world-model polygons**; 621 centers passed the hull support check and **480 surfaces** passed all nine standing-hull center probes. The inventory includes 799 horizontal tread candidates (506 center-supported; 395 pass all nine probes, grouped into 49 center-supported flat patches containing 277 faces) and 158 inclined ramp candidates (109 center-supported; 81 pass all nine probes, grouped into 9 ramp patches containing 24 faces). Six geometric stair-like candidate groups contain 24 center-supported tread faces.

A static GoldSrc movement check tested 18 adjacent stair-tread transitions with the original 18 GU step height and 2.5 GU fixed horizontal displacement per probe frame. **15 transitions reached the upper tread**: group 1 (8/8), group 2 (0/2), group 3 (1/2), group 4 (2/2), group 5 (2/2), group 6 (2/2). Four groups passed every tested transition; groups 2 and 3 contain unconfirmed/failed links. The probe includes world and inline `func_breakable` collision but does not model acceleration, gravity, jump input, water, full command timing, or all possible approach points. It is not a Unity runtime test.

The ten inline `func_breakable` brush models are analyzed separately using their own standing collision hulls. Their 19 upward-facing face candidates include ten center-supported faces; **all ten pass all nine player-hull center probes** with the normal-dependent support height. The source transform audit verifies identity placement for all 42 inline brush entities (zero model origin vectors and no entity `origin`/`angles`/`angle` keys). Detailed source-derived coordinates and probe results remain local-only. Methodology and candidate bounds: `docs/maps/DE_DUST2_SURFACE_ANALYSIS.md`.

## Inline entity keyvalue preservation

The local BSP importer now retains all 218 parsed key/value pairs across the 42 inline brush entities in the entity manifest and attaches those values to preview entity metadata components. Source inspection confirms the ten Dust2 `func_breakable` entities are trigger-only (`spawnflags=1`), with `health=1`, material 2, and explosion magnitude 100; their targetnames link to `tgt_a` or `tgt_b`, the respective `func_bomb_target` target values. These values are preserved verbatim. No bullet-damage behavior is assigned to these breakables because the source spawnflag explicitly marks them as trigger-only; the preview builder adds MeshColliders so they still obstruct weapon raycasts. `func_illusionary` stays non-solid. Target dispatch and bomb-explosion behavior remain pending a separate source-grounded implementation.


## GoldSrc entity-behavior source checks

The approved BSP's ten `func_breakable` entities use `spawnflags=1`. ReGameDLL defines bit 0 as `SF_BREAK_TRIGGER_ONLY`; `CBreakable::Spawn` sets `takedamage=DAMAGE_NO` and removes touch handling for this flag. Their health/material/explosion fields are therefore preserved as source metadata, but they must not be made bullet-damageable. `CBreakable::Use` is the trigger-driven break path.

The two `func_bomb_target` entities link to `tgt_a` and `tgt_b`. ReGameDLL's `CBombTarget::BombTargetUse` dispatches its targets, but the bomb-explosion call to `pBombTarget->Use` in `ggrenade.cpp` is guarded by `REGAMEDLL_FIXES`. That conditional is not proof of vanilla CS 1.6 behavior, so the project preserves the links but does not yet fire them on bomb detonation. This avoids silently importing an optional ReGameDLL fix as if it were original game behavior.

References:
- [ReGameDLL func_break.h](https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/func_break.h)
- [ReGameDLL func_break.cpp](https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/func_break.cpp)
- [ReGameDLL triggers.cpp](https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/triggers.cpp)
- [ReGameDLL ggrenade.cpp](https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/ggrenade.cpp)
- [ReGameDLL pm_shared.cpp](https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/pm_shared/pm_shared.cpp)
