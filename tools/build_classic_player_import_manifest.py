#!/usr/bin/env python3
"""Build a lossless, Unity-facing metadata manifest from decompiler QC files."""
from __future__ import annotations

import argparse
import json
import re
from pathlib import Path


def quoted_paths(block: str) -> list[str]:
    return re.findall(r'"(anims/[^"\s]+)"', block)


def parse_sequence(name: str, block: str) -> dict:
    fps_match = re.search(r'^\s*fps\s+([0-9.]+)', block, re.M)
    blend_match = re.search(r'^\s*blend\s+(\S+)\s+(-?[0-9.]+)\s+(-?[0-9.]+)', block, re.M)
    activity_match = re.search(r'^\s*(ACT_[A-Z0-9_]+)\s+([0-9.]+)', block, re.M)
    events = []
    for event_id, frame, options in re.findall(
        r'\{\s*event\s+(\d+)\s+(\d+)\s+"([^"]*)"\s*\}', block
    ):
        events.append({"id": int(event_id), "frame": int(frame), "options": options})

    refs = quoted_paths(block)
    blend = None
    if blend_match:
        axis, minimum, maximum = blend_match.groups()
        low, high = float(minimum), float(maximum)
        count = len(refs)
        thresholds = [
            low if count == 1 else low + (high - low) * i / (count - 1)
            for i in range(count)
        ]
        blend = {
            "axis": axis,
            "minimum": low,
            "maximum": high,
            "thresholds": thresholds,
        }

    movement_flags = [
        flag for flag in ("LX", "LY", "LZ", "AX", "AY", "AZ")
        if re.search(rf'^\s*{flag}\s*$', block, re.M)
    ]
    return {
        "name": name,
        "source_smd": refs,
        "fps": float(fps_match.group(1)) if fps_match else None,
        "loop": bool(re.search(r'^\s*loop\s*$', block, re.M)),
        "activity": (
            {"name": activity_match.group(1), "weight": float(activity_match.group(2))}
            if activity_match else None
        ),
        "blend": blend,
        "events": events,
        "movement_flags": movement_flags,
    }


def parse_model(folder: Path) -> dict:
    qc_files = list(folder.glob("*.qc"))
    if len(qc_files) != 1:
        raise ValueError(f"{folder.name}: expected one QC file")
    qc = qc_files[0].read_text(encoding="utf-8")
    model_name = re.search(r'^\$modelname\s+"([^"]+)"', qc, re.M)
    bodies = []
    for line in qc.splitlines():
        if line.strip().startswith("$body "):
            refs = re.findall(r'"([^"]+)"', line)
            if len(refs) >= 2:
                bodies.append({"name": refs[0], "smd": refs[1] + ".smd"})

    bodygroups = []
    for group_name, block in re.findall(
        r'(?ms)^\$bodygroup\s+"([^"]+)"\s*\{(.*?)^\}', qc
    ):
        options = []
        for line in block.splitlines():
            line = line.strip()
            if line == "blank":
                options.append({"type": "blank"})
            else:
                match = re.match(r'^studio\s+"([^"]+)"', line)
                if match:
                    options.append({"type": "studio", "smd": match.group(1) + ".smd"})
        bodygroups.append({"name": group_name, "options": options})

    attachments = []
    for index, bone, x, y, z in re.findall(
        r'^\$attachment\s+(\d+)\s+"([^"]+)"\s+(-?[0-9.]+)\s+(-?[0-9.]+)\s+(-?[0-9.]+)',
        qc, re.M
    ):
        attachments.append({
            "index": int(index), "bone": bone,
            "position_goldsrc": [float(x), float(y), float(z)],
        })

    hitboxes = []
    for group, bone, x1, y1, z1, x2, y2, z2 in re.findall(
        r'^\$hbox\s+(\d+)\s+"([^"]+)"\s+(-?[0-9.]+)\s+(-?[0-9.]+)\s+(-?[0-9.]+)\s+(-?[0-9.]+)\s+(-?[0-9.]+)\s+(-?[0-9.]+)',
        qc, re.M
    ):
        hitboxes.append({
            "group": int(group), "bone": bone,
            "minimum_goldsrc": [float(x1), float(y1), float(z1)],
            "maximum_goldsrc": [float(x2), float(y2), float(z2)],
        })

    controllers = []
    for name, bone, control_type, minimum, maximum in re.findall(
        r'^\$controller\s+(\S+)\s+"([^"]+)"\s+(\S+)\s+(-?[0-9.]+)\s+(-?[0-9.]+)',
        qc, re.M
    ):
        controllers.append({
            "name": name, "bone": bone, "type": control_type,
            "minimum": float(minimum), "maximum": float(maximum),
        })

    sequences = [
        parse_sequence(name, block)
        for name, block in re.findall(
            r'(?ms)^\$sequence\s+"([^"]+)"\s*\{(.*?)^\}', qc
        )
    ]
    texture_render_modes = [
        {"texture": texture, "mode": mode}
        for texture, mode in re.findall(
            r'^\$texrendermode\s+"([^"]+)"\s+"([^"]+)"', qc, re.M | re.I
        )
    ]
    textures = sorted(
        p.relative_to(folder).as_posix()
        for p in (folder / "textures").rglob("*")
        if p.is_file()
    )
    return {
        "model": folder.name,
        "model_name": model_name.group(1) if model_name else None,
        "reference_bodies": bodies,
        "bodygroups": bodygroups,
        "attachments": attachments,
        "hitboxes": hitboxes,
        "bone_controllers": controllers,
        "textures": textures,
        "texture_render_modes": texture_render_modes,
        "sequences": sequences,
    }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    models = [
        parse_model(folder)
        for folder in sorted(path for path in args.input.iterdir() if path.is_dir())
    ]
    if len(models) != 9:
        raise ValueError(f"Expected nine player models, found {len(models)}")
    document = {
        "format": "Counter-Strike Memories classic player import manifest",
        "version": 1,
        "coordinate_source": "GoldSrc QC/SMD; positions remain in GoldSrc units",
        "models": models,
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(
        json.dumps(document, indent=2, ensure_ascii=False) + "\n",
        encoding="utf-8",
    )
    print(
        f"Generated manifest for {len(models)} models, "
        f"{sum(len(m['sequences']) for m in models)} QC sequences."
    )


if __name__ == "__main__":
    main()
