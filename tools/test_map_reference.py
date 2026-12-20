#!/usr/bin/env python3
"""Check verified de_dust2 BSP bounds and GoldSrc-to-Unity unit conversion.

This verifies recorded source measurements and scale arithmetic. It does not
compile Unity, build the production map, or run gameplay tests.
"""
import ast
from pathlib import Path
import json
import math
import re

ROOT = Path(__file__).resolve().parents[1]
doc = (ROOT / "docs/maps/DE_DUST2_REFERENCE.md").read_text(encoding="utf-8")
scale_source = (ROOT / "Assets/_Project/Scripts/Player/GoldSrcMovementConstants.cs").read_text(encoding="utf-8")
layout = json.loads((ROOT / "Assets/_Project/Data/Maps/de_dust2_ReferenceLayout.json").read_text(encoding="utf-8"))
routes = json.loads((ROOT / "Assets/_Project/Data/Maps/de_dust2_RouteReference.json").read_text(encoding="utf-8"))

units = re.search(r"public const float UnitsPerMeter\s*=\s*([0-9.]+)f;", scale_source)
if not units:
    raise AssertionError("Project GoldSrc world-scale constant is missing")
for token in (
    "StandingHullHeight = 72f",
    "CrouchingHullHeight = 36f",
    "PlayerHalfWidth = 16f",
    "StepHeight = 18f",
    "StandingViewOffset = 53f",
    "CrouchingViewOffset = 30f",
):
    assert token in scale_source, f"Player-scale baseline is missing: {token}"

units_per_meter = float(units.group(1))
meters_per_unit = 1.0 / units_per_meter
assert math.isclose(meters_per_unit, 0.0254, rel_tol=0, abs_tol=1e-8)


def assert_table_row(section: str, axis: str, values: tuple[str, ...]) -> None:
    start = doc.index(section)
    tail = doc[start:]
    pattern = r"\|\s*" + re.escape(axis) + r"\s*\|\s*" + r"\s*\|\s*".join(
        re.escape(value) for value in values
    ) + r"\s*\|"
    if not re.search(pattern, tail):
        raise AssertionError(f"Missing or incorrect {section} row for axis {axis}: {values}")


world_section = "**World-model bounds**"
vertex_section = "**Render-vertex bounds**"
for axis, values in {
    "X": ("-2816", "2048", "4864", "123.5456"),
    "Y": ("-1664", "3936", "5600", "142.2400"),
    "Z": ("-320", "640", "960", "24.3840"),
}.items():
    assert_table_row(world_section, axis, values)

for axis, values in {
    "X": ("-2816", "2048", "4864", "123.5456"),
    "Y": ("-1664", "3904", "5568", "141.4272"),
    "Z": ("-192", "640", "832", "21.1328"),
}.items():
    assert_table_row(vertex_section, axis, values)

for extent, units_value, metres_value in (
    ("X", 4864.0, 123.5456),
    ("Y", 5600.0, 142.24),
    ("Z", 960.0, 24.384),
):
    assert math.isclose(units_value * meters_per_unit, metres_value, rel_tol=0, abs_tol=1e-4)

for marker in (
    "freshly re-read by the current BSP parser",
    "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286",
    "No guessed or generic blockout",
    "Runtime gameplay testing remains owner-controlled",
    "Player-scale baseline for map clearance",
):
    assert marker.lower() in doc.lower(), f"Reference verification note missing: {marker}"

assert layout["source"]["sha256"] == "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
assert len(layout["spawns"]["counter_terrorists"]) == 20
assert len(layout["spawns"]["terrorists"]) == 20
for group in layout["spawns"].values():
    for spawn in group:
        gx, gy, gz = spawn["goldsrc_origin"]
        expected_position = (gx * 0.0254, gz * 0.0254, gy * 0.0254)
        for actual, expected_value in zip(spawn["unity_position_m"], expected_position):
            assert math.isclose(actual, expected_value, rel_tol=0, abs_tol=1e-6)
        assert math.isclose(
            spawn["unity_yaw_degrees"], 90.0 - spawn["goldsrc_angles"][1],
            rel_tol=0, abs_tol=1e-6
        )

assert {site["id"] for site in layout["bomb_sites"]} == {"A", "B"}
assert {zone["team"] for zone in layout["buy_zones"]} == {"Terrorists", "CounterTerrorists"}
for volume in layout["bomb_sites"] + layout["buy_zones"]:
    gs_min = volume["goldsrc_bounds"]["min"]
    gs_max = volume["goldsrc_bounds"]["max"]
    expected_min = (gs_min[0] * 0.0254, gs_min[2] * 0.0254, gs_min[1] * 0.0254)
    expected_max = (gs_max[0] * 0.0254, gs_max[2] * 0.0254, gs_max[1] * 0.0254)
    for actual, expected_value in zip(volume["unity_bounds_m"]["min"], expected_min):
        assert math.isclose(actual, expected_value, rel_tol=0, abs_tol=1e-6)
    for actual, expected_value in zip(volume["unity_bounds_m"]["max"], expected_max):
        assert math.isclose(actual, expected_value, rel_tol=0, abs_tol=1e-6)

assert routes["schema_version"] == 3
assert routes["source_sha256"] == layout["source"]["sha256"]
assert routes["method"]["maximum_step_gu"] == 18
assert routes["method"]["segment_collision_sampling_gu"] == 4
assert set(routes["routes"]) == {
    "info_player_start_to_A", "info_player_start_to_B",
    "info_player_deathmatch_to_A", "info_player_deathmatch_to_B",
}
assert routes["waypoint_validation"]["waypoints_are_ground_following"] is True
assert routes["waypoint_validation"]["all_median_waypoint_polylines_within_threshold"] is True
assert routes["waypoint_validation"]["maximum_median_waypoint_polyline_error_percent"] <= 5.0
route_builder = ROOT / "tools/build_dust2_grounded_routes.py"
ast.parse(route_builder.read_text(encoding="utf-8"))
assert routes["graph_summary"]["all_spawns_reachable_to_both_sites"] is True
assert routes["graph_summary"]["node_count"] == 34458
for route in routes["routes"].values():
    audit = route["ground_support_audit"]
    assert audit["unsupported_samples"] == 0
    assert audit["ground_supported_within_16_gu"] == audit["sample_count"]
    assert route["reachable_spawn_count"] == 20
    assert route["distance_range_m"][0] <= route["median_distance_m"] <= route["distance_range_m"][1]
    assert len(route["median_route_waypoints_goldsrc_gu"]) >= 2
    points=route["median_route_waypoints_goldsrc_gu"]
    polyline_m=sum(math.dist(points[i-1],points[i]) for i in range(1,len(points)))*0.0254
    assert math.isclose(polyline_m,route["median_waypoint_polyline_distance_m"],rel_tol=0,abs_tol=0.01)
    assert math.isclose(polyline_m-route["median_distance_m"],route["median_waypoint_polyline_difference_m"],rel_tol=0,abs_tol=0.02)
    assert abs(route["median_waypoint_polyline_difference_percent"]) <= routes["waypoint_validation"]["median_waypoint_polyline_error_threshold_percent"]
    assert audit["sample_spacing_gu"] == 4
    for point in route["median_route_waypoints_goldsrc_gu"]:
        assert len(point) == 3 and all(math.isfinite(float(v)) for v in point)


clearance = json.loads((ROOT / "Assets/_Project/Data/Maps/de_dust2_CorridorClearanceReference.json").read_text(encoding="utf-8"))
clearance_tool = ROOT / "tools/analyze_dust2_route_clearance.py"
ast.parse(clearance_tool.read_text(encoding="utf-8"))
assert clearance["source_sha256"] == layout["source"]["sha256"]
assert clearance["method"]["standing_player_hull"] == 1
assert clearance["method"]["crouched_player_hull"] == 3
assert clearance["method"]["route_sampling_spacing_gu"] == 8
assert clearance["method"]["ground_support_tolerance_gu"] == 18
assert clearance["method"]["vertical_probe_step_gu"] == 2
assert "ground_support_gap(standing_hull, candidate, max_drop=18, step=1)" in clearance_tool.read_text(encoding="utf-8")
assert "sample_polyline(waypoints, spacing=8.0)" in clearance_tool.read_text(encoding="utf-8")
assert "def contiguous_center_clearance(standing_hull, point, perpendicular, sign, max_distance=256, step=2):" in clearance_tool.read_text(encoding="utf-8")\nassert "chokepoint_analysis" in clearance_tool.read_text(encoding="utf-8")\nassert "distance_along_route_gu" in clearance_tool.read_text(encoding="utf-8")
assert "def vertical_headroom(standing_hull, point, max_rise=512, step=2):" in clearance_tool.read_text(encoding="utf-8")
assert clearance["method"]["lateral_sampling_step_gu"] == 2
assert set(clearance["routes"]) == set(routes["routes"])
for route_key, result in clearance["routes"].items():
    assert result["sample_count"] > 0
    assert result["standing_clear_samples"] == result["sample_count"]
    assert result["crouched_clear_samples"] == result["sample_count"]
    assert result["ground_supported_samples"] == result["sample_count"]
    assert result["unsupported_or_airborne_samples"] == 0
    assert result["ground_support_coverage"] == round(result["ground_supported_samples"] / result["sample_count"], 4)
    widths = result["equivalent_corridor_width_gu"]
    assert widths["min"] <= widths["p10"] <= widths["median"] <= widths["p90"]
    assert widths["min"] >= 32
    headroom = result["vertical_headroom_gu"]
    assert headroom["min"] >= 72
    assert headroom["min"] <= headroom["p10"] <= headroom["median"] <= headroom["p90"]
    assert headroom["unbounded_within_probe_samples"] == 0
    low_point = result["lowest_headroom_sample"]["point_goldsrc_gu"]
    assert len(low_point) == 3 and all(math.isfinite(float(value)) for value in low_point)
    point = result["narrowest_sample"]["point_goldsrc_gu"]
    assert len(point) == 3 and all(math.isfinite(float(value)) for value in point)


spawn_builder = (ROOT / "Assets/_Project/Editor/CSMDust2GameplayLayoutBuilder.cs").read_text(encoding="utf-8")
assert "StandingHullHeight * 0.5f - 1f" in spawn_builder
assert "playerRootPosition.y -=" in spawn_builder
player_controller = (ROOT / "Assets/_Project/Scripts/Player/CSMPlayerController.cs").read_text(encoding="utf-8")
match_player = (ROOT / "Assets/_Project/Scripts/Match/CSMMatchPlayer.cs").read_text(encoding="utf-8")
bomb_objective = (ROOT / "Assets/_Project/Scripts/Match/CSMBombObjective.cs").read_text(encoding="utf-8")
hostage = (ROOT / "Assets/_Project/Scripts/Match/CSMHostage.cs").read_text(encoding="utf-8")
match_manager = (ROOT / "Assets/_Project/Scripts/Match/CSMMatchManager.cs").read_text(encoding="utf-8")
assert "public Vector3 CollisionCenter" in player_controller
assert "public Vector3 CollisionCenter" in match_player
assert "site.Contains(p.CollisionCenter)" in match_manager
assert "site.Contains(player.CollisionCenter)" in bomb_objective
assert "Vector3.Distance(player.CollisionCenter,transform.position)" in bomb_objective
assert "Vector3.Distance(player.CollisionCenter,transform.position)" in hostage


sightlines = json.loads((ROOT / "Assets/_Project/Data/Maps/de_dust2_SightlineReference.json").read_text(encoding="utf-8"))
sightline_tool = ROOT / "tools/analyze_dust2_route_sightlines.py"
ast.parse(sightline_tool.read_text(encoding="utf-8"))
assert sightlines["source_sha256"] == layout["source"]["sha256"]
assert sightlines["method"]["route_sample_spacing_gu"] == 32
assert sightlines["method"]["ground_support_tolerance_gu"] == 18
assert sightlines["method"]["route_eye_offset_gu"] == 17
assert sightlines["method"]["target_points_per_site"] == 5
assert set(sightlines["summary"]) == set(routes["routes"])
for route_key, result in sightlines["summary"].items():
    assert result["sample_count"] > 0
    assert result["ground_supported_samples"] == result["sample_count"]
    assert result["unsupported_or_airborne_samples"] == 0
    assert 0 <= result["ground_supported_visible_samples"] <= result["ground_supported_samples"]
    assert result["airborne_or_unsupported_visible_samples"] == 0
    assert 0 <= result["samples_with_center_sightline"] <= result["samples_with_any_site_sightline"] <= result["sample_count"]
    windows = result["ground_supported_visibility_windows"]
    assert sum(window["visible_sample_count"] for window in windows) == result["ground_supported_visible_samples"]
    for window in windows:
        assert window["first_sample_index"] <= window["last_sample_index"]
        assert len(window["first_position_goldsrc_gu"]) == 3
        assert len(window["last_position_goldsrc_gu"]) == 3

print("de_dust2 verified BSP bounds, layout coordinates, route references, player-hull corridor clearance, route sightline data and GoldSrc-to-Unity conversions passed.")
print("This checks recorded data and arithmetic only; it does not compile Unity or test gameplay.")
