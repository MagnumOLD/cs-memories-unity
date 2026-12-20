# de_dust2 — World-model stair and ramp surface inventory

## Result

The approved, unchanged GoldSrc BSP v30 was scanned directly. Its SHA-256 was verified as:

`15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286`

| Inventory | Count |
|---|---:|
| Upward-facing world-model render polygons | 1,680 |
| Centers clear and supported by standing hull within 18 GU | 619 |
| Horizontal tread candidates | 799 |
| Tread centers clear and supported by standing hull | 506 |
| Connected flat-floor surface patches | 49 |
| Faces in those flat-floor patches | 277 |
| Inclined ramp-face candidates | 158 |
| Ramp centers clear and supported by standing hull | 108 |
| Coplanar supported ramp surface clusters | 22 |
| Faces in those ramp clusters | 59 |
| Stair-like geometric clusters | 14 |
| Faces included in stair-like clusters | 87 |
| Stair tread centers clear and supported by standing hull | 40

These counts add a source-derived surface inventory to the existing route and player-hull clearance references. They do **not** mean that all candidates are confirmed walkable stairs or ramps.

## Method

- Read GoldSrc BSP v30 planes, vertices, edges, surfedges, faces, texinfo, textures, and world-model face range directly.
- Verify the source SHA-256 before parsing.
- Calculate each polygon's outward-facing normal, area, centroid, and bounds in original GoldSrc coordinates.
- Keep upward-facing world-model polygons with normal Z at least 0.55 and area at least 16 GU².
- Mark ramp-face candidates when normal Z is 0.70–0.985, area is at least 128 GU², and the texture is not sky.
- First require the face center to pass the standing-hull support check. Then group those supported horizontal faces when neighboring centers differ by 4–24 GU in elevation, their projected bounds are within 3 GU, and their centers are within 96 GU. A candidate cluster requires at least three faces and 12 GU of total elevation range.
- For each candidate face center, place the standing GoldSrc hull origin 36 GU above the render surface. Count a center as supported only if that point is clear and a solid collision-hull sample is found within 18 GU directly below it.

## Important limitations

- Render polygons are not the GoldSrc player collision clip hull. An upward-facing render surface may be decorative, obstructed, or otherwise non-walkable.
- The numeric counts in this document were generated before the full-footprint refinement and are center-only results. The analyzer now performs a separate nine-point player-footprint support check; those updated counts still need to be regenerated from the approved local BSP before they can replace the existing table.
- Inline brush-model faces are excluded because their entity origins and angles must be applied before world-space analysis. Their local geometry needs a separate transform-aware pass.
- Stair clusters are geometric candidates. Broad landings, ledges, and nearby stepped geometry can create false positives. The largest detected candidate contains nine tread faces across 128 GU of elevation; its detailed coordinates remain local-only.
- Ramp candidates include sloped terrain and other inclined upward-facing surfaces; they are not yet classified by GoldSrc's actual movement slope rules. The 108 supported face centers form 22 coplanar/adjacent candidate patches (59 faces); the largest patch contains 12 faces.
- The analysis does not measure rendered visibility, live player traversal, or gameplay timing.

## Reproduction

Keep the original BSP and detailed output local-only:

```bash
python tools/analyze_dust2_walkable_surfaces.py /path/to/de_dust2.bsp -o /path/to/local/de_dust2_WalkableSurfaceReference.json
python tools/test_dust2_walkable_surfaces.py
```

The generated JSON includes exact source-derived polygon coordinates, bounds, normals, texture names, and candidate clusters. It must not be committed to the public repository. Use it as a local measurement reference, then cross-check candidate stairs and ramps against the original collision hull before creating project-owned geometry and collision.

This inventory does not complete the full route, choke-point, stair, ramp, and clearance measurement task. It narrows the next collision-hull cross-check and geometry-authoring work.
