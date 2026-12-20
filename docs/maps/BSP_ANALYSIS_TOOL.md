# GoldSrc BSP v30 analysis and model export

`tools/analyze_goldsrc_bsp.py` reads a GoldSrc BSP v30 file without modifying it.
It records the input SHA-256 and can reject a file whose hash differs from the previously supplied reference. It records raw vertex coordinates, face polygons, texture references and
dimensions, texinfo vectors, model face ranges, map entities, spawn entities,
bomb targets, and entities that reference inline brush models (`model "*N"`).

`tools/export_goldsrc_bsp_obj.py` exports every BSP model to separate OBJ/MTL
files at Unity scale (1 GU = 0.0254 m), with GoldSrc Z-up converted to Unity
Y-up and polygon winding corrected for the handedness change. The accompanying
`entity_manifest.json` preserves brush-model entity references and transforms.

## Usage

```bash
python tools/analyze_goldsrc_bsp.py /path/to/de_dust2.bsp --expected-sha256 15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286
python tools/extract_goldsrc_textures.py /path/to/de_dust2.bsp --wad /path/to/halflife.wad --wad /path/to/decals.wad --wad /path/to/cs_dust.wad --output /path/to/ReferenceLocal/Textures
python tools/export_goldsrc_bsp_obj.py /path/to/de_dust2.analysis.json --texture-dir /path/to/ReferenceLocal/Textures -o /path/to/ReferenceLocal/Models
```

By default the exporter writes beside the analysis JSON; the `-o` argument
sets the exact output folder. When `--texture-dir` is supplied, MTL files
reference matching extracted TGA textures (including masked-texture alpha via
`map_d`). Texture paths are relative so the local model folder can be moved
together with its sibling texture folder. Without `--texture-dir`, material
slots remain neutral placeholders.

## Approved reference validation\n\nRun `python tools/validate_dust2_reference.py /path/to/de_dust2.bsp` after recovering the approved local BSP. The validator checks the expected SHA-256, file/version identity, source counts, world-model and render-vertex bounds, spawn/objective/buy-zone counts, collision clipnode hash, hull 1–3 graph structure, and static spawn-point contents. It does not require the BSP to be committed to the repository. It does not run Unity or gameplay tests.\n\n## Transform limitation

The analysis report includes GoldSrc collision plane/clipnode records and the
per-model roots for hulls 1, 2, and 3. This preserves the source collision tree
for subsequent hull extraction; it does not yet convert the trees into Unity
colliders or claim that render geometry is a correct player collision hull.

The exporter also writes spawn, bomb-target, and inline brush-model entity
records into the manifest so scene setup can consume the exact extracted values.

The Unity Editor menu `Counter-Strike Memories/Build de_dust2 Local Reference
Preview` imports the ignored local `ReferenceLocal/Models/model_00.obj` and creates a
temporary inspection scene with matching static MeshColliders. It refuses to
create a guessed preview when the imported BSP world model is absent. The
preview scene and source geometry are ignored by Git. The validator checks
mesh/collider wiring only; it does not certify player collision hull fidelity
or gameplay readiness.

The exporter does not apply entity pivots, entity origins, or angles to brush
submodels. It preserves those values in the manifest instead. Correct moving
and rotating brush placement must be implemented after verifying GoldSrc's
inline-model pivot/origin semantics. Do not interpret exported brush OBJ files
as final placed scene objects.

## Boundaries

- Keep the original BSP and extracted proprietary assets local-only.
- OBJ output is structural geometry, not a finished playable map.
- Collision hulls, visibility, navigation, lighting, and special surface
  behavior are separate work.
- Tests use synthetic BSP fixtures; they do not claim to validate the original
  de_dust2 file or runtime gameplay.
- Unity Play Mode and live CS 1.6 comparisons remain owner-controlled.


## de_dust2 walkable-surface inventory

Run the read-only, source-hash-bound surface inventory after recovering the approved local BSP:

```bash
python tools/analyze_dust2_walkable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_WalkableSurfaceReference.json
python tools/test_dust2_walkable_surfaces.py
```

The analyzer inventories upward-facing world-model render polygons, horizontal tread clusters, and inclined ramp candidates. It checks each candidate center and nine additional player-center positions against the actual GoldSrc standing collision hull (hull 1). The nine positions follow the source face plane and use a normal-dependent center height derived from the standing hull extents (X/Y ±16 GU, Z ±36 GU). Inline `func_breakable` top surfaces are checked separately by `tools/analyze_dust2_inline_breakable_surfaces.py`; its source audit verifies the identity transforms of all 42 inline brush entities. Detailed source-derived geometry remains local-only.

The nine-position support filter is discrete, not a continuous sweep over the complete player footprint. Stair-tread candidates also receive fixed-displacement transition probes using the GoldSrc `PM_WalkMove` step/slide selection and `PM_FlyMove` collision-plane solver, with world and inline `func_breakable` collision. The current Dust2 scan tests 18 adjacent transitions; 15 reach the upper tread. These are source-collision checks, not full movement simulation or Unity runtime validation. See `docs/maps/DE_DUST2_SURFACE_ANALYSIS.md` for the current counts and limitations.


## Local BSP/WAD3 texture extraction

`tools/extract_goldsrc_textures.py` extracts embedded GoldSrc BSP v30 miptextures and uncompressed WAD3 type-0x43 miptextures into local TGA files. It preserves masked-texture transparency (palette index 255), records source hashes and texture provenance in `texture_manifest.json`, and gives embedded BSP textures precedence over WAD entries with the same name. Compressed or unsupported WAD entries are skipped; malformed supported entries are rejected. Source BSP/WAD files are never modified.

Example (local-only output):

```bash
python tools/extract_goldsrc_textures.py de_dust2.bsp \
  --expected-sha256 15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286 \
  --wad halflife.wad --wad decals.wad --wad cs_dust.wad \
  --output ReferenceLocal/Textures
```

Generated textures and manifests are local reference/import inputs, not distributable project assets. Verify rights before redistribution. This analyzer does not itself build a Unity scene; the separate local OBJ/MTL exporter, clipnode exporter, and guarded Unity Editor builder provide those steps.


## Verified de_dust2 local conversion result

The approved source BSP was re-read from the recovered reference artifact and its SHA-256 matched the approved value. The current local pipeline produced:

- 43 OBJ/MTL model pairs, representing all 43 BSP models.
- 5,383 exported faces and 6,555 exported vertices.
- 44 required TGA textures: 15 embedded in the BSP and all 29 external WAD slots resolved; zero missing texture names.
- 84 MTL albedo texture references across the model exports; every referenced TGA path resolves.
- The world-model OBJ bounds match the source BSP render-vertex bounds after the documented 0.0254 m scale and axis conversion.
- The entity manifest contains 42 inline brush-model entity references, 40 spawn entities, and 2 bomb-target entities.

The output was kept outside GitHub in the local-only import package. This verifies source extraction and conversion, not the Unity Editor import or final production scene. Brush-model entity pivots/origins/angles are preserved and checked; this approved source has zero model pivots and no entity origin/angle transforms, so the preview builder places all 42 inline submodels at identity. The builder attaches metadata to all inline entities, world MeshColliders for preview inspection, and additional MeshColliders to the 10 trigger-only func_breakable models so weapon raycasts are blocked by them. func_illusionary remains non-solid. The original clipnode query, not these MeshColliders, is the player movement collision. Unity scene generation and C# execution remain pending.


## Inline brush submodels in the local preview

The approved Dust2 source audit confirms that all 43 BSP model records have a zero model-origin vector and all 42 inline brush-model entities omit `origin`, `angles`, and `angle`. The preview builder therefore uses identity placement for this specific source only and refuses to build if a future manifest contains a non-zero pivot or entity transform. It imports the 42 inline submodels as separate visual objects; the two `func_bomb_target` and two `func_buyzone` renderers are hidden because they are trigger volumes. Other `func_illusionary` and `func_breakable` geometry is shown for reference, but no breakable behavior or brush collision is implemented.

The preview builder adds render-mesh MeshColliders to model_00 world geometry for inspection and static MeshColliders to inline `func_breakable` models for weapon-raycast obstruction. `func_illusionary` remains non-solid, and bombsite/buy-zone trigger renderers are hidden. It also attaches a separate `CSMGoldSrcBspCollisionWorld` query component loaded from the local `collision_hulls.bytes` asset. `CSMPlayerController` now selects standing/crouched hull traces, multi-plane slide movement, 18 GU step attempts, and 2 GU ground categorization when this component is present. The Unity Editor is not available in the current development environment; the scene has not been generated or inspected in Unity, and no C# compilation or Play Mode movement test has been performed.


## Local import package validation

After exporting the OBJ/MTL models and extracting the referenced TGA textures, run `tools/validate_dust2_import_package.py`. It checks source-hash agreement, model/face/vertex counts, model and entity identity transforms, texture dimensions and masked alpha, every MTL texture path, and the collision binary header/model roots against the source analysis. It writes a local `import_manifest.json` containing hashes for the generated files. It does not import assets into Unity or validate gameplay collision.

```bash
python tools/validate_dust2_import_package.py \
  --analysis /path/to/de_dust2.analysis.json \
  --texture-manifest /path/to/ReferenceLocal/Textures/texture_manifest.json \
  --entity-manifest /path/to/ReferenceLocal/Models/entity_manifest.json \
  --models-dir /path/to/ReferenceLocal/Models \
  --textures-dir /path/to/ReferenceLocal/Textures \
  --collision-data /path/to/ReferenceLocal/collision_hulls.bytes \
  --collision-manifest /path/to/ReferenceLocal/collision_hulls_manifest.json \
  --collision-validation /path/to/ReferenceLocal/collision_trace_validation.json \
  --expected-sha256 15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286 \
  --output /path/to/ReferenceLocal/import_manifest.json
```


## GoldSrc player collision hulls

`tools/export_goldsrc_collision_hulls.py` writes a source-SHA-bound `CSMDHUL1` binary containing the BSP planes, clipnodes, and solid model roots. For de_dust2, solid collision models are worldspawn plus the 10 `func_breakable` submodels; `func_illusionary`, `func_bomb_target`, and `func_buyzone` are excluded from solid collision. Standing traces use BSP hull 1 and crouched traces use hull 3. The runtime `CSMGoldSrcBspCollisionWorld` component exposes player-center point contents and swept-hull traces, plus per-breakable collision enable/disable. Its broadphase uses the source BSP model bounds for each breakable and expands them by the active player hull plus a 1 GU safety margin; only intersecting breakable models are sent through recursive clipnode tracing. Worldspawn is always traced. This is a conservative rejection test and does not replace the original clipnode result. The local preview builder attaches it, and `CSMPlayerController` now selects standing/crouched clipnode hulls for trace-based movement when this component is present. Unity compilation and runtime behavior remain unverified.

The Python reference tracer is covered by synthetic tests. The approved local Dust2 source was also checked at all 40 player spawns: 40/40 clear and 40/40 floor-supported with standing hull 1; 40/40 clear and 40/40 floor-supported with crouched hull 3 after lowering the hull center by 18 GoldSrc units. This is static source-level validation, not a Unity Play Mode movement test. The C# component has not yet been executed in Unity.

Run the local spawn validation after producing `de_dust2.analysis.json`:

```bash
python tools/validate_dust2_collision_spawns.py /path/to/de_dust2.analysis.json \
  --output /path/to/ReferenceLocal/collision_trace_validation.json
```


## Preserved inline brush entity keyvalues

The BSP analyzer now exports each inline brush entity's original keyvalues as an ordered `properties` array, while retaining the convenience fields used by the importer. This preserves entity links and behavior parameters rather than discarding them during geometry conversion. The Unity local preview attaches `CSMGoldSrcBrushEntityMetadata` to each of the 42 inline entity objects; it exposes exact source keyvalues for later behavior adapters and does not execute guessed behavior.

For the approved Dust2 BSP, the source contains 10 `func_breakable` entities with `health=1`, `material=2`, `explodemagnitude=100`, and `spawnflags=1` (trigger-only). Their targetnames are `tgt_a` or `tgt_b`. The two `func_bomb_target` entities preserve their `target` links to those names. This is metadata preservation only: target dispatch, breakable visuals/effects, and the exact bomb-explosion trigger path remain unimplemented pending source-behavior verification.


## Ladder contents and trigger-only breakables

The analyzer now records BSP leaf contents and inline brush entities whose `skin` equals GoldSrc `CONTENTS_LADDER` (-16). The approved Dust2 source has 1,455 leaves, none with contents -16, and no inline brush entity with `skin=-16`; it therefore contains no GoldSrc ladder brush to convert. The generic `CSMLadderVolume` remains available for maps that actually use ladder brushes.

The ten Dust2 `func_breakable` entities have `spawnflags=1`, which ReGameDLL defines as `SF_BREAK_TRIGGER_ONLY`; their spawn code sets `takedamage=DAMAGE_NO`. The source importer preserves their full keyvalues and the Unity preview keeps them as raycast blockers, but does not apply bullet damage. The two bomb-target target links are also preserved. ReGameDLL's bomb-explosion target firing is guarded by `REGAMEDLL_FIXES`, so target dispatch is deliberately deferred until vanilla CS 1.6 behavior is established.
