#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CounterStrikeMemories.Match;
using CounterStrikeMemories.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CounterStrikeMemories.Editor
{
    public static class CSMDust2GameplayLayoutBuilder
    {
        private const string LayoutPath = "Assets/_Project/Data/Maps/de_dust2_ReferenceLayout.json";
        private const string RootName = "de_dust2_GAMEPLAY_ENTITIES";
        private const string ReferencePreviewPath = "Assets/_Project/Scenes/de_dust2_ReferencePreview.unity";
        private const string ExpectedSourceSha256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286";

        [Serializable]
        public sealed class LayoutFile
        {
            public int schema_version;
            public string map;
            public LayoutSource source;
            public SpawnGroups spawns;
            public VolumeRecord[] bomb_sites;
            public VolumeRecord[] buy_zones;
        }

        [Serializable]
        public sealed class LayoutSource
        {
            public string sha256;
        }

        [Serializable]
        public sealed class SpawnGroups
        {
            public SpawnRecord[] counter_terrorists;
            public SpawnRecord[] terrorists;
        }

        [Serializable]
        public sealed class SpawnRecord
        {
            public int entity_index;
            public float[] unity_position_m;
            public float unity_yaw_degrees;
        }

        [Serializable]
        public sealed class VolumeRecord
        {
            public string id;
            public string team;
            public int model_index;
            public BoxColliderRecord unity_box_collider;
        }

        [Serializable]
        public sealed class BoxColliderRecord
        {
            public float[] center_m;
            public float[] size_m;
        }

        [MenuItem("Counter-Strike Memories/Build de_dust2 Gameplay Entities In Open Scene")]
        public static void BuildGameplayEntities()
        {
            if (!TryLoadLayout(out LayoutFile layout))
                return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("Save the production de_dust2 scene before adding its gameplay entities.");
                return;
            }

            if (scene.path == ReferencePreviewPath)
            {
                Debug.LogError("Gameplay entities must be added to the production map scene, not the local BSP reference preview.");
                return;
            }

            CSMMatchManager manager = FindMatchManager(scene);
            if (manager == null)
            {
                Debug.LogError("Add a CSMMatchManager to the saved production scene before building the Dust2 gameplay entities.");
                return;
            }
            if (manager.Rules == null)
            {
                Debug.LogError("Assign a CSMMatchRules asset to CSMMatchManager before building the Dust2 gameplay entities.");
                return;
            }

            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.name == RootName)
                {
                    Debug.LogError("The de_dust2 gameplay entity root already exists. Refusing to duplicate or overwrite it.");
                    return;
                }
            }

            SerializedObject currentManagerData = new SerializedObject(manager);
            if (HasExistingReferences(currentManagerData))
            {
                Debug.LogError("CSMMatchManager already has gameplay references assigned. Refusing to overwrite them.");
                return;
            }

            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build de_dust2 gameplay entities");
            SceneManager.MoveGameObjectToScene(root, scene);

            List<CSMSpawnPoint> spawnPoints = new List<CSMSpawnPoint>(40);
            List<CSMBombSite> bombSites = new List<CSMBombSite>(2);
            List<CSMBuyZone> buyZones = new List<CSMBuyZone>(2);

            CreateSpawns(root.transform, layout.spawns.counter_terrorists, CSMTeam.CounterTerrorists, "CT", spawnPoints);
            CreateSpawns(root.transform, layout.spawns.terrorists, CSMTeam.Terrorists, "T", spawnPoints);

            foreach (VolumeRecord record in layout.bomb_sites)
                bombSites.Add(CreateBombSite(root.transform, record));

            foreach (VolumeRecord record in layout.buy_zones)
                buyZones.Add(CreateBuyZone(root.transform, record));

            CSMBombObjective bombObjective = CreateBombObjective(root.transform, manager);

            Undo.RecordObject(manager, "Assign de_dust2 gameplay entities");
            SerializedObject serializedManager = new SerializedObject(manager);
            serializedManager.FindProperty("bomb").objectReferenceValue = bombObjective;
            SetObjectArray(serializedManager, "spawnPoints", spawnPoints.ToArray());
            SetObjectArray(serializedManager, "bombSites", bombSites.ToArray());
            SetObjectArray(serializedManager, "buyZones", buyZones.ToArray());
            serializedManager.ApplyModifiedProperties();
            EditorUtility.SetDirty(manager);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log(
                "Created source-measured de_dust2 gameplay entities: " + spawnPoints.Count +
                " spawns, " + bombSites.Count + " bombsites, " + buyZones.Count + " buy zones, and an empty C4 objective. " +
                "CSMMatchManager references assigned. No map geometry or bomb visual was created or modified.");
        }

        [MenuItem("Counter-Strike Memories/Validate de_dust2 Gameplay Entities")]
        public static void ValidateGameplayEntities()
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject root = null;
            foreach (GameObject rootObject in scene.GetRootGameObjects())
                if (rootObject.name == RootName)
                    root = rootObject;

            List<string> errors = new List<string>();
            CSMMatchManager manager = FindMatchManager(scene);
            if (manager == null)
                errors.Add("CSMMatchManager is missing from the active production scene.");
            else if (manager.Rules == null)
                errors.Add("CSMMatchManager has no CSMMatchRules asset assigned.");

            if (root == null)
                errors.Add("Gameplay entity root is missing.");
            else
            {
                CSMSpawnPoint[] spawns = root.GetComponentsInChildren<CSMSpawnPoint>(true);
                CSMBombSite[] sites = root.GetComponentsInChildren<CSMBombSite>(true);
                CSMBuyZone[] zones = root.GetComponentsInChildren<CSMBuyZone>(true);
                CSMBombObjective bombObjective = root.GetComponentInChildren<CSMBombObjective>(true);
                if (spawns.Length != 40) errors.Add("Expected 40 spawn points, found " + spawns.Length + ".");
                if (sites.Length != 2) errors.Add("Expected 2 bombsites, found " + sites.Length + ".");
                if (zones.Length != 2) errors.Add("Expected 2 buy zones, found " + zones.Length + ".");
                if (bombObjective == null) errors.Add("The C4 objective component is missing.");

                int terroristSpawns = 0;
                int counterTerroristSpawns = 0;
                foreach (CSMSpawnPoint spawn in spawns)
                {
                    if (spawn.Team == CSMTeam.Terrorists) terroristSpawns++;
                    if (spawn.Team == CSMTeam.CounterTerrorists) counterTerroristSpawns++;
                }
                if (terroristSpawns != 20 || counterTerroristSpawns != 20)
                    errors.Add("Expected 20 T and 20 CT spawn points.");

                bool hasA = false;
                bool hasB = false;
                foreach (CSMBombSite site in sites)
                {
                    if (site.SiteId == "A") hasA = true;
                    if (site.SiteId == "B") hasB = true;
                    if (site.GetComponent<BoxCollider>() == null || !site.GetComponent<BoxCollider>().isTrigger)
                        errors.Add("Bombsite is missing its trigger BoxCollider: " + site.name);
                }
                if (!hasA || !hasB) errors.Add("Expected bombsites A and B.");

                int terroristZones = 0;
                int counterTerroristZones = 0;
                foreach (CSMBuyZone zone in zones)
                {
                    if (zone.GetComponent<BoxCollider>() == null || !zone.GetComponent<BoxCollider>().isTrigger)
                        errors.Add("Buy zone is missing its trigger BoxCollider: " + zone.name);
                    if (zone.Team == CSMTeam.Terrorists) terroristZones++;
                    if (zone.Team == CSMTeam.CounterTerrorists) counterTerroristZones++;
                }
                if (terroristZones != 1 || counterTerroristZones != 1)
                    errors.Add("Expected one Terrorist and one Counter-Terrorist buy zone.");

                if (manager != null)
                {
                    SerializedObject managerData = new SerializedObject(manager);
                    if (managerData.FindProperty("bomb").objectReferenceValue != bombObjective)
                        errors.Add("CSMMatchManager is not wired to the generated C4 objective.");
                    ValidateReferenceArray(managerData, "spawnPoints", 40, errors);
                    ValidateReferenceArray(managerData, "bombSites", 2, errors);
                    ValidateReferenceArray(managerData, "buyZones", 2, errors);

                    if (bombObjective != null)
                    {
                        SerializedObject bombData = new SerializedObject(bombObjective);
                        if (bombData.FindProperty("match").objectReferenceValue != manager)
                            errors.Add("C4 objective is not wired back to CSMMatchManager.");
                    }
                }
            }

            if (errors.Count == 0)
                Debug.Log("de_dust2 gameplay entity structure and CSMMatchManager wiring passed validation. This does not validate map geometry, Unity compilation, or runtime gameplay.");
            else
            {
                foreach (string error in errors) Debug.LogError(error);
                Debug.LogError("de_dust2 gameplay entity validation failed with " + errors.Count + " issue(s).");
            }
        }

        private static CSMMatchManager FindMatchManager(Scene scene)
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                CSMMatchManager manager = rootObject.GetComponentInChildren<CSMMatchManager>(true);
                if (manager != null)
                    return manager;
            }
            return null;
        }

        private static bool HasExistingReferences(SerializedObject serialized)
        {
            SerializedProperty bomb = serialized.FindProperty("bomb");
            if (bomb != null && bomb.objectReferenceValue != null)
                return true;

            foreach (string propertyName in new[] { "spawnPoints", "bombSites", "buyZones" })
            {
                SerializedProperty property = serialized.FindProperty(propertyName);
                if (property != null && property.isArray && property.arraySize > 0)
                    return true;
            }
            return false;
        }

        private static void ValidateReferenceArray(
            SerializedObject serialized, string propertyName, int expectedCount, List<string> errors)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray || property.arraySize != expectedCount)
            {
                errors.Add("CSMMatchManager array " + propertyName + " must contain " + expectedCount + " references.");
                return;
            }

            for (int i = 0; i < property.arraySize; i++)
                if (property.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    errors.Add("CSMMatchManager array " + propertyName + " contains a missing reference at index " + i + ".");
        }

        private static CSMBombObjective CreateBombObjective(Transform parent, CSMMatchManager manager)
        {
            GameObject bombObject = new GameObject("C4Objective");
            bombObject.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(bombObject, "Create de_dust2 C4 objective");
            CSMBombObjective objective = bombObject.AddComponent<CSMBombObjective>();
            SerializedObject serializedObjective = new SerializedObject(objective);
            serializedObjective.FindProperty("match").objectReferenceValue = manager;
            serializedObjective.ApplyModifiedProperties();
            return objective;
        }

        private static bool TryLoadLayout(out LayoutFile layout)
        {
            layout = null;
            TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
            if (asset == null)
            {
                Debug.LogError("Missing source-measured de_dust2 layout data at " + LayoutPath);
                return false;
            }

            try
            {
                layout = JsonUtility.FromJson<LayoutFile>(asset.text);
            }
            catch (Exception exception)
            {
                Debug.LogError("Could not parse de_dust2 layout data: " + exception.Message);
                return false;
            }

            if (layout == null || layout.schema_version != 1 || layout.map != "de_dust2" ||
                layout.source == null || layout.source.sha256 != ExpectedSourceSha256 ||
                layout.spawns == null || layout.spawns.counter_terrorists == null ||
                layout.spawns.terrorists == null || layout.bomb_sites == null || layout.buy_zones == null ||
                layout.spawns.counter_terrorists.Length != 20 || layout.spawns.terrorists.Length != 20 ||
                layout.bomb_sites.Length != 2 || layout.buy_zones.Length != 2)
            {
                Debug.LogError("The de_dust2 gameplay layout data is incomplete or does not match the approved BSP source.");
                return false;
            }

            return true;
        }

        private static void CreateSpawns(
            Transform parent, SpawnRecord[] records, CSMTeam team, string prefix, List<CSMSpawnPoint> output)
        {
            for (int i = 0; i < records.Length; i++)
            {
                SpawnRecord record = records[i];
                if (record.unity_position_m == null || record.unity_position_m.Length != 3)
                    throw new InvalidOperationException("Invalid spawn position at BSP entity " + record.entity_index + ".");

                GameObject spawnObject = new GameObject("Spawn_" + prefix + "_" + (i + 1).ToString("00"));
                spawnObject.transform.SetParent(parent, false);
                // GoldSrc spawn origins are player-hull centers. ReGameDLL lifts the
                // player origin by 1 GU and the standing hull extends 36 GU downward.
                // This Unity controller's transform is at the capsule feet.
                Vector3 playerRootPosition = ToVector3(record.unity_position_m);
                playerRootPosition.y -= GoldSrcMovementConstants.ToMeters(
                    GoldSrcMovementConstants.StandingHullHeight * 0.5f - 1f);
                spawnObject.transform.localPosition = playerRootPosition;
                spawnObject.transform.localRotation = Quaternion.Euler(0f, record.unity_yaw_degrees, 0f);
                Undo.RegisterCreatedObjectUndo(spawnObject, "Create de_dust2 spawn point");

                CSMSpawnPoint spawn = spawnObject.AddComponent<CSMSpawnPoint>();
                SerializedObject serializedSpawn = new SerializedObject(spawn);
                serializedSpawn.FindProperty("team").enumValueIndex = (int)team;
                serializedSpawn.ApplyModifiedProperties();
                output.Add(spawn);
            }
        }

        private static CSMBombSite CreateBombSite(Transform parent, VolumeRecord record)
        {
            GameObject siteObject = new GameObject("Bombsite_" + record.id);
            siteObject.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(siteObject, "Create de_dust2 bombsite");

            BoxCollider box = siteObject.AddComponent<BoxCollider>();
            ApplyBox(box, record.unity_box_collider);
            CSMBombSite site = siteObject.AddComponent<CSMBombSite>();
            SerializedObject serializedSite = new SerializedObject(site);
            serializedSite.FindProperty("siteId").stringValue = record.id;
            serializedSite.ApplyModifiedProperties();
            return site;
        }

        private static CSMBuyZone CreateBuyZone(Transform parent, VolumeRecord record)
        {
            GameObject zoneObject = new GameObject("BuyZone_" + record.team);
            zoneObject.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(zoneObject, "Create de_dust2 buy zone");

            BoxCollider box = zoneObject.AddComponent<BoxCollider>();
            ApplyBox(box, record.unity_box_collider);
            CSMBuyZone zone = zoneObject.AddComponent<CSMBuyZone>();
            CSMTeam team = record.team == "CounterTerrorists"
                ? CSMTeam.CounterTerrorists
                : record.team == "Terrorists" ? CSMTeam.Terrorists : CSMTeam.None;
            SerializedObject serializedZone = new SerializedObject(zone);
            serializedZone.FindProperty("team").enumValueIndex = (int)team;
            serializedZone.ApplyModifiedProperties();
            return zone;
        }

        private static void ApplyBox(BoxCollider box, BoxColliderRecord record)
        {
            if (record == null || record.center_m == null || record.center_m.Length != 3 ||
                record.size_m == null || record.size_m.Length != 3)
                throw new InvalidOperationException("Invalid de_dust2 trigger volume data.");

            box.center = ToVector3(record.center_m);
            box.size = ToVector3(record.size_m);
            box.isTrigger = true;
        }

        private static Vector3 ToVector3(float[] value)
        {
            return new Vector3(value[0], value[1], value[2]);
        }

        private static void SetObjectArray(SerializedObject serialized, string propertyName, UnityEngine.Object[] values)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray)
                throw new InvalidOperationException("CSMMatchManager is missing serialized array: " + propertyName);

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
#endif
