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

After the local reference package has been extracted into its matching Unity asset paths and imported, generate the source-bound lightmap and per-face mesh sidecar directly into the ignored local Unity reference folder:

```bash
LIGHTMAP_DIR="Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/Lightmaps"
mkdir -p "$LIGHTMAP_DIR"
python tools/build_goldsrc_lightmap_atlas.py /local/path/de_dust2.bsp \
  /local/path/de_dust2_lighting_reference.json \
  --output-prefix "$LIGHTMAP_DIR/lightmap_atlas"
python tools/build_dust2_unity_mesh_package.py \
  /local/path/de_dust2.analysis.json "$LIGHTMAP_DIR/lightmap_atlas.json" \
  --output "$LIGHTMAP_DIR/world_mesh.json"
```

This creates `lightmap_atlas.rgb`, `lightmap_atlas.json`, and `world_mesh.json`. All are local-only. The mesh package preserves each source face corner explicitly, including reversed winding, original texture UV0, and the matching lightmap UV2. The Unity Editor importer builds a mesh from this data instead of relying on Unity's OBJ importer vertex ordering.

1. Run **Counter-Strike Memories → Build de_dust2 Local Reference Preview**.
2. Run **Counter-Strike Memories → Validate de_dust2 Local Reference Preview** and resolve any missing model, collider, entity metadata, or texture assignment before continuing.
3. Run **Counter-Strike Memories → Build de_dust2 Production Scene**. It creates a local `CSMMatchRules.asset` when needed, promotes the validated map root into `Assets/_Project/Scenes/de_dust2.unity`, and invokes the existing source-measured gameplay-layout builder.
4. Run **Counter-Strike Memories → Validate de_dust2 Production Scene**.

The production-scene builder refuses to overwrite an existing scene. Both generated scenes and all original-derived imports are local-only; `de_dust2.unity` is excluded from Git because its mesh and texture references point to local proprietary-derived assets. The builder checks world mesh/collider pairing, textured material slots, all 42 inline entities, 10 trigger-only breakables, both bomb-target links, 40 spawns, both bombsites, both buy zones, C4 objective, and match-manager references.

Breakable brush bounds are serialized with their source entity metadata and automatically restored into the collision world's broadphase when the map scene initializes. This avoids losing the broadphase optimization when the preview root is promoted or the production scene is reopened.

These are Editor assembly instructions, not a claim that the Unity scene has already been generated. Unity Editor execution and visual/runtime verification remain pending.

## Source lightmap atlas export

`tools/build_goldsrc_lightmap_atlas.py` combines the pinned BSP's RGB light-sample lump with the face-level lighting audit. It packs one chart per lit face into a deterministic RGB24 atlas, adds a one-luxel dilated border, and writes per-face corner UV2 coordinates in a JSON sidecar. The tool rejects mismatched BSP/audit hashes, unsupported multi-style faces, invalid sample ranges, and face-corner coordinates outside their source chart.

`tools/build_dust2_unity_mesh_package.py` joins the full BSP analysis with the atlas sidecar and writes a per-face geometry package. `CSMDust2LightmapMeshImporter` consumes it in the Unity Editor, builds the world mesh with face-corner-aligned UV0/UV2, preserves texture material slots, imports the RGB atlas as a linear texture asset, and records the pinned BSP hash and source counts on the map root. This deliberately bypasses OBJ vertex reordering and keeps each face's UV2 tied to the exact source corner.

The preview and production-scene validators now require the source-hash-bound UV2 metadata (5,383 faces / 4,002 lightmapped faces). This is mesh/UV/texture-data integration, not yet final light rendering: the importer does not assign `LightmapSettings` or reproduce GoldSrc sample decoding, radiosity, entity lights, sky rendering, or dynamic lighting. Those require a separate renderer/encoding implementation and visual review. The RGB, JSON, mesh, and texture outputs remain local-only alongside the proprietary BSP and must not be committed or redistributed.
