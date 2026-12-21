using System;
using System.Collections.Generic;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>Applies declared GoldSrc bone controllers without inventing controller semantics.</summary>
    public sealed class CSMGoldSrcBoneController : MonoBehaviour
    {
        private sealed class Entry
        {
            public string Name;
            public Transform Bone;
            public string Type;
            public float Minimum;
            public float Maximum;
            public Quaternion BaseRotation;
        }

        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public void Register(string name, Transform bone, string type, float minimum, float maximum)
        {
            if (bone == null || string.IsNullOrEmpty(name)) return;
            entries[name] = new Entry
            {
                Name = name, Bone = bone, Type = type, Minimum = minimum, Maximum = maximum,
                BaseRotation = bone.localRotation
            };
        }

        public bool SetController(string name, float value)
        {
            if (!entries.TryGetValue(name, out Entry entry)) return false;
            float normalized = Mathf.Clamp(value, 0f, 1f);
            float degrees = Mathf.Lerp(entry.Minimum, entry.Maximum, normalized);
            Vector3 axis = entry.Type.EndsWith("X", StringComparison.OrdinalIgnoreCase) ? Vector3.right :
                entry.Type.EndsWith("Y", StringComparison.OrdinalIgnoreCase) ? Vector3.up : Vector3.forward;
            entry.Bone.localRotation = entry.BaseRotation * Quaternion.AngleAxis(degrees, axis);
            return true;
        }
    }
}