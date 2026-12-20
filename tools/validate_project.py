#!/usr/bin/env python3
"""Fast repository checks; this does not replace Unity Editor compilation or Play Mode."""
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
errors = []

def require(path: str, description: str) -> str:
    file_path = ROOT / path
    if not file_path.is_file():
        errors.append(f"Missing {description}: {path}")
        return ""
    return file_path.read_text(encoding="utf-8")

manifest_text = require("Packages/manifest.json", "Unity package manifest")
if manifest_text:
    try:
        manifest = json.loads(manifest_text)
        if not isinstance(manifest.get("dependencies"), dict):
            errors.append("Packages/manifest.json must contain a dependencies object")
    except json.JSONDecodeError as exc:
        errors.append(f"Invalid package manifest JSON: {exc}")

version = require("ProjectSettings/ProjectVersion.txt", "Unity editor version")
if version and not re.search(r"m_EditorVersion:\s*6000\.6\.12f1\b", version):
    errors.append("Unity editor version does not match the pinned 6000.6.12f1")

controller = require("Assets/_Project/Scripts/Player/CSMPlayerController.cs", "player controller")
for token in ("CharacterController", "HandleLook", "HandleMovement", "HandleCrouch", "ApplyFriction", "Accelerate"):
    if controller and token not in controller:
        errors.append(f"Player controller is missing expected implementation marker: {token}")

builder = require("Assets/_Project/Editor/CSMPrototypeSceneBuilder.cs", "prototype scene builder")
for token in ("MovementPrototype.unity", "Build Movement Prototype Scene", "CharacterController", "CreatePrimitive"):
    if builder and token not in builder:
        errors.append(f"Scene builder is missing expected implementation marker: {token}")

require("docs/PLAYER_CONTROLLER_BASELINE.md", "controller baseline documentation")
require("DEVELOPMENT_RULES.md", "development rules")
require("docs/APPROVED_PROJECT_DECISIONS.md", "approved project decisions")
require("docs/PROJECT_ROADMAP.md", "project roadmap")

if errors:
    print("Repository validation failed:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("Repository validation passed.")
print("Note: Unity Editor compilation, Play Mode, and Windows build are not tested by this script.")
