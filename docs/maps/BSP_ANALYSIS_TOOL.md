# GoldSrc BSP v30 analysis tool

`tools/analyze_goldsrc_bsp.py` is a read-only, dependency-free parser for the
GoldSrc BSP v30 structure used by Counter-Strike 1.6.

## Usage

```bash
python tools/analyze_goldsrc_bsp.py /path/to/de_dust2.bsp
```

It writes `de_dust2.analysis.json` beside the input unless `--output` is used.
The JSON contains raw GoldSrc vertex coordinates, face polygons and texture
references, model face ranges, entity key/value data, player spawn entities,
bomb-target entities, and vertex bounds.

## Important boundaries

- The parser never modifies the BSP.
- It does not convert axes or units; raw coordinates remain authoritative.
- It does not infer brush volumes, collision hulls, visibility, navigation, or
  final Unity scene setup from vertex bounds alone.
- Entity-based spawn and bomb-target summaries are only as complete as the
  entity lump. Some gameplay volumes are brush models referenced by entities;
  those need to be resolved against model face ranges and BSP geometry in the
  next extraction step.
- Output is analysis data, not a finished or faithful Unity map.

## Validation

`tools/test_bsp_parser.py` builds a tiny synthetic BSP v30 fixture in memory
and checks header handling, face-to-edge-to-vertex reconstruction, texture
lookup, model ranges, and spawn entity parsing. It does not claim to validate
the original de_dust2 BSP itself.
