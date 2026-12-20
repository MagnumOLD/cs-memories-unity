#!/usr/bin/env python3
"""Unit checks for the local-only de_dust2 walkable-surface analyzer."""
import importlib.util
from pathlib import Path
import tempfile
from goldsrc_hull_trace import trace_hull
from dust2_footprint_support import render_contents_with_normal, standing_hull_footprint_support, point_has_upward_support
ROOT=Path(__file__).resolve().parents[1]
TOOL=ROOT/"tools/analyze_dust2_walkable_surfaces.py"
spec=importlib.util.spec_from_file_location("dust2_surfaces",TOOL)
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

# Nine standing collision-hull center positions must follow a sloped face plane.
slope_normal=(-0.25,0.0,0.9682458366)
slope_distance=16.0*abs(slope_normal[0])+16.0*abs(slope_normal[1])+36.0*abs(slope_normal[2])
slope_planes=[(*slope_normal,slope_distance,2)]
slope_nodes=[(0,-1,-2)]
assert module.standing_hull_surface_support_gap((0.0,0.0,0.0),slope_normal,slope_planes,slope_nodes,0)==1
slope=module.standing_hull_nine_position_support((0.0,0.0,0.0),slope_normal,slope_planes,slope_nodes,0)
assert slope["supported"] and slope["supported_point_count"]==9
assert slope["support_gaps_gu"]==[1]*9

# GoldSrc PM_WalkMove can climb an 18-GU step, but not a 19-GU step.
def stair_trace(step_top):
    step_planes=[(1.0,0.0,0.0,0.0,0),(0.0,0.0,1.0,36.0,2),(0.0,0.0,1.0,step_top,2)]
    step_nodes=[(0,2,1),(1,-1,-2),(2,-1,-2)]
    return lambda start,end: trace_hull(step_planes,step_nodes,0,start,end)
lower={"normal":[0.0,0.0,1.0],"center_goldsrc_gu":[-4.0,0.0,0.0]}
upper18={"normal":[0.0,0.0,1.0],"center_goldsrc_gu":[4.0,0.0,18.0]}
upper19={"normal":[0.0,0.0,1.0],"center_goldsrc_gu":[4.0,0.0,19.0]}
step18=module.simulate_step_transition(lower,upper18,stair_trace(54.0))
step19=module.simulate_step_transition(lower,upper19,stair_trace(55.0))
assert step18["reachable"] and step18["movement_modes"]["step"]==1
assert not step19["reachable"]


render_nodes=[(0,-1,-2,0,0,0,0,0,0,0,0)]
leaves=[(-1,0,(0,0,0),(0,0,0),0,0,0,0,0,0,0,0),(-2,0,(0,0,0),(0,0,0),0,0,0,0,0,0,0,0)]
contents,normal=render_contents_with_normal((0,0,-1),planes,render_nodes,leaves,0)
assert contents==-2 and normal==(0.0,0.0,1.0)
flat_footprint=standing_hull_footprint_support((0,0,0),planes,render_nodes,leaves,0)
assert flat_footprint["supported"] and flat_footprint["supported_point_count"]==9
wall_planes=[(1.0,0.0,0.0,0.0,0)]
wall_nodes=[(0,-1,-2,0,0,0,0,0,0,0,0)]
wall_leaves=[(-1,0,(0,0,0),(0,0,0),0,0,0,0,0,0,0,0),(-2,0,(0,0,0),(0,0,0),0,0,0,0,0,0,0,0)]
assert point_has_upward_support(-1,0,0,wall_planes,wall_nodes,wall_leaves,0) is None

ramp_a={"face_index":1,"normal":[0.0,0.8,0.6],"center_goldsrc_gu":[0.0,0.0,0.0],
         "bounds_goldsrc_gu":{"min":[0.0,0.0,0.0],"max":[16.0,16.0,8.0]},"standing_hull_center_supported":True,"standing_hull_nine_position_supported":True}
ramp_b={"face_index":2,"normal":[0.0,0.8,0.6],"center_goldsrc_gu":[24.0,0.0,0.0],
         "bounds_goldsrc_gu":{"min":[16.0,0.0,0.0],"max":[32.0,16.0,8.0]},"standing_hull_center_supported":True,"standing_hull_nine_position_supported":True}
ramp_c={"face_index":3,"normal":[0.0,0.8,0.6],"center_goldsrc_gu":[400.0,0.0,0.0],
         "bounds_goldsrc_gu":{"min":[392.0,0.0,0.0],"max":[408.0,16.0,8.0]},"standing_hull_center_supported":True,"standing_hull_nine_position_supported":False}
clusters=module.cluster_ramp_faces([ramp_a,ramp_b,ramp_c])
assert len(clusters)==1 and clusters[0]["face_count"]==2
assert 'clipnodes=list(struct.iter_unpack("<i2h",lump(raw,9)))' in TOOL.read_text(encoding="utf-8")
assert "standing_hull_root=models[0][10]" in TOOL.read_text(encoding="utf-8")

flat_faces=[]
for index,x in enumerate((0.0,24.0,48.0,400.0)):
    flat_faces.append({"face_index":index,"center_goldsrc_gu":[x,0.0,32.0],
      "bounds_goldsrc_gu":{"min":[x-12.0,0.0,32.0],"max":[x+12.0,16.0,32.0]}})
flat_clusters=module.cluster_flat_surfaces(flat_faces)
assert len(flat_clusters)==1 and flat_clusters[0]["face_count"]==3

groups=module.connected_components(5,[(0,1),(1,2),(3,4)])
assert sorted(sorted(group) for group in groups)==[[0,1,2],[3,4]]
with tempfile.TemporaryDirectory() as temp_dir:
    fake=Path(temp_dir)/"not_the_approved_map.bsp"; fake.write_bytes(b"not a BSP")
    try: module.analyze(fake)
    except ValueError as error: assert "BSP SHA-256 mismatch" in str(error)
    else: raise AssertionError("Analyzer accepted a BSP with the wrong source hash")
print("de_dust2 walkable-surface analyzer unit checks passed.")
