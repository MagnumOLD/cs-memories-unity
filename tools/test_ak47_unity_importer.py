#!/usr/bin/env python3
"""Static importer regression checks, with optional validation of a local SMD/BMP package."""
from pathlib import Path
import argparse
import json
import math
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
source_path = ROOT / "Assets/_Project/Editor/CSMAk47SmdImporter.cs"
if not source_path.is_file():
    raise SystemExit("AK-47 Unity Editor importer is missing")
source = source_path.read_text(encoding="utf-8")
required = {
    "Unity Editor menu entry": "Import Local AK-47 SMD Package",
    "GoldSrc scale conversion": "GoldSrcToMeters = 0.0254f",
    "GoldSrc-to-Unity basis conversion": "new Vector3(p.x, p.z, p.y)",
    "StudioMDL root-motion inverse": "pos = new Vector3(-pos.y, pos.x, pos.z)",
    "SMD triangle winding correction": "Triangles[materialIndex].Add(c)",
    "single-bone skinning": "weights[i].weight0 = 1f",
    "bind poses": "mesh.bindposes =",
    "source FPS metadata": "ReadSequenceFps(source, name)",
    "animation hierarchy paths": "CalculateTransformPath(bone, animatorRoot)",
    "weapon mesh": 'CreateSkinnedPart("Weapon"',
    "hands mesh": 'CreateSkinnedPart("Hands"',
    "Animator trigger wiring": 'AddActionState(machine, bindPose, clips, "reload", "Reload", "ReloadFinished", "ReloadCancelled")',
    "prefab output": "PrefabUtility.SaveAsPrefabAsset",
    "source-only importer guard": "Output must be under Assets",
}
errors = [f"Missing {label}: {token}" for label, token in required.items() if token not in source]
if "frame / 30f" in source or "frame.Time / fps" not in source:
    errors.append("Animation key times must use source sequence FPS")
if "textures_contact" in source.lower() or "validation_report" in source.lower():
    errors.append("Importer must not depend on audit-only contact sheets/reports")
if source.count("#if UNITY_EDITOR") != 1 or source.count("#endif") != 1:
    errors.append("Editor-only compilation guard is missing or unbalanced")


def parse_smd(path: Path):
    lines = path.read_text(encoding="utf-8").splitlines()
    nodes, frames, triangles, materials = [], [], 0, set()
    i = 0
    while i < len(lines):
        section = lines[i].strip()
        i += 1
        if section == "nodes":
            while i < len(lines) and lines[i].strip() != "end":
                match = re.match(r'\s*(\d+)\s+"(.*)"\s+(-?\d+)\s*$', lines[i])
                if not match:
                    raise ValueError(f"bad nodes line in {path.name}: {lines[i]}")
                nodes.append((int(match.group(1)), match.group(2), int(match.group(3))))
                i += 1
            i += 1
        elif section == "skeleton":
            while i < len(lines):
                line = lines[i].strip()
                i += 1
                if line == "end":
                    break
                if line.startswith("time "):
                    frame_id = int(line.split()[1])
                    rows = 0
                    while i < len(lines):
                        pose = lines[i].strip()
                        if pose == "end" or pose == "triangles" or pose.startswith("time "):
                            break
                        i += 1
                        if pose:
                            fields = pose.split()
                            bone = int(fields[0])
                            values = [float(x) for x in fields[1:]]
                            if len(values) != 6 or not all(math.isfinite(x) for x in values):
                                raise ValueError(f"bad pose row in {path.name}")
                            if bone < 0 or bone >= len(nodes):
                                raise ValueError(f"bone index out of range in {path.name}")
                            rows += 1
                    frames.append((frame_id, rows))
                elif line == "triangles":
                    i -= 1
                    break
        elif section == "triangles":
            while i < len(lines):
                material = lines[i].strip()
                i += 1
                if material == "end":
                    break
                materials.add(material)
                for _ in range(3):
                    fields = lines[i].split()
                    i += 1
                    if len(fields) != 9:
                        raise ValueError(f"bad vertex row in {path.name}")
                    bone = int(fields[0])
                    values = [float(x) for x in fields[1:]]
                    if bone < 0 or bone >= len(nodes) or not all(math.isfinite(x) for x in values):
                        raise ValueError(f"bad vertex/bone in {path.name}")
                triangles += 1
    if [node[0] for node in nodes] != list(range(len(nodes))):
        raise ValueError(f"non-contiguous bone ids in {path.name}")
    for index, (_, _, parent) in enumerate(nodes):
        if parent >= len(nodes) or parent == index or parent < -1:
            raise ValueError(f"bad parent index in {path.name}")
    return nodes, frames, triangles, materials


parser = argparse.ArgumentParser()
parser.add_argument("--source", type=Path, help="Optional local converted AK-47 package directory")
args = parser.parse_args()
if args.source:
    manifest = json.loads((args.source / "conversion_manifest.json").read_text(encoding="utf-8"))
    for filename, expected_triangles in (("weapon.smd", 1074), ("hands.smd", 600)):
        nodes, frames, triangles, materials = parse_smd(args.source / filename)
        if len(nodes) != 54 or triangles != expected_triangles or len(frames) != 1 or frames[0][1] != 54:
            errors.append(f"{filename}: unexpected skeleton/frame/triangle totals")
        for material in materials:
            if not (args.source / material).is_file():
                errors.append(f"{filename}: missing texture {material}")
    for sequence in manifest["sequences"]:
        path = args.source / ("anim_" + sequence["name"] + ".smd")
        nodes, frames, _, _ = parse_smd(path)
        if len(nodes) != 54 or len(frames) != sequence["frames"]:
            errors.append(f"{sequence['name']}: sequence frame/bone totals differ from manifest")
        if any(rows != 54 for _, rows in frames):
            errors.append(f"{sequence['name']}: frame does not contain all 54 bone poses")
    if len(manifest["sequences"]) != 6:
        errors.append("Expected all six source sequences")

if errors:
    print("AK-47 Unity importer validation failed:")
    for error in errors:
        print(" -", error)
    sys.exit(1)
print("AK-47 Unity Editor importer source checks passed.")
if args.source:
    print("AK-47 local SMD package compatibility checks passed.")
print("Note: these checks do not compile or execute Unity Editor code.")
