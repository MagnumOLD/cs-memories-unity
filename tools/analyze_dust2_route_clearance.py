#!/usr/bin/env python3
"""Measure sampled route cross-section clearance in a GoldSrc BSP v30 map."""
from __future__ import annotations
import argparse
import hashlib
import json
import math
import struct
from pathlib import Path

EXPECTED_SHA256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
LUMP_NAMES = ("entities", "planes", "textures", "vertices", "visibility", "nodes", "texinfo", "faces", "lighting", "clipnodes", "leaves", "marksurfaces", "edges", "surfedges", "models")


def read_collision_data(path: Path):
    raw = path.read_bytes()
    digest = hashlib.sha256(raw).hexdigest()
    if digest != EXPECTED_SHA256:
        raise ValueError(f"BSP SHA-256 mismatch: {digest}")
    version, = struct.unpack_from("<i", raw, 0)
    if version != 30:
        raise ValueError(f"Expected GoldSrc BSP v30, got {version}")
    lumps = {}
    for index, name in enumerate(LUMP_NAMES):
        offset, size = struct.unpack_from("<ii", raw, 4 + index * 8)
        if offset < 124 or size < 0 or offset + size > len(raw):
            if size == 0 and offset == 0:
                lumps[name] = b""
                continue
            raise ValueError(f"Invalid {name} lump range")
        lumps[name] = raw[offset:offset + size]
    planes = list(struct.iter_unpack("<3ffi", lumps["planes"]))
    clipnodes = list(struct.iter_unpack("<i2h", lumps["clipnodes"]))
    models = list(struct.iter_unpack("<9f7i", lumps["models"]))
    if not models:
        raise ValueError("BSP has no world model")
    return digest, planes, clipnodes, models


class ClipHull:
    def __init__(self, planes, clipnodes, root: int):
        if root < 0 or root >= len(clipnodes):
            raise ValueError(f"Invalid world clip-hull root: {root}")
        self.planes, self.clipnodes, self.root = planes, clipnodes, root

    def contents(self, point):
        node = self.root
        depth = 0
        while node >= 0:
            if depth > 128:
                raise ValueError("Clipnode traversal exceeded safe depth")
            plane_index, child_front, child_back = self.clipnodes[node]
            nx, ny, nz, distance, _ = self.planes[plane_index]
            side = point[0] * nx + point[1] * ny + point[2] * nz - distance
            node = child_front if side >= 0 else child_back
            depth += 1
        return node

    def is_clear(self, point):
        return self.contents(point) != -2  # GoldSrc CONTENTS_SOLID


def sample_polyline(points, spacing: float):
    samples = []
    for start, end in zip(points, points[1:]):
        delta = [end[i] - start[i] for i in range(3)]
        length = math.sqrt(sum(value * value for value in delta))
        divisions = max(1, math.ceil(length / spacing))
        for step in range(divisions):
            fraction = step / divisions
            samples.append(tuple(start[i] + delta[i] * fraction for i in range(3)))
    samples.append(tuple(points[-1]))
    return samples


def contiguous_center_clearance(standing_hull, point, perpendicular, sign, max_distance=256, step=2):
    clearance = 0
    for distance in range(step, max_distance + 1, step):
        candidate = (point[0] + perpendicular[0] * sign * distance,
                     point[1] + perpendicular[1] * sign * distance, point[2])
        if not standing_hull.is_clear(candidate):
            break
        if ground_support_gap(standing_hull, candidate, max_drop=18, step=1) is None:
            break
        clearance = distance
    return clearance


def ground_support_gap(standing_hull, point, max_drop=64, step=1):
    for drop in range(step, max_drop + 1, step):
        candidate = (point[0], point[1], point[2] - drop)
        if not standing_hull.is_clear(candidate):
            return drop
    return None


def vertical_headroom(standing_hull, point, max_rise=512, step=2):
    last_clear_rise = 0
    for rise in range(step, max_rise + 1, step):
        candidate = (point[0], point[1], point[2] + rise)
        if not standing_hull.is_clear(candidate):
            return last_clear_rise + 72
        last_clear_rise = rise
    return None


def cumulative_route_distances(samples):
    distances = [0.0]
    for previous, current in zip(samples, samples[1:]):
        distances.append(distances[-1] + math.dist(previous, current))
    return distances


def build_chokepoint_windows(measurements, width_threshold_gu, max_gap_gu=12):
    if width_threshold_gu is None:
        return [], []
    narrow = [item for item in measurements
              if item["standing_clear"] and item["ground_support_gap_gu"] is not None
              and item["ground_support_gap_gu"] <= 18
              and item["equivalent_corridor_width_gu"] <= width_threshold_gu]
    groups = []
    current = []
    for item in narrow:
        if current and (item["sample_index"] != current[-1]["sample_index"] + 1
                        or item["distance_along_route_gu"] - current[-1]["distance_along_route_gu"] > max_gap_gu):
            groups.append(current)
            current = []
        current.append(item)
    if current:
        groups.append(current)
    windows, isolated = [], []
    for group in groups:
        if len(group) == 1:
            isolated.append(group[0])
            continue
        widths = [item["equivalent_corridor_width_gu"] for item in group]
        headrooms = [item["vertical_headroom_gu"] for item in group if item["vertical_headroom_gu"] is not None]
        narrowest = min(group, key=lambda item: item["equivalent_corridor_width_gu"])
        windows.append({
            "first_sample_index": group[0]["sample_index"],
            "last_sample_index": group[-1]["sample_index"],
            "first_distance_along_route_gu": group[0]["distance_along_route_gu"],
            "last_distance_along_route_gu": group[-1]["distance_along_route_gu"],
            "window_length_gu": round(group[-1]["distance_along_route_gu"] - group[0]["distance_along_route_gu"], 2),
            "sample_count": len(group),
            "minimum_equivalent_corridor_width_gu": min(widths),
            "median_equivalent_corridor_width_gu": sorted(widths)[len(widths)//2],
            "minimum_vertical_headroom_gu": min(headrooms) if headrooms else None,
            "first_position_goldsrc_gu": group[0]["point_goldsrc_gu"],
            "last_position_goldsrc_gu": group[-1]["point_goldsrc_gu"],
            "narrowest_sample": narrowest,
        })
    return windows, isolated


def analyze_route(route, standing_hull, crouched_hull, include_measurements=False):
    waypoints = route["median_route_waypoints_goldsrc_gu"]
    if len(waypoints) < 2:
        raise ValueError("A route must contain at least two waypoints")
    samples = sample_polyline(waypoints, spacing=8.0)
    sample_distances = cumulative_route_distances(samples)
    measurements = []
    for index, point in enumerate(samples):
        if index == 0:
            dx, dy = waypoints[1][0] - waypoints[0][0], waypoints[1][1] - waypoints[0][1]
        elif index == len(samples) - 1:
            dx, dy = waypoints[-1][0] - waypoints[-2][0], waypoints[-1][1] - waypoints[-2][1]
        else:
            dx = samples[index + 1][0] - samples[index - 1][0]
            dy = samples[index + 1][1] - samples[index - 1][1]
        horizontal_length = math.hypot(dx, dy)
        if horizontal_length < 1e-6:
            continue
        perpendicular = (-dy / horizontal_length, dx / horizontal_length)
        standing_clear = standing_hull.is_clear(point)
        crouched_clear = crouched_hull.is_clear(point)
        left = contiguous_center_clearance(standing_hull, point, perpendicular, 1) if standing_clear else 0
        right = contiguous_center_clearance(standing_hull, point, perpendicular, -1) if standing_clear else 0
        measurements.append({
            "sample_index": index,
            "distance_along_route_gu": round(sample_distances[index], 2),
            "point_goldsrc_gu": [round(value, 2) for value in point],
            "standing_clear": standing_clear,
            "crouched_clear": crouched_clear,
            "left_center_clearance_gu": left,
            "right_center_clearance_gu": right,
            "equivalent_corridor_width_gu": left + right + 32,
            "ground_support_gap_gu": ground_support_gap(standing_hull, point) if standing_clear else None,
            "vertical_headroom_gu": vertical_headroom(standing_hull, point) if standing_clear else None,
        })
    ground_supported = [item for item in measurements
                        if item["standing_clear"] and item["ground_support_gap_gu"] is not None
                        and item["ground_support_gap_gu"] <= 18]
    standing_samples = ground_supported
    widths = sorted(item["equivalent_corridor_width_gu"] for item in standing_samples)

    def percentile(fraction):
        return widths[round((len(widths) - 1) * fraction)] if widths else None

    narrowest = sorted(standing_samples, key=lambda item: item["equivalent_corridor_width_gu"])
    width_p10 = percentile(0.10)
    choke_windows, isolated_narrow_samples = build_chokepoint_windows(measurements, width_p10)
    absolute_thresholds = []
    for threshold, multiple in ((64, 2), (96, 3)):
        abs_windows, abs_isolated = build_chokepoint_windows(measurements, threshold)
        supported_count = sum(item["standing_clear"] and item["ground_support_gap_gu"] is not None
            and item["ground_support_gap_gu"] <= 18 and item["equivalent_corridor_width_gu"] <= threshold
            for item in measurements)
        absolute_thresholds.append({"width_threshold_gu": threshold, "multiple_of_player_hull_width": multiple,
            "supported_sample_count": supported_count, "windows": abs_windows,
            "isolated_narrow_samples": abs_isolated})
    headroom_samples = [item for item in standing_samples if item["vertical_headroom_gu"] is not None]
    headrooms = sorted(item["vertical_headroom_gu"] for item in headroom_samples)
    lowest_headroom = min(headroom_samples, key=lambda item: item["vertical_headroom_gu"]) if headroom_samples else None
    result = {
        "sample_count": len(measurements),
        "standing_clear_samples": sum(item["standing_clear"] for item in measurements),
        "crouched_clear_samples": sum(item["crouched_clear"] for item in measurements),
        "ground_supported_samples": len(ground_supported),
        "unsupported_or_airborne_samples": len(measurements) - len(ground_supported),
        "ground_support_coverage": round(len(ground_supported) / len(measurements), 4) if measurements else 0.0,
        "clearance_scope": "Ground-supported samples only; not a continuous grounded route measurement.",
        "equivalent_corridor_width_gu": {
            "min": min(widths) if widths else None,
            "p10": percentile(0.10),
            "median": percentile(0.50),
            "p90": percentile(0.90),
        },
        "vertical_headroom_gu": {
            "min": min(headrooms) if headrooms else None,
            "p10": headrooms[round((len(headrooms) - 1) * 0.10)] if headrooms else None,
            "median": headrooms[round((len(headrooms) - 1) * 0.50)] if headrooms else None,
            "p90": headrooms[round((len(headrooms) - 1) * 0.90)] if headrooms else None,
            "unbounded_within_probe_samples": sum(item["vertical_headroom_gu"] is None for item in standing_samples),
        },
        "probe_saturated_samples": sum(item["left_center_clearance_gu"] == 256 or item["right_center_clearance_gu"] == 256 for item in ground_supported),
        "chokepoint_analysis": {
            "relative_p10": {"width_percentile": 10, "width_threshold_gu": width_p10,
                "window_merge_max_gap_gu": 12, "windows": choke_windows,
                "isolated_narrow_samples": isolated_narrow_samples},
            "absolute_width_thresholds": absolute_thresholds,
        },
        "narrowest_sample": narrowest[0] if narrowest else None,
        "lowest_headroom_sample": lowest_headroom,
    }
    if include_measurements:
        result["measurements"] = measurements
    return result


def validate_route_reference(route_data, source_sha256):
    """Reject stale or unrelated route references before measuring clearances."""
    if route_data.get("map") != "de_dust2":
        raise ValueError("Route reference is not for de_dust2")
    if route_data.get("source_sha256") != source_sha256:
        raise ValueError("Route reference and BSP hashes differ")
    routes = route_data.get("routes")
    expected = {
        "info_player_start_to_A",
        "info_player_start_to_B",
        "info_player_deathmatch_to_A",
        "info_player_deathmatch_to_B",
    }
    if not isinstance(routes, dict) or set(routes) != expected:
        raise ValueError("Route reference must contain exactly the four CT/T-to-A/B routes")
    for key, route in routes.items():
        waypoints = route.get("median_route_waypoints_goldsrc_gu")
        if not isinstance(waypoints, list) or len(waypoints) < 2:
            raise ValueError(f"Route {key} has fewer than two waypoints")
        for point in waypoints:
            if (not isinstance(point, list) or len(point) != 3
                    or any(not isinstance(value, (int, float)) or not math.isfinite(value) for value in point)):
                raise ValueError(f"Route {key} contains an invalid GoldSrc waypoint")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bsp", type=Path, help="Approved local original de_dust2 BSP")
    parser.add_argument("routes", type=Path, help="Project route-reference JSON")
    parser.add_argument("-o", "--output", type=Path, required=True)
    parser.add_argument("--include-measurements", action="store_true", help="Include every sampled cross-section in the output JSON")
    args = parser.parse_args()
    digest, planes, clipnodes, models = read_collision_data(args.bsp)
    standing_root, crouched_root = models[0][10], models[0][12]
    standing_hull = ClipHull(planes, clipnodes, standing_root)
    crouched_hull = ClipHull(planes, clipnodes, crouched_root)
    route_data = json.loads(args.routes.read_text(encoding="utf-8"))
    validate_route_reference(route_data, digest)
    result = {
        "schema_version": 2,
        "map": "de_dust2",
        "source_sha256": digest,
        "method": {
            "route_sampling_spacing_gu": 8,
            "lateral_sampling_step_gu": 2,
            "maximum_lateral_probe_gu": 256,
            "vertical_probe_step_gu": 2,
            "maximum_vertical_probe_gu": 512,
            "ground_support_probe_step_gu": 1,
            "maximum_ground_support_probe_gu": 64,
            "ground_support_tolerance_gu": 18,
            "standing_hull_height_gu": 72,
            "standing_player_hull": 1,
            "crouched_player_hull": 3,
            "world_hull_1_root": standing_root,
            "world_hull_3_root": crouched_root,
            "player_hull_width_gu": 32,
            "chokepoint_width_thresholds_gu": [64, 96],
            "chokepoint_relative_percentile": 10,
            "chokepoint_window_merge_max_gap_gu": 12,
        },
        "limitations": [
            "Equivalent width is 32 GU standing-player hull width plus contiguous left/right travel available to the player-hull center; it is a sampled estimate, not a direct polygon-to-polygon measurement.",
            "Headroom is estimated by moving the standing hull upward in 2 GU increments from the route sample; the result is the last safe offset plus 72 GU hull height, not a direct ceiling-surface measurement.",
            "Width and headroom summaries use only samples with standing-hull ground support within 18 GU; the provisional centerline itself is not a continuous grounded trajectory.",
            "Dynamic func_breakable models, jumps, ladders, floor-following corrections, and player movement are not simulated.",
            "Route centerlines are provisional median graph paths, not verified player trajectories.",
            "Relative p10 windows identify each route's sampled narrowest sections; 64 GU and 96 GU absolute thresholds are 2x and 3x the standing hull width.",
            "The lateral probe is capped at 256 GU on each side; widths at that ceiling are lower bounds rather than exact corridor widths.",
        ],
        "routes": {key: analyze_route(value, standing_hull, crouched_hull, include_measurements=args.include_measurements)
                   for key, value in route_data["routes"].items()},
    }
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({key: {
        "ground_supported_samples": value["ground_supported_samples"],
        "equivalent_corridor_width_gu": value["equivalent_corridor_width_gu"],
    } for key, value in result["routes"].items()}, indent=2))


if __name__ == "__main__":
    main()
