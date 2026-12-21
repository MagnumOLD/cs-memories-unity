#!/usr/bin/env python3
"""Build a QC-driven Unity import manifest for archive-sourced GoldSrc first-person weapon models."""
from __future__ import annotations
import argparse, hashlib, json, math, re
from pathlib import Path

def parse_model(folder: Path) -> dict:
    qc_path = next(folder.glob("*.qc"))
    qc = qc_path.read_text(encoding="utf-8", errors="replace")
    internal = re.search(r'Original internal name:\s*"([^"]+)"', qc)
    model_name = re.search(r'^\$modelname\s+"([^"]+)"', qc, re.M | re.I)
    scale = re.search(r'^\$scale\s+([-+\deE.]+)', qc, re.M | re.I)
    refs = [{"name": a, "smd": b + ".smd"} for a, b in re.findall(
        r'^\$body\s+"([^"]+)"\s+"([^"]+)"', qc, re.M | re.I)]
    attachments = []
    for index, bone, x, y, z in re.findall(
        r'^\$attachment\s+(\d+)\s+"([^"]+)"\s+([-+\deE.]+)\s+([-+\deE.]+)\s+([-+\deE.]+)', qc, re.M | re.I):
        position = [float(x), float(y), float(z)]
        valid = all(math.isfinite(v) and abs(v) <= 1000 for v in position)
        attachments.append({"index": int(index), "bone": bone, "position_goldsrc": position, "valid": valid})
    hitboxes = []
    for group, bone, values in re.findall(r'^\$hbox\s+(\d+)\s+"([^"]+)"\s+(.+)$', qc, re.M | re.I):
        numbers = [float(x) for x in values.split()]
        if len(numbers) == 6:
            hitboxes.append({"group": int(group), "bone": bone,
                "minimum_goldsrc": numbers[:3], "maximum_goldsrc": numbers[3:]})
    controllers = []
    for index, bone, kind, low, high in re.findall(
        r'^\$controller\s+(\d+)\s+"([^"]+)"\s+(\S+)\s+([-+\deE.]+)\s+([-+\deE.]+)', qc, re.M | re.I):
        controllers.append({"index": int(index), "bone": bone, "type": kind,
            "minimum": float(low), "maximum": float(high)})
    sequences = []
    for name, block in re.findall(r'(?ms)^\$sequence\s+"([^"]+)"\s*\{(.*?)^\}', qc):
        sources = [value.replace("\\", "/") for value in re.findall(r'^\s*"([^"\n]+)"\s*$', block, re.M)]
        fps = re.search(r'^\s*fps\s+([-+\deE.]+)', block, re.M | re.I)
        activity = re.search(r'^\s*activity\s+(\S+)\s+([-+\deE.]+)', block, re.M | re.I)
        blend = re.search(r'^\s*blend\s+(\S+)\s+([-+\deE.]+)\s+([-+\deE.]+)', block, re.M | re.I)
        events = [{"id": int(e), "frame": int(f), "options": o} for e, f, o in re.findall(
            r'\{\s*event\s+(\d+)\s+(\d+)\s+"([^"]*)"\s*\}', block, re.I)]
        sequences.append({
            "name": name, "source_smd": sources,
            "fps": float(fps.group(1)) if fps else 30.0,
            "loop": bool(re.search(r'^\s*loop\s*$', block, re.M | re.I)),
            "activity": {"name": activity.group(1), "weight": float(activity.group(2))} if activity else None,
            "blend": {"axis": blend.group(1), "minimum": float(blend.group(2)), "maximum": float(blend.group(3))} if blend else None,
            "events": events
        })
    texture_modes = [{"texture": t, "mode": m} for t, m in re.findall(
        r'^\$texrendermode\s+"([^"]+)"\s+"([^"]+)"', qc, re.M | re.I)]
    textures = sorted(p.relative_to(folder).as_posix() for p in (folder / "textures").rglob("*")
        if p.is_file() and p.suffix.lower() == ".bmp")
    warnings = [f"Attachment {a['index']} has invalid position and must not be instantiated: {a['position_goldsrc']}"
        for a in attachments if not a["valid"]]
    if internal and model_name and internal.group(1).lower() != model_name.group(1).lower():
        warnings.append(f"MDL internal name differs from QC model name: {internal.group(1)} vs {model_name.group(1)}")
    if folder.name.lower() == "v_ak47":
        warnings.append("Sequence ak_de_cu_e_rola is preserved but not assigned as idle; use the reference-pose idle until its role is verified.")
    return {
        "model": folder.name, "model_name": model_name.group(1) if model_name else folder.name + ".mdl",
        "original_internal_name": internal.group(1) if internal else None,
        "scale": float(scale.group(1)) if scale else 1.0,
        "reference_bodies": refs, "attachments": attachments, "hitboxes": hitboxes,
        "bone_controllers": controllers, "textures": textures, "texture_render_modes": texture_modes,
        "sequences": sequences, "warnings": warnings
    }

def nodes(path: Path) -> list[tuple[int, str, int]]:
    lines = path.read_text(encoding="utf-8", errors="replace").splitlines()
    try: index = lines.index("nodes") + 1
    except ValueError as exc: raise ValueError(f"No SMD nodes section: {path}") from exc
    result = []
    while index < len(lines) and lines[index].strip() != "end":
        match = re.match(r'\s*(\d+)\s+"([^"]+)"\s+(-?\d+)', lines[index])
        if match: result.append((int(match.group(1)), match.group(2), int(match.group(3))))
        index += 1
    return result

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path, help="Folder containing converted v_/p_/w_ model folders")
    parser.add_argument("--source-root", required=True, type=Path, help="Original extracted GoldSrc MDL source directory")
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--sound-root", type=Path)
    args = parser.parse_args()
    models, errors = [], []
    for folder in sorted(p for p in args.input.iterdir() if p.is_dir() and p.name.startswith(("v_", "p_", "w_"))):
        model = parse_model(folder)
        source_mdl = args.source_root / (folder.name + ".mdl")
        if not source_mdl.is_file():
            errors.append(f"{folder.name}: original source MDL missing: {source_mdl}")
        else:
            model["source_sha256"] = hashlib.sha256(source_mdl.read_bytes()).hexdigest()
        reference_nodes = None
        for body in model["reference_bodies"]:
            path = folder / body["smd"]
            if not path.is_file():
                errors.append(f"{folder.name}: missing reference SMD {body['smd']}")
                continue
            current = nodes(path)
            if reference_nodes is None: reference_nodes = current
            elif current != reference_nodes: errors.append(f"{folder.name}: reference skeleton mismatch in {body['smd']}")
        bone_names = {item[1] for item in (reference_nodes or [])}
        for attachment in model["attachments"]:
            if attachment["bone"] not in bone_names:
                errors.append(f"{folder.name}: attachment {attachment['index']} references missing bone {attachment['bone']}")
        for hitbox in model["hitboxes"]:
            if hitbox["bone"] not in bone_names:
                errors.append(f"{folder.name}: hitbox references missing bone {hitbox['bone']}")
        for sequence in model["sequences"]:
            if not sequence["source_smd"]:
                errors.append(f"{folder.name}/{sequence['name']}: no SMD animation source")
            for source in sequence["source_smd"]:
                path = folder / (source + ".smd")
                if not path.is_file(): errors.append(f"{folder.name}/{sequence['name']}: missing animation SMD {source}")
                else: nodes(path)
        for texture in model["textures"]:
            if not (folder / texture).is_file(): errors.append(f"{folder.name}: missing texture {texture}")
        model["bone_count"] = len(reference_nodes or [])
        model["smd_file_count"] = len(list(folder.rglob("*.smd")))
        model["texture_count"] = len(model["textures"])
        model["sequence_count"] = len(model["sequences"])
        model["event_count"] = sum(len(sequence["events"]) for sequence in model["sequences"])
        models.append(model)
    actual = {model["model"] for model in models}
    group_counts = {prefix: sum(name.startswith(prefix) for name in actual) for prefix in ("v_", "p_", "w_")}
    expected_counts = {"v_": 31, "p_": 31, "w_": 34}
    if len(actual) != 96: errors.append(f"Expected 96 archive weapon models, got {len(actual)}")
    for prefix, expected in expected_counts.items():
        if group_counts[prefix] != expected:
            errors.append(f"{prefix} model count: expected {expected}, got {group_counts[prefix]}")
    sound_root = args.sound_root if args.sound_root else args.input / "sound"
    sound_files = sorted(path.relative_to(sound_root).as_posix() for path in sound_root.rglob("*.wav")) if sound_root.is_dir() else []
    report = {
        "source_archive": "Assets/SourceAssets/Archives/modcs.zip",
        "sound_files": sound_files,
        "models": models,
        "summary": {
            "models": len(models), "model_groups": group_counts, "smd_files": sum(m["smd_file_count"] for m in models),
            "bmp_textures": sum(m["texture_count"] for m in models),
            "sequences": sum(m["sequence_count"] for m in models),
            "animation_events": sum(m["event_count"] for m in models),
            "invalid_attachments": sum(not a["valid"] for m in models for a in m["attachments"])
        },
        "passed": not errors, "errors": errors
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report["summary"], indent=2))
    for error in errors: print(error)
    return 0 if not errors else 1

if __name__ == "__main__":
    raise SystemExit(main())
