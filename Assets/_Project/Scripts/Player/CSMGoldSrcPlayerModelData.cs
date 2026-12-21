using System;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    [CreateAssetMenu(menuName = "Counter-Strike Memories/GoldSrc Player Model Data")]
    public sealed class CSMGoldSrcPlayerModelData : ScriptableObject
    {
        [Serializable] public sealed class Event { public int id; public int frame; public string options; }
        [Serializable] public sealed class Sequence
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
        [Serializable] public sealed class Attachment
        {
            public int index;
            public string bone;
            public Vector3 localPosition;
        }
        [Serializable] public sealed class Hitbox
        {
            public int group;
            public string bone;
            public Vector3 minimum;
            public Vector3 maximum;
        }
        [Serializable] public sealed class BoneController
        {
            public string name;
            public string bone;
            public string type;
            public float minimum;
            public float maximum;
        }
        [Serializable] public sealed class Bodygroup
        {
            public string name;
            public string[] options;
        }
        [Serializable] public sealed class TextureRenderMode
        {
            public string texture;
            public string mode;
        }

        [SerializeField] private string modelName;
        [SerializeField] private string sourceModelName;
        [SerializeField] private Sequence[] sequences = Array.Empty<Sequence>();
        [SerializeField] private Attachment[] attachments = Array.Empty<Attachment>();
        [SerializeField] private Hitbox[] hitboxes = Array.Empty<Hitbox>();
        [SerializeField] private BoneController[] boneControllers = Array.Empty<BoneController>();
        [SerializeField] private Bodygroup[] bodygroups = Array.Empty<Bodygroup>();
        [SerializeField] private TextureRenderMode[] textureRenderModes = Array.Empty<TextureRenderMode>();

        public string ModelName => modelName;
        public string SourceModelName => sourceModelName;
        public Sequence[] Sequences => sequences;
        public Attachment[] Attachments => attachments;
        public Hitbox[] Hitboxes => hitboxes;
        public BoneController[] BoneControllers => boneControllers;
        public Bodygroup[] Bodygroups => bodygroups;
        public TextureRenderMode[] TextureRenderModes => textureRenderModes;

        public void Initialize(string model, string sourceName, Sequence[] sequenceData,
            Attachment[] attachmentData, Hitbox[] hitboxData, BoneController[] controllerData, Bodygroup[] bodygroupData,
            TextureRenderMode[] textureModeData)
        {
            modelName = model;
            sourceModelName = sourceName;
            sequences = sequenceData ?? Array.Empty<Sequence>();
            attachments = attachmentData ?? Array.Empty<Attachment>();
            hitboxes = hitboxData ?? Array.Empty<Hitbox>();
            boneControllers = controllerData ?? Array.Empty<BoneController>();
            bodygroups = bodygroupData ?? Array.Empty<Bodygroup>();
            textureRenderModes = textureModeData ?? Array.Empty<TextureRenderMode>();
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