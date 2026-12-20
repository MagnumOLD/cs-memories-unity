#!/usr/bin/env python3
"""Static checks that the one-command Dust2 pipeline includes lightmap, UV2, and route-clearance exports."""
from pathlib import Path
import sys
ROOT=Path(__file__).resolve().parents[1]
source=(ROOT/"tools/build_dust2_reference_pipeline.py").read_text(encoding="utf-8")
required=("build_goldsrc_lightmap_atlas.py","build_dust2_unity_mesh_package.py","decode_goldsrc_lightmap.py","lightmap_atlas_decoded.rgb","lightmap_atlas","models_mesh.json","atlas_prefix.with_suffix(\".rgb\")","atlas_prefix.with_suffix(\".json\")","mesh_package","analyze_dust2_route_clearance.py","--route-reference","route_clearance_schema","de_dust2_CorridorClearanceReference.schema2.json")
missing=[x for x in required if x not in source]
if missing:
 print("Dust2 reference pipeline is missing integrated outputs:",", ".join(missing)); sys.exit(1)
print("Dust2 reference pipeline integration checks passed.")
