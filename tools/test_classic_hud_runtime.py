#!/usr/bin/env python3
"""Source-level checks for the classic HUD runtime bridge and layout."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RUNTIME = ROOT / "Assets/_Project/Scripts/Presentation/CSMClassicHud.cs"
INSTALLER = ROOT / "Assets/_Project/Editor/CSMClassicHudInstaller.cs"

def main() -> int:
    runtime = RUNTIME.read_text(encoding="utf-8")
    installer = INSTALLER.read_text(encoding="utf-8")
    required = [
        "player.Health.Health", "player.Health.Armor", "player.Health.HasHelmet",
        "player.Money", "player.HasBomb", "match.CanBuy(player)", "weapons.MagazineAmmo", "weapons.ReserveAmmo",
        "match.RemainingTime", "match.TerroristScore", "match.CounterTerroristScore",
        "Resources.Load<CSMClassicHudSpriteLibrary>",
        "Screen.height / ReferenceHeight", "GUI.matrix",
        "AddComponent<CSMClassicHud>", "CSMMatchPlayer", "SaveAsPrefabAsset",
        "d_ak47", "d_awp", "d_m4a1", "d_deagle", "d_knife", "d_famas",
    ]
    missing = [item for item in required if item not in runtime + installer]
    if "private void RefreshSnapshot()" not in runtime or "private void OnGUI()" not in runtime:
        missing.append("cached runtime snapshot and GUI rendering")
    if "Mathf.CeilToInt(match.RemainingTime)" not in runtime:
        missing.append("rounded-up round clock")
    if "DrawNumber(minutes, width * 0.5f - 44f, top, 2, true)" not in runtime:
        missing.append("two-digit minute display")
    if missing:
        print("Classic HUD source checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("Classic HUD source checks passed: gameplay bindings, original sprite mapping, and height-scaled layout.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
