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
