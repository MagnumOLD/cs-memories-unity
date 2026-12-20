#if UNITY_EDITOR
using CounterStrikeMemories.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CounterStrikeMemories.Editor
{
    [InitializeOnLoad]
    public static class CSMPrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/MovementPrototype.unity";
        static CSMPrototypeSceneBuilder() { EditorApplication.delayCall += CreateSceneIfMissing; }

        [MenuItem("Counter-Strike Memories/Build Movement Prototype Scene")]
        public static void CreateSceneIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return;
            BuildScene();
        }

        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material floor = MakeMaterial("Prototype_Floor", new Color(0.34f, 0.36f, 0.38f));
            Material wall = MakeMaterial("Prototype_Wall", new Color(0.48f, 0.49f, 0.50f));
            Material accent = MakeMaterial("Prototype_Accent", new Color(0.78f, 0.57f, 0.24f));

            Block("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(50f, 1f, 50f), floor);
            Block("Low Platform", new Vector3(-7f, 0.5f, 5f), new Vector3(4f, 1f, 4f), wall);
            Block("High Platform", new Vector3(-7f, 1.5f, 11f), new Vector3(4f, 3f, 4f), accent);
            Block("Jump Test Platform", new Vector3(5f, 1f, 8f), new Vector3(3f, 2f, 3f), accent);
            for (int i = 0; i < 6; i++)
                Block("Stair " + (i + 1), new Vector3(1f, 0.15f + i * 0.3f, 4f + i * 0.65f),
                    new Vector3(3f, 0.3f + i * 0.3f, 0.7f), wall);
            Block("Corridor Left", new Vector3(-4f, 1.5f, -9f), new Vector3(0.5f, 3f, 12f), wall);
            Block("Corridor Right", new Vector3(4f, 1.5f, -9f), new Vector3(0.5f, 3f, 12f), wall);
            Block("Corridor End", new Vector3(0f, 1.5f, -15f), new Vector3(8f, 3f, 0.5f), wall);
            Block("Crouch Clearance", new Vector3(12f, 2.4f, -5f), new Vector3(8f, 0.3f, 8f), accent);

            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            CharacterController capsule = player.AddComponent<CharacterController>();
            capsule.height = 1.8f; capsule.radius = 0.35f;
            capsule.center = Vector3.up * 0.9f; capsule.stepOffset = 0.3f; capsule.slopeLimit = 45f;
            GameObject cam = new GameObject("Player Camera");
            cam.transform.SetParent(player.transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            cam.tag = "MainCamera";
            Camera camera = cam.AddComponent<Camera>();
            cam.AddComponent<AudioListener>();
            CSMPlayerController controller = player.AddComponent<CSMPlayerController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("playerCamera").objectReferenceValue = camera;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject sun = new GameObject("Directional Light");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Movement prototype scene created: " + ScenePath);
        }

        private static void Block(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.position = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string path = "Assets/_Project/Art/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
#endif