#!/usr/bin/env python3
"""Validate the classic HUD source definitions and Unity importer assumptions."""
from __future__ import annotations

import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONFIG = ROOT / "Assets/_Project/Art/HUD/Source/Config/text/01_hud.txt"
ATLAS_ROOT = ROOT / "Assets/_Project/Art/HUD/Source/Atlases"
IMPORTER = ROOT / "Assets/_Project/Editor/CSMClassicHudSpriteImporter.cs"

def main() -> int:
    if not CONFIG.is_file() or not IMPORTER.is_file():
        raise SystemExit("Classic HUD source config or Unity importer is missing.")

    atlas_files = {}
    for path in ATLAS_ROOT.rglob("*.png"):
        atlas_files.setdefault(path.stem, path)

    atlas_files["radar640"] = atlas_files.get("UNUSED-radar640")
    atlas_files["radaropaque640"] = atlas_files.get("UNUSED-radaropaque640")

    definitions = []
    errors = []
    for line_number, line in enumerate(CONFIG.read_text(encoding="utf-8-sig").splitlines(), 1):
        parts = re.split(r"\s+", line.strip())
        if len(parts) < 7 or parts[0] == "400" or parts[1] != "640":
            continue
        try:
            x, y, width, height = map(int, parts[3:7])
        except ValueError:
            errors.append(f"line {line_number}: invalid rectangle")
            continue
        atlas = atlas_files.get(parts[2])
        if atlas is None:
            errors.append(f"line {line_number}: unresolved atlas {parts[2]}")
            continue
        from PIL import Image
        with Image.open(atlas) as image:
            if x < 0 or y < 0 or width <= 0 or height <= 0 or x + width > image.width or y + height > image.height:
                errors.append(f"line {line_number}: out-of-bounds sprite {parts[0]}")
                continue
        definitions.append((parts[0], parts[2], x, y, width, height))

    if errors:
        raise SystemExit("\n".join(errors))
    if len(definitions) != 102:
        raise SystemExit(f"Expected 102 640-scale HUD definitions, found {len(definitions)}")
    if len({item[0] for item in definitions}) != len(definitions):
        raise SystemExit("Duplicate 640-scale HUD sprite identifiers found.")

    importer = IMPORTER.read_text(encoding="utf-8")
    required = [
        "texture.height - definition.Y - definition.Height",
        'AtlasRoot + "/famaswithgrip11/sprites/" + file',
        "UNUSED-radar640.png",
        "UNUSED-radaropaque640.png",
        "CSMClassicHudSpriteLibrary",
    ]
    for token in required:
        if token not in importer:
            raise SystemExit(f"Unity importer is missing required mapping/behavior: {token}")

    print(f"Classic HUD source validation passed: {len(definitions)} unique 640-scale definitions; all atlas rectangles are in bounds.")
    print("Unity importer source checks passed. Unity Editor import/render validation remains separate.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
