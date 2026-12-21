#!/usr/bin/env python3
"""Validate FWGS mdldec output for the nine classic CS 1.6 player models.

This is a structural validation only. It does not replace Unity Editor import,
visual comparison, or animation playback checks.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path


def parse_smd(path: Path) -> dict:
    lines = path.read_text(encoding="utf-8", errors="strict").splitlines()
    section = None
    nodes = []
    frames = []
    triangle_count = 0
    materials = set()
    errors = []
    index = 0

    while index < len(lines):
        line_number = index + 1
        value = lines[index].strip()
        index += 1
        if value in {"nodes", "skeleton", "triangles"}:
            section = value
            continue
        if value == "end":
            section = None
            continue

        if section == "nodes" and value:
            match = re.match(r'^(\d+)\s+"(.*)"\s+(-?\d+)$', value)
            if not match:
                errors.append(f"invalid node record at line {line_number}")
                continue
            nodes.append((int(match.group(1)), match.group(2), int(match.group(3))))

        elif section == "skeleton":
            if value.startswith("time "):
                try:
                    frames.append({"time": int(value[5:]), "poses": set()})
                except ValueError:
                    errors.append(f"invalid frame time at line {line_number}")
            elif value and frames:
                fields = value.split()
                if len(fields) != 7:
                    errors.append(f"invalid pose record at line {line_number}")
                    continue
                try:
                    bone_id = int(fields[0])
                    for component in fields[1:]:
                        float(component)
                    frames[-1]["poses"].add(bone_id)
                except ValueError:
                    errors.append(f"invalid pose data at line {line_number}")

        elif section == "triangles" and value:
            materials.add(value)
            for _ in range(3):
                if index >= len(lines):
                    errors.append("truncated triangle")
                    break
                fields = lines[index].split()
                index += 1
                if len(fields) < 9:
                    errors.append(f"invalid vertex record at line {index}")
                    continue
                try:
                    bone_id = int(fields[0])
                    for component in fields[1:9]:
                        float(component)
                    if nodes and bone_id not in {node[0] for node in nodes}:
                        errors.append(f"vertex references unknown bone {bone_id}")
                except ValueError:
                    errors.append(f"invalid vertex data at line {index}")
            triangle_count += 1

    ids = [node[0] for node in nodes]
    id_set = set(ids)
    if not nodes:
        errors.append("missing nodes section")
    if not frames:
        errors.append("missing skeleton frames")
    if ids != list(range(len(ids))):
        errors.append("bone IDs are not contiguous and zero-based")

    for bone_id, name, parent in nodes:
        if parent != -1 and parent not in id_set:
            errors.append(f"bone {bone_id} references missing parent {parent}")
        if parent == bone_id:
            errors.append(f"bone {bone_id} is its own parent")

    for frame in frames:
        if frame["poses"] != id_set:
            errors.append(
                f"frame {frame['time']} has {len(frame['poses'])}/{len(id_set)} bone poses"
            )

    return {
        "bones": nodes,
        "frame_count": len(frames),
        "triangle_count": triangle_count,
        "materials": sorted(materials),
        "errors": errors,
    }


def validate_model(folder: Path) -> dict:
    qc_files = sorted(folder.glob("*.qc"))
    if len(qc_files) != 1:
        raise ValueError(f"{folder.name}: expected exactly one QC, found {len(qc_files)}")
    qc = qc_files[0].read_text(encoding="utf-8", errors="strict")

    model_refs = []
    for line in qc.splitlines():
        stripped = line.strip()
        if stripped.startswith("$body "):
            quoted = re.findall(r'"([^"]+)"', line)
            model_refs.extend(quoted[1:])
        elif stripped.startswith("studio "):
            model_refs.extend(re.findall(r'"([^"]+)"', line))

    sequence_blocks = re.findall(
        r'(?ms)^\$sequence\s+"([^"]+)"\s*\{(.*?)^\}', qc
    )
    sequence_refs = []
    for sequence_name, body in sequence_blocks:
        sequence_refs.extend(re.findall(r'"(anims/[^"\s]+)"', body))

    missing_models = [
        ref for ref in model_refs if not (folder / f"{ref}.smd").is_file()
    ]
    missing_animations = [
        ref for ref in sorted(set(sequence_refs))
        if not (folder / f"{ref}.smd").is_file()
    ]

    texture_files = {
        file.name.lower(): file
        for file in (folder / "textures").rglob("*")
        if file.is_file()
    } if (folder / "textures").is_dir() else {}

    smd_results = {}
    for path in sorted(folder.rglob("*.smd")):
        relative = path.relative_to(folder).as_posix()
        smd_results[relative] = parse_smd(path)

    primary_ref = next(
        (ref for ref in model_refs if (folder / f"{ref}.smd").is_file()), None
    )
    if primary_ref is None:
        raise ValueError(f"{folder.name}: QC has no resolvable primary model reference")
    primary = smd_results[f"{primary_ref}.smd"]
    primary_hierarchy = primary["bones"]

    hierarchy_mismatches = []
    parse_errors = []
    missing_textures = []
    for relative, result in smd_results.items():
        if result["bones"] != primary_hierarchy:
            hierarchy_mismatches.append(relative)
        if result["errors"]:
            parse_errors.append({"file": relative, "errors": result["errors"][:10]})
        for material in result["materials"]:
            key = material.lower()
            if key not in texture_files and f"{key}.bmp" not in texture_files:
                missing_textures.append({"file": relative, "material": material})

    referenced_animation_count = len(sequence_refs)
    unique_animation_count = len(set(sequence_refs))
    return {
        "model": folder.name,
        "qc_file": qc_files[0].name,
        "qc_sequence_count": len(sequence_blocks),
        "qc_animation_reference_count": referenced_animation_count,
        "unique_animation_reference_count": unique_animation_count,
        "smd_file_count": len(smd_results),
        "primary_reference_smd": f"{primary_ref}.smd",
        "bone_count": len(primary_hierarchy),
        "primary_triangle_count": primary["triangle_count"],
        "total_smd_frames": sum(item["frame_count"] for item in smd_results.values()),
        "missing_model_references": missing_models,
        "missing_animation_references": missing_animations,
        "hierarchy_mismatches": hierarchy_mismatches,
        "smd_parse_errors": parse_errors,
        "missing_textures": missing_textures,
        "passed": not any((
            missing_models, missing_animations, hierarchy_mismatches,
            parse_errors, missing_textures,
        )),
    }


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path, help="directory containing the nine model folders")
    parser.add_argument("--output", type=Path, help="optional JSON report path")
    args = parser.parse_args()

    folders = sorted(path for path in args.input.iterdir() if path.is_dir())
    expected = {"arctic", "gign", "gsg9", "guerilla", "leet", "sas", "terror", "urban", "vip"}
    actual = {path.name.lower() for path in folders}
    if actual != expected:
        print(f"Expected nine classic models; found: {sorted(actual)}", file=sys.stderr)
        return 1

    models = [validate_model(folder) for folder in folders]
    report = {
        "validation_scope": "SMD/QC structural validation; not Unity or visual validation",
        "model_count": len(models),
        "smd_file_count": sum(model["smd_file_count"] for model in models),
        "qc_sequence_count": sum(model["qc_sequence_count"] for model in models),
        "passed": all(model["passed"] for model in models),
        "models": models,
    }
    output = json.dumps(report, indent=2, ensure_ascii=False) + "\n"
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(output, encoding="utf-8")
    print(output)
    return 0 if report["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
