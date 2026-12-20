#if UNITY_EDITOR
using System.Collections.Generic;
using CounterStrikeMemories.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CounterStrikeMemories.Editor
{
    public static class CSMPrototypeSceneValidator
    {
        private const string ScenePath = "Assets/_Project/Scenes/MovementPrototype.unity";

        [MenuItem("Counter-Strike Memories/Validate Movement Prototype Scene")]
        public static void ValidateMovementPrototypeScene()
        {
            CSMPrototypeSceneBuilder.CreateSceneIfMissing();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            List<string> errors = new List<string>();
            GameObject player = FindInScene(scene, "Player");
            if (player == null)
            {
                errors.Add("Player root is missing.");
            }
            else
            {
                CharacterController capsule = player.GetComponent<CharacterController>();
                CSMPlayerController controller = player.GetComponent<CSMPlayerController>();
                Camera camera = player.GetComponentInChildren<Camera>();

                if (capsule == null)
                    errors.Add("Player has no CharacterController.");
                else
                {
                    CheckNear(capsule.height, GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingHullHeight), "Standing hull height", errors);
                    CheckNear(capsule.radius, GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.PlayerHalfWidth), "Hull radius", errors);
                    CheckNear(capsule.stepOffset, GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StepHeight), "Step offset", errors);
                    float expectedSlopeLimit = Mathf.Acos(GoldSrcMovementConstants.MinimumWalkableGroundNormal) * Mathf.Rad2Deg;
                    CheckNear(capsule.slopeLimit, expectedSlopeLimit, "GoldSrc walkable slope limit", errors);
                }

                if (controller == null)
                    errors.Add("Player has no CSMPlayerController.");

                if (camera == null)
                    errors.Add("Player camera is missing.");
                else
                {
                    CheckNear(camera.fieldOfView, 74f, "Vertical camera FOV", errors);
                    CheckNear(camera.transform.localPosition.y,
                        GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset),
                        "Standing camera eye height", errors);
                }
            }

            string[] requiredObjects =
            {
                "Ground",
                "Single 18 GU Step Test",
                "30 Degree Slope Test",
                "45 Degree Slope Limit Test",
                "46 Degree Steep Slope Test",
                "Crouch Tunnel Roof",
                "Edge Friction Platform",
                "GoldSrc Ladder Test"
            };

            foreach (string objectName in requiredObjects)
            {
                if (FindInScene(scene, objectName) == null)
                    errors.Add("Required movement test geometry is missing: " + objectName);
            }

            GameObject ladderObject = FindInScene(scene, "GoldSrc Ladder Test");
            if (ladderObject != null)
            {
                if (ladderObject.GetComponent<CSMLadderVolume>() == null)
                    errors.Add("Ladder test volume has no CSMLadderVolume component.");
                BoxCollider ladderCollider = ladderObject.GetComponent<BoxCollider>();
                if (ladderCollider == null || !ladderCollider.isTrigger)
                    errors.Add("Ladder test volume must use a trigger BoxCollider.");
                Rigidbody ladderBody = ladderObject.GetComponent<Rigidbody>();
                if (ladderBody == null || !ladderBody.isKinematic || ladderBody.useGravity)
                    errors.Add("Ladder test volume must use a kinematic Rigidbody without gravity.");
                if (Vector3.Dot(ladderObject.transform.forward, Vector3.back) < 0.99f)
                    errors.Add("Ladder test volume forward axis must point outward toward the negative-Z approach side.");
            }

            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);

            if (errors.Count == 0)
                Debug.Log("Movement prototype scene validation passed. This checks scene structure and reference dimensions only; it does not test Play Mode physics.");
            else
            {
                foreach (string error in errors)
                    Debug.LogError(error);
                Debug.LogError("Movement prototype scene validation failed with " + errors.Count + " issue(s).");
            }
        }

        private static GameObject FindInScene(Scene scene, string objectName)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform item in transforms)
                {
                    if (item.name == objectName)
                        return item.gameObject;
                }
            }

            return null;
        }

        private static void CheckNear(float actual, float expected, string label, List<string> errors)
        {
            if (Mathf.Abs(actual - expected) > 0.001f)
                errors.Add(label + " mismatch. Expected " + expected + ", got " + actual + ".");
        }
    }
}
#endif
