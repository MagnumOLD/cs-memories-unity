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

        static CSMPrototypeSceneBuilder()
        {
            EditorApplication.delayCall += CreateSceneIfMissing;
        }

        [MenuItem("Counter-Strike Memories/Build Movement Prototype Scene")]
        public static void CreateSceneIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                return;

            BuildScene();
        }

        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            Material floor = MakeMaterial("Prototype_Floor", new Color(0.30f, 0.32f, 0.34f));
            Material wall = MakeMaterial("Prototype_Wall", new Color(0.46f, 0.47f, 0.48f));
            Material accent = MakeMaterial("Prototype_Accent", new Color(0.78f, 0.57f, 0.24f));

            // A 50-metre test floor gives enough room for acceleration and speed checks.
            Block("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(50f, 1f, 50f), floor);
            BuildSpeedMarkers(accent);
            BuildStepTests(wall, accent);
            BuildSlopeTests(wall, accent);
            BuildJumpTests(wall, accent);
            BuildCrouchTunnel(wall, accent);
            BuildCorridor(wall);
            BuildEdgeFrictionTest(wall);
            BuildLadderTest(wall, accent);

            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.02f, -18f);
            CharacterController capsule = player.AddComponent<CharacterController>();
            capsule.height = GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingHullHeight);
            capsule.radius = GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.PlayerHalfWidth);
            capsule.center = Vector3.up * (capsule.height * 0.5f);
            capsule.stepOffset = GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StepHeight);
            capsule.slopeLimit = Mathf.Acos(GoldSrcMovementConstants.MinimumWalkableGroundNormal) * Mathf.Rad2Deg;

            GameObject cameraObject = new GameObject("Player Camera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(
                0f,
                GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset),
                0f);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            // 74 vertical degrees is approximately a 90-degree horizontal FOV at 4:3.
            camera.fieldOfView = 74f;
            cameraObject.AddComponent<AudioListener>();

            CSMPlayerController controller = player.AddComponent<CSMPlayerController>();
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("playerCamera").objectReferenceValue = camera;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            GameObject sun = new GameObject("Directional Light");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("GoldSrc-scaled movement prototype scene created: " + ScenePath);
        }

        private static void BuildSpeedMarkers(Material material)
        {
            float markerSpacing = GoldSrcMovementConstants.ToMeters(250f);
            for (int i = 1; i <= 4; i++)
            {
                float z = -18f + markerSpacing * i;
                Block(
                    "Speed Marker " + (i * 250) + " GU",
                    new Vector3(3.2f, 0.025f, z),
                    new Vector3(0.12f, 0.05f, 0.5f),
                    material,
                    false);
            }
        }

        private static void BuildStepTests(Material wall, Material accent)
        {
            float stepRise = GoldSrcMovementConstants.ToMeters(18f);
            float stepRun = GoldSrcMovementConstants.ToMeters(32f);
            for (int i = 0; i < 6; i++)
            {
                float height = stepRise * (i + 1);
                Block(
                    "GoldSrc Step " + (i + 1),
                    new Vector3(-7f, height * 0.5f, -3f + stepRun * i),
                    new Vector3(3f, height, stepRun),
                    i == 0 ? accent : wall);
            }

            Block(
                "Single 18 GU Step Test",
                new Vector3(7f, stepRise * 0.5f, -3f),
                new Vector3(2f, stepRise, 1.2f),
                accent);
        }

        private static void BuildSlopeTests(Material wall, Material accent)
        {
            // Validate the CharacterController's 45-degree walkable-slope boundary.
            CreateRamp("30 Degree Slope Test", new Vector3(13f, 0.78f, 0f), 3f, 3f, 30f, wall);
            CreateRamp("45 Degree Slope Limit Test", new Vector3(19f, 1.08f, 0f), 3f, 3f, 45f, accent);
            CreateRamp("46 Degree Steep Slope Test", new Vector3(23f, 1.2f, 0f), 3f, 3f, 46f, wall);
        }

        private static void CreateRamp(string name, Vector3 position, float width, float length, float angle, Material material)
        {
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            ramp.transform.position = position;
            ramp.transform.localScale = new Vector3(width, 0.12f, length);
            ramp.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);
            ramp.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void BuildJumpTests(Material wall, Material accent)
        {
            float[] heights = { 24f, 36f, GoldSrcMovementConstants.JumpHeight };
            for (int i = 0; i < heights.Length; i++)
            {
                float height = GoldSrcMovementConstants.ToMeters(heights[i]);
                Block(
                    "Jump Height Test " + heights[i] + " GU",
                    new Vector3(6f + i * 3f, height * 0.5f, 8f),
                    new Vector3(2.4f, height, 2.4f),
                    i == heights.Length - 1 ? accent : wall);
            }
        }

        private static void BuildCrouchTunnel(Material wall, Material accent)
        {
            float tunnelWidth = GoldSrcMovementConstants.ToMeters(96f);
            float tunnelHeight = GoldSrcMovementConstants.ToMeters(40f);
            float tunnelLength = GoldSrcMovementConstants.ToMeters(240f);
            float wallThickness = 0.2f;

            Block("Crouch Tunnel Left", new Vector3(-tunnelWidth * 0.5f, tunnelHeight * 0.5f, 7f),
                new Vector3(wallThickness, tunnelHeight, tunnelLength), wall);
            Block("Crouch Tunnel Right", new Vector3(tunnelWidth * 0.5f, tunnelHeight * 0.5f, 7f),
                new Vector3(wallThickness, tunnelHeight, tunnelLength), wall);
            Block("Crouch Tunnel Roof", new Vector3(0f, tunnelHeight + wallThickness * 0.5f, 7f),
                new Vector3(tunnelWidth + wallThickness * 2f, wallThickness, tunnelLength), accent);
        }

        private static void BuildEdgeFrictionTest(Material wall)
        {
            // The platform straddles the floor boundary so the player can test the
            // 16 GU forward / 34 GU downward edge-friction probe.
            Block("Edge Friction Platform", new Vector3(27f, 0.15f, 15f),
                new Vector3(12f, 0.3f, 8f), wall);
        }

        private static void BuildLadderTest(Material wall, Material accent)
        {
            GameObject ladder = new GameObject("GoldSrc Ladder Test");
            ladder.transform.position = new Vector3(10f, 2f, -10f);
            // The player spawns on the negative-Z side and approaches toward +Z,
            // so the outward ladder normal points back toward -Z.
            ladder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            BoxCollider volume = ladder.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            volume.size = new Vector3(1.2f, 4f, 0.5f);
            Rigidbody body = ladder.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            ladder.AddComponent<CSMLadderVolume>();

            Block("Ladder Left Rail", new Vector3(9.55f, 2f, -10f), new Vector3(0.08f, 4f, 0.08f), accent, false);
            Block("Ladder Right Rail", new Vector3(10.45f, 2f, -10f), new Vector3(0.08f, 4f, 0.08f), accent, false);
            for (int rung = 0; rung < 9; rung++)
                Block("Ladder Rung " + rung, new Vector3(10f, 0.2f + rung * 0.45f, -10f),
                    new Vector3(0.9f, 0.06f, 0.08f), wall, false);
        }

        private static void BuildCorridor(Material wall)
        {
            float width = GoldSrcMovementConstants.ToMeters(128f);
            float height = GoldSrcMovementConstants.ToMeters(128f);
            float length = GoldSrcMovementConstants.ToMeters(400f);
            float thickness = 0.2f;

            Block("Corridor Left", new Vector3(-width * 0.5f, height * 0.5f, -4f),
                new Vector3(thickness, height, length), wall);
            Block("Corridor Right", new Vector3(width * 0.5f, height * 0.5f, -4f),
                new Vector3(thickness, height, length), wall);
            // Keep the near end open so the player can enter from the spawn point.
            Block("Corridor End", new Vector3(0f, height * 0.5f, -4f + length * 0.5f),
                new Vector3(width, height, thickness), wall);
        }

        private static void Block(string name, Vector3 position, Vector3 scale, Material material, bool hasCollision = true)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            if (!hasCollision)
                block.GetComponent<Collider>().enabled = false;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            const string folder = "Assets/_Project/Art";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_Project", "Art");

            string path = folder + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                throw new System.InvalidOperationException("No compatible shader found for the prototype scene.");

            Material material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
#endif