#!/usr/bin/env python3
"""Source-level checks for the de_dust2 offline local-player bootstrap."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BUILDER = ROOT / "Assets/_Project/Editor/CSMDust2LocalPlayerBuilder.cs"
PRESENTER = ROOT / "Assets/_Project/Scripts/Player/CSMPlayerModelPresenter.cs"

def main() -> int:
    builder = BUILDER.read_text(encoding="utf-8")
    presenter = PRESENTER.read_text(encoding="utf-8")
    required = [
        "Assets/_Project/Scenes/de_dust2.unity",
        "CSMMatchManager", "CSMSpawnPoint", "CSMTeam.CounterTerrorists",
        "CSMWeaponReferencePresetBuilder.CreatePresets()",
        "Weapon_AK47.asset", "ImportBundledAk47IfNeeded", "PickupPrefab", "GetComponent<Rigidbody>()", "GetComponentsInChildren<Collider>(true).Length < 2", "Held/p_ak47.prefab", "World/w_ak47.prefab", "ImportBundledGignIfNeeded", "TryBindImportedAk47ViewModel", "viewModelPrefab", "BindImportedGignModel", 'LoadImportedPrefab(importedPrefabPath, "GIGN")', "GignPrefabPath", "Ak47ViewModelPrefabPath", "CharacterController", "CSMPlayerController",
        "CSMHealthArmor", "CSMWeaponController", "CSMMatchPlayer",
        "CSMWeaponViewModel", "CSMClassicHud", "CSMPlayerModelLifecycle",
        "localViewCamera", "initialModelPrefab", "MarkSceneDirty", "EditorSceneManager.SaveScene(scene)",
        "BindImportedGignModel(GignPrefabPath)", "BindImportedAk47ViewModel(Ak47ViewModelPrefabPath)", "ValidateLocalPlayer()",
    ]
    missing = [value for value in required if value not in builder]
    if "SetModel(initialModelPrefab)" not in presenter:
        missing.append("initial classic player model setup")
    if "SetLayerRecursively(modelObject, firstPersonHiddenLayer)" not in presenter:
        missing.append("local first-person model camera exclusion")
    if missing:
        print("Local player bootstrap checks failed:")
        for value in missing:
            print(" - " + value)
        return 1
    print("Local player bootstrap checks passed: scene guard, CT spawn, AK-47 prefab binding, GIGN binding, camera, movement, combat, model and HUD wiring.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
