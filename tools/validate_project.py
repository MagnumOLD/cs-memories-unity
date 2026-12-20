#!/usr/bin/env python3
"""Validate the repository-level Unity project skeleton without Unity installed."""

import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = [
    "Assets/_Project/Scenes",
    "Assets/_Project/Scripts",
    "Assets/_Project/Art",
    "Assets/_Project/Audio",
    "Assets/_Project/Prefabs",
    "Assets/_Project/Settings",
    "Packages/manifest.json",
    "ProjectSettings/ProjectVersion.txt",
    "DEVELOPMENT_RULES.md",
    "docs/APPROVED_PROJECT_DECISIONS.md",
    "docs/PROJECT_ROADMAP.md",
    "docs/TECHNICAL_BASELINE.md",
]

errors = []
for item in REQUIRED:
    if not (ROOT / item).exists():
        errors.append(f"Missing required path: {item}")

manifest_path = ROOT / "Packages/manifest.json"
if manifest_path.exists():
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        if not isinstance(manifest.get("dependencies"), dict):
            errors.append("Packages/manifest.json must contain a dependencies object.")
    except (json.JSONDecodeError, OSError) as exc:
        errors.append(f"Invalid package manifest: {exc}")

version_path = ROOT / "ProjectSettings/ProjectVersion.txt"
if version_path.exists():
    version_text = version_path.read_text(encoding="utf-8")
    if "m_EditorVersion: 6000.6.12f1" not in version_text:
        errors.append("Unexpected Unity Editor version; expected 6000.6.12f1.")

if errors:
    print("Project validation FAILED:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("Project validation PASSED.")
print(f"Checked {len(REQUIRED)} required paths, package manifest, and pinned Unity version.")
