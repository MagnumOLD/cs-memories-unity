#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CounterStrikeMemories.Editor
{
    public static class CSMDust2SceneBuilder
    {
        private const string WorldModelPath = "Assets/_Project/Art/Maps/de_dust2/ReferenceLocal/Models/model_00.obj";
        private const string ScenePath = "Assets/_Project/Scenes/de_dust2_ReferencePreview.unity";
        private const string MapRootName = "de_dust2_REFERENCE_PREVIEW";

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

            EnsureFolder("Assets/_Project/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject mapRoot = new GameObject(MapRootName);
            SceneManager.MoveGameObjectToScene(mapRoot, scene);

            GameObject worldInstance = (GameObject)PrefabUtility.InstantiatePrefab(worldAsset, scene);
            worldInstance.name = "World Geometry";
            worldInstance.transform.SetParent(mapRoot.transform, false);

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
                "Mesh colliders: " + colliderCount +
                ". Spawn points, bombsite triggers, lighting, and project-owned materials are separate pending tasks.");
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

            int meshCount = 0;
            int colliderCount = 0;
            int materialSlotCount = 0;
            int texturedMaterialSlotCount = 0;
            if (mapRoot != null)
            {
                MeshFilter[] meshes = mapRoot.GetComponentsInChildren<MeshFilter>(true);
                foreach (MeshFilter filter in meshes)
                {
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

                MeshRenderer[] renderers = mapRoot.GetComponentsInChildren<MeshRenderer>(true);
                foreach (MeshRenderer renderer in renderers)
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        materialSlotCount++;
                        if (material == null)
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
                    "; matching mesh colliders: " + colliderCount +
                    "; textured material slots: " + texturedMaterialSlotCount + "/" + materialSlotCount +
                    ". This does not validate GoldSrc player hulls, map entities, lighting, or Play Mode gameplay.");
            else
            {
                foreach (string error in errors)
                    Debug.LogError(error);
                Debug.LogError("de_dust2_REFERENCE_PREVIEW structural scene validation failed with " + errors.Count + " issue(s).");
            }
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
