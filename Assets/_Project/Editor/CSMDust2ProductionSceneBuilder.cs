#if UNITY_EDITOR
using System.Collections.Generic;
using CounterStrikeMemories.Match;
using CounterStrikeMemories.Maps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CounterStrikeMemories.Editor
{
    /// <summary>
    /// Creates a local production scene by promoting the already validated,
    /// local-only BSP reference preview and adding source-measured match entities.
    /// No original-derived geometry or scene is committed to the public repository.
    /// </summary>
    public static class CSMDust2ProductionSceneBuilder
    {
        private const string PreviewScenePath = "Assets/_Project/Scenes/de_dust2_ReferencePreview.unity";
        private const string ProductionScenePath = "Assets/_Project/Scenes/de_dust2.unity";
        private const string PreviewRootName = "de_dust2_REFERENCE_PREVIEW";
        private const string ProductionRootName = "de_dust2_MAP";
        private const string GameplayRootName = "de_dust2_GAMEPLAY_ENTITIES";
        private const string RulesFolder = "Assets/_Project/Data/Match";
        private const string RulesPath = RulesFolder + "/CSMMatchRules.asset";

        [MenuItem("Counter-Strike Memories/Build de_dust2 Production Scene")]
        public static void BuildProductionScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ProductionScenePath) != null)
            {
                Debug.LogError("Refusing to overwrite the existing de_dust2 production scene. Review or back it up before replacing it.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PreviewScenePath) == null)
            {
                Debug.LogError("Build and validate the local BSP reference preview first. Missing: " + PreviewScenePath);
                return;
            }

            CSMMatchRules rules = LoadOrCreateRules();
            if (rules == null)
            {
                Debug.LogError("Could not load or create the CSMMatchRules asset.");
                return;
            }

            Scene preview = SceneManager.GetSceneByPath(PreviewScenePath);
            bool openedPreviewHere = !preview.IsValid() || !preview.isLoaded;
            if (openedPreviewHere)
                preview = EditorSceneManager.OpenScene(PreviewScenePath, OpenSceneMode.Additive);

            Scene production = default;
            Scene previousActive = SceneManager.GetActiveScene();
            bool productionSaved = false;
            try
            {
                GameObject sourceRoot = FindRoot(preview, PreviewRootName);
                if (!ValidateReferenceRoot(sourceRoot))
                    return;

                production = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(production);

                GameObject matchRoot = new GameObject("Match Systems");
                SceneManager.MoveGameObjectToScene(matchRoot, production);
                CSMMatchManager manager = matchRoot.AddComponent<CSMMatchManager>();
                SerializedObject managerData = new SerializedObject(manager);
                SerializedProperty rulesProperty = managerData.FindProperty("rules");
                if (rulesProperty == null)
                {
                    Debug.LogError("CSMMatchManager no longer exposes its expected serialized rules reference.");
                    return;
                }
                rulesProperty.objectReferenceValue = rules;
                managerData.ApplyModifiedPropertiesWithoutUndo();

                GameObject mapRoot = Object.Instantiate(sourceRoot);
                mapRoot.name = ProductionRootName;
                SceneManager.MoveGameObjectToScene(mapRoot, production);
                mapRoot.transform.SetParent(null, false);

                EditorSceneManager.SaveScene(production, ProductionScenePath);
                productionSaved = true;
                SceneManager.SetActiveScene(production);

                // Reuse the established source-measured layout builder; it guards
                // against duplicate entities and refuses to overwrite assigned references.
                CSMDust2GameplayLayoutBuilder.BuildGameplayEntities();

                if (!ValidateBuiltProduction(production, mapRoot, manager))
                {
                    Debug.LogError("de_dust2 production scene was created but failed structural validation. Do not treat it as ready.");
                    EditorSceneManager.SaveScene(production, ProductionScenePath);
                    return;
                }

                // Build the offline local player only after the map and match layout pass validation.
                // This keeps the production scene a one-command setup for the local developer.
                CSMDust2LocalPlayerBuilder.BuildLocalPlayer();
                CSMDust2LocalPlayerBuilder.ValidateLocalPlayer();

                EditorSceneManager.SaveScene(production, ProductionScenePath);
                AssetDatabase.SaveAssets();
                Debug.Log(
                    "Created local de_dust2 production scene with imported BSP world geometry, 42 inline brush entities, " +
                    "source-hash-bound GoldSrc collision, 40 source-measured spawns, two bombsites, two buy zones, " +
                    "C4 objective, and CSMMatchManager wiring. The scene and imported original-derived assets are local-only. " +
                    "Unity compilation, visual review, lighting fidelity, and Play Mode gameplay remain unverified.");
            }
            finally
            {
                if (openedPreviewHere && preview.IsValid() && preview.isLoaded)
                    EditorSceneManager.CloseScene(preview, true);
                if (production.IsValid() && production.isLoaded)
                {
                    if (productionSaved)
                        SceneManager.SetActiveScene(production);
                    else
                        EditorSceneManager.CloseScene(production, true);
                }
                if (!productionSaved && previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
            }
        }

        [MenuItem("Counter-Strike Memories/Validate de_dust2 Production Scene")]
        public static void ValidateProductionScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ProductionScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ProductionScenePath) == null)
                {
                    Debug.LogError("Missing local production scene: " + ProductionScenePath);
                    return;
                }
                scene = EditorSceneManager.OpenScene(ProductionScenePath, OpenSceneMode.Additive);
            }

            Scene previousActive = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            GameObject mapRoot = FindRoot(scene, ProductionRootName);
            CSMMatchManager manager = FindMatchManager(scene);
            bool valid = ValidateBuiltProduction(scene, mapRoot, manager);
            if (valid)
                Debug.Log("de_dust2 production scene structural validation passed. This does not validate Unity rendering, lighting fidelity, compilation outside the Editor, or runtime gameplay.");
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
            if (previousActive.IsValid() && previousActive.isLoaded)
                SceneManager.SetActiveScene(previousActive);
        }

        private static CSMMatchRules LoadOrCreateRules()
        {
            CSMMatchRules rules = AssetDatabase.LoadAssetAtPath<CSMMatchRules>(RulesPath);
            if (rules != null)
                return rules;

            EnsureFolder("Assets/_Project/Data");
            EnsureFolder(RulesFolder);
            rules = ScriptableObject.CreateInstance<CSMMatchRules>();
            AssetDatabase.CreateAsset(rules, RulesPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<CSMMatchRules>(RulesPath);
        }

        private static bool ValidateReferenceRoot(GameObject root)
        {
            if (root == null)
            {
                Debug.LogError("Reference preview is missing its expected map root.");
                return false;
            }

            List<string> errors = new List<string>();
            ValidateMapGeometryRoot(root, errors);
            if (errors.Count == 0)
                return true;
            foreach (string error in errors)
                Debug.LogError(error);
            return false;
        }

        private static void ValidateMapGeometryRoot(GameObject root, List<string> errors)
        {
            CSMDust2SourceLightmapMetadata lightmapMetadata = root.GetComponent<CSMDust2SourceLightmapMetadata>();
            if (lightmapMetadata == null || lightmapMetadata.SourceSha256 != "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286" || lightmapMetadata.FaceCount <= 0 || lightmapMetadata.LightmappedFaceCount <= 0 || lightmapMetadata.TotalFaceCount != 5383 || lightmapMetadata.TotalLightmappedFaceCount != 4002 || lightmapMetadata.TotalSpecialFaceCount < 0 || lightmapMetadata.SourceLightmapAtlas == null || lightmapMetadata.RawSourceLightmapAtlas == null)
                errors.Add("Map root is missing source-hash-bound decoded/raw lightmap provenance.");
            CSMDust2SourceSunlightMetadata sunlight = root.GetComponentInChildren<CSMDust2SourceSunlightMetadata>(true);
            Light sourceSun = sunlight == null ? null : sunlight.GetComponent<Light>();
            if (sunlight == null || sunlight.SourceSha256 != "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286" || Vector3.Dot(sunlight.transform.forward, sunlight.SourceDirectionUnity) < 0.999f || sourceSun == null || sourceSun.type != LightType.Directional || sourceSun.lightmapBakeType != LightmapBakeType.Realtime || sourceSun.shadows == LightShadows.None)
                errors.Add("Map is missing its fixed source-derived light_environment directional sun.");
            CSMGoldSrcBspCollisionWorld collision = root.GetComponent<CSMGoldSrcBspCollisionWorld>();
            if (collision == null || !collision.Initialize())
                errors.Add("Map has no initialized source-hash-bound GoldSrc collision world.");

            Transform world = root.transform.Find("World Geometry");
            if (world == null)
                errors.Add("Map is missing imported BSP world geometry.");
            else
            {
                MeshFilter[] meshes = world.GetComponentsInChildren<MeshFilter>(true);
                if (meshes.Length == 0)
                    errors.Add("Map world geometry contains no meshes.");
                foreach (MeshFilter filter in meshes)
                {
                    if (filter.sharedMesh != null && filter.sharedMesh.uv2.Length != filter.sharedMesh.vertexCount)
                        errors.Add("World mesh is missing a complete UV2 channel: " + filter.name);
                    if (filter.sharedMesh == null || filter.sharedMesh.vertexCount == 0)
                    {
                        errors.Add("Map world contains an empty mesh: " + filter.name);
                        continue;
                    }
                    MeshCollider collider = filter.GetComponent<MeshCollider>();
                    if (collider == null || collider.sharedMesh != filter.sharedMesh)
                        errors.Add("Map world mesh is missing its matching collision mesh: " + filter.name);
                }

                MeshRenderer[] renderers = world.GetComponentsInChildren<MeshRenderer>(true);
                int materialSlots = 0;
                foreach (MeshRenderer renderer in renderers)
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        materialSlots++;
                        if (lightmapMetadata == null || material == null || material.mainTexture == null || !material.shader.name.StartsWith("CounterStrikeMemories/GoldSrc/Source Lightmapped", System.StringComparison.Ordinal) || !material.HasProperty("_SourceLightmap") || material.GetTexture("_SourceLightmap") != lightmapMetadata.SourceLightmapAtlas || !material.HasProperty("_GoldSrcSurfaceFlags") || !material.HasProperty("_GoldSrcSurfaceSpecial") || !material.HasProperty("_GoldSrcTextureType") || string.IsNullOrEmpty(material.GetTag("GoldSrcTextureName", false, "")))
                            errors.Add("Map world has a missing or untextured material on " + renderer.name + ".");
                    }
                }
                if (materialSlots == 0)
                    errors.Add("Map world has no imported textured material slots.");
            }

            Transform inline = root.transform.Find("Inline Brush Entities");
            if (inline == null)
            {
                errors.Add("Map is missing its inline brush entity root.");
                return;
            }

            CSMGoldSrcBrushEntityMetadata[] metadata = inline.GetComponentsInChildren<CSMGoldSrcBrushEntityMetadata>(true);
            foreach (MeshFilter filter in inline.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.sharedMesh.uv2.Length != filter.sharedMesh.vertexCount)
                    errors.Add("Inline BSP mesh is missing a complete UV2 channel: " + filter.name);
            foreach (MeshRenderer renderer in inline.GetComponentsInChildren<MeshRenderer>(true))
                foreach (Material material in renderer.sharedMaterials)
                    if (lightmapMetadata == null || material == null || material.mainTexture == null || !material.shader.name.StartsWith("CounterStrikeMemories/GoldSrc/Source Lightmapped", System.StringComparison.Ordinal) || !material.HasProperty("_SourceLightmap") || material.GetTexture("_SourceLightmap") != lightmapMetadata.SourceLightmapAtlas)
                        errors.Add("Inline brush renderer has an invalid source-lightmapped material: " + renderer.name);
            if (metadata.Length != 42 || inline.childCount != 42)
                errors.Add("Map must preserve all 42 inline brush entities.");

            int breakables = 0, bombTargets = 0, buyZones = 0, inlineMeshes = 0;
            HashSet<string> breakableTargets = new HashSet<string>(System.StringComparer.Ordinal);
            HashSet<string> bombTargetsLinked = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (MeshFilter filter in inline.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0)
                    inlineMeshes++;

            foreach (CSMGoldSrcBrushEntityMetadata entity in metadata)
            {
                MeshCollider[] colliders = entity.GetComponentsInChildren<MeshCollider>(true);
                if (entity.ClassName == "func_breakable")
                {
                    breakables++;
                    if (colliders.Length == 0)
                        errors.Add("func_breakable has no raycast collider: entity " + entity.EntityIndex + ".");
                    if (!entity.IsTriggerOnlyBreakable || entity.GetFloat("health") != 1f ||
                        entity.GetInt("material") != 2 || entity.GetFloat("explodemagnitude") != 100f)
                        errors.Add("func_breakable source keyvalues mismatch: entity " + entity.EntityIndex + ".");
                    string targetName = entity.GetValue("targetname");
                    if (!string.IsNullOrEmpty(targetName))
                        breakableTargets.Add(targetName);
                }
                else if (entity.ClassName == "func_illusionary" && colliders.Length != 0)
                    errors.Add("func_illusionary must remain non-solid: entity " + entity.EntityIndex + ".");
                else if (entity.ClassName == "func_bomb_target")
                {
                    bombTargets++;
                    string target = entity.GetValue("target");
                    if (!string.IsNullOrEmpty(target))
                        bombTargetsLinked.Add(target);
                    foreach (MeshRenderer renderer in entity.GetComponentsInChildren<MeshRenderer>(true))
                        if (renderer.enabled)
                            errors.Add("func_bomb_target renderers must remain hidden: entity " + entity.EntityIndex + ".");
                }
                else if (entity.ClassName == "func_buyzone")
                {
                    buyZones++;
                    foreach (MeshRenderer renderer in entity.GetComponentsInChildren<MeshRenderer>(true))
                        if (renderer.enabled)
                            errors.Add("func_buyzone renderers must remain hidden: entity " + entity.EntityIndex + ".");
                }
            }

            if (breakables != 10)
                errors.Add("Map must contain 10 source func_breakable entities.");
            if (bombTargets != 2)
                errors.Add("Map must contain two source func_bomb_target entities.");
            if (buyZones != 2)
                errors.Add("Map must contain two source func_buyzone entities.");
            if (!breakableTargets.SetEquals(bombTargetsLinked))
                errors.Add("Source bomb-target links do not match func_breakable target names.");
            if (inlineMeshes != 42)
                errors.Add("Map must contain all 42 inline brush model meshes.");
        }

        private static bool ValidateBuiltProduction(Scene scene, GameObject mapRoot, CSMMatchManager manager)
        {
            List<string> errors = new List<string>();
            if (!scene.IsValid() || !scene.isLoaded)
                errors.Add("Production scene is not loaded.");
            if (mapRoot == null)
                errors.Add("Production map root is missing.");
            else
                ValidateMapGeometryRoot(mapRoot, errors);

            if (manager == null || manager.Rules == null)
                errors.Add("CSMMatchManager or its CSMMatchRules asset is missing.");
            else
            {
                SerializedObject managerData = new SerializedObject(manager);
                ValidateObjectReferenceArray(managerData, "spawnPoints", 40, errors);
                ValidateObjectReferenceArray(managerData, "bombSites", 2, errors);
                ValidateObjectReferenceArray(managerData, "buyZones", 2, errors);
            }

            GameObject gameplayRoot = FindRoot(scene, GameplayRootName);
            if (gameplayRoot == null)
                errors.Add("Source-measured gameplay entity root is missing.");
            else
            {
                CSMSpawnPoint[] spawns = gameplayRoot.GetComponentsInChildren<CSMSpawnPoint>(true);
                CSMBombSite[] sites = gameplayRoot.GetComponentsInChildren<CSMBombSite>(true);
                CSMBuyZone[] zones = gameplayRoot.GetComponentsInChildren<CSMBuyZone>(true);
                CSMBombObjective objective = gameplayRoot.GetComponentInChildren<CSMBombObjective>(true);
                if (spawns.Length != 40)
                    errors.Add("Production scene must contain 40 source-measured spawn points.");
                int terrorists = 0, counterTerrorists = 0;
                foreach (CSMSpawnPoint spawn in spawns)
                {
                    if (spawn.Team == CSMTeam.Terrorists) terrorists++;
                    if (spawn.Team == CSMTeam.CounterTerrorists) counterTerrorists++;
                }
                if (terrorists != 20 || counterTerrorists != 20)
                    errors.Add("Production scene must contain 20 T and 20 CT spawn points.");
                if (sites.Length != 2 || !HasBombsite(sites, "A") || !HasBombsite(sites, "B"))
                    errors.Add("Production scene must contain bombsites A and B.");
                if (zones.Length != 2)
                    errors.Add("Production scene must contain two buy zones.");
                int tZones = 0, ctZones = 0;
                foreach (CSMBuyZone zone in zones)
                {
                    if (zone.Team == CSMTeam.Terrorists) tZones++;
                    if (zone.Team == CSMTeam.CounterTerrorists) ctZones++;
                }
                if (tZones != 1 || ctZones != 1)
                    errors.Add("Production scene must contain one buy zone per team.");
                if (objective == null)
                    errors.Add("Production scene must contain its C4 objective.");
                else if (manager != null)
                {
                    SerializedObject objectiveData = new SerializedObject(objective);
                    if (objectiveData.FindProperty("match").objectReferenceValue != manager)
                        errors.Add("C4 objective is not wired back to CSMMatchManager.");
                    SerializedObject managerData = new SerializedObject(manager);
                    if (managerData.FindProperty("bomb").objectReferenceValue != objective)
                        errors.Add("CSMMatchManager is not wired to the generated C4 objective.");
                }
            }

            if (errors.Count == 0)
                return true;

            foreach (string error in errors)
                Debug.LogError(error);
            return false;
        }

        private static bool HasBombsite(CSMBombSite[] sites, string id)
        {
            foreach (CSMBombSite site in sites)
                if (site != null && site.SiteId == id)
                    return true;
            return false;
        }

        private static void ValidateObjectReferenceArray(SerializedObject serialized, string propertyName, int expectedCount, List<string> errors)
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

        private static CSMMatchManager FindMatchManager(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                CSMMatchManager manager = root.GetComponentInChildren<CSMMatchManager>(true);
                if (manager != null)
                    return manager;
            }
            return null;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name)
                    return root;
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            string folder = path.Substring(separator + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
