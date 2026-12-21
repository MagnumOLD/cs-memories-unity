using System;
using System.Collections.Generic;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>Runtime access to imported GoldSrc player attachments and bodygroups.</summary>
    public sealed class CSMGoldSrcPlayerModelInstance : MonoBehaviour
    {
        [Serializable]
        private sealed class BodygroupState
        {
            public string name;
            public string[] optionNames;
            public GameObject[] options;
        }
        [Serializable]
        private sealed class AttachmentBinding
        {
            public int index;
            public Transform transform;
        }

        [SerializeField] private string modelName;
        [SerializeField] private CSMGoldSrcPlayerModelData modelData;
        [SerializeField] private BodygroupState[] bodygroups = Array.Empty<BodygroupState>();
        [SerializeField] private AttachmentBinding[] attachments = Array.Empty<AttachmentBinding>();

        private readonly Dictionary<string, BodygroupState> bodygroupLookup =
            new Dictionary<string, BodygroupState>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, Transform> attachmentLookup = new Dictionary<int, Transform>();

        public string ModelName => modelName;
        public CSMGoldSrcPlayerModelData ModelData => modelData;

        public void InitializePrefabMetadata(string model) => modelName = model;
        public void SetModelData(CSMGoldSrcPlayerModelData data) => modelData = data;

        public void RegisterBodygroupOption(string groupName, string optionName, GameObject option)
        {
            BodygroupState state = GetOrCreate(groupName);
            int index = Array.IndexOf(state.optionNames, optionName);
            if (index < 0)
            {
                Array.Resize(ref state.optionNames, state.optionNames.Length + 1);
                Array.Resize(ref state.options, state.options.Length + 1);
                index = state.optionNames.Length - 1;
                state.optionNames[index] = optionName;
                state.options[index] = option;
            }
            else state.options[index] = option;
            if (option != null) option.SetActive(false);
        }

        public bool SetBodygroup(string groupName, string optionName)
        {
            if (!bodygroupLookup.TryGetValue(groupName, out BodygroupState state)) return false;
            bool found = false;
            for (int i = 0; i < state.options.Length; i++)
            {
                bool active = string.Equals(state.optionNames[i], optionName, StringComparison.OrdinalIgnoreCase);
                if (state.options[i] != null) state.options[i].SetActive(active);
                found |= active;
            }
            return found;
        }

        public void ClearBodygroup(string groupName)
        {
            if (!bodygroupLookup.TryGetValue(groupName, out BodygroupState state)) return;
            foreach (GameObject option in state.options)
                if (option != null) option.SetActive(false);
        }

        public void RegisterAttachment(int index, Transform attachment)
        {
            int existing = Array.FindIndex(attachments, x => x.index == index);
            var binding = new AttachmentBinding { index = index, transform = attachment };
            if (existing >= 0) attachments[existing] = binding;
            else
            {
                var list = new List<AttachmentBinding>(attachments) { binding };
                attachments = list.ToArray();
            }
            attachmentLookup[index] = attachment;
        }

        public Transform GetAttachment(int index)
        {
            if (attachmentLookup.TryGetValue(index, out Transform attachment)) return attachment;
            AttachmentBinding serialized = Array.Find(attachments ?? Array.Empty<AttachmentBinding>(), x => x.index == index);
            return serialized != null ? serialized.transform : null;
        }

        private BodygroupState GetOrCreate(string groupName)
        {
            if (bodygroupLookup.TryGetValue(groupName, out BodygroupState existing)) return existing;
            var state = new BodygroupState { name = groupName, optionNames = Array.Empty<string>(), options = Array.Empty<GameObject>() };
            var list = new List<BodygroupState>(bodygroups) { state };
            bodygroups = list.ToArray();
            bodygroupLookup.Add(groupName, state);
            return state;
        }

        private void Awake()
        {
            bodygroupLookup.Clear();
            foreach (BodygroupState state in bodygroups)
                if (!bodygroupLookup.ContainsKey(state.name)) bodygroupLookup.Add(state.name, state);
            attachmentLookup.Clear();
            foreach (AttachmentBinding attachment in attachments)
                if (attachment.transform != null && !attachmentLookup.ContainsKey(attachment.index))
                    attachmentLookup.Add(attachment.index, attachment.transform);
        }
    }
}