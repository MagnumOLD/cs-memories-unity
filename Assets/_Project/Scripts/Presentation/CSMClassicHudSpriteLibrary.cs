using System;
using UnityEngine;

namespace CounterStrikeMemories.Presentation
{
    [CreateAssetMenu(menuName = "Counter-Strike Memories/Classic HUD Sprite Library", fileName = "CSMClassicHudSpriteLibrary")]
    public sealed class CSMClassicHudSpriteLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;
            public Sprite sprite;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public Sprite Find(string id)
        {
            if (string.IsNullOrEmpty(id) || entries == null)
                return null;

            for (int i = 0; i < entries.Length; i++)
            {
                Entry entry = entries[i];
                if (entry != null && entry.id == id)
                    return entry.sprite;
            }

            return null;
        }

        public void ReplaceEntries(Entry[] value)
        {
            entries = value ?? Array.Empty<Entry>();
        }
    }
}
