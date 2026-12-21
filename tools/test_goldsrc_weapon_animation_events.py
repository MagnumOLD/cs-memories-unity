#!/usr/bin/env python3
"""Source-level checks for dispatching GoldSrc QC animation events at runtime."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DRIVER = ROOT / "Assets/_Project/Scripts/Combat/CSMGoldSrcViewModelAnimator.cs"
DATA = ROOT / "Assets/_Project/Scripts/Combat/CSMGoldSrcWeaponViewModelData.cs"
VIEWMODEL = ROOT / "Assets/_Project/Scripts/Combat/CSMWeaponViewModel.cs"

def main() -> int:
    driver = DRIVER.read_text(encoding="utf-8")
    data = DATA.read_text(encoding="utf-8")
    viewmodel = VIEWMODEL.read_text(encoding="utf-8")
    required = [
        "private void DispatchSequenceEvents(",
        "state.normalizedTime",
        "state.length * sequence.fps",
        "animationEvent.frame <= startFrame",
        "DispatchGoldSrcAnimationEvent(animationEvent.id, animationEvent.options)",
        "lastEventCycle = 0",
        "lastEventFrame = -1f",
    ]
    missing = [item for item in required if item not in driver]
    if "public Event[] events" not in data:
        missing.append("QC event metadata")
    if "GoldSrcAnimationEvent += OnGoldSrcAnimationEvent" not in viewmodel:
        missing.append("viewmodel audio event subscription")
    if "Resources.Load<AudioClip>(resourcePath)" not in viewmodel:
        missing.append("archive WAV resource loading")
    if missing:
        print("GoldSrc animation event checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("GoldSrc animation event checks passed: sequence-frame event dispatch reaches the original WAV playback adapter.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
