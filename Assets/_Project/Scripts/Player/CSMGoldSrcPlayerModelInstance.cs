using System;
using System.Collections.Generic;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>Runtime access to imported GoldSrc player bodygroups and model metadata.</summary>
    public sealed class CSMGoldSrcPlayerModelInstance : MonoBehaviour
    {
        [Serializable]
        private sealed class BodygroupState
        {
            public string name;
            public string[] optionNames;
            public GameObject[] options;
        }

        [SerializeField] private string modelName;
        [SerializeField] private CSMGoldSrcPlayerModelData modelData;
        [SerializeField] private BodygroupState[] bodygroups = Array.Empty<BodygroupState>();

        private readonly Dictionary<string, BodygroupState> bodygroupLookup =
            new Dictionary<string, BodygroupState>(StringComparer.OrdinalIgnoreCase);

        public string ModelName => modelName;
        public CSMGoldSrcPlayerModelData ModelData => modelData;

        public void InitializePrefabMetadata(string model, object[] groups, object[] attachments, object[] hitboxes, object[] controllers)
        {
            modelName = model;
            // QC metadata is retained in the generated ModelData asset and hierarchy.
            // The importer registers concrete optional body meshes through RegisterBodygroupOption.
            bodygroupLookup.Clear();
        }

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
            option.SetActive(false);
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
        }
    }
}