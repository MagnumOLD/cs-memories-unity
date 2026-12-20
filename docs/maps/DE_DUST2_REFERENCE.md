# de_dust2 — Reference Baseline

## Purpose and status

This is the first map for Counter-Strike: Memories. No other map is to enter production until de_dust2 is complete and has reached the agreed quality.

The measurements below are **provisional catalog-reported bounds**, not yet verified directly against the original Counter-Strike 1.6 BSP. They are sufficient to establish the expected order of magnitude and unit conversion, but not to lay out rooms, corridors, elevations, spawns, or bombsites.

## Current reference values

| Property | GoldSrc units | Unity metres | Status |
|---|---:|---:|---|
| Overall X extent | 4864 | 123.5456 | Provisional |
| Overall Y extent | 5600 | 142.2400 | Provisional |
| Overall Z extent | 960 | 24.3840 | Provisional |
| World scale | 1 GU | 0.0254 | Existing project convention |

Conversion: `1 GoldSrc unit = 0.0254 metres`, consistent with the project's established Unity scale of `1 Unity unit = 1 metre`.

Public map catalogs report the original de_dust2 bounds as 4864 × 5600 × 960 GoldSrc units. A separate catalog's de_dust2-derived map metadata reports the same bounds. These are secondary references and must not be treated as a substitute for reading the original map's actual BSP bounds and entities.

## What is not verified yet

Do not infer any of the following from the overall bounds:

- Whether the map origin is centered or offset, and the exact world-space minimum/maximum coordinates.
- Exact room, corridor, doorway, stair, ramp, platform, wall, and ceiling dimensions.
- Elevation changes and the playable vertical envelope.
- T and CT spawn coordinates and orientations.
- A and B bombsite trigger bounds and plantable surfaces.
- Buy-zone bounds, ladders, doors, breakables, and other map entities.
- Exact route lengths, sightlines, timings, and cover positions.
- Original texture, material, sky, and lighting assignments.

No guessed or generic blockout may be described as a faithful de_dust2 recreation.

## Original BSP reference already supplied

The project owner previously supplied the original working `de_dust2.bsp` reference. The earlier inspection recorded:

| Property | Previously recorded value |
|---|---:|
| File size | 2,057,288 bytes |
| SHA-256 | `15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286` |
| BSP version | 30 (GoldSrc) |
| Texture entries | 44 |
| Vertices | 6,555 |
| Faces | 5,383 |
| Models | 43 |
| T/CT spawn entities | 20 |
| Bomb target entities | 2 |

Two copies supplied at the time were reported byte-identical. These are historical inspection results, not a fresh run of the current parser. The binary reference is not currently mounted in the active development workspace, so the exact coordinate bounds, full entity records, brush model geometry, and collision hull data still need to be re-extracted and checked against the recorded SHA-256 before they are treated as verified current measurements. Do not ask the owner to upload the same file again unless recovery options have been exhausted and the missing binary is genuinely blocking.

The read-only extraction and Unity OBJ export workflow is documented in [BSP_ANALYSIS_TOOL.md](BSP_ANALYSIS_TOOL.md). The original BSP and extracted proprietary assets stay outside this public repository.

- Use the local reference to measure BSP bounds, brush geometry, entity origins, spawn angles, bombsite and buy-zone volumes, and gameplay-critical spatial relationships.
- Record measurements and derived coordinates in this document or a focused companion data file, clearly marking each value as directly extracted, independently cross-checked, or provisional.
- Create new project geometry, materials, textures, and decorative assets for distribution. Do not commit the original BSP, WADs, extracted textures, or other proprietary files.

## Production sequence

1. Verify the source map's actual bounds and establish its coordinate-to-Unity transform.
2. Extract and record gameplay-critical entities and spatial measurements.
3. Build the matching structural geometry and collision.
4. Configure spawn points, buy zones, bombsites, and match integration.
5. Add project-owned materials, textures, sky, lighting, and environment details without changing the layout.
6. Validate geometry and key measurements against the local reference; runtime gameplay comparison remains owner-controlled.

## References

- CS16Forge map entry for a de_dust2-derived CS 1.6 map, which reports 4864 × 5600 × 960 units: https://cs16forge.com/maps/de/de_dust2_hns/
- CS Nation map catalog also lists 4864 × 5600 × 960 as the original de_dust2 dimensions in entries for derivative maps: https://csnation.net/maps/de-dust2-xmas
- Project scale and fidelity decisions: `docs/APPROVED_PROJECT_DECISIONS.md` and `docs/PROJECT_ROADMAP.md`.

These catalog entries are secondary sources. The original BSP remains the required measurement authority for exact geometry.
