#!/usr/bin/env python3
"""Source-level checks for GoldSrc horizontal FOV preservation in Unity."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONTROLLER = ROOT / "Assets/_Project/Scripts/Player/CSMPlayerController.cs"
BUILDER = ROOT / "Assets/_Project/Editor/CSMDust2LocalPlayerBuilder.cs"

def main() -> int:
    source = CONTROLLER.read_text(encoding="utf-8")
    builder = BUILDER.read_text(encoding="utf-8")
    required = [
        "horizontalFieldOfView = 90f",
        "ApplyGoldSrcHorizontalFieldOfView();",
        "Mathf.Tan(halfHorizontalRadians) / playerCamera.aspect",
        "playerCamera.fieldOfView = verticalDegrees",
        "private void LateUpdate()",
    ]
    missing = [item for item in required if item not in source]
    if "camera.fieldOfView = 74f" in builder:
        missing.append("remove hard-coded non-GoldSrc vertical FOV")
    if missing:
        print("GoldSrc camera FOV checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("GoldSrc camera FOV checks passed: 90-degree horizontal FOV is converted to Unity's vertical FOV for the active aspect ratio.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
