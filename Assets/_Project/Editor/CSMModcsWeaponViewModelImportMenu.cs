#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;
using CounterStrikeMemories.Combat;

namespace CounterStrikeMemories.Editor
{
    /// <summary>
    /// Imports the approved modcs.zip AK-47 first-person model from the committed
    /// conversion package. QC-declared WAV events are routed at runtime by CSMWeaponViewModel.
    /// </summary>
    public static class CSMModcsWeaponViewModelImportMenu
    {
        private const string BundledPackageAssetPath = "Assets/SourceAssets/Converted/modcs-weapon-conversion.zip";
        private const string BundledOutputAssetPath = "Assets/_Project/Art/Weapons/AK47";
        private const string HeldModelOutputAssetPath = BundledOutputAssetPath + "/Held";
        private const string WorldModelOutputAssetPath = BundledOutputAssetPath + "/World";
        private const string HeldModelPrefabAssetPath = HeldModelOutputAssetPath + "/p_ak47.prefab";
        private const string WorldModelPrefabAssetPath = WorldModelOutputAssetPath + "/w_ak47.prefab";
        private const string PickupPrefabAssetPath = BundledOutputAssetPath + "/AK47_Pickup.prefab";
        private const string Ak47DefinitionAssetPath = "Assets/_Project/Data/Weapons/Weapon_AK47.asset";

        [MenuItem("Counter-Strike Memories/Import modcs AK-47 ViewModel from Package...")]
        private static void ImportAk47()
        {
            string package = EditorUtility.OpenFilePanel("Select converted modcs weapon package", "", "zip");
            if (string.IsNullOrEmpty(package))
                return;
            string output = EditorUtility.SaveFolderPanel("Choose output folder inside Assets", "Assets", "ModcsAK47");
            if (string.IsNullOrEmpty(output))
                return;

            try
            {
                ImportPackage(package, output);
                EditorUtility.DisplayDialog("modcs AK-47 import",
                    "The original archive AK-47 model, animations, attachments, hitboxes, and WAV files were imported. " +
                    "Visual alignment and Play Mode verification still need to be performed in Unity.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("modcs AK-47 import failed", exception.Message, "OK");
            }
        }

        public static bool ImportBundledAk47IfNeeded()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string package = Path.Combine(projectRoot, BundledPackageAssetPath.Replace('/', Path.DirectorySeparatorChar));
            string prefabPath = BundledOutputAssetPath + "/v_ak47.prefab";
            string firstSoundPath = BundledOutputAssetPath + "/Resources/Sounds/weapons/ak47-1.wav";
            string secondSoundPath = BundledOutputAssetPath + "/Resources/Sounds/weapons/ak47-2.wav";

            try
            {
                bool complete = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null &&
                    AssetDatabase.LoadAssetAtPath<GameObject>(HeldModelPrefabAssetPath) != null &&
                    AssetDatabase.LoadAssetAtPath<GameObject>(WorldModelPrefabAssetPath) != null &&
                    AssetDatabase.LoadAssetAtPath<CSMWeaponPickup>(PickupPrefabAssetPath) != null &&
                    AssetDatabase.LoadAssetAtPath<AudioClip>(firstSoundPath) != null &&
                    AssetDatabase.LoadAssetAtPath<AudioClip>(secondSoundPath) != null;
                if (!complete)
                {
                    if (!File.Exists(package))
                    {
                        Debug.LogWarning("Bundled original modcs weapon package is missing: " + package);
                        return false;
                    }
                    string output = Path.Combine(projectRoot, BundledOutputAssetPath.Replace('/', Path.DirectorySeparatorChar));
                    ImportPackage(package, output, true);
                }
                else
                {
                    CSMDust2LocalPlayerBuilder.BindImportedAk47ViewModel(prefabPath);
                    CSMDust2LocalPlayerBuilder.BindImportedAk47Audio(firstSoundPath, secondSoundPath);
                    BindAk47PickupPrefab();
                }

                return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        private static void ImportPackage(string package, string output, bool importAdditionalAk47Roles = false)
        {
            string extractionRoot = ExtractPackage(package);
            string modelsRoot = Path.Combine(extractionRoot, "modcs", "models");
            string modelFolder = Path.Combine(modelsRoot, "v_ak47");
            string manifest = Path.Combine(modelsRoot, "viewmodel_import_manifest.json");
            string soundsFolder = Path.Combine(extractionRoot, "modcs", "sound");

            if (!Directory.Exists(modelFolder))
                throw new DirectoryNotFoundException("Converted v_ak47 folder not found: " + modelFolder);
            if (!File.Exists(manifest))
                throw new FileNotFoundException("viewmodel_import_manifest.json not found: " + manifest);
            if (!Directory.Exists(soundsFolder))
                throw new DirectoryNotFoundException("Converted archive sound folder not found: " + soundsFolder);

            string assetPath = ToAssetPath(output);
            CopySounds(soundsFolder, Path.Combine(output, "Resources", "Sounds"));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            CSMGoldSrcViewModelImporter.ImportModel(modelFolder, assetPath);

            if (importAdditionalAk47Roles)
            {
                string heldModelFolder = Path.Combine(modelsRoot, "p_ak47");
                string worldModelFolder = Path.Combine(modelsRoot, "w_ak47");
                if (!Directory.Exists(heldModelFolder) || !Directory.Exists(worldModelFolder))
                    throw new DirectoryNotFoundException("The converted package is missing the original p_ak47 or w_ak47 model folder.");

                CSMGoldSrcViewModelImporter.ImportModel(heldModelFolder, HeldModelOutputAssetPath);
                CSMGoldSrcViewModelImporter.ImportModel(worldModelFolder, WorldModelOutputAssetPath);
                CreateAk47PickupPrefab();
            }

            CSMDust2LocalPlayerBuilder.BindImportedAk47ViewModel(assetPath + "/v_ak47.prefab");
            CSMDust2LocalPlayerBuilder.BindImportedAk47Audio(
                assetPath + "/Resources/Sounds/weapons/ak47-1.wav",
                assetPath + "/Resources/Sounds/weapons/ak47-2.wav");
            if (importAdditionalAk47Roles)
                BindAk47PickupPrefab();
            AssetDatabase.SaveAssets();
        }

        private static void CreateAk47PickupPrefab()
        {
            CSMWeaponDefinition definition = AssetDatabase.LoadAssetAtPath<CSMWeaponDefinition>(Ak47DefinitionAssetPath);
            GameObject worldModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorldModelPrefabAssetPath);
            if (definition == null || worldModelPrefab == null)
                throw new InvalidOperationException("AK-47 definition or imported original w_ak47 prefab is missing.");

            GameObject root = new GameObject("AK47_Pickup");
            try
            {
                GameObject model = PrefabUtility.InstantiatePrefab(worldModelPrefab) as GameObject;
                if (model == null)
                    throw new InvalidOperationException("Unity could not instantiate the imported original w_ak47 prefab.");
                model.transform.SetParent(root.transform, false);

                bool hasBounds = false;
                Bounds combinedBounds = default;
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds localBounds = renderer.localBounds;
                    Matrix4x4 toRoot = root.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                    for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = localBounds.center + Vector3.Scale(localBounds.extents, new Vector3(x, y, z));
                        Vector3 point = toRoot.MultiplyPoint3x4(corner);
                        if (!hasBounds)
                        {
                            combinedBounds = new Bounds(point, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                            combinedBounds.Encapsulate(point);
                    }
                }

                if (!hasBounds || combinedBounds.size.sqrMagnitude < 0.0001f)
                    throw new InvalidOperationException("The imported original w_ak47 prefab has no usable renderer bounds.");

                combinedBounds.Expand(new Vector3(0.06f, 0.06f, 0.06f));
                BoxCollider pickupTrigger = root.AddComponent<BoxCollider>();
                pickupTrigger.center = combinedBounds.center;
                pickupTrigger.size = combinedBounds.size;
                pickupTrigger.isTrigger = true;

                GameObject solidColliderObject = new GameObject("Ground Collision");
                solidColliderObject.transform.SetParent(root.transform, false);
                BoxCollider groundCollider = solidColliderObject.AddComponent<BoxCollider>();
                groundCollider.center = combinedBounds.center;
                groundCollider.size = combinedBounds.size;

                Rigidbody body = root.AddComponent<Rigidbody>();
                body.mass = 2f;
                body.useGravity = true;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                CSMWeaponPickup pickup = root.AddComponent<CSMWeaponPickup>();
                SerializedObject pickupData = new SerializedObject(pickup);
                pickupData.FindProperty("definition").objectReferenceValue = definition;
                pickupData.FindProperty("magazineAmmo").intValue = -1;
                pickupData.FindProperty("reserveAmmo").intValue = -1;
                pickupData.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabAssetPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BindAk47PickupPrefab()
        {
            CSMWeaponDefinition definition = AssetDatabase.LoadAssetAtPath<CSMWeaponDefinition>(Ak47DefinitionAssetPath);
            CSMWeaponPickup pickup = AssetDatabase.LoadAssetAtPath<CSMWeaponPickup>(PickupPrefabAssetPath);
            if (definition == null || pickup == null)
                throw new InvalidOperationException("The AK-47 pickup prefab or weapon definition is missing.");

            SerializedObject data = new SerializedObject(definition);
            SerializedProperty property = data.FindProperty("pickupPrefab");
            if (property == null)
                throw new InvalidOperationException("Weapon definition has no pickupPrefab field.");
            property.objectReferenceValue = pickup;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
        }

        private static string ExtractPackage(string package)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string destinationRoot = Path.Combine(projectRoot, "Library", "CSM", "ModcsWeaponConversion");
            if (Directory.Exists(destinationRoot))
                Directory.Delete(destinationRoot, true);
            Directory.CreateDirectory(destinationRoot);

            string rootPrefix = destinationRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            using (FileStream file = File.OpenRead(package))
            using (ZipArchive archive = new ZipArchive(file, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                    string destination = Path.GetFullPath(Path.Combine(destinationRoot, relative));
                    if (!destination.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Unsafe path in conversion package: " + entry.FullName);
                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                    {
                        Directory.CreateDirectory(destination);
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    using (Stream input = entry.Open())
                    using (FileStream output = File.Create(destination))
                        input.CopyTo(output);
                }
            }
            return destinationRoot;
        }

        private static string ToAssetPath(string folder)
        {
            string assets = Path.GetFullPath(Application.dataPath);
            string full = Path.GetFullPath(folder);
            if (!full.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Output must be a folder below this Unity project's Assets directory.");
            return "Assets" + full.Substring(assets.Length).Replace('\\', '/');
        }

        private static void CopySounds(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source, "*.wav", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string target = Path.Combine(destination, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        }
    }
}
#endif
