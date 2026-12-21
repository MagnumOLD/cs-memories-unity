#if UNITY_EDITOR
using CounterStrikeMemories.Match;
using CounterStrikeMemories.Presentation;
using UnityEditor;
using UnityEngine;

namespace CounterStrikeMemories.Editor
{
    public static class CSMClassicHudInstaller
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/UI";
        private const string PrefabPath = PrefabFolder + "/CSMClassicHud.prefab";

        [MenuItem("Counter-Strike Memories/Create Classic HUD Prefab")]
        private static void CreatePrefab()
        {
            EnsureFolder("Assets/_Project");
            EnsureFolder("Assets/_Project/Prefabs");
            EnsureFolder(PrefabFolder);

            GameObject root = new GameObject("CSMClassicHud");
            CSMClassicHud hud = root.AddComponent<CSMClassicHud>();
            CSMClassicHudSpriteLibrary library =
                Resources.Load<CSMClassicHudSpriteLibrary>("ClassicHUD/CSMClassicHudSpriteLibrary");
            SerializedObject serialized = new SerializedObject(hud);
            SerializedProperty libraryProperty = serialized.FindProperty("spriteLibrary");
            if (libraryProperty != null)
                libraryProperty.objectReferenceValue = library;
            serialized.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Classic HUD prefab created: " + PrefabPath);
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
        [MenuItem("Counter-Strike Memories/Add Classic HUD to Selected Player")]
        private static void AddToSelectedPlayer()
        {
            GameObject target = Selection.activeGameObject;
            if (target == null)
            {
                Debug.LogError("Select the local player GameObject first.");
                return;
            }

            CSMMatchPlayer player = target.GetComponent<CSMMatchPlayer>();
            if (player == null)
            {
                Debug.LogError("The selected GameObject has no CSMMatchPlayer component.", target);
                return;
            }

            CSMClassicHud hud = target.GetComponent<CSMClassicHud>();
            if (hud == null)
                hud = Undo.AddComponent<CSMClassicHud>(target);

            CSMMatchManager match = Object.FindFirstObjectByType<CSMMatchManager>();
            CSMClassicHudSpriteLibrary library =
                Resources.Load<CSMClassicHudSpriteLibrary>("ClassicHUD/CSMClassicHudSpriteLibrary");

            SerializedObject serialized = new SerializedObject(hud);
            serialized.FindProperty("player").objectReferenceValue = player;
            SerializedProperty matchProperty = serialized.FindProperty("match");
            if (matchProperty != null)
                matchProperty.objectReferenceValue = match;
            SerializedProperty libraryProperty = serialized.FindProperty("spriteLibrary");
            if (libraryProperty != null)
                libraryProperty.objectReferenceValue = library;
            serialized.ApplyModifiedProperties();

            EditorUtility.SetDirty(hud);
            Debug.Log(library == null
                ? "Classic HUD component added. Import the classic HUD sprites before entering Play Mode."
                : "Classic HUD component added and linked to the imported classic sprite library.", target);
        }

        [MenuItem("Counter-Strike Memories/Add Classic HUD to Selected Player", true)]
        private static bool ValidateAddToSelectedPlayer()
        {
            return Selection.activeGameObject != null &&
                   Selection.activeGameObject.GetComponent<CSMMatchPlayer>() != null;
        }
    }
}
#endif
