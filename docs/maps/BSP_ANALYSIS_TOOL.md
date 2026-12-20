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
python tools/export_goldsrc_bsp_obj.py /path/to/de_dust2.analysis.json -o Assets/_Project/Art/Maps/de_dust2/ReferenceLocal
```

The exporter writes a folder named after the analysis file. MTL files contain
neutral placeholders only. They do not contain original texture pixels; replace
them with independently created project-owned materials and textures.

## Transform limitation

The analysis report includes GoldSrc collision plane/clipnode records and the
per-model roots for hulls 1, 2, and 3. This preserves the source collision tree
for subsequent hull extraction; it does not yet convert the trees into Unity
colliders or claim that render geometry is a correct player collision hull.

The exporter also writes spawn, bomb-target, and inline brush-model entity
records into the manifest so scene setup can consume the exact extracted values.

The Unity Editor menu `Counter-Strike Memories/Build de_dust2 Local Reference
Preview` imports the ignored local `ReferenceLocal/model_00.obj` and creates a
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
