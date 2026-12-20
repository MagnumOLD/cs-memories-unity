#!/usr/bin/env python3
"""Unit checks for the local-only de_dust2 walkable-surface analyzer."""
import importlib.util
from pathlib import Path
import tempfile
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("dust2_surfaces",ROOT/"tools/analyze_dust2_walkable_surfaces.py")
module=importlib.util.module_from_spec(spec); spec.loader.exec_module(module)
polygon=[(0.0,0.0,0.0),(16.0,0.0,0.0),(16.0,16.0,0.0),(0.0,16.0,0.0)]
normal,area,center=module.polygon_metrics(polygon,(0.0,0.0,1.0),1)
assert normal==[0.0,0.0,1.0] and area==256.0 and center==[8.0,8.0,0.0]
normal_back,_,_=module.polygon_metrics(polygon,(0.0,0.0,1.0),0)
assert normal_back==[0.0,0.0,-1.0]
assert module.polygon_metrics([(0,0,0),(1,1,1),(2,2,2)],(0,0,1),1) is None
planes=[(0.0,0.0,1.0,0.0,2)]
clipnodes=[(0,-1,-2)]
assert module.clip_contents((0.0,0.0,1.0),planes,clipnodes,0)==-1
assert module.clip_contents((0.0,0.0,-1.0),planes,clipnodes,0)==-2
assert module.standing_hull_support_gap((0.0,0.0,-35.0),planes,clipnodes,0)==2

groups=module.connected_components(5,[(0,1),(1,2),(3,4)])
assert sorted(sorted(group) for group in groups)==[[0,1,2],[3,4]]
with tempfile.TemporaryDirectory() as temp_dir:
    fake=Path(temp_dir)/"not_the_approved_map.bsp"; fake.write_bytes(b"not a BSP")
    try: module.analyze(fake)
    except ValueError as error: assert "BSP SHA-256 mismatch" in str(error)
    else: raise AssertionError("Analyzer accepted a BSP with the wrong source hash")
print("de_dust2 walkable-surface analyzer unit checks passed.")
