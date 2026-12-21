#if UNITY_EDITOR
using System.Collections.Generic;
using CounterStrikeMemories.Combat;
using CounterStrikeMemories.Match;
using CounterStrikeMemories.Player;
using CounterStrikeMemories.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CounterStrikeMemories.Editor
{
    /// <summary>
    /// Adds one offline local player to the currently open, source-validated de_dust2 production scene.
    /// The original BSP and generated map geometry are never modified.
    /// </summary>
    public static class CSMDust2LocalPlayerBuilder
    {
        private const string ProductionScenePath = "Assets/_Project/Scenes/de_dust2.unity";
        private const string PlayerRootName = "CSM_LOCAL_PLAYER";
        private const string Ak47DefinitionPath = "Assets/_Project/Data/Weapons/Weapon_AK47.asset";
        private const string Ak47ViewModelPrefabPath = "Assets/_Project/Art/Weapons/AK47/v_ak47.prefab";
        private const string GignPrefabPath = "Assets/_Project/Art/PlayerModels/GIGN/GIGN.prefab";

        [MenuItem("Counter-Strike Memories/Bind Imported GIGN Model to Local Player")]
        public static void BindImportedGignModel()
        {
            BindImportedGignModel(null);
        }

        public static void BindImportedGignModel(string importedPrefabPath)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ProductionScenePath)
            {
                Debug.LogError("Open the de_dust2 production scene before binding the GIGN model.");
                return;
            }

            GameObject player = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == PlayerRootName) { player = root; break; }
            if (player == null)
            {
                Debug.LogError("The de_dust2 local player has not been built yet.");
                return;
            }

            GameObject gignPrefab = LoadImportedPrefab(importedPrefabPath, "GIGN");
            if (gignPrefab == null)
            {
                Debug.LogWarning("The exact imported GIGN.prefab was not found. Expected path: " + importedPrefabPath);
                return;
            }

            CSMPlayerModelPresenter presenter = player.GetComponent<CSMPlayerModelPresenter>();
            if (presenter == null)
            {
                Debug.LogError("The local player has no CSMPlayerModelPresenter component.");
                return;
            }

            SerializedObject data = new SerializedObject(presenter);
            SerializedProperty modelProperty = data.FindProperty("initialModelPrefab");
            if (modelProperty == null)
            {
                Debug.LogError("The player model presenter has no initialModelPrefab field.");
                return;
            }
            modelProperty.objectReferenceValue = gignPrefab;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presenter);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                Debug.LogWarning("GIGN was assigned, but Unity could not save the de_dust2 scene automatically.", player);
            Debug.Log("Classic GIGN prefab assigned to the existing de_dust2 local player: " +
                AssetDatabase.GetAssetPath(gignPrefab) + ". Unity visual and Play Mode verification is still required.", player);
        }

        [MenuItem("Counter-Strike Memories/Bind Imported AK-47 ViewModel")]
        public static void BindImportedAk47ViewModel()
        {
            BindImportedAk47ViewModel(null);
        }

        public static void BindImportedAk47ViewModel(string importedPrefabPath)
        {
            CSMWeaponDefinition ak47 = AssetDatabase.LoadAssetAtPath<CSMWeaponDefinition>(Ak47DefinitionPath);
            if (ak47 == null)
            {
                Debug.LogError("The AK-47 weapon definition is missing. Create the CS 1.6 weapon reference presets first.");
                return;
            }

            GameObject prefab = LoadImportedPrefab(importedPrefabPath, "v_ak47");
            if (prefab == null)
            {
                Debug.LogWarning("The exact imported v_ak47.prefab was not found. Expected path: " + importedPrefabPath);
                return;
            }

            SerializedObject data = new SerializedObject(ak47);
            SerializedProperty prefabProperty = data.FindProperty("viewModelPrefab");
            if (prefabProperty == null)
                throw new System.InvalidOperationException("Weapon definition has no viewModelPrefab field.");
            prefabProperty.objectReferenceValue = prefab;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ak47);
            AssetDatabase.SaveAssets();
            Debug.Log("Original archive AK-47 first-person prefab bound to Weapon_AK47: " +
                AssetDatabase.GetAssetPath(prefab) + ". Camera alignment still requires Unity visual verification.");
        }

        public static void BindImportedAk47Audio(string firstShotPath, string secondShotPath)
        {
            CSMWeaponDefinition ak47 = AssetDatabase.LoadAssetAtPath<CSMWeaponDefinition>(Ak47DefinitionPath);
            if (ak47 == null)
                throw new System.InvalidOperationException("The AK-47 weapon definition is missing.");

            AudioClip first = AssetDatabase.LoadAssetAtPath<AudioClip>(firstShotPath);
            AudioClip second = AssetDatabase.LoadAssetAtPath<AudioClip>(secondShotPath);
            if (first == null || second == null)
                throw new System.InvalidOperationException("Both original AK-47 firing sounds must exist: " +
                    firstShotPath + " | " + secondShotPath);

            SerializedObject data = new SerializedObject(ak47);
            data.FindProperty("fireAudio").objectReferenceValue = first;
            data.FindProperty("fireAudioAlternate").objectReferenceValue = second;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ak47);
            AssetDatabase.SaveAssets();
            Debug.Log("Original CS 1.6 AK-47 fire sounds assigned: " +
                AssetDatabase.GetAssetPath(first) + " and " + AssetDatabase.GetAssetPath(second));
        }

        private static bool TryBindImportedAk47ViewModel(CSMWeaponDefinition definition, out string prefabPath)
        {
            prefabPath = null;
            GameObject prefab = LoadImportedPrefab(Ak47ViewModelPrefabPath, "v_ak47");
            if (prefab == null) prefab = LoadImportedPrefab(null, "v_ak47");
            prefabPath = prefab != null ? AssetDatabase.GetAssetPath(prefab) : null;
            if (prefab == null)
                return false;

            SerializedObject data = new SerializedObject(definition);
            SerializedProperty prefabProperty = data.FindProperty("viewModelPrefab");
            if (prefabProperty == null)
                throw new System.InvalidOperationException("Weapon definition has no viewModelPrefab field.");
            if (prefabProperty.objectReferenceValue != prefab)
            {
                prefabProperty.objectReferenceValue = prefab;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(definition);
            }
            return true;
        }

        private static GameObject LoadImportedPrefab(string assetPath, string prefabName)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                string[] guids = AssetDatabase.FindAssets(prefabName + " t:Prefab", new[] { "Assets" });
                string match = null;
                foreach (string guid in guids)
                {
                    string candidate = AssetDatabase.GUIDToAssetPath(guid);
                    if (!string.Equals(System.IO.Path.GetFileName(candidate), prefabName + ".prefab", System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (match != null)
                    {
                        Debug.LogError("Multiple " + prefabName + ".prefab assets exist. Refusing ambiguous automatic binding.");
                        return null;
                    }
                    match = candidate;
                }
                assetPath = match;
            }

            if (string.IsNullOrEmpty(assetPath) ||
                !string.Equals(System.IO.Path.GetFileName(assetPath), prefabName + ".prefab", System.StringComparison.OrdinalIgnoreCase))
                return null;
            return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        }

        private static GameObject FindClassicWeaponViewModelPrefab(string modelName, out string assetPath)
        {
            assetPath = null;
            string[] guids = AssetDatabase.FindAssets(modelName + " t:Prefab", new[] { "Assets" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.Equals(System.IO.Path.GetFileName(path), modelName + ".prefab", System.StringComparison.OrdinalIgnoreCase))
                    continue;
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;
                assetPath = path;
                return prefab;
            }
            return null;
        }

        [MenuItem("Counter-Strike Memories/Build de_dust2 Local Player")]
        public static void BuildLocalPlayer()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ProductionScenePath)
            {
                Debug.LogError("Open the de_dust2 production scene before building the local player. No other scene will be modified.");
                return;
            }

            CSMMatchManager match = FindMatchManager(scene);
            if (match == null || match.Rules == null)
            {
                Debug.LogError("The production scene needs a CSMMatchManager with CSMMatchRules.");
                return;
            }

            CSMSpawnPoint[] spawns = FindObjectsInScene<CSMSpawnPoint>(scene);
            CSMSpawnPoint spawn = null;
            foreach (CSMSpawnPoint candidate in spawns)
                if (candidate.Team == CSMTeam.CounterTerrorists) { spawn = candidate; break; }
            if (spawn == null)
            {
                Debug.LogError("No source-measured Counter-Terrorist spawn point was found.");
                return;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == PlayerRootName)
                {
                    CSMWeaponReferencePresetBuilder.CreatePresets();
                    CSMModcsWeaponViewModelImportMenu.ImportBundledAk47IfNeeded();
                    CSMClassicPlayerModelImporter.ImportBundledGignIfNeeded();
                    BindImportedAk47ViewModel(Ak47ViewModelPrefabPath);
                    BindImportedGignModel(GignPrefabPath);
                    ValidateLocalPlayer();
                    return;
                }

            CSMWeaponReferencePresetBuilder.CreatePresets();
            CSMModcsWeaponViewModelImportMenu.ImportBundledAk47IfNeeded();
            CSMClassicPlayerModelImporter.ImportBundledGignIfNeeded();
            CSMWeaponDefinition ak47 = AssetDatabase.LoadAssetAtPath<CSMWeaponDefinition>(Ak47DefinitionPath);
            if (ak47 == null)
            {
                Debug.LogError("The approved CS 1.6 AK-47 reference definition could not be created.");
                return;
            }

            bool ak47ViewModelBound = TryBindImportedAk47ViewModel(ak47, out string ak47PrefabPath);
            if (ak47ViewModelBound)
                AssetDatabase.SaveAssets();

            GameObject player = new GameObject(PlayerRootName);
            Undo.RegisterCreatedObjectUndo(player, "Build de_dust2 local player");
            SceneManager.MoveGameObjectToScene(player, scene);
            player.transform.SetPositionAndRotation(spawn.Position, spawn.Rotation);

            CharacterController character = player.AddComponent<CharacterController>();
            character.minMoveDistance = 0f;

            GameObject cameraObject = new GameObject("Player Camera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = Vector3.up * GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            // CSMPlayerController applies GoldSrc's 90-degree horizontal FOV for the active aspect ratio.
            camera.nearClipPlane = 0.01f;
            cameraObject.AddComponent<AudioListener>();

            CSMPlayerController movement = player.AddComponent<CSMPlayerController>();
            CSMHealthArmor health = player.AddComponent<CSMHealthArmor>();
            CSMWeaponController weapons = player.AddComponent<CSMWeaponController>();
            CSMMatchPlayer matchPlayer = player.AddComponent<CSMMatchPlayer>();
            CSMPlayerModelPresenter modelPresenter = player.AddComponent<CSMPlayerModelPresenter>();
            player.AddComponent<CSMPlayerModelLifecycle>();
            AudioSource audio = player.AddComponent<AudioSource>();
            CSMWeaponViewModel weaponPresentation = player.AddComponent<CSMWeaponViewModel>();
            CSMClassicHud hud = player.AddComponent<CSMClassicHud>();

            SerializedObject movementData = new SerializedObject(movement);
            movementData.FindProperty("playerCamera").objectReferenceValue = camera;
            movementData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject weaponData = new SerializedObject(weapons);
            weaponData.FindProperty("playerCamera").objectReferenceValue = camera;
            weaponData.FindProperty("playerRoot").objectReferenceValue = player.transform;
            weaponData.FindProperty("startingPrimary").objectReferenceValue = ak47;
            weaponData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject playerData = new SerializedObject(matchPlayer);
            playerData.FindProperty("team").enumValueIndex = (int)CSMTeam.CounterTerrorists;
            playerData.FindProperty("match").objectReferenceValue = match;
            playerData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject modelData = new SerializedObject(modelPresenter);
            modelData.FindProperty("localViewCamera").objectReferenceValue = camera;
            GameObject gignPrefab = LoadImportedPrefab(GignPrefabPath, "GIGN");
            if (gignPrefab == null) gignPrefab = LoadImportedPrefab(null, "GIGN");
            SerializedProperty modelPrefabProperty = modelData.FindProperty("initialModelPrefab");
            if (modelPrefabProperty != null)
                modelPrefabProperty.objectReferenceValue = gignPrefab;
            modelData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject viewModelData = new SerializedObject(weaponPresentation);
            viewModelData.FindProperty("weaponController").objectReferenceValue = weapons;
            viewModelData.FindProperty("playerCamera").objectReferenceValue = camera;
            viewModelData.FindProperty("audioSource").objectReferenceValue = audio;
            viewModelData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject hudData = new SerializedObject(hud);
            hudData.FindProperty("player").objectReferenceValue = matchPlayer;
            hudData.FindProperty("match").objectReferenceValue = match;
            hudData.FindProperty("spriteLibrary").objectReferenceValue =
                Resources.Load<CSMClassicHudSpriteLibrary>("ClassicHUD/CSMClassicHudSpriteLibrary");
            hudData.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(player);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                Debug.LogWarning("Local player was created, but Unity could not save the de_dust2 scene automatically.", player);
            Selection.activeGameObject = player;

            if (gignPrefab == null)
                Debug.LogWarning("Local player and gameplay systems were created, but the imported GIGN prefab was not found. The first-person camera and gameplay work without the third-person model; import GIGN to complete player presentation.", player);
            if (!ak47ViewModelBound)
                Debug.LogWarning("The AK-47 gameplay definition is assigned, but its original first-person prefab is not imported yet. Import the converted modcs AK-47 package, then use Counter-Strike Memories > Bind Imported AK-47 ViewModel.", player);
            else
                Debug.Log("Original archive AK-47 viewmodel prefab assigned: " + ak47PrefabPath, player);
            Debug.Log("Local CT player structure created with classic HUD and gameplay bindings. Unity Play Mode and visual alignment verification are still required.", player);
        }

        [MenuItem("Counter-Strike Memories/Validate de_dust2 Local Player")]
        public static void ValidateLocalPlayer()
        {
            Scene scene = SceneManager.GetActiveScene();
            List<string> errors = new List<string>();
            GameObject player = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == PlayerRootName) player = root;
            if (player == null) errors.Add("Local player root is missing.");
            else
            {
                Require< CharacterController >(player, errors);
                Require<CSMPlayerController>(player, errors);
                Require<CSMHealthArmor>(player, errors);
                Require<CSMWeaponController>(player, errors);
                Require<CSMMatchPlayer>(player, errors);
                Require<CSMPlayerModelPresenter>(player, errors);
                Require<CSMPlayerModelLifecycle>(player, errors);
                Require<CSMWeaponViewModel>(player, errors);
                Require<CSMClassicHud>(player, errors);
                CSMPlayerModelPresenter presenter = player.GetComponent<CSMPlayerModelPresenter>();
                if (presenter != null)
                {
                    SerializedObject modelData = new SerializedObject(presenter);
                    if (modelData.FindProperty("initialModelPrefab").objectReferenceValue == null)
                        errors.Add("The classic GIGN player model prefab is not assigned.");
                }
                if (player.GetComponentInChildren<Camera>(true) == null)
                    errors.Add("Player camera is missing.");
                CSMWeaponController weapons = player.GetComponent<CSMWeaponController>();
                if (weapons != null)
                {
                    SerializedObject data = new SerializedObject(weapons);
                    CSMWeaponDefinition definition = data.FindProperty("startingPrimary").objectReferenceValue as CSMWeaponDefinition;
                    if (definition == null)
                        errors.Add("Starting AK-47 definition is not assigned.");
                    else
                    {
                        if (definition.ViewModelPrefab == null)
                            errors.Add("The AK-47 gameplay definition has no imported first-person viewmodel prefab.");
                        if (definition.PickupPrefab == null)
                            errors.Add("The AK-47 gameplay definition has no original world-model pickup prefab.");
                        else
                        {
                            Collider pickupTrigger = definition.PickupPrefab.GetComponent<Collider>();
                            if (pickupTrigger == null || !pickupTrigger.isTrigger)
                                errors.Add("The AK-47 pickup prefab is missing its raycast trigger collider.");
                            if (definition.PickupPrefab.GetComponent<Rigidbody>() == null)
                                errors.Add("The AK-47 pickup prefab is missing its physics Rigidbody.");
                            if (definition.PickupPrefab.GetComponentsInChildren<Collider>(true).Length < 2)
                                errors.Add("The AK-47 pickup prefab is missing its separate solid ground collider.");
                        }
                    }

                    if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Weapons/AK47/Held/p_ak47.prefab") == null)
                        errors.Add("The original p_ak47 player-held model prefab is missing.");
                    if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Weapons/AK47/World/w_ak47.prefab") == null)
                        errors.Add("The original w_ak47 world model prefab is missing.");
                }
            }

            if (errors.Count == 0)
                Debug.Log("Local player structure and required gameplay components passed validation. This is an Editor structural check, not a Play Mode test.");
            else
                foreach (string error in errors) Debug.LogError(error);
        }

        private static void Require<T>(GameObject target, List<string> errors) where T : Component
        {
            if (target.GetComponent<T>() == null)
                errors.Add("Local player is missing " + typeof(T).Name + ".");
        }

        private static GameObject FindClassicModelPrefab(string modelName)
        {
            string[] guids = AssetDatabase.FindAssets(modelName + " t:Prefab", new[] { "Assets" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(System.IO.Path.GetFileName(path), modelName + ".prefab", System.StringComparison.OrdinalIgnoreCase))
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        private static T[] FindObjectsInScene<T>(Scene scene) where T : Component
        {
            var results = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
                results.AddRange(root.GetComponentsInChildren<T>(true));
            return results.ToArray();
        }

        private static CSMMatchManager FindMatchManager(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                CSMMatchManager manager = root.GetComponentInChildren<CSMMatchManager>(true);
                if (manager != null) return manager;
            }
            return null;
        }
    }
}
#endif
