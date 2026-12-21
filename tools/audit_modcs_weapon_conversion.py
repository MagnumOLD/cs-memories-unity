#!/usr/bin/env python3
"""Structural audit of the modcs.zip GoldSrc weapon conversion output."""
from __future__ import annotations

import argparse
import json
import math
import os
import re
from collections import Counter
from pathlib import Path


def parse_smd(path: Path):
    lines = path.read_text(encoding="utf-8", errors="replace").splitlines()
    nodes, frames, materials = [], [], set()
    vertex_count = triangle_count = 0
    errors = []
    i = 0
    while i < len(lines):
        section = lines[i].strip()
        i += 1
        if section == "nodes":
            while i < len(lines) and lines[i].strip() != "end":
                match = re.match(r'\s*(\d+)\s+"([^"]+)"\s+(-?\d+)', lines[i])
                if match:
                    nodes.append((int(match.group(1)), match.group(2), int(match.group(3))))
                i += 1
            i += 1
        elif section == "skeleton":
            while i < len(lines):
                line = lines[i].strip()
                i += 1
                if line == "end":
                    break
                if not line.startswith("time "):
                    continue
                frame_time = int(line[5:])
                pose_ids = []
                while i < len(lines):
                    pose = lines[i].strip()
                    if pose in ("end", "triangles") or pose.startswith("time "):
                        break
                    i += 1
                    if pose:
                        fields = pose.split()
                        if len(fields) < 7:
                            errors.append("malformed skeleton pose")
                        else:
                            pose_ids.append(int(fields[0]))
                frames.append((frame_time, pose_ids))
        elif section == "triangles":
            while i < len(lines):
                material = lines[i].strip()
                i += 1
                if material == "end":
                    break
                if not material:
                    continue
                materials.add(material)
                for _ in range(3):
                    if i >= len(lines):
                        errors.append("truncated triangle block")
                        break
                    fields = lines[i].split()
                    i += 1
                    if len(fields) != 9:
                        errors.append("malformed triangle vertex")
                        continue
                    bone_id = int(fields[0])
                    vertex_count += 1
                    if bone_id < 0 or bone_id >= len(nodes):
                        errors.append(f"vertex references invalid bone {bone_id}")
                triangle_count += 1

    if not nodes:
        errors.append("missing nodes")
    ids = [node[0] for node in nodes]
    if ids != list(range(len(nodes))):
        errors.append("bone IDs are not contiguous")
    for bone_id, _, parent in nodes:
        if parent < -1 or parent >= len(nodes) or parent == bone_id:
            errors.append(f"invalid parent index for bone {bone_id}: {parent}")
    for frame_time, pose_ids in frames:
        if len(pose_ids) != len(nodes) or sorted(pose_ids) != list(range(len(nodes))):
            errors.append(f"incomplete or invalid skeleton frame {frame_time}")
    return nodes, frames, materials, vertex_count, triangle_count, errors


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path, help="Converted modcs/models directory")
    parser.add_argument("--manifest", required=True, type=Path)
    parser.add_argument("--sound-root", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()

    manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
    models = manifest["models"]
    sound_files = set(manifest.get("sound_files", []))
    errors, warnings = [], []
    totals = Counter()
    groups = Counter()
    event_sound_refs = []
    unsupported_viewmodel_sequences = []

    for model in models:
        name = model["model"]
        folder = args.input / name
        prefix = name[:2]
        groups[prefix] += 1
        totals["models"] += 1
        smd_files = sorted(folder.rglob("*.smd"))
        totals["smd_files"] += len(smd_files)
        reference_nodes = None
        texture_names = {Path(texture).name.lower() for texture in model.get("textures", [])}

        for smd in smd_files:
            nodes, frames, materials, vertices, triangles, smd_errors = parse_smd(smd)
            totals["frames"] += len(frames)
            totals["triangles"] += triangles
            totals["vertices"] += vertices
            for error in smd_errors:
                errors.append(f"{name}/{smd.relative_to(folder)}: {error}")
            for material in materials:
                if Path(material).name.lower() not in texture_names:
                    errors.append(f"{name}/{smd.relative_to(folder)}: missing material texture {material}")

        if model.get("reference_bodies"):
            reference_path = folder / model["reference_bodies"][0]["smd"]
            if not reference_path.is_file():
                errors.append(f"{name}: missing reference body {reference_path.name}")
                continue
            reference_nodes = parse_smd(reference_path)[0]
            bone_names = {bone[1] for bone in reference_nodes}

            for body in model["reference_bodies"]:
                body_path = folder / body["smd"]
                if not body_path.is_file():
                    errors.append(f"{name}: missing body SMD {body['smd']}")
                elif parse_smd(body_path)[0] != reference_nodes:
                    errors.append(f"{name}: body skeleton mismatch in {body['smd']}")

            for attachment in model.get("attachments", []):
                if attachment["bone"] not in bone_names:
                    errors.append(f"{name}: attachment references missing bone {attachment['bone']}")
            for hitbox in model.get("hitboxes", []):
                if hitbox["bone"] not in bone_names:
                    errors.append(f"{name}: hitbox references missing bone {hitbox['bone']}")

        elif name.startswith("v_"):
            errors.append(f"{name}: first-person model has no reference body")

        for sequence in model.get("sequences", []):
            totals["sequences"] += 1
            totals["animation_events"] += len(sequence.get("events", []))
            if name.startswith("v_") and (sequence.get("blend") or len(sequence.get("source_smd", [])) != 1):
                unsupported_viewmodel_sequences.append(f"{name}/{sequence['name']}")
            for source in sequence.get("source_smd", []):
                animation_path = folder / (source + ".smd")
                if not animation_path.is_file():
                    errors.append(f"{name}/{sequence['name']}: missing animation SMD {source}")
                    continue
                animation_nodes, animation_frames, *_ = parse_smd(animation_path)
                if reference_nodes is not None and animation_nodes != reference_nodes:
                    errors.append(f"{name}/{sequence['name']}: animation skeleton mismatch")
                if not math.isfinite(sequence.get("fps") or 0) or (sequence.get("fps") or 0) <= 0:
                    errors.append(f"{name}/{sequence['name']}: invalid FPS")
                last_frame = max((frame[0] for frame in animation_frames), default=-1)
                for event in sequence.get("events", []):
                    if event["frame"] > last_frame:
                        errors.append(f"{name}/{sequence['name']}: event frame {event['frame']} exceeds last frame {last_frame}")
                    option = event.get("options", "")
                    if option.lower().endswith(".wav"):
                        event_sound_refs.append((name, sequence["name"], option))
                        if option not in sound_files:
                            warnings.append(f"{name}/{sequence['name']}: source archive lacks referenced sound {option}")
                        elif not (args.sound_root / option).is_file():
                            errors.append(f"{name}/{sequence['name']}: manifest sound file missing on disk {option}")

    expected_groups = {"v_": 31, "p_": 31, "w_": 34}
    for prefix, expected in expected_groups.items():
        if groups[prefix] != expected:
            errors.append(f"{prefix} model count: expected {expected}, found {groups[prefix]}")

    if unsupported_viewmodel_sequences:
        errors.extend("Viewmodel sequence requires unsupported blend/multi-source import: " + item
                      for item in unsupported_viewmodel_sequences)

    report = {
        "passed": not errors,
        "scope": "GoldSrc source conversion structure; not Unity Editor, visual, or Play Mode validation",
        "summary": {
            "models": totals["models"],
            "model_groups": dict(groups),
            "smd_files": totals["smd_files"],
            "bmp_textures": sum(model.get("texture_count", 0) for model in models),
            "sequences": totals["sequences"],
            "animation_events": totals["animation_events"],
            "skeleton_frames": totals["frames"],
            "triangles": totals["triangles"],
            "vertices": totals["vertices"],
            "wav_files": len(sound_files),
            "explicit_wav_event_references": len(event_sound_refs),
            "unique_explicit_wav_event_references": len({item[2] for item in event_sound_refs}),
            "viewmodel_sequences_supported_by_current_importer": not unsupported_viewmodel_sequences,
        },
        "warnings": warnings,
        "errors": errors,
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2, ensure_ascii=False))
    return 0 if not errors else 1


if __name__ == "__main__":
    raise SystemExit(main())
