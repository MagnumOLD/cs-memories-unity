#!/usr/bin/env python3
"""Trace GoldSrc render-BSP sightlines from median route samples to bombsites."""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import struct
from pathlib import Path

EXPECTED_SHA256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"


def get_lump(raw, index):
    offset, size = struct.unpack_from("<ii", raw, 4 + index * 8)
    if size == 0:
        return b""
    if offset < 124 or size < 0 or offset + size > len(raw):
        raise ValueError(f"Invalid BSP lump {index}")
    return raw[offset:offset + size]


class RenderBSP:
    def __init__(self, path: Path):
        raw = path.read_bytes()
        self.sha256 = hashlib.sha256(raw).hexdigest()
        if self.sha256 != EXPECTED_SHA256:
            raise ValueError(f"BSP SHA-256 mismatch: {self.sha256}")
        if struct.unpack_from("<i", raw)[0] != 30:
            raise ValueError("Expected GoldSrc BSP v30")
        self.planes = list(struct.iter_unpack("<3ffi", get_lump(raw, 1)))
        self.nodes = list(struct.iter_unpack("<i2h3h3h2H", get_lump(raw, 5)))
        self.leaves = list(struct.iter_unpack("<ii3h3h2H4B", get_lump(raw, 10)))
        self.clipnodes = list(struct.iter_unpack("<i2h", get_lump(raw, 9)))
        model = list(struct.iter_unpack("<9f7i", get_lump(raw, 14)))[0]
        self.root = model[9]
        self.standing_hull_root = model[10]

    def contents(self, point):
        node = self.root
        depth = 0
        while node >= 0:
            if depth > 128:
                raise ValueError("Render BSP traversal exceeded safe depth")
            plane_index, front, back, *_ = self.nodes[node]
            nx, ny, nz, distance, _ = self.planes[plane_index]
            side = point[0] * nx + point[1] * ny + point[2] * nz - distance
            node = front if side >= 0 else back
            depth += 1
        return self.leaves[-1 - node][0]

    def ground_support_gap(self, point, max_drop=64, step=1):
        for drop in range(step, max_drop + 1, step):
            candidate = (point[0], point[1], point[2] - drop)
            node = self.standing_hull_root
            depth = 0
            while node >= 0:
                if depth > 128:
                    raise ValueError("Standing clip-hull traversal exceeded safe depth")
                plane_index, front, back = self.clipnodes[node]
                nx, ny, nz, distance, _ = self.planes[plane_index]
                side = candidate[0] * nx + candidate[1] * ny + candidate[2] * nz - distance
                node = front if side >= 0 else back
                depth += 1
            if node == -2:
                return drop
        return None

    def trace_clear(self, start, end):
        def walk(node, a, b, depth=0):
            if depth > 128:
                raise ValueError("Render BSP trace exceeded safe depth")
            if node < 0:
                return self.leaves[-1 - node][0] != -2
            plane_index, front, back, *_ = self.nodes[node]
            nx, ny, nz, distance, _ = self.planes[plane_index]
            d1 = a[0] * nx + a[1] * ny + a[2] * nz - distance
            d2 = b[0] * nx + b[1] * ny + b[2] * nz - distance
            epsilon = 1e-5
            if abs(d1) < epsilon:
                d1 = epsilon if d2 >= 0 else -epsilon
            if abs(d2) < epsilon:
                d2 = epsilon if d1 >= 0 else -epsilon
            if d1 > 0 and d2 > 0:
                return walk(front, a, b, depth + 1)
            if d1 < 0 and d2 < 0:
                return walk(back, a, b, depth + 1)
            fraction = d1 / (d1 - d2)
            midpoint = tuple(a[i] + (b[i] - a[i]) * fraction for i in range(3))
            near, far = (front, back) if d1 > 0 else (back, front)
            return walk(near, a, midpoint, depth + 1) and walk(far, midpoint, b, depth + 1)

        return walk(self.root, start, end)


def sample_path(points, spacing=32.0):
    samples = []
    for start, end in zip(points, points[1:]):
        length = math.dist(start, end)
        divisions = max(1, math.ceil(length / spacing))
        for index in range(divisions):
            fraction = index / divisions
            samples.append(tuple(start[i] + (end[i] - start[i]) * fraction for i in range(3)))
    samples.append(tuple(points[-1]))
    return samples


def bombsite_targets(site, bsp):
    low = site["goldsrc_bounds"]["min"]
    high = site["goldsrc_bounds"]["max"]
    center_x = (low[0] + high[0]) * 0.5
    center_y = (low[1] + high[1]) * 0.5
    eye_z = low[2] + 53
    offset_x = (high[0] - low[0]) * 0.25
    offset_y = (high[1] - low[1]) * 0.25
    candidates = [
        (center_x, center_y, eye_z),
        (center_x - offset_x, center_y, eye_z),
        (center_x + offset_x, center_y, eye_z),
        (center_x, center_y - offset_y, eye_z),
        (center_x, center_y + offset_y, eye_z),
    ]
    if bsp.contents(candidates[0]) == -2:
        raise ValueError(f"Bombsite {site['id']} center eye point is in solid")
    return [point for point in candidates if bsp.contents(point) != -2]


def visibility_windows(checks):
    windows = []
    start_index = None
    for index, item in enumerate(checks + [{"visible": False}]):
        if item["visible"] and start_index is None:
            start_index = index
        elif not item["visible"] and start_index is not None:
            run = checks[start_index:index]
            windows.append({
                "first_sample_index": start_index,
                "last_sample_index": index - 1,
                "visible_sample_count": len(run),
                "center_visible_sample_count": sum(item["center_visible"] for item in run),
                "first_position_goldsrc_gu": run[0]["position"],
                "last_position_goldsrc_gu": run[-1]["position"],
            })
            start_index = None
    return windows


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bsp", type=Path)
    parser.add_argument("routes", type=Path)
    parser.add_argument("layout", type=Path)
    parser.add_argument("-o", "--output", type=Path, required=True)
    args = parser.parse_args()

    bsp = RenderBSP(args.bsp)
    routes = json.loads(args.routes.read_text(encoding="utf-8"))["routes"]
    layout = json.loads(args.layout.read_text(encoding="utf-8"))
    sites = {site["id"]: bombsite_targets(site, bsp) for site in layout["bomb_sites"]}
    results = {}
    for route_key, route in routes.items():
        site_id = route_key.rsplit("_", 1)[1]
        targets = sites[site_id]
        checks = []
        for position in sample_path(route["median_route_waypoints_goldsrc_gu"], 32.0):
            eye = (position[0], position[1], position[2] + 17)
            center_visible = bsp.trace_clear(eye, targets[0])
            visible_count = sum(bsp.trace_clear(eye, target) for target in targets)
            support_gap = bsp.ground_support_gap(position)
            grounded = support_gap is not None and support_gap <= 18
            checks.append({
                "position": [round(value, 2) for value in position],
                "visible": visible_count > 0,
                "center_visible": center_visible,
                "ground_support_gap_gu": support_gap,
                "ground_supported": grounded,
            })
        grounded_checks = [item for item in checks if item["ground_supported"]]
        grounded_visible = [item for item in grounded_checks if item["visible"]]
        grounded_windows = visibility_windows([
            {
                "visible": item["visible"] and item["ground_supported"],
                "center_visible": item["center_visible"] and item["ground_supported"],
                "position": item["position"],
            }
            for item in checks
        ])
        results[route_key] = {
            "sample_count": len(checks),
            "ground_supported_samples": len(grounded_checks),
            "unsupported_or_airborne_samples": len(checks) - len(grounded_checks),
            "samples_with_any_site_sightline": sum(item["visible"] for item in checks),
            "ground_supported_visible_samples": len(grounded_visible),
            "airborne_or_unsupported_visible_samples": sum(item["visible"] and not item["ground_supported"] for item in checks),
            "samples_with_center_sightline": sum(item["center_visible"] for item in checks),
            "ground_supported_center_visible_samples": sum(item["center_visible"] for item in grounded_checks),
            "ground_supported_visibility_windows": grounded_windows,
        }

    output = {
        "schema_version": 1,
        "map": "de_dust2",
        "source_sha256": bsp.sha256,
        "method": {
            "trace": "Recursive segment traversal through original render BSP nodes/leaves; solid leaf contents block the ray.",
            "route_sample_spacing_gu": 32,
            "route_eye_offset_gu": 17,
            "ground_support_tolerance_gu": 18,
            "ground_support_probe_step_gu": 1,
            "site_target_eye_height": "bombsite floor +53 GU",
            "target_points_per_site": 5,
            "world_only": True,
        },
        "limitations": [
            "Static world BSP only; transparent surfaces and dynamic brush entities are not separately modeled.",
            "Five target samples per site can miss narrow visible slivers.",
            "Route centerlines are provisional graph paths, not verified player trajectories; many samples are not ground-supported.",
            "This is a geometric ray test, not a rendered-image or player-to-player visibility test.",
        ],
        "summary": results,
    }
    args.output.write_text(json.dumps(output, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(results, indent=2))


if __name__ == "__main__":
    main()
