using System;
using System.Globalization;
using UnityEngine;

namespace CounterStrikeMemories.Maps
{
    /// <summary>
    /// Preserves the source keyvalues for one imported GoldSrc inline brush entity.
    /// This component does not invent or execute entity behavior.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CSMGoldSrcBrushEntityMetadata : MonoBehaviour
    {
        [Serializable]
        public struct KeyValue
        {
            public string key;
            public string value;
        }

        [SerializeField] private int entityIndex;
        [SerializeField] private int modelIndex;
        [SerializeField] private string className;
        [SerializeField] private KeyValue[] properties = Array.Empty<KeyValue>();
        [SerializeField] private bool hasSourceBounds;
        [SerializeField] private Bounds sourceBounds;

        public int EntityIndex => entityIndex;
        public int ModelIndex => modelIndex;
        public string ClassName => className;
        public bool IsTriggerOnlyBreakable =>
            string.Equals(className, "func_breakable", StringComparison.Ordinal) &&
            (GetInt("spawnflags") & 1) != 0;

        public void Configure(int sourceEntityIndex, int sourceModelIndex, string sourceClassName, KeyValue[] sourceProperties)
        {
            entityIndex = sourceEntityIndex;
            modelIndex = sourceModelIndex;
            className = sourceClassName ?? string.Empty;
            properties = sourceProperties ?? Array.Empty<KeyValue>();
            hasSourceBounds = false;
            sourceBounds = default;
        }

        public void Configure(int sourceEntityIndex, int sourceModelIndex, string sourceClassName,
            KeyValue[] sourceProperties, Bounds localSourceBounds)
        {
            Configure(sourceEntityIndex, sourceModelIndex, sourceClassName, sourceProperties);
            sourceBounds = localSourceBounds;
            hasSourceBounds = true;
        }

        public bool TryGetSourceBounds(out Bounds bounds)
        {
            bounds = sourceBounds;
            return hasSourceBounds;
        }

        public string GetValue(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            for (int i = 0; i < properties.Length; i++)
            {
                if (string.Equals(properties[i].key, key, StringComparison.OrdinalIgnoreCase))
                    return properties[i].value;
            }

            return null;
        }

        public int GetInt(string key)
        {
            return int.TryParse(GetValue(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                ? value
                : 0;
        }

        public float GetFloat(string key)
        {
            return float.TryParse(GetValue(key), NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                ? value
                : 0f;
        }
    }
}
