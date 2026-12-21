#!/usr/bin/env python3
"""Create a compact, self-contained GIGN-only Unity import package from the CI conversion artifact."""
from __future__ import annotations

import argparse
import json
import zipfile
from pathlib import Path


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", type=Path, required=True, help="Extracted classic-player-model-conversion artifact")
    parser.add_argument("--output", type=Path, required=True, help="Output ZIP package path")
    args = parser.parse_args()

    manifest_path = args.input / "player_import_manifest.json"
    model_folder = args.input / "gign"
    if not manifest_path.is_file() or not model_folder.is_dir():
        raise SystemExit("Conversion artifact must contain gign/ and player_import_manifest.json.")

    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    models = [model for model in manifest.get("models", []) if model.get("model") == "gign"]
    if len(models) != 1:
        raise SystemExit(f"Expected exactly one GIGN manifest entry, found {len(models)}.")

    model = models[0]
    required = []
    required.extend(body["smd"] for body in model.get("reference_bodies", []))
    for group in model.get("bodygroups", []):
        required.extend(option["smd"] for option in group.get("options", [])
                        if option.get("type") == "studio" and option.get("smd"))
    for sequence in model.get("sequences", []):
        required.extend(source + ".smd" for source in sequence.get("source_smd", []))
    missing = [relative for relative in required if not (model_folder / relative).is_file()]
    if missing:
        raise SystemExit("GIGN conversion is incomplete: " + ", ".join(missing[:10]))

    args.output.parent.mkdir(parents=True, exist_ok=True)
    package_manifest = {"models": models}
    with zipfile.ZipFile(args.output, "w", compression=zipfile.ZIP_DEFLATED,
                         compresslevel=9, allowZip64=True) as archive:
        for path in sorted(model_folder.rglob("*")):
            if path.is_file():
                archive.write(path, ("gign/" + path.relative_to(model_folder).as_posix()))
        archive.writestr("player_import_manifest.json",
                         json.dumps(package_manifest, indent=2, ensure_ascii=False) + "\n")

    with zipfile.ZipFile(args.output, "r") as archive:
        bad = archive.testzip()
        if bad:
            raise SystemExit("Generated GIGN package failed ZIP integrity check: " + bad)
        names = archive.namelist()
        if "player_import_manifest.json" not in names or not any(name.startswith("gign/") for name in names):
            raise SystemExit("Generated GIGN package is missing its manifest or model files.")

    print(f"GIGN package created: {len(names)} entries, {args.output.stat().st_size} bytes, "
          f"{len(model.get('sequences', []))} animation sequences.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
