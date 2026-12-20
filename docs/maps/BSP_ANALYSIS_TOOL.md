# GoldSrc BSP v30 analysis and geometry export

`tools/analyze_goldsrc_bsp.py` reads a GoldSrc BSP v30 file without modifying it.
It writes a JSON report containing raw GoldSrc vertex coordinates, face
polygons, texture references and dimensions, texinfo vectors, model face
ranges, and entity data.

`tools/export_goldsrc_bsp_obj.py` converts the world model (model 0) from that
JSON report into Wavefront OBJ/MTL. It converts GoldSrc coordinates to Unity
metres using 1 GU = 0.0254 m and maps GoldSrc Z-up to Unity Y-up. It reverses
polygon winding to account for the handedness change and calculates texture
UVs from BSP texinfo vectors.

## Usage

```bash
python tools/analyze_goldsrc_bsp.py /path/to/de_dust2.bsp
python tools/export_goldsrc_bsp_obj.py /path/to/de_dust2.analysis.json
```

The generated OBJ can be imported as a model asset in Unity. MTL entries are
neutral placeholders only; they are not extracted original textures and must
be replaced by project-owned materials and textures.

## Boundaries

- The source BSP remains unchanged and must stay local-only.
- The exporter currently emits world model 0. Brush submodels such as doors and
  objective volumes are reported in model/entity data but are not yet assembled
  into independent scene objects.
- Collision hulls, visibility, navigation, lighting, and special surface
  behavior require separate processing; the OBJ is structural render geometry,
  not a finished playable map.
- Runtime gameplay testing remains owner-controlled.
- Tests use a synthetic BSP fixture and do not claim to validate the original
  de_dust2 file.
