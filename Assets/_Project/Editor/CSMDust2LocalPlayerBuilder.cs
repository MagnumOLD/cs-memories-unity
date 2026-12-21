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
                    Debug.LogError("A local player already exists. Refusing to duplicate or overwrite it.");
                    return;
                }

            CSMWeaponReferencePresetBuilder.CreatePresets();
            CSMWeaponDefinition ak47 = AssetDatabase.LoadAssetAtPath<CSMWeaponDefinition>(Ak47DefinitionPath);
            if (ak47 == null)
            {
                Debug.LogError("The approved CS 1.6 AK-47 reference definition could not be created.");
                return;
            }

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
            camera.fieldOfView = 74f;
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
            GameObject gignPrefab = FindClassicModelPrefab("GIGN");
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
            Selection.activeGameObject = player;

            if (gignPrefab == null)
                Debug.LogWarning("Local player and gameplay systems were created, but the imported GIGN prefab was not found. The first-person camera and gameplay work without the third-person model; import GIGN to complete player presentation.", player);
            else
                Debug.Log("Local CT player created with classic GIGN model, AK-47 reference definition, first-person camera, combat, movement, match state and classic HUD. Unity Play Mode verification is still required.", player);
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
                if (player.GetComponentInChildren<Camera>(true) == null)
                    errors.Add("Player camera is missing.");
                CSMWeaponController weapons = player.GetComponent<CSMWeaponController>();
                if (weapons != null && weapons.ActiveWeaponDefinition == null)
                {
                    SerializedObject data = new SerializedObject(weapons);
                    if (data.FindProperty("startingPrimary").objectReferenceValue == null)
                        errors.Add("Starting AK-47 definition is not assigned.");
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
