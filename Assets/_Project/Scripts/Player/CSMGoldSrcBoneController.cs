using System;
using System.Collections.Generic;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>Applies declared GoldSrc rotational bone controllers.</summary>
    public sealed class CSMGoldSrcBoneController : MonoBehaviour
    {
        [Serializable]
        private sealed class Entry
        {
            public string Name;
            public Transform Bone;
            public string Type;
            public float Minimum;
            public float Maximum;
            public Quaternion BaseRotation;
        }

        [SerializeField] private Entry[] serializedEntries = Array.Empty<Entry>();
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public void Register(string name, Transform bone, string type, float minimum, float maximum)
        {
            if (bone == null || string.IsNullOrEmpty(name)) return;
            var entry = new Entry
            {
                Name = name, Bone = bone, Type = type, Minimum = minimum, Maximum = maximum,
                BaseRotation = bone.localRotation
            };
            var list = new List<Entry>(serializedEntries);
            int existing = list.FindIndex(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing >= 0) list[existing] = entry; else list.Add(entry);
            serializedEntries = list.ToArray();
            entries[name] = entry;
        }

        public bool SetController(string name, float value)
        {
            if (!entries.TryGetValue(name, out Entry entry) || entry.Bone == null) return false;
            float normalized = Mathf.Clamp01(value);
            float degrees = Mathf.Lerp(entry.Minimum, entry.Maximum, normalized);
            char axisCode = string.IsNullOrEmpty(entry.Type) ? 'Z' : char.ToUpperInvariant(entry.Type[0]);
            Vector3 axis = axisCode == 'X' ? Vector3.right : axisCode == 'Y' ? Vector3.up : Vector3.forward;
            entry.Bone.localRotation = entry.BaseRotation * Quaternion.AngleAxis(degrees, axis);
            return true;
        }

        private void Awake()
        {
            entries.Clear();
            foreach (Entry entry in serializedEntries)
                if (entry.Bone != null && !entries.ContainsKey(entry.Name)) entries.Add(entry.Name, entry);
        }
    }
}