#!/usr/bin/env python3
"""Regression audit for the approved GIGN reference player model."""
from __future__ import annotations

import argparse
import json
from pathlib import Path


def require(condition: bool, message: str, failures: list[str]) -> None:
    if not condition:
        failures.append(message)


def root_rotation(path: Path) -> list[float]:
    section = False
    in_first_frame = False
    for raw in path.read_text(encoding="utf-8").splitlines():
        line = raw.strip()
        if line == "skeleton":
            section = True
            continue
        if not section:
            continue
        if line.startswith("time "):
            if in_first_frame:
                break
            in_first_frame = True
            continue
        if in_first_frame and line and line != "end":
            fields = line.split()
            if int(fields[0]) == 0:
                return [float(v) for v in fields[4:7]]
        if in_first_frame and line == "end":
            break
    raise ValueError(f"No root pose found in {path}")


def geometry_bounds(path: Path) -> tuple[list[float], list[float]]:
    lines = path.read_text(encoding="utf-8").splitlines()
    try:
        index = lines.index("triangles") + 1
    except ValueError as exc:
        raise ValueError(f"No triangles section in {path}") from exc
    points: list[list[float]] = []
    while index < len(lines):
        material = lines[index].strip()
        index += 1
        if material == "end":
            break
        for _ in range(3):
            fields = lines[index].split()
            index += 1
            if len(fields) < 9:
                raise ValueError(f"Invalid vertex in {path}")
            points.append([float(fields[1]), float(fields[2]), float(fields[3])])
    if not points:
        raise ValueError(f"No vertices in {path}")
    columns = list(zip(*points))
    return [min(axis) for axis in columns], [max(axis) for axis in columns]


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--validation", required=True, type=Path)
    parser.add_argument("--manifest", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()

    failures: list[str] = []
    validation = json.loads(args.validation.read_text(encoding="utf-8"))
    manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
    gign_validation = next((m for m in validation["models"] if m["model"].lower() == "gign"), None)
    gign = next((m for m in manifest["models"] if m["model"].lower() == "gign"), None)
    require(gign_validation is not None, "GIGN missing from structural validation", failures)
    require(gign is not None, "GIGN missing from import manifest", failures)
    if gign_validation is None or gign is None:
        return 1

    sequences = gign["sequences"]
    blends = [s for s in sequences if s["blend"] is not None]
    single = [s for s in sequences if s["blend"] is None]
    require(len(sequences) == 111, f"Expected 111 GIGN sequences, got {len(sequences)}", failures)
    require(len(blends) == 66, f"Expected 66 directional blends, got {len(blends)}", failures)
    require(len(single) == 45, f"Expected 45 single-source sequences, got {len(single)}", failures)
    require(all(s["blend"]["axis"] == "XR" for s in blends), "Unexpected directional blend axis", failures)
    require(all(len(s["source_smd"]) == 9 for s in blends), "A directional blend does not have nine source clips", failures)
    require(all(abs(s["blend"]["minimum"] + 90.0) < 1e-5 and abs(s["blend"]["maximum"] - 90.0) < 1e-5 for s in blends), "Unexpected directional blend range", failures)
    require(gign_validation["bone_count"] == 53, f"Expected 53 GIGN bones, got {gign_validation['bone_count']}", failures)
    require(gign_validation["passed"], "GIGN structural validation did not pass", failures)
    require(gign_validation["smd_file_count"] == 632, f"Expected 632 GIGN SMD files, got {gign_validation['smd_file_count']}", failures)

    groups = {g["name"]: g for g in gign["bodygroups"]}
    require("backpack" in groups, "GIGN backpack bodygroup missing", failures)
    if "backpack" in groups:
        options = groups["backpack"]["options"]
        require(len(options) == 2 and options[0]["type"] == "blank" and options[1].get("smd") == "defuse.smd", "GIGN backpack/defuse bodygroup changed", failures)
    require(len(gign["attachments"]) == 2, "Expected two GIGN attachments", failures)
    require(len(gign["hitboxes"]) == 21, "Expected 21 GIGN hitboxes", failures)
    require(any(c["name"] == "Mouth" for c in gign["bone_controllers"]), "GIGN mouth controller missing", failures)
    require(sum(len(s["events"]) for s in sequences) == 24, "Expected 24 GIGN animation event declarations", failures)

    model_dir = args.input / "gign"
    required_files = ["gign.smd", "defuse.smd", "textures/GIGN_DMBASE2.bmp", "textures/Backpack2.BMP"]
    for relative in required_files:
        require((model_dir / relative).is_file(), f"Missing GIGN source asset: {relative}", failures)
    for sequence in sequences:
        for relative in sequence["source_smd"]:
            require((model_dir / f"{relative}.smd").is_file(), f"Missing sequence SMD: {relative}", failures)

    reference_root = root_rotation(model_dir / "gign.smd")
    idle_root = root_rotation(model_dir / "anims/idle1.smd")
    root_z_delta = abs(reference_root[2] - idle_root[2])
    require(root_z_delta < 0.1, f"Reference/idle root Z convention diverged ({root_z_delta:.6f} rad)", failures)

    bounds_min, bounds_max = geometry_bounds(model_dir / "gign.smd")
    width_gu = bounds_max[0] - bounds_min[0]
    depth_gu = bounds_max[1] - bounds_min[1]
    height_gu = bounds_max[2] - bounds_min[2]
    require(72.0 <= width_gu <= 74.0, f"Unexpected GIGN reference width ({width_gu:.3f} GU)", failures)
    require(14.0 <= depth_gu <= 16.0, f"Unexpected GIGN reference depth ({depth_gu:.3f} GU)", failures)
    require(68.0 <= height_gu <= 71.0, f"Unexpected GIGN reference height ({height_gu:.3f} GU)", failures)

    report = {
        "model": "GIGN",
        "scope": "QC/SMD/texture metadata regression audit; not Unity Editor or visual validation",
        "passed": not failures,
        "smd_files": gign_validation["smd_file_count"],
        "bones": gign_validation["bone_count"],
        "sequences": len(sequences),
        "directional_blends": len(blends),
        "single_source_sequences": len(single),
        "animation_events": sum(len(s["events"]) for s in sequences),
        "attachments": len(gign["attachments"]),
        "hitboxes": len(gign["hitboxes"]),
        "reference_bounds_min_goldsrc": bounds_min,
        "reference_bounds_max_goldsrc": bounds_max,
        "reference_dimensions_goldsrc": {"width": width_gu, "depth": depth_gu, "height": height_gu},
        "reference_dimensions_meters": {"width": width_gu * 0.0254, "depth": depth_gu * 0.0254, "height": height_gu * 0.0254},
        "root_pose_reference_radians": reference_root,
        "root_pose_idle_radians": idle_root,
        "root_z_delta_radians": root_z_delta,
        "failures": failures,
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))
    return 0 if not failures else 1


if __name__ == "__main__":
    raise SystemExit(main())
