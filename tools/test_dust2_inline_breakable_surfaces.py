#!/usr/bin/env python3
"""Unit tests for source-hull nine-position checks on Dust2 breakable brushes."""
import importlib.util, sys, tempfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]; TOOLS=ROOT/"tools"
sys.path.insert(0,str(TOOLS))
spec=importlib.util.spec_from_file_location("dust2_inline",TOOLS/"analyze_dust2_inline_breakable_surfaces.py")
module=importlib.util.module_from_spec(spec); spec.loader.exec_module(module)

def bounded_platform_hull(extent):
    planes=[(1.,0,0,-extent,0),(1.,0,0,extent,0),(0,1.,0,-extent,0),(0,1.,0,extent,0),(0,0,1.,36.,2)]
    nodes=[(0,1,-1),(1,-1,2),(2,3,-1),(3,-1,4),(4,-1,-2)]
    return planes,nodes

planes,nodes=bounded_platform_hull(32.)
full=module.nine_position_support((0.,0.,0.),(0.,0.,1.),planes,nodes,0)
assert full["supported"] and full["supported_position_count"]==9
assert full["support_gaps_gu"]==[1]*9
slope_normal=(-0.25,0.0,0.9682458366)
slope_support_distance=16.0*abs(slope_normal[0])+36.0*abs(slope_normal[2])
slope_planes=[(*slope_normal,slope_support_distance,2)]
slope_nodes=[(0,-1,-2)]
slope=module.nine_position_support((0.,0.,0.),slope_normal,slope_planes,slope_nodes,0)
assert slope["supported"] and slope["supported_position_count"]==9
assert slope["support_gaps_gu"]==[1]*9

planes,nodes=bounded_platform_hull(10.)
partial=module.nine_position_support((0.,0.,0.),(0.,0.,1.),planes,nodes,0)
assert not partial["supported"] and partial["supported_position_count"]==1
assert partial["support_gaps_gu"]==[1]+[None]*8
with tempfile.TemporaryDirectory() as directory:
    fake=Path(directory)/"wrong.bsp"; fake.write_bytes(b"not a BSP")
    try: module.analyze(fake)
    except ValueError as error: assert "BSP SHA-256 mismatch" in str(error)
    else: raise AssertionError("Analyzer accepted a BSP with the wrong source hash")
print("Dust2 inline breakable surface analyzer unit checks passed.")
