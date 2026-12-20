# de_dust2 — Reproducible Reference Pipeline

## Purpose

Use one repeatable local command to regenerate the source analysis, face-lighting/material audit, OBJ/MTL reference geometry, entity manifest, and integrity manifest from the approved original BSP. This replaces repeated manual command sequences and makes each output traceable to the exact approved source.

## Command

```bash
python tools/build_dust2_reference_pipeline.py /path/to/de_dust2.bsp \
  --output /local/path/de_dust2_reference \
  --texture-dir /local/path/Textures
```

The BSP SHA-256 is pinned to `15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286`. The pipeline refuses a different source. Omit `--texture-dir` only when texture pixel references are not available; geometry and metadata export still runs.

## Outputs

- `de_dust2.analysis.json`: validated source geometry, entities, collision tree, textures and models.
- `de_dust2_lighting_reference.json`: per-face material assignment, 16-GU lightmap extents, active light styles, RGB sample ranges, sky name and original light entities.
- `Models/model_XX.obj/.mtl`: all 43 BSP models with source texture-coordinate mapping.
- `Models/entity_manifest.json`: brush entities, spawns, objective metadata and source model bounds.
- `pipeline_manifest.json`: source hash and SHA-256 of key generated outputs.

## Lighting audit semantics

GoldSrc face lightmap extents are derived from face vertices and the two texinfo vectors using 16-GU luxels. Each active style contributes one RGB sample plane. The analyzer verifies the referenced byte range in the BSP lighting lump and reports invalid offsets. Faces with `lightofs=-1` are correctly recorded as unlit.

### Approved Dust2 source audit

The approved BSP was independently checked against the pinned SHA-256. The face-lighting calculation produced:

| Measurement | Source result |
|---|---:|
| BSP faces | 5,383 |
| Faces with light samples | 4,002 |
| Faces without light samples (`lightofs=-1`) | 1,381 |
| Lighting lump | 502,962 bytes |
| RGB luxel samples referenced by lit faces | 170,017 |
| Invalid face light-sample ranges | 0 |
| Texture names used by faces | 36 |
| Active light styles | Style 0 only |
| Faces using multiple light styles | 0 |
| World sky name | `des` |
| Lighting entities | 1 `light_environment` + 11 `light` |

This establishes that Dust2's static face lighting can be reconstructed from a single active light style without style blending. The 1,381 faces without samples are not arbitrary gaps: 1,356 use the special `sky` texture and 25 use `aaatrigger`; all other face textures have static light samples. These special faces must not be assigned invented lightmap values or treated as ordinary opaque surfaces. The largest measured face lightmap extent is 16 × 17 luxels. Exact per-face sample offsets remain available from the source audit; the final Unity lightmap presentation and skybox are still unimplemented and unverified.

This is source-data extraction, not a Unity lightmap importer or a finished lighting solution. It does not recreate GoldSrc radiosity, animated styles, entity lighting, dynamic lights, sky rendering, or final material appearance. Those require a later Unity-side implementation and visual review.

## Parallel work packages now made repeatable

1. Geometry and entity extraction — existing BSP parser/exporter.
2. Material and lighting reference — new face-level lighting audit, independent of geometry export.
3. Gameplay layout and collision references — existing source-measured layout, collision, grounded route, clearance and sightline tools.
4. Integration — one manifest binds outputs to the same pinned BSP hash.

The first three analyses can be regenerated independently; the wrapper executes them in one deterministic order and fails fast on source/hash or lighting-range errors.

## Asset and test boundaries

All outputs derived from the proprietary original BSP/WADs are local-only. Do not commit generated geometry, original texture pixels, BSP/WAD files, or local Unity preview scenes. Only source code, tests, and methodology documentation belong in the public repository.

Automated Python tests and CI static checks are permitted. Unity Editor compilation, preview-scene generation, visual inspection, Play Mode, and live comparison against CS 1.6 remain separate checks; the owner-controlled gameplay tests are not run by this pipeline.


## Local Unity scene assembly

After the local reference textures have been extracted into the ignored Unity reference folder, run the single reproducible pipeline directly into that folder:

```bash
python tools/build_dust2_reference_pipeline.py /local/path/de_dust2.bsp \
  --output Assets/_Project/Art/Maps/de_dust2/ReferenceLocal \
  --texture-dir Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/Textures
```

In addition to the analysis and OBJ/MTL references, this now creates `Lightmaps/lightmap_atlas.rgb`, `Lightmaps/lightmap_atlas.json`, and `Lightmaps/models_mesh.json`. The latter preserves every face corner of all 43 BSP models with matching original UV0 and source-derived UV2; the Unity Editor importer uses it rather than relying on OBJ importer vertex ordering. All generated files remain local-only.

1. Run **Counter-Strike Memories → Build de_dust2 Local Reference Preview**.
2. Run **Counter-Strike Memories → Validate de_dust2 Local Reference Preview** and resolve any missing model, collider, entity metadata, or texture assignment before continuing.
3. Run **Counter-Strike Memories → Build de_dust2 Production Scene**. It creates a local `CSMMatchRules.asset` when needed, promotes the validated map root into `Assets/_Project/Scenes/de_dust2.unity`, and invokes the existing source-measured gameplay-layout builder.
4. Run **Counter-Strike Memories → Validate de_dust2 Production Scene**.

The production-scene builder refuses to overwrite an existing scene. Both generated scenes and all original-derived imports are local-only; `de_dust2.unity` is excluded from Git because its mesh and texture references point to local proprietary-derived assets. The builder checks world mesh/collider pairing, textured material slots, all 42 inline entities, 10 trigger-only breakables, both bomb-target links, 40 spawns, both bombsites, both buy zones, C4 objective, and match-manager references.

Breakable brush bounds are serialized with their source entity metadata and automatically restored into the collision world's broadphase when the map scene initializes. This avoids losing the broadphase optimization when the preview root is promoted or the production scene is reopened.

These are Editor assembly instructions, not a claim that the Unity scene has already been generated. Unity Editor execution and visual/runtime verification remain pending.

## Source lightmap atlas export

`tools/build_goldsrc_lightmap_atlas.py` combines the pinned BSP's RGB light-sample lump with the face-level lighting audit. It packs one chart per lit face into a deterministic RGB24 atlas, adds a one-luxel dilated border, and writes per-face corner UV2 coordinates in a JSON sidecar. The tool rejects mismatched BSP/audit hashes, unsupported multi-style faces, invalid sample ranges, and face-corner coordinates outside their source chart.

`tools/build_dust2_unity_mesh_package.py` joins the full BSP analysis with the atlas sidecar and writes a per-model geometry package. `CSMDust2LightmapMeshImporter` consumes it in the Unity Editor, builds separate meshes for all 43 BSP models with face-corner-aligned UV0/UV2, creates local project-owned GoldSrc lightmapped materials, preserves full-strength diffuse texture/color/tiling, recognizes GoldSrc `{` masked textures as alpha-cutout surfaces, and exports neutral white diffuse material coefficients instead of introducing an arbitrary 0.8 tint, and retains transparent material modes, imports both raw and decoded lightmap textures as linear assets, and records pinned BSP provenance and aggregate counts on the map root. Unlit faces retain the `(-1, -1)` UV2 sentinel and the shader bypasses lightmap sampling for those faces. This deliberately bypasses OBJ vertex reordering and keeps each face's UV2 tied to the exact source corner.

The preview and production-scene validators now require source-hash-bound world-mesh metadata and a complete UV2 channel on every world and inline brush-model mesh. The package schema 3 checks all 43 model ranges against the pinned source; it also rejects unexpected source totals (5,383 faces / 4,002 lit faces), verifies every corner of every unlit face uses the `(-1, -1)` no-lightmap sentinel, and preserves each face's original `TEX_SPECIAL` flag and source texture name. Local materials retain those flags and a texture-family marker (sky, water, masked, animated) without inventing their final rendering behavior. The shader bypasses static lightmap sampling on `TEX_SPECIAL` surfaces; the owner-defined sky presentation and any specialized water/animation rendering remain future work. The map material shader multiplies diffuse color by the decoded static GoldSrc lightmap, reproducing the source multiplicative lightmap path. A separate static directional sun is built from the original BSP `light_environment` keyvalues; it does not animate and is retained for dynamic scene objects. The source lightmap already contains static shadows, so the map shader does not apply the sun shadowmap a second time. This does not yet recreate radiosity from scratch, dynamic lightmaps, animated lightstyles, the original sky renderer, or final visual fidelity; those require subsequent implementation and review. The RGB, JSON, mesh, and texture outputs remain local-only alongside the proprietary BSP and must not be committed or redistributed.


## GoldSrc lightmap rendering reference

The exported RGB atlas intentionally preserves raw BSP samples. The integrated `decode_goldsrc_lightmap.py` step creates a separate linear RGB24 texture using the Xash3D reference profile (`gamma=1.0`, `texgamma=2.2`, style 0 scale 264, overbright disabled): each raw byte is gamma-mapped through the source lookup, multiplied by the style scale, shifted right by seven, and clamped. The raw atlas remains unchanged and both outputs are source-hash-bound. These are explicit Xash3D reference defaults, not a claim that every retail CS 1.6 build used identical display settings. The Xash3D renderer reference builds a surface lightmap by applying its texture-gamma lookup to each RGB sample, multiplying by the active lightstyle value, accumulating the results, then converting to 8-bit output with a right shift and clamp. Its gamma table is generated as `floor(255 * (sample / 255)^(texGamma / gamma))`, with engine-side parameter bounds; the accumulated output is `min(sum(gammaMappedSample * lightstyleValue) >> 7, 255)` per channel. Its static lightmap pass is blended multiplicatively with the diffuse texture; the overbright path changes the blend operation and applies an additional factor. Dynamic lights are rebuilt separately at runtime.

Relevant renderer source:
- `R_BuildLightMap`: https://github.com/FWGS/xash3d/blob/master/engine/client/gl_rsurf.c#L3280-L3357
- `R_BlendLightmaps`: https://github.com/FWGS/xash3d/blob/master/engine/client/gl_rsurf.c#L3618-L3718
- Gamma table and `TextureToTexGamma`: https://github.com/FWGS/xash3d/blob/master/engine/client/gamma.c
- Gamma rebuild entry point: https://github.com/FWGS/xash3d/blob/master/engine/client/gl_rmain.c

This is a renderer-source reference from Xash3D, not proof that every detail matches the original retail CS 1.6 renderer. Dust2's BSP audit has only light style 0, so animated lightstyle channels are absent, but gamma conversion, style scaling, overbright behavior, material blending, and dynamic lighting still matter. Keep the original raw samples intact; implement and validate the Unity renderer path separately rather than baking an assumed gamma transform into the atlas exporter.


## Route-clearance regeneration

The same pipeline also regenerates `de_dust2_CorridorClearanceReference.schema2.json` from the pinned BSP and the committed source-hash-bound route reference. The clearance analyzer now rejects a route file with a different BSP hash, wrong map name, missing/extra CT/T-to-A/B route, or malformed waypoint. This prevents an older clearance file from being mistaken for measurements of the current route centerlines.

The schema-2 output is local-only and is included in `pipeline_manifest.json` with its SHA-256. It replaces older local clearance exports; do not commit the generated file or treat historical schema-1 summary numbers as current schema-2 choke-window measurements. The pipeline requires the approved original BSP locally; it does not fetch or publish proprietary source assets.
