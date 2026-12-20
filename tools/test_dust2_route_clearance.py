#!/usr/bin/env python3
"""Unit tests for sampled Dust2 corridor bottleneck windows."""
import importlib.util
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("route_clearance",ROOT/"tools/analyze_dust2_route_clearance.py")
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
points=[(0,0,0),(3,4,0),(3,4,12)]
assert module.cumulative_route_distances(points)==[0.0,5.0,17.0]
def sample(i,d,width,supported=True,headroom=80):
 return {"sample_index":i,"distance_along_route_gu":d,"standing_clear":True,
  "ground_support_gap_gu":1 if supported else None,"equivalent_corridor_width_gu":width,
  "vertical_headroom_gu":headroom,"point_goldsrc_gu":[d,0,36]}
measurements=[sample(0,0,80),sample(1,8,60),sample(2,16,56),sample(3,24,62),
              sample(4,32,90),sample(5,40,60),sample(6,48,58,False)]
windows,isolated=module.build_chokepoint_windows(measurements,62)
assert len(windows)==1 and len(isolated)==1
assert windows[0]["first_sample_index"]==1 and windows[0]["last_sample_index"]==3
assert windows[0]["sample_count"]==3 and windows[0]["minimum_equivalent_corridor_width_gu"]==56
assert windows[0]["window_length_gu"]==16 and windows[0]["minimum_vertical_headroom_gu"]==80
assert isolated[0]["sample_index"]==5
assert module.build_chokepoint_windows(measurements,None)==([],[])
print("Dust2 route chokepoint analysis unit checks passed.")
