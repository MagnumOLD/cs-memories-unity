#!/usr/bin/env python3
"""Source-level checks for automatic binding of the imported original AK-47 viewmodel."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BUILDER = ROOT / "Assets/_Project/Editor/CSMDust2LocalPlayerBuilder.cs"
DEFINITION = ROOT / "Assets/_Project/Scripts/Combat/CSMWeaponDefinition.cs"
VIEWMODEL = ROOT / "Assets/_Project/Scripts/Combat/CSMWeaponViewModel.cs"
IMPORTER = ROOT / "Assets/_Project/Editor/CSMGoldSrcViewModelImporter.cs"

def main() -> int:
    builder = BUILDER.read_text(encoding="utf-8")
    definition = DEFINITION.read_text(encoding="utf-8")
    viewmodel = VIEWMODEL.read_text(encoding="utf-8")
    importer = IMPORTER.read_text(encoding="utf-8")
    import_menu = (ROOT / "Assets/_Project/Editor/CSMModcsWeaponViewModelImportMenu.cs").read_text(encoding="utf-8")
    required = [
        '[MenuItem("Counter-Strike Memories/Bind Imported AK-47 ViewModel")]',
        'LoadImportedPrefab(importedPrefabPath, "v_ak47")',
        'AssetDatabase.LoadAssetAtPath<GameObject>(assetPath)',
        'FindProperty("viewModelPrefab")',
        "TryBindImportedAk47ViewModel(ak47, out string ak47PrefabPath)",
        "AssetDatabase.SaveAssets()",
        "definition.ViewModelPrefab == null",
    ]
    missing = [item for item in required if item not in builder]
    if "viewModelPrefab" not in definition or "ViewModelPrefab=>viewModelPrefab" not in definition:
        missing.append("weapon definition viewmodel prefab property")
    if "Instantiate(definition.ViewModelPrefab, playerCamera.transform, false)" not in viewmodel:
        missing.append("camera-parented runtime prefab instantiation")
    if "PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath)" not in importer:
        missing.append("importer-generated prefab output")
    if "CreateAttachments(bones, model.attachments, driver, model.scale)" not in importer:
        missing.append("QC attachment import")
    if 'CSMDust2LocalPlayerBuilder.BindImportedAk47ViewModel(assetPath + "/v_ak47.prefab");' not in import_menu:
        missing.append("exact-path automatic binding after package import")
    if 'assetRoot + "/" + model.model + ".prefab"' not in importer:
        missing.append("deterministic imported prefab path")
    for token in ("p_ak47.prefab", "w_ak47.prefab", "AK47_Pickup.prefab", "ImportModel(heldModelFolder", "ImportModel(worldModelFolder", "CreateAk47PickupPrefab", "pickupPrefab"):
        if token not in import_menu:
            missing.append("original AK-47 held/world/pickup import: " + token)
    if "fireAudioAlternate" not in definition or "FireAudioAlternate" not in definition:
        missing.append("alternate AK-47 fire sound field")
    if "UnityEngine.Random.value >= 0.5f" not in viewmodel:
        missing.append("randomized original AK-47 fire sound variant")
    if "BindImportedAk47Audio(" not in import_menu or '"/Resources/Sounds/weapons/ak47-1.wav"' not in import_menu or '"/Resources/Sounds/weapons/ak47-2.wav"' not in import_menu:
        missing.append("verified original archive AK-47 fire sound mapping")
    if missing:
        print("AK-47 viewmodel binding checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("AK-47 viewmodel binding checks passed: exact imported prefab discovery, ScriptableObject binding, camera-parented runtime instantiation, and QC attachment generation.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
