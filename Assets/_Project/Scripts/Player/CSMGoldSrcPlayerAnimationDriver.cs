using System;
using System.Collections.Generic;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>Plays preserved QC sequence states and drives their original directional XR blends.</summary>
    [DisallowMultipleComponent]
    public sealed class CSMGoldSrcPlayerAnimationDriver : MonoBehaviour
    {
        private static readonly int DirectionParameter = Animator.StringToHash("CSM_DirectionXR");
        [SerializeField] private Animator animator;
        [SerializeField] private CSMGoldSrcPlayerModelData modelData;

        public Animator Animator => animator;
        public CSMGoldSrcPlayerModelData ModelData => modelData;

        public void Initialize(Animator target, CSMGoldSrcPlayerModelData data)
        {
            animator = target;
            modelData = data;
        }

        public bool PlaySequence(string sequenceName, float transitionSeconds = 0.08f)
        {
            if (animator == null || modelData == null || modelData.FindSequence(sequenceName) == null) return false;
            animator.CrossFade(sequenceName, Mathf.Max(0f, transitionSeconds));
            return true;
        }

        public void SetDirectionalAngle(float degrees)
        {
            if (animator == null) return;
            animator.SetFloat(DirectionParameter, Mathf.Clamp(degrees, -90f, 90f));
        }

        public bool HasSequence(string sequenceName) => modelData != null && modelData.FindSequence(sequenceName) != null;
    }
}