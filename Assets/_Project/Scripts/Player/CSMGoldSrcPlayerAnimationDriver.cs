using System;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>
    /// Runtime sequence API for GoldSrc player models. When parented below a CSMPlayerController,
    /// it can drive the basic locomotion states while preserving manual action playback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CSMGoldSrcPlayerAnimationDriver : MonoBehaviour
    {
        private static readonly int DirectionParameter = Animator.StringToHash("CSM_DirectionXR");
        [SerializeField] private Animator animator;
        [SerializeField] private CSMGoldSrcPlayerModelData modelData;
        [SerializeField] private CSMPlayerController movementSource;
        [SerializeField] private bool automaticLocomotion = true;
        [SerializeField, Min(0f)] private float walkRunThreshold = 170f;
        [SerializeField, Min(0f)] private float movementDeadZone = 4f;
        [SerializeField, Min(0f)] private float transitionSeconds = 0.1f;

        private string currentSequence = "idle1";
        private bool manualSequenceActive;

        public Animator Animator => animator;
        public CSMGoldSrcPlayerModelData ModelData => modelData;
        public event Action<int, string> GoldSrcAnimationEvent;

        public void Initialize(Animator target, CSMGoldSrcPlayerModelData data)
        {
            animator = target;
            modelData = data;
        }

        public void BindMovementController(CSMPlayerController source) => movementSource = source;
        public void SetAutomaticLocomotion(bool enabled) => automaticLocomotion = enabled;

        public bool PlaySequence(string sequenceName, float blendSeconds = -1f)
        {
            if (animator == null || modelData == null || modelData.FindSequence(sequenceName) == null) return false;
            float duration = blendSeconds < 0f ? transitionSeconds : Mathf.Max(0f, blendSeconds);
            animator.CrossFade(sequenceName, duration);
            currentSequence = sequenceName;
            manualSequenceActive = true;
            return true;
        }

        public void ResumeLocomotion() => manualSequenceActive = false;
        public void DispatchGoldSrcAnimationEvent(int eventId, string options) =>
            GoldSrcAnimationEvent?.Invoke(eventId, options);

        public void SetDirectionalAngle(float degrees)
        {
            if (animator != null)
                animator.SetFloat(DirectionParameter, Mathf.Clamp(degrees, -90f, 90f));
        }

        public bool HasSequence(string sequenceName) => modelData != null && modelData.FindSequence(sequenceName) != null;

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (movementSource == null) movementSource = GetComponentInParent<CSMPlayerController>();
        }

        private void Update()
        {
            if (!automaticLocomotion || animator == null || modelData == null || movementSource == null) return;

            if (manualSequenceActive)
            {
                CSMGoldSrcPlayerModelData.Sequence active = modelData.FindSequence(currentSequence);
                if (active == null || active.loop) return;
                if (animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f) return;
                manualSequenceActive = false;
            }

            Vector3 velocity = movementSource.VelocityGoldSrcUnitsPerSecond;
            Vector3 localVelocity = transform.InverseTransformDirection(velocity);
            localVelocity.y = 0f;
            float speed = localVelocity.magnitude;
            if (speed > movementDeadZone)
                SetDirectionalAngle(Mathf.Atan2(localVelocity.x, localVelocity.z) * Mathf.Rad2Deg);

            string desired;
            if (!movementSource.IsGroundedForGameplay)
                desired = HasSequence("jump") ? "jump" : "idle1";
            else if (movementSource.IsCrouchedForGameplay)
                desired = speed > movementDeadZone ? "crouchrun" : "crouch_idle";
            else if (speed > movementDeadZone)
                desired = speed >= walkRunThreshold ? "run" : "walk";
            else
                desired = "idle1";

            if (HasSequence(desired) && !string.Equals(currentSequence, desired, StringComparison.OrdinalIgnoreCase))
            {
                animator.CrossFade(desired, transitionSeconds);
                currentSequence = desired;
            }
        }
    }
}