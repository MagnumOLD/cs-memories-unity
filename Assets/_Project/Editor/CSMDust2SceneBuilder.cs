#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CounterStrikeMemories.Maps;

namespace CounterStrikeMemories.Editor
{
    public static class CSMDust2SceneBuilder
    {
        private const string ModelsFolder = "Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/Models/";
        private const string ManifestPath = ModelsFolder + "entity_manifest.json";
        private const string CollisionDataPath = "Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/collision_hulls.bytes";
        private const string LightingReferencePath = "Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/de_dust2_lighting_reference.json";
        private const string WorldModelPath = ModelsFolder + "model_00.obj";
        private const string ScenePath = "Assets/_Project/Scenes/de_dust2_ReferencePreview.unity";
        private const string MapRootName = "de_dust2_REFERENCE_PREVIEW";
        private const string InlineEntitiesRootName = "Inline Brush Entities";

        [Serializable]
        private sealed class EntityManifest
        {
            public ModelRecord[] models;
            public BrushEntityRecord[] brush_model_entities;
        }

        [Serializable]
        private sealed class ModelRecord
        {
            public int model_index;
            public float[] goldsrc_origin;
            public GoldSrcBoundsRecord goldsrc_bounds;
        }

        [Serializable]
        private sealed class GoldSrcBoundsRecord
        {
            public float[] mins;
            public float[] maxs;
        }

        [Serializable]
        private sealed class BrushEntityRecord
        {
            public int entity_index;
            public string classname;
            public int model_index;
            public float[] origin;
            public string angles;
            public string angle;
            public CSMGoldSrcBrushEntityMetadata.KeyValue[] properties;
        }

        [MenuItem("Counter-Strike Memories/Build de_dust2 Local Reference Preview")]
        public static void BuildScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogError("Refusing to overwrite the existing de_dust2_REFERENCE_PREVIEW scene. Preserve it and review it before any replacement.");
                return;
            }

            AssetDatabase.Refresh();
            GameObject worldAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WorldModelPath);
            if (worldAsset == null)
            {
                Debug.LogError(
                    "Cannot build de_dust2_REFERENCE_PREVIEW: imported BSP world model is missing at " + WorldModelPath +
                    ". Analyze the local original BSP and export its model_00.obj first.");
                return;
            }

            MeshFilter[] sourceMeshes = worldAsset.GetComponentsInChildren<MeshFilter>(true);
            bool hasUsableMesh = false;
            foreach (MeshFilter filter in sourceMeshes)
                if (filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0)
                    hasUsableMesh = true;

            if (!hasUsableMesh)
            {
                Debug.LogError("Cannot build de_dust2_REFERENCE_PREVIEW: the imported world model contains no usable mesh.");
                return;
            }

            MeshRenderer[] sourceRenderers = worldAsset.GetComponentsInChildren<MeshRenderer>(true);
            int texturedMaterialSlots = 0;
            foreach (MeshRenderer renderer in sourceRenderers)
            {
                foreach (Material material in renderer.sharedMaterials)
                    if (material != null && material.mainTexture != null)
                        texturedMaterialSlots++;
            }

            if (texturedMaterialSlots == 0)
            {
                Debug.LogError(
                    "Cannot build de_dust2_REFERENCE_PREVIEW: no imported material has an albedo texture. " +
                    "Check that the OBJ MTL files and sibling ReferenceLocal/Textures TGA files were extracted together.");
                return;
            }

            if (!TryLoadIdentityBrushManifest(out EntityManifest manifest))
                return;

            TextAsset collisionData = AssetDatabase.LoadAssetAtPath<TextAsset>(CollisionDataPath);
            TextAsset lightingReference = AssetDatabase.LoadAssetAtPath<TextAsset>(LightingReferencePath);
            if (collisionData == null || lightingReference == null)
            {
                Debug.LogError("Cannot build de_dust2_REFERENCE_PREVIEW: missing local collision or source lighting reference data.");
                return;
            }

            Dictionary<int, GameObject> modelAssets = new Dictionary<int, GameObject>();
            foreach (ModelRecord model in manifest.models)
            {
                string modelPath = ModelsFolder + "model_" + model.model_index.ToString("00") + ".obj";
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (modelAsset == null)
                {
                    Debug.LogError("Cannot build de_dust2_REFERENCE_PREVIEW: a BSP submodel asset is missing at " + modelPath);
                    return;
                }
                modelAssets.Add(model.model_index, modelAsset);
            }

            CSMDust2LightmapMeshImporter.Prepare();
            EnsureFolder("Assets/_Project/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject mapRoot = new GameObject(MapRootName);
            SceneManager.MoveGameObjectToScene(mapRoot, scene);
            if (!CSMDust2SourceSunlightBuilder.Build(mapRoot, lightingReference))
            {
                UnityEngine.Object.DestroyImmediate(mapRoot);
                EditorSceneManager.CloseScene(scene, true);
                return;
            }

            CSMGoldSrcBspCollisionWorld collisionWorld = mapRoot.AddComponent<CSMGoldSrcBspCollisionWorld>();
            if (!collisionWorld.Configure(collisionData))
            {
                UnityEngine.Object.DestroyImmediate(mapRoot);
                Debug.LogError("Cannot build de_dust2_REFERENCE_PREVIEW: " + collisionWorld.InitializationError);
                return;
            }

            GameObject worldInstance = CSMDust2LightmapMeshImporter.BuildModelGeometry(worldAsset, 0, mapRoot);
            SceneManager.MoveGameObjectToScene(worldInstance, scene);
            worldInstance.transform.SetParent(mapRoot.transform, false);

            GameObject inlineRoot = new GameObject(InlineEntitiesRootName);
            inlineRoot.transform.SetParent(mapRoot.transform, false);
            int inlineEntityCount = 0;
            int hiddenTriggerRendererCount = 0;
            int breakableRaycastColliderCount = 0;
            foreach (BrushEntityRecord record in manifest.brush_model_entities)
            {
                GameObject entityObject = new GameObject(
                    record.classname + "_" + record.entity_index.ToString("000") +
                    "_model_" + record.model_index.ToString("00"));
                entityObject.transform.SetParent(inlineRoot.transform, false);

                CSMGoldSrcBrushEntityMetadata metadata = entityObject.AddComponent<CSMGoldSrcBrushEntityMetadata>();
                if (record.classname == "func_breakable")
                {
                    ModelRecord sourceModel = FindModelRecord(manifest.models, record.model_index);
                    if (sourceModel == null || !TryBuildUnityBounds(sourceModel.goldsrc_bounds, out Bounds sourceBounds))
                    {
                        Debug.LogError("Could not preserve source BSP bounds in metadata for func_breakable entity " + record.entity_index + ".");
                        return;
                    }
                    metadata.Configure(record.entity_index, record.model_index, record.classname, record.properties, sourceBounds);
                }
                else
                    metadata.Configure(record.entity_index, record.model_index, record.classname, record.properties);

                GameObject modelInstance = CSMDust2LightmapMeshImporter.BuildModelGeometry(
                    modelAssets[record.model_index], record.model_index);
                SceneManager.MoveGameObjectToScene(modelInstance, scene);
                modelInstance.name = "Geometry";
                modelInstance.transform.SetParent(entityObject.transform, false);

                if (record.classname == "func_breakable")
                {
                    ModelRecord sourceModel = FindModelRecord(manifest.models, record.model_index);
                    if (sourceModel == null || !TryBuildUnityBounds(sourceModel.goldsrc_bounds, out Bounds localBounds) ||
                        !collisionWorld.RegisterEntityBounds(record.entity_index, localBounds))
                    {
                        Debug.LogError("Could not register source BSP bounds for func_breakable entity " + record.entity_index + ".");
                        return;
                    }

                    MeshFilter[] breakableMeshes = modelInstance.GetComponentsInChildren<MeshFilter>(true);
                    int entityColliderCount = AttachStaticRaycastColliders(breakableMeshes);
                    if (entityColliderCount == 0)
                    {
                        Debug.LogError("A source func_breakable entity has no imported mesh for weapon raycasts: " + record.entity_index);
                        return;
                    }
                    breakableRaycastColliderCount += entityColliderCount;
                }

                if (record.classname == "func_bomb_target" || record.classname == "func_buyzone")
                {
                    MeshRenderer[] renderers = modelInstance.GetComponentsInChildren<MeshRenderer>(true);
                    foreach (MeshRenderer renderer in renderers)
                    {
                        renderer.enabled = false;
                        hiddenTriggerRendererCount++;
                    }
                }
                inlineEntityCount++;
            }

            int colliderCount = 0;
            MeshFilter[] importedMeshes = worldInstance.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter filter in importedMeshes)
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || mesh.vertexCount == 0)
                    continue;

                MeshCollider collider = filter.GetComponent<MeshCollider>();
                if (collider == null)
                    collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
                collider.convex = false;
                filter.gameObject.isStatic = true;
                colliderCount++;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log(
                "Created a LOCAL-ONLY de_dust2 reference preview from extracted original-BSP geometry. Do not ship or commit this scene or its source mesh. " +
                "World mesh colliders: " + colliderCount +
                "; inline brush entities: " + inlineEntityCount +
                "; source entity metadata: " + inlineRoot.GetComponentsInChildren<CSMGoldSrcBrushEntityMetadata>(true).Length +
                "; func_breakable raycast MeshColliders: " + breakableRaycastColliderCount +
                "; hidden trigger renderers: " + hiddenTriggerRendererCount +
                ". Inline transforms are identity only because this Dust2 BSP has zero model pivots and no entity origin/angle keys. " +
                "The source-hash-verified clipnode query and source-level PlayerController movement integration are present; Unity runtime verification and entity-specific behavior remain pending.");
        }

        [MenuItem("Counter-Strike Memories/Validate de_dust2 Local Reference Preview")]
        public static void ValidateScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere)
            {
                if (!System.IO.File.Exists(ScenePath))
                {
                    Debug.LogError("de_dust2_REFERENCE_PREVIEW scene does not exist. Build it from the imported BSP world model first.");
                    return;
                }
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            List<string> errors = new List<string>();
            GameObject mapRoot = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == MapRootName)
                    mapRoot = root;

            if (mapRoot == null)
                errors.Add("Map root is missing.");
            else
            {
                CSMGoldSrcBspCollisionWorld collisionWorld = mapRoot.GetComponent<CSMGoldSrcBspCollisionWorld>();
                if (collisionWorld == null)
                    errors.Add("The source-hash-verified GoldSrc clipnode collision query component is missing.");
                else if (!collisionWorld.Initialize())
                    errors.Add("The GoldSrc clipnode collision query could not initialize: " + collisionWorld.InitializationError);
            }

            int meshCount = 0;
            int colliderCount = 0;
            int inlineEntityCount = 0;
            int inlineMeshCount = 0;
            int breakableEntityColliderCount = 0;
            int materialSlotCount = 0;
            int texturedMaterialSlotCount = 0;
            if (mapRoot != null)
            {
                Transform inlineRoot = mapRoot.transform.Find(InlineEntitiesRootName);
                if (inlineRoot == null)
                    errors.Add("Inline brush entity root is missing.");
                else
                {
                    inlineEntityCount = inlineRoot.childCount;
                    CSMGoldSrcBrushEntityMetadata[] metadata = inlineRoot.GetComponentsInChildren<CSMGoldSrcBrushEntityMetadata>(true);
                    if (metadata.Length != 42)
                        errors.Add("Expected metadata for all 42 inline BSP entities, found " + metadata.Length + ".");
                    int breakableCount = 0;
                    int bombTargetCount = 0;
                    HashSet<string> breakableTargetNames = new HashSet<string>(StringComparer.Ordinal);
                    HashSet<string> bombTargetNames = new HashSet<string>(StringComparer.Ordinal);
                    foreach (CSMGoldSrcBrushEntityMetadata entity in metadata)
                    {
                        MeshCollider[] entityColliders = entity.GetComponentsInChildren<MeshCollider>(true);
                        if (entity.ClassName == "func_breakable")
                        {
                            breakableCount++;
                            if (entityColliders.Length == 0)
                                errors.Add("func_breakable is missing its weapon-raycast MeshCollider at entity " + entity.EntityIndex + ".");
                            else
                                breakableEntityColliderCount++;
                            string targetName = entity.GetValue("targetname");
                            if (!string.IsNullOrEmpty(targetName))
                                breakableTargetNames.Add(targetName);
                            if (!entity.IsTriggerOnlyBreakable || entity.GetFloat("health") != 1f ||
                                entity.GetInt("material") != 2 || entity.GetFloat("explodemagnitude") != 100f)
                                errors.Add("func_breakable source keyvalues differ from the approved Dust2 BSP at entity " + entity.EntityIndex + ".");
                        }
                        else if (entity.ClassName == "func_illusionary" && entityColliders.Length != 0)
                        {
                            errors.Add("func_illusionary must remain non-solid for weapon raycasts at entity " + entity.EntityIndex + ".");
                        }
                        else if (entity.ClassName == "func_bomb_target")
                        {
                            bombTargetCount++;
                            string target = entity.GetValue("target");
                            if (string.IsNullOrEmpty(target))
                                errors.Add("func_bomb_target has no preserved target key at entity " + entity.EntityIndex + ".");
                            else
                                bombTargetNames.Add(target);
                        }
                    }
                    if (breakableCount != 10) errors.Add("Expected 10 metadata-backed func_breakable entities, found " + breakableCount + ".");
                    if (breakableEntityColliderCount != 10) errors.Add("Expected weapon-raycast colliders on all 10 func_breakable entities.");
                    if (bombTargetCount != 2) errors.Add("Expected 2 metadata-backed func_bomb_target entities, found " + bombTargetCount + ".");
                    if (!breakableTargetNames.SetEquals(bombTargetNames))
                        errors.Add("func_bomb_target target links do not match the source func_breakable targetnames.");
                    if (inlineEntityCount != 42)
                        errors.Add("Expected 42 inline brush entity instances, found " + inlineEntityCount + ".");
                    MeshFilter[] inlineMeshes = inlineRoot.GetComponentsInChildren<MeshFilter>(true);
                    foreach (MeshFilter filter in inlineMeshes)
                    {
                        if (filter.sharedMesh != null && filter.sharedMesh.uv2.Length != filter.sharedMesh.vertexCount)
                            errors.Add("Inline BSP mesh is missing a complete UV2 channel: " + filter.name);
                        if (filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0)
                            inlineMeshCount++;
                    }
                    if (inlineMeshCount != 42)
                        errors.Add("Expected 42 inline brush submodel meshes, found " + inlineMeshCount + ".");
                }

                Transform worldRoot = mapRoot.transform.Find("World Geometry");
                CSMDust2SourceLightmapMetadata lightmapMetadata = mapRoot.GetComponent<CSMDust2SourceLightmapMetadata>();
                if (lightmapMetadata == null || lightmapMetadata.SourceSha256 != "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286" || lightmapMetadata.FaceCount <= 0 || lightmapMetadata.LightmappedFaceCount <= 0 || lightmapMetadata.TotalFaceCount != 5383 || lightmapMetadata.TotalLightmappedFaceCount != 4002 || lightmapMetadata.TotalSpecialFaceCount < 0 || lightmapMetadata.SourceLightmapAtlas == null || lightmapMetadata.RawSourceLightmapAtlas == null)
                    errors.Add("Map root is missing source-hash-bound decoded/raw lightmap provenance.");
                CSMDust2SourceSunlightMetadata sunlight = mapRoot.GetComponentInChildren<CSMDust2SourceSunlightMetadata>(true);
                Light sourceSun = sunlight == null ? null : sunlight.GetComponent<Light>();
                if (sunlight == null || sunlight.SourceSha256 != "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286" || Vector3.Dot(sunlight.transform.forward, sunlight.SourceDirectionUnity) < 0.999f || sourceSun == null || sourceSun.type != LightType.Directional || sourceSun.lightmapBakeType != LightmapBakeType.Realtime || sourceSun.shadows == LightShadows.None)
                    errors.Add("Map is missing its fixed source-derived light_environment directional sun.");
                if (worldRoot == null)
                    errors.Add("Imported world geometry root is missing.");
                else
                {
                    MeshFilter[] meshes = worldRoot.GetComponentsInChildren<MeshFilter>(true);
                    foreach (MeshFilter filter in meshes)
                    {
                        if (filter.sharedMesh != null && filter.sharedMesh.uv2.Length != filter.sharedMesh.vertexCount)
                            errors.Add("World mesh is missing a complete UV2 channel: " + filter.name);
                        if (filter.sharedMesh == null || filter.sharedMesh.vertexCount == 0)
                        {
                            errors.Add("An imported world MeshFilter has no geometry: " + filter.name);
                            continue;
                        }
                        meshCount++;
                        MeshCollider collider = filter.GetComponent<MeshCollider>();
                        if (collider == null || collider.sharedMesh != filter.sharedMesh)
                            errors.Add("World mesh is missing its matching MeshCollider: " + filter.name);
                        else
                            colliderCount++;
                    }
                }

                MeshRenderer[] renderers = mapRoot.GetComponentsInChildren<MeshRenderer>(true);
                foreach (MeshRenderer renderer in renderers)
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        materialSlotCount++;
                        if (lightmapMetadata == null || material == null || material.mainTexture == null || !material.shader.name.StartsWith("CounterStrikeMemories/GoldSrc/Source Lightmapped", StringComparison.Ordinal) || !material.HasProperty("_SourceLightmap") || material.GetTexture("_SourceLightmap") != lightmapMetadata.SourceLightmapAtlas || !material.HasProperty("_GoldSrcSurfaceFlags") || !material.HasProperty("_GoldSrcSurfaceSpecial") || !material.HasProperty("_GoldSrcTextureType") || string.IsNullOrEmpty(material.GetTag("GoldSrcTextureName", false, "")))
                            errors.Add("World renderer has a missing material slot: " + renderer.name);
                        else if (material.mainTexture != null)
                            texturedMaterialSlotCount++;
                        else
                            errors.Add("World material has no imported albedo texture: " + material.name);
                    }
                }
            }

            if (meshCount == 0)
                errors.Add("No imported BSP world meshes were found.");
            if (materialSlotCount == 0 || texturedMaterialSlotCount == 0)
                errors.Add("No textured world materials were imported from the OBJ/MTL/TGA package.");

            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);

            if (errors.Count == 0)
                Debug.Log("de_dust2 local reference preview validation passed. Meshes: " + meshCount +
                    "; matching world mesh colliders: " + colliderCount +
                    "; inline brush entities: " + inlineEntityCount +
                    "; inline brush meshes: " + inlineMeshCount +
                    "; GoldSrc clipnode collision: initialized" +
                    "; textured material slots: " + texturedMaterialSlotCount + "/" + materialSlotCount +
                    ". This does not execute player hull traces or validate movement, breakable behavior, lighting, or Play Mode gameplay.");
            else
            {
                foreach (string error in errors)
                    Debug.LogError(error);
                Debug.LogError("de_dust2_REFERENCE_PREVIEW structural scene validation failed with " + errors.Count + " issue(s).");
            }
        }

        private static bool TryLoadIdentityBrushManifest(out EntityManifest manifest)
        {
            manifest = null;
            TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (asset == null)
            {
                Debug.LogError("Cannot build de_dust2_REFERENCE_PREVIEW: missing entity manifest at " + ManifestPath);
                return false;
            }

            try
            {
                manifest = JsonUtility.FromJson<EntityManifest>(asset.text);
            }
            catch (Exception exception)
            {
                Debug.LogError("Could not parse the local BSP entity manifest: " + exception.Message);
                return false;
            }

            if (manifest == null || manifest.models == null || manifest.models.Length != 43 ||
                manifest.brush_model_entities == null || manifest.brush_model_entities.Length != 42)
            {
                Debug.LogError("The Dust2 entity manifest must contain all 43 BSP models and 42 inline brush entities.");
                return false;
            }

            Dictionary<int, ModelRecord> models = new Dictionary<int, ModelRecord>();
            foreach (ModelRecord model in manifest.models)
            {
                if (model == null || model.goldsrc_origin == null || model.goldsrc_origin.Length != 3 ||
                    !IsZero(model.goldsrc_origin) || models.ContainsKey(model.model_index))
                {
                    Debug.LogError("The Dust2 BSP model manifest contains a non-zero pivot or duplicate/invalid model index. Refusing to guess brush transforms.");
                    return false;
                }
                models.Add(model.model_index, model);
            }

            foreach (BrushEntityRecord entity in manifest.brush_model_entities)
            {
                if (entity == null || !models.ContainsKey(entity.model_index) ||
                    entity.properties == null || entity.properties.Length == 0 ||
                    (entity.origin != null && !IsZero(entity.origin)) ||
                    !string.IsNullOrEmpty(entity.angles) || !string.IsNullOrEmpty(entity.angle))
                {
                    Debug.LogError("A Dust2 inline entity has missing source keyvalues, an unresolved origin/angle, or an invalid model reference. Refusing to apply guessed transforms.");
                    return false;
                }
            }

            return true;
        }

        private static ModelRecord FindModelRecord(ModelRecord[] models, int modelIndex)
        {
            foreach (ModelRecord model in models)
                if (model != null && model.model_index == modelIndex)
                    return model;
            return null;
        }

        private static bool TryBuildUnityBounds(GoldSrcBoundsRecord source, out Bounds bounds)
        {
            bounds = default;
            if (source == null || source.mins == null || source.maxs == null ||
                source.mins.Length != 3 || source.maxs.Length != 3)
                return false;

            Vector3 min = new Vector3(source.mins[0], source.mins[2], source.mins[1]) * 0.0254f;
            Vector3 max = new Vector3(source.maxs[0], source.maxs[2], source.maxs[1]) * 0.0254f;
            if (max.x < min.x || max.y < min.y || max.z < min.z)
                return false;

            bounds = new Bounds((min + max) * 0.5f, max - min);
            return true;
        }

        private static int AttachStaticRaycastColliders(MeshFilter[] filters)
        {
            int count = 0;
            foreach (MeshFilter filter in filters)
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || mesh.vertexCount == 0)
                    continue;

                MeshCollider collider = filter.GetComponent<MeshCollider>();
                if (collider == null)
                    collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
                collider.convex = false;
                filter.gameObject.isStatic = true;
                count++;
            }
            return count;
        }

        private static bool IsZero(float[] value)
        {
            return value != null && value.Length == 3 &&
                   Mathf.Abs(value[0]) < 0.0001f &&
                   Mathf.Abs(value[1]) < 0.0001f &&
                   Mathf.Abs(value[2]) < 0.0001f;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
