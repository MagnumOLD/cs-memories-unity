#if UNITY_EDITOR
using CounterStrikeMemories.Match;
using CounterStrikeMemories.Presentation;
using UnityEditor;
using UnityEngine;

namespace CounterStrikeMemories.Editor
{
    public static class CSMClassicHudInstaller
    {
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
