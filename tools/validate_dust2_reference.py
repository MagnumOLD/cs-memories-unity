#!/usr/bin/env python3
"""Validate the approved local de_dust2 BSP reference without modifying it."""
from __future__ import annotations

import argparse
import collections
import hashlib
import json
import struct
from pathlib import Path

from analyze_goldsrc_bsp import parse_bsp

EXPECTED_SHA256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
EXPECTED_COUNTS = {
    "size_bytes": 2057288, "bsp_version": 30, "vertex_count": 6555,
    "face_count": 5383, "model_count": 43, "texture_count": 44,
    "clipnode_count": 8321, "plane_count": 9582,
}
EXPECTED_WORLD_MINS = [-2816.0, -1664.0, -320.0]
EXPECTED_WORLD_MAXS = [2048.0, 3936.0, 640.0]
EXPECTED_VERTEX_MINS = [-2816.0, -1664.0, -192.0]
EXPECTED_VERTEX_MAXS = [2048.0, 3904.0, 640.0]
EXPECTED_HULL_GRAPHS = {1: (2671, 30), 2: (2492, 31), 3: (3158, 37)}
EXPECTED_CLIPNODE_SHA256 = "debb451836f165a48f3d2b47e5ccda4d03eb627f3fce995c65926fedf81f3365"


def point_contents(point, hull, report):
    models, clips, planes = report["models"], report["clipnodes"], report["planes"]
    node = models[0]["headnodes"][hull]
    steps = 0
    while node >= 0:
        steps += 1
        if steps > len(clips) + 1:
            raise ValueError("Cycle detected while tracing a BSP collision hull")
        plane_index, child_front, child_back = clips[node]
        plane = planes[plane_index]
        distance = sum(point[i] * plane[i] for i in range(3)) - plane[3]
        node = child_front if distance >= 0.0 else child_back
    return node


def hull_graph_stats(report, hull):
    clips = report["clipnodes"]
    roots = [model["headnodes"][hull] for model in report["models"]]
    visited = set()
    maximum_depth = 0
    stack = [(root, 0) for root in roots if root >= 0]
    while stack:
        node, depth = stack.pop()
        maximum_depth = max(maximum_depth, depth)
        if node < 0 or node in visited:
            continue
        visited.add(node)
        _, child_a, child_b = clips[node]
        stack.extend(((child_a, depth + 1), (child_b, depth + 1)))
    return len(visited), maximum_depth


def validate(path: Path):
    report = parse_bsp(path, EXPECTED_SHA256)
    checks = {}

    def add(name, passed, actual, expected):
        checks[name] = {"passed": bool(passed), "actual": actual, "expected": expected}

    source = report["source"]
    summary = report["summary"]
    for key, expected in EXPECTED_COUNTS.items():
        actual = source.get(key) if key in ("size_bytes", "bsp_version") else (
            len(report["clipnodes"]) if key == "clipnode_count" else
            len(report["planes"]) if key == "plane_count" else summary[key]
        )
        add(key, actual == expected, actual, expected)

    add("approved_sha256", source["sha256"] == EXPECTED_SHA256, source["sha256"], EXPECTED_SHA256)
    world = report["models"][0]
    world_bounds = {"mins": world["mins"], "maxs": world["maxs"]}
    expected_world = {"mins": EXPECTED_WORLD_MINS, "maxs": EXPECTED_WORLD_MAXS}
    add("world_model_bounds", world_bounds == expected_world, world_bounds, expected_world)
    vertex_bounds = report["vertex_bounds_goldsrc"]
    expected_vertices = {"mins": EXPECTED_VERTEX_MINS, "maxs": EXPECTED_VERTEX_MAXS}
    add("render_vertex_bounds", vertex_bounds == expected_vertices, vertex_bounds, expected_vertices)

    classes = collections.Counter(entity.get("classname", "") for entity in report["entities"])
    for classname, expected in (
        ("info_player_start", 20), ("info_player_deathmatch", 20),
        ("func_bomb_target", 2), ("func_buyzone", 2),
    ):
        add(f"{classname}_count", classes[classname] == expected, classes[classname], expected)

    clip_hash = hashlib.sha256(
        b"".join(struct.pack("<i2h", *record) for record in report["clipnodes"])
    ).hexdigest()
    add("clipnode_lump_sha256", clip_hash == EXPECTED_CLIPNODE_SHA256,
        clip_hash, EXPECTED_CLIPNODE_SHA256)

    hull_results = {}
    for hull, expected in EXPECTED_HULL_GRAPHS.items():
        actual = hull_graph_stats(report, hull)
        hull_results[str(hull)] = {"reachable_nodes": actual[0], "maximum_depth": actual[1]}
        add(f"hull_{hull}_graph", actual == expected, actual, expected)
        spawn_contents = collections.Counter(
            point_contents(spawn["origin"], hull, report)
            for spawn in report["spawn_entities"]
        )
        actual_contents = dict(spawn_contents)
        add(f"hull_{hull}_spawn_clearance", spawn_contents == {-1: 40},
            actual_contents, {"-1": 40})

    return {
        "status": "passed" if all(item["passed"] for item in checks.values()) else "failed",
        "source": source,
        "checks": checks,
        "summary": summary,
        "world_model_bounds_goldsrc": world_bounds,
        "render_vertex_bounds_goldsrc": vertex_bounds,
        "hull_graphs": hull_results,
        "spawn_count": len(report["spawn_entities"]),
        "bomb_target_count": classes["func_bomb_target"],
        "buy_zone_count": classes["func_buyzone"],
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bsp", type=Path, help="Local approved de_dust2.bsp")
    parser.add_argument("--output", type=Path, help="Optional JSON validation report")
    args = parser.parse_args()
    result = validate(args.bsp)
    rendered = json.dumps(result, indent=2)
    if args.output:
        args.output.write_text(rendered + "\n", encoding="utf-8")
    print(rendered)
    if result["status"] != "passed":
        raise SystemExit(1)


if __name__ == "__main__":
    main()
