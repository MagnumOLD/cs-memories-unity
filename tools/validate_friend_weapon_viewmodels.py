#!/usr/bin/env python3
"""Validate all converted friend-made first-person weapon SMD/QC resources."""
from __future__ import annotations
import argparse, json, re, sys
from pathlib import Path

def parse_smd(path: Path):
    lines = path.read_text(encoding="utf-8", errors="replace").splitlines()
    nodes, frames, materials, vertex_count, bad_bones = [], [], set(), 0, []
    index = 0
    while index < len(lines):
        section = lines[index].strip(); index += 1
        if section == "nodes":
            while index < len(lines) and lines[index].strip() != "end":
                match = re.match(r'\s*(\d+)\s+"([^"]+)"\s+(-?\d+)', lines[index])
                if match: nodes.append((int(match.group(1)), match.group(2), int(match.group(3))))
                index += 1
            index += 1
        elif section == "skeleton":
            while index < len(lines):
                line = lines[index].strip(); index += 1
                if line == "end": break
                if not line.startswith("time "): continue
                frame = {"time": int(line[5:]), "poses": set()}; frames.append(frame)
                while index < len(lines):
                    pose = lines[index].strip()
                    if pose == "end" or pose == "triangles" or pose.startswith("time "): break
                    index += 1
                    if pose:
                        fields = pose.split()
                        if len(fields) < 7: raise ValueError(f"Malformed pose in {path}")
                        frame["poses"].add(int(fields[0]))
        elif section == "triangles":
            while index < len(lines):
                material = lines[index].strip(); index += 1
                if material == "end": break
                if not material: continue
                materials.add(material)
                for _ in range(3):
                    fields = lines[index].split(); index += 1
                    if len(fields) != 9: raise ValueError(f"Expected 9 vertex fields in {path}, got {len(fields)}")
                    bone = int(fields[0]); vertex_count += 1
                    if bone < 0 or bone >= len(nodes): bad_bones.append(bone)
    if not nodes or not frames: raise ValueError(f"Missing nodes or skeleton in {path}")
    if [node[0] for node in nodes] != list(range(len(nodes))): raise ValueError(f"Non-contiguous bone ids in {path}")
    for bone_id, _, parent in nodes:
        if parent < -1 or parent >= len(nodes) or parent == bone_id: raise ValueError(f"Invalid parent index in {path}")
    for frame in frames:
        if len(frame["poses"]) != len(nodes): raise ValueError(f"Incomplete frame {frame['time']} in {path}")
    if bad_bones: raise ValueError(f"Invalid vertex bone references in {path}: {sorted(set(bad_bones))}")
    return nodes, frames, materials, vertex_count

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--manifest", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
    errors, warnings = [], []
    totals = {"models": len(manifest["models"]), "smd_files": 0, "textures": 0, "sequences": 0,
        "events": 0, "triangles": 0, "bone_count_sum": 0, "pose_samples": 0}
    expected = {"v_ak47", "v_aug", "v_awp", "v_deagle", "v_elite", "v_fiveseven", "v_g3sg1",
        "v_glock18", "v_m4a1", "v_mp5", "v_p228", "v_scout", "v_sg552", "v_usp", "v_xm1014"}
    if {m["model"] for m in manifest["models"]} != expected: errors.append("Expected exactly the 15 supplied friend viewmodels.")
    for model in manifest["models"]:
        folder = args.input / model["model"]
        reference_nodes = None
        texture_names = {Path(t).name.lower() for t in model["textures"]}
        for smd in sorted(folder.rglob("*.smd")):
            nodes, frames, materials, vertices = parse_smd(smd)
            if reference_nodes is None and smd.name == Path(model["reference_bodies"][0]["smd"]).name:
                reference_nodes = nodes
            elif reference_nodes is not None and nodes != reference_nodes:
                errors.append(f"{model['model']}: skeleton hierarchy mismatch in {smd.relative_to(folder)}")
            totals["pose_samples"] += sum(len(frame["poses"]) for frame in frames)
            totals["triangles"] += vertices // 3
            for material in materials:
                if Path(material).name.lower() not in texture_names:
                    errors.append(f"{model['model']}: missing BMP material {material} in {smd.relative_to(folder)}")
        if reference_nodes is None:
            errors.append(f"{model['model']}: reference skeleton not found")
            continue
        bone_names = {node[1] for node in reference_nodes}
        totals["bone_count_sum"] += len(reference_nodes)
        for attachment in model["attachments"]:
            if attachment["bone"] not in bone_names:
                errors.append(f"{model['model']}: missing attachment bone {attachment['bone']}")
            if not attachment["valid"]:
                warnings.append(f"{model['model']}: attachment {attachment['index']} invalid; omitted from runtime prefab")
        for hitbox in model["hitboxes"]:
            if hitbox["bone"] not in bone_names: errors.append(f"{model['model']}: missing hitbox bone {hitbox['bone']}")
        for sequence in model["sequences"]:
            totals["sequences"] += 1
            totals["events"] += len(sequence["events"])
            for source in sequence["source_smd"]:
                path = folder / (source + ".smd")
                if not path.is_file(): errors.append(f"{model['model']}/{sequence['name']}: missing animation {source}")
                else:
                    nodes, frames, _, _ = parse_smd(path)
                    if nodes != reference_nodes: errors.append(f"{model['model']}/{sequence['name']}: animation skeleton mismatch")
                    last_frame = max(frame["time"] for frame in frames)
                    for event in sequence["events"]:
                        if event["frame"] > last_frame:
                            errors.append(f"{model['model']}/{sequence['name']}: event frame {event['frame']} beyond frame {last_frame}")
        for texture in model["textures"]:
            if not (folder / texture).is_file(): errors.append(f"{model['model']}: missing texture {texture}")
        totals["smd_files"] += model["smd_file_count"]
        totals["textures"] += model["texture_count"]
    sound_files = manifest.get("sound_files", [])
    for sound in sound_files:
        if not (args.input / sound).is_file(): errors.append(f"Missing supplied WAV sound: {sound}")
    if len(sound_files) != 12: errors.append(f"Expected 12 supplied WAV sounds, got {len(sound_files)}")
    totals["wav_sounds"] = len(sound_files)
    if totals["smd_files"] != 147: errors.append(f"Expected 147 SMD files, got {totals['smd_files']}")
    if totals["textures"] != 133: errors.append(f"Expected 133 BMP textures, got {totals['textures']}")
    if totals["sequences"] != 126: errors.append(f"Expected 126 QC sequences, got {totals['sequences']}")
    if totals["events"] != 160: errors.append(f"Expected 160 QC animation events, got {totals['events']}")
    report = {"passed": not errors, "summary": totals, "warnings": warnings, "errors": errors,
        "scope": "GoldSrc source conversion validation; not Unity Editor, visual, or Play Mode validation"}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))
    return 0 if not errors else 1

if __name__ == "__main__":
    raise SystemExit(main())
