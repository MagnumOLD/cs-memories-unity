using System;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    [CreateAssetMenu(menuName = "Counter-Strike Memories/GoldSrc Player Model Data")]
    public sealed class CSMGoldSrcPlayerModelData : ScriptableObject
    {
        [Serializable]
        public sealed class Event
        {
            public int id;
            public int frame;
            public string options;
        }

        [Serializable]
        public sealed class Sequence
        {
            public string name;
            public float fps;
            public bool loop;
            public string activity;
            public string blendAxis;
            public float blendMinimum;
            public float blendMaximum;
            public string[] sourceClips;
            public Event[] events;
            public string[] movementFlags;
        }

        [SerializeField] private string modelName;
        [SerializeField] private string sourceModelName;
        [SerializeField] private Sequence[] sequences = Array.Empty<Sequence>();

        public string ModelName => modelName;
        public string SourceModelName => sourceModelName;
        public Sequence[] Sequences => sequences;

        public void Initialize(string model, string sourceName, Sequence[] sequenceData)
        {
            modelName = model;
            sourceModelName = sourceName;
            sequences = sequenceData ?? Array.Empty<Sequence>();
        }

        public Sequence FindSequence(string sequenceName)
        {
            if (string.IsNullOrEmpty(sequenceName)) return null;
            for (int i = 0; i < sequences.Length; i++)
                if (string.Equals(sequences[i].name, sequenceName, StringComparison.OrdinalIgnoreCase))
                    return sequences[i];
            return null;
        }
    }
}