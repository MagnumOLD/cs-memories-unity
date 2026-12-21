using System;
using UnityEngine;

namespace CounterStrikeMemories.Combat
{
    [CreateAssetMenu(menuName = "Counter-Strike Memories/GoldSrc Weapon View Model Data")]
    public sealed class CSMGoldSrcWeaponViewModelData : ScriptableObject
    {
        [Serializable] public sealed class Event { public int id; public int frame; public string options; }
        [Serializable] public sealed class Sequence
        {
            public string name;
            public float fps;
            public bool loop;
            public string[] sourceSmd;
            public Event[] events;
        }
        [Serializable] public sealed class Attachment
        {
            public int index;
            public string bone;
            public Vector3 localPosition;
            public bool valid;
        }
        [Serializable] public sealed class Hitbox
        {
            public int group;
            public string bone;
            public Vector3 minimum;
            public Vector3 maximum;
        }
        [Serializable] public sealed class TextureRenderMode { public string texture; public string mode; }

        [SerializeField] private string modelName;
        [SerializeField] private string originalInternalName;
        [SerializeField] private string idleSequenceName;
        [SerializeField] private Sequence[] sequences = Array.Empty<Sequence>();
        [SerializeField] private Attachment[] attachments = Array.Empty<Attachment>();
        [SerializeField] private Hitbox[] hitboxes = Array.Empty<Hitbox>();
        [SerializeField] private string[] warnings = Array.Empty<string>();
        [SerializeField] private TextureRenderMode[] textureRenderModes = Array.Empty<TextureRenderMode>();

        public string ModelName => modelName;
        public string OriginalInternalName => originalInternalName;
        public string IdleSequenceName => idleSequenceName;
        public Sequence[] Sequences => sequences;
        public Attachment[] Attachments => attachments;
        public Hitbox[] Hitboxes => hitboxes;
        public string[] Warnings => warnings;
        public TextureRenderMode[] TextureRenderModes => textureRenderModes;

        public void Initialize(string model, string internalName, string idleName, Sequence[] sequenceData,
            Attachment[] attachmentData, Hitbox[] hitboxData, string[] warningData, TextureRenderMode[] textureModes)
        {
            modelName = model;
            originalInternalName = internalName;
            idleSequenceName = idleName;
            sequences = sequenceData ?? Array.Empty<Sequence>();
            attachments = attachmentData ?? Array.Empty<Attachment>();
            hitboxes = hitboxData ?? Array.Empty<Hitbox>();
            warnings = warningData ?? Array.Empty<string>();
            textureRenderModes = textureModes ?? Array.Empty<TextureRenderMode>();
        }

        public Sequence FindSequence(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (Sequence sequence in sequences)
                if (string.Equals(sequence.name, name, StringComparison.OrdinalIgnoreCase)) return sequence;
            return null;
        }
    }
}