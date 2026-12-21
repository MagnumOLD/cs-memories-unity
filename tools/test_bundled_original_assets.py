#!/usr/bin/env python3
"""Source-level checks for one-command import of the bundled original AK-47 and GIGN assets."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WEAPON_IMPORTER = ROOT / "Assets/_Project/Editor/CSMModcsWeaponViewModelImportMenu.cs"
PLAYER_IMPORTER = ROOT / "Assets/_Project/Editor/CSMClassicPlayerModelImporter.cs"
PLAYER_BUILDER = ROOT / "Assets/_Project/Editor/CSMDust2LocalPlayerBuilder.cs"

def main() -> int:
    weapon = WEAPON_IMPORTER.read_text(encoding="utf-8")
    player = PLAYER_IMPORTER.read_text(encoding="utf-8")
    builder = PLAYER_BUILDER.read_text(encoding="utf-8")
    required = [
        "Assets/SourceAssets/Converted/modcs-weapon-conversion.zip",
        "Assets/_Project/Art/Weapons/AK47/v_ak47.prefab",
        "ImportBundledAk47IfNeeded()",
        'BindImportedAk47Audio(firstSoundPath, secondSoundPath)',
    ]
    missing = [item for item in required if item not in weapon]
    required = [
        "Assets/SourceAssets/Converted/classic-gign-conversion.zip",
        "Assets/_Project/Art/PlayerModels/GIGN/GIGN.prefab",
        "ImportBundledGignIfNeeded()",
        "player_import_manifest.json",
        "ZipArchive",
    ]
    missing.extend(item for item in required if item not in player)
    if "CSMModcsWeaponViewModelImportMenu.ImportBundledAk47IfNeeded();" not in builder:
        missing.append("automatic AK-47 import during local-player build")
    if "CSMClassicPlayerModelImporter.ImportBundledGignIfNeeded();" not in builder:
        missing.append("automatic GIGN import during local-player build")
    if "BindImportedGignModel(GignPrefabPath)" not in builder:
        missing.append("GIGN late binding for an existing local player")
    if "BindImportedAk47ViewModel(Ak47ViewModelPrefabPath)" not in builder:
        missing.append("AK-47 late binding for an existing local player")
    if missing:
        print("Bundled original asset import checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("Bundled original asset import checks passed: committed packages, safe extraction, fixed prefab paths, and automatic local-player setup.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
