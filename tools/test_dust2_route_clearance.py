#!/usr/bin/env python3
"""Unit tests for sampled Dust2 corridor bottleneck windows."""
import importlib.util
import json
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


class BoundedCorridorHull:
    """Small deterministic hull fixture: a flat floor, ceiling, and 32-GU corridor."""
    def is_clear(self, point):
        x, y, z = point
        return abs(y) <= 16 and 0 < z < 120


route = {
    "median_route_waypoints_goldsrc_gu": [[0, 0, 18], [32, 0, 18]],
}
standing = BoundedCorridorHull()
crouched = BoundedCorridorHull()
summary = module.analyze_route(route, standing, crouched)
assert summary["sample_count"] == 5
assert summary["ground_supported_samples"] == 5
assert "measurements" not in summary
thresholds = summary["chokepoint_analysis"]["absolute_width_thresholds"]
assert [item["width_threshold_gu"] for item in thresholds] == [64, 96]
assert [item["multiple_of_player_hull_width"] for item in thresholds] == [2, 3]
for threshold in thresholds:
    assert threshold["supported_sample_count"] == 5
    assert len(threshold["windows"]) == 1
    window = threshold["windows"][0]
    assert window["first_sample_index"] == 0
    assert window["last_sample_index"] == 4
    assert window["sample_count"] == 5
    assert window["minimum_equivalent_corridor_width_gu"] == 64
    assert window["window_length_gu"] == 32
    assert threshold["isolated_narrow_samples"] == []

detailed = module.analyze_route(route, standing, crouched, include_measurements=True)
assert len(detailed["measurements"]) == 5
assert all(item["equivalent_corridor_width_gu"] == 64 for item in detailed["measurements"])
print("Dust2 route clearance summaries, absolute choke thresholds, and optional measurements passed.")

# Source identity and route-set guards prevent stale local clearance references.
approved_hash = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
valid_routes = {
    "map": "de_dust2",
    "source_sha256": approved_hash,
    "routes": {
        "info_player_start_to_A": {"median_route_waypoints_goldsrc_gu": [[0, 0, 18], [32, 0, 18]]},
        "info_player_start_to_B": {"median_route_waypoints_goldsrc_gu": [[0, 0, 18], [32, 0, 18]]},
        "info_player_deathmatch_to_A": {"median_route_waypoints_goldsrc_gu": [[0, 0, 18], [32, 0, 18]]},
        "info_player_deathmatch_to_B": {"median_route_waypoints_goldsrc_gu": [[0, 0, 18], [32, 0, 18]]},
    },
}
module.validate_route_reference(valid_routes, approved_hash)
for invalid, message in (
    ({**valid_routes, "source_sha256": "0" * 64}, "hash"),
    ({**valid_routes, "map": "de_inferno"}, "map"),
    ({**valid_routes, "routes": {"only_one": valid_routes["routes"]["info_player_start_to_A"]}}, "routes"),
):
    try:
        module.validate_route_reference(invalid, approved_hash)
    except ValueError:
        pass
    else:
        raise AssertionError(f"Invalid route reference was accepted ({message})")
bad_waypoints = json.loads(json.dumps(valid_routes))
bad_waypoints["routes"]["info_player_start_to_A"]["median_route_waypoints_goldsrc_gu"] = [[0, 0]]
try:
    module.validate_route_reference(bad_waypoints, approved_hash)
except ValueError:
    pass
else:
    raise AssertionError("Malformed route waypoint was accepted")
print("Dust2 route-reference provenance and shape checks passed.")
