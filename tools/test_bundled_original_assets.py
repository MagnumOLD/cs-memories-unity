#!/usr/bin/env python3
"""Source-level checks for one-command import of the bundled original AK-47 and GIGN assets."""
from pathlib import Path
import json
import zipfile

ROOT = Path(__file__).resolve().parents[1]
WEAPON_IMPORTER = ROOT / "Assets/_Project/Editor/CSMModcsWeaponViewModelImportMenu.cs"
PLAYER_IMPORTER = ROOT / "Assets/_Project/Editor/CSMClassicPlayerModelImporter.cs"
PLAYER_BUILDER = ROOT / "Assets/_Project/Editor/CSMDust2LocalPlayerBuilder.cs"
WEAPON_RUNTIME = ROOT / "Assets/_Project/Scripts/Combat/CSMWeaponController.cs"
MATCH_PLAYER = ROOT / "Assets/_Project/Scripts/Match/CSMMatchPlayer.cs"

def main() -> int:
    weapon = WEAPON_IMPORTER.read_text(encoding="utf-8")
    player = PLAYER_IMPORTER.read_text(encoding="utf-8")
    builder = PLAYER_BUILDER.read_text(encoding="utf-8")
    weapon_runtime = WEAPON_RUNTIME.read_text(encoding="utf-8")
    match_player = MATCH_PLAYER.read_text(encoding="utf-8")
    required = [
        "Assets/SourceAssets/Converted/modcs-weapon-conversion.zip",
        "ImportBundledAk47IfNeeded()",
        'BindImportedAk47Audio(firstSoundPath, secondSoundPath)',
        "ImportModel(heldModelFolder, HeldModelOutputAssetPath)",
        "ImportModel(worldModelFolder, WorldModelOutputAssetPath)",
        "CreateAk47PickupPrefab()",
        "BindAk47PickupPrefab()",
        "Rigidbody",
        "pickupTrigger.isTrigger = true",
        "groundCollider.size = combinedBounds.size",
        "FindProperty(\"pickupPrefab\")",
    ]
    missing = [item for item in required if item not in weapon]
    if "Assets/_Project/Art/Weapons/AK47/v_ak47.prefab" not in builder:
        missing.append("fixed AK-47 prefab destination")
    if "Assets/_Project/Art/PlayerModels/GIGN/GIGN.prefab" not in builder:
        missing.append("fixed GIGN prefab destination")
    required = [
        "Assets/SourceAssets/Converted/classic-gign-conversion.zip",
        "ImportBundledGignIfNeeded()",
        "player_import_manifest.json",
        "ZipArchive",
    ]
    missing.extend(item for item in required if item not in player)
    if "CSMModcsWeaponViewModelImportMenu.ImportBundledAk47IfNeeded();" not in builder:
        missing.append("automatic AK-47 import during local-player build")
    if "public void DropAllWeapons()" not in weapon_runtime:
        missing.append("runtime drop of all carried weapons on death")
    if "DropState(inventory[i]" not in weapon_runtime or "ForceMode.Impulse" not in weapon_runtime:
        missing.append("physics-driven weapon drops with retained ammunition")
    if "weapons.DropAllWeapons()" not in match_player:
        missing.append("death event must drop the player's carried weapon instead of deleting it")
    if "CSMClassicPlayerModelImporter.ImportBundledGignIfNeeded();" not in builder:
        missing.append("automatic GIGN import during local-player build")
    if "BindImportedGignModel(GignPrefabPath)" not in builder:
        missing.append("GIGN late binding for an existing local player")
    if "BindImportedAk47ViewModel(Ak47ViewModelPrefabPath)" not in builder:
        missing.append("AK-47 late binding for an existing local player")
    gign_package = ROOT / "Assets/SourceAssets/Converted/classic-gign-conversion.zip"
    weapon_package = ROOT / "Assets/SourceAssets/Converted/modcs-weapon-conversion.zip"
    if not gign_package.is_file():
        missing.append("committed compact classic GIGN conversion package")
    else:
        with zipfile.ZipFile(gign_package) as archive:
            if archive.testzip() is not None:
                missing.append("GIGN package ZIP integrity")
            names = set(archive.namelist())
            if "player_import_manifest.json" not in names:
                missing.append("GIGN package import manifest")
            else:
                manifest = json.loads(archive.read("player_import_manifest.json"))
                models = manifest.get("models", [])
                if len(models) != 1 or models[0].get("model") != "gign":
                    missing.append("GIGN-only package manifest")
                else:
                    model = models[0]
                    refs = [body["smd"] for body in model.get("reference_bodies", [])]
                    refs += [option["smd"] for group in model.get("bodygroups", [])
                             for option in group.get("options", [])
                             if option.get("type") == "studio" and option.get("smd")]
                    refs += [source + ".smd" for sequence in model.get("sequences", [])
                             for source in sequence.get("source_smd", [])]
                    if any("gign/" + relative not in names for relative in refs):
                        missing.append("all manifest-referenced GIGN SMD files")
    if not weapon_package.is_file():
        missing.append("committed original modcs weapon conversion package")
    else:
        with zipfile.ZipFile(weapon_package) as archive:
            if archive.testzip() is not None:
                missing.append("original weapon package ZIP integrity")
            names = set(archive.namelist())
            for relative in (
                "modcs/models/v_ak47/v_ak47.qc",
                "modcs/models/p_ak47/p_ak47.qc",
                "modcs/models/w_ak47/w_ak47.qc",
                "modcs/sound/weapons/ak47-1.wav",
                "modcs/sound/weapons/ak47-2.wav",
                "modcs/sound/weapons/ak47_clipout.wav",
                "modcs/sound/weapons/ak47_clipin.wav",
                "modcs/sound/weapons/ak47_boltpull.wav",
            ):
                if relative not in names:
                    missing.append("weapon package entry " + relative)
    if missing:
        print("Bundled original asset import checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("Bundled original asset import checks passed: committed packages, safe extraction, fixed prefab paths, and automatic local-player setup.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
