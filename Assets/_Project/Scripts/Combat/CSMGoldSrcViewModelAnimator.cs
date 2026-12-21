using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CounterStrikeMemories.Combat
{
    /// <summary>GoldSrc sequence playback for imported first-person weapon models.</summary>
    [DisallowMultipleComponent]
    public sealed class CSMGoldSrcViewModelAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private CSMGoldSrcWeaponViewModelData modelData;
        [SerializeField] private float transitionSeconds = 0.045f;
        [SerializeField] private string modeSuffix = "";

        [Serializable] private sealed class AttachmentBinding { public int index; public Transform transform; }
        [SerializeField] private AttachmentBinding[] serializedAttachments = Array.Empty<AttachmentBinding>();
        private readonly Dictionary<int, Transform> attachments = new Dictionary<int, Transform>();
        private string currentSequence;
        private bool reloadInProgress;
        private int lastEventCycle;
        private float lastEventFrame = -1f;

        public event Action<int, string> GoldSrcAnimationEvent;
        public Animator Animator => animator;
        public CSMGoldSrcWeaponViewModelData ModelData => modelData;

        public void Initialize(Animator target, CSMGoldSrcWeaponViewModelData data)
        {
            animator = target;
            modelData = data;
        }

        public void RegisterAttachment(int index, Transform attachment)
        {
            if (attachment == null) return;
            attachments[index] = attachment;
            int existing = Array.FindIndex(serializedAttachments, x => x.index == index);
            var binding = new AttachmentBinding { index = index, transform = attachment };
            if (existing >= 0) serializedAttachments[existing] = binding;
            else
            {
                var list = new List<AttachmentBinding>(serializedAttachments) { binding };
                serializedAttachments = list.ToArray();
            }
        }
        public Transform GetAttachment(int index)
        {
            if (attachments.TryGetValue(index, out Transform value)) return value;
            AttachmentBinding serialized = Array.Find(serializedAttachments ?? Array.Empty<AttachmentBinding>(), x => x.index == index);
            return serialized != null ? serialized.transform : null;
        }
        public void DispatchGoldSrcAnimationEvent(int eventId, string options) => GoldSrcAnimationEvent?.Invoke(eventId, options);

        public void SetModeSuffix(string suffix)
        {
            modeSuffix = suffix ?? "";
            PlayIdle();
        }

        public bool PlaySequence(string name, float blendSeconds = -1f)
        {
            if (animator == null || modelData == null) return false;
            CSMGoldSrcWeaponViewModelData.Sequence sequence = modelData.FindSequence(name);
            if (sequence == null) return false;
            animator.CrossFade(sequence.name, blendSeconds < 0f ? transitionSeconds : Mathf.Max(0f, blendSeconds));
            currentSequence = sequence.name;
            lastEventCycle = 0;
            lastEventFrame = -1f;
            return true;
        }

        public bool PlayDraw() => PlayBest(new[] { "draw", "deploy" }, false);

        public bool PlayFire()
        {
            List<CSMGoldSrcWeaponViewModelData.Sequence> candidates = modelData.Sequences
                .Where(x => IsModeMatch(x.name) && (x.name.IndexOf("shoot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.name.StartsWith("fire", StringComparison.OrdinalIgnoreCase)) &&
                    x.name.IndexOf("empty", StringComparison.OrdinalIgnoreCase) < 0)
                .ToList();
            if (candidates.Count == 0)
                candidates = modelData.Sequences.Where(x => x.name.IndexOf("shoot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.name.StartsWith("fire", StringComparison.OrdinalIgnoreCase)).ToList();
            if (candidates.Count == 0) return false;
            return PlaySequence(candidates[UnityEngine.Random.Range(0, candidates.Count)].name);
        }

        public bool PlayReload()
        {
            reloadInProgress = true;
            bool started = HasSequence("start_reload")
                ? PlaySequence("start_reload")
                : PlayBest(new[] { "reload", "reload1", "reload2" }, true);
            if (!started) reloadInProgress = false;
            return started;
        }

        public void PlayReloadFinished()
        {
            reloadInProgress = false;
            if (!PlaySequence("after_reload")) PlayIdle();
        }

        public void PlayReloadCancelled()
        {
            reloadInProgress = false;
            if (!PlaySequence("after_reload")) PlayIdle();
        }

        public void PlayIdle()
        {
            if (modelData == null) return;
            if (PlayBest(new[] { "idle", "idle1", "idle2", "idle3" }, false)) return;
            if (!string.IsNullOrEmpty(modelData.IdleSequenceName) && PlaySequence(modelData.IdleSequenceName)) return;
            currentSequence = null;
        }

        public bool HasSequence(string name) => modelData != null && modelData.FindSequence(name) != null;

        private bool PlayBest(string[] prefixes, bool preferMode)
        {
            if (modelData == null) return false;
            foreach (string prefix in prefixes)
            {
                CSMGoldSrcWeaponViewModelData.Sequence exact = modelData.FindSequence(prefix + modeSuffix);
                if (exact != null) return PlaySequence(exact.name);
                exact = modelData.FindSequence(prefix);
                if (exact != null && (!preferMode || string.IsNullOrEmpty(modeSuffix))) return PlaySequence(exact.name);
            }

            foreach (string prefix in prefixes)
            {
                CSMGoldSrcWeaponViewModelData.Sequence candidate = modelData.Sequences.FirstOrDefault(x =>
                    x.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && IsModeMatch(x.name));
                if (candidate != null) return PlaySequence(candidate.name);
            }
            return false;
        }

        private void DispatchSequenceEvents(CSMGoldSrcWeaponViewModelData.Sequence sequence, AnimatorStateInfo state)
        {
            if (sequence.events == null || sequence.events.Length == 0 || sequence.fps <= 0f || state.length <= 0f)
                return;

            float sequenceFrames = Mathf.Max(1f, state.length * sequence.fps);
            float normalizedTime = Mathf.Max(0f, state.normalizedTime);
            int cycle = sequence.loop ? Mathf.FloorToInt(normalizedTime) : 0;
            float frame = sequence.loop
                ? (normalizedTime - Mathf.Floor(normalizedTime)) * sequenceFrames
                : Mathf.Min(normalizedTime * sequenceFrames, sequenceFrames);

            if (cycle < lastEventCycle)
            {
                lastEventCycle = cycle;
                lastEventFrame = -1f;
            }

            for (int currentCycle = lastEventCycle; currentCycle <= cycle; currentCycle++)
            {
                float startFrame = currentCycle == lastEventCycle ? lastEventFrame : -1f;
                float endFrame = currentCycle == cycle ? frame : sequenceFrames;
                foreach (CSMGoldSrcWeaponViewModelData.Event animationEvent in sequence.events)
                {
                    if (animationEvent == null || animationEvent.frame <= startFrame || animationEvent.frame > endFrame)
                        continue;
                    DispatchGoldSrcAnimationEvent(animationEvent.id, animationEvent.options);
                }
            }

            lastEventCycle = cycle;
            lastEventFrame = frame;
        }

        private bool IsModeMatch(string sequenceName)
        {
            if (string.IsNullOrEmpty(modeSuffix))
                return !sequenceName.EndsWith("_unsil", StringComparison.OrdinalIgnoreCase);
            return sequenceName.EndsWith(modeSuffix, StringComparison.OrdinalIgnoreCase);
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            attachments.Clear();
            foreach (AttachmentBinding attachment in serializedAttachments)
                if (attachment.transform != null) attachments[attachment.index] = attachment.transform;
            if (modelData != null) PlayIdle();
        }

        private void Update()
        {
            if (animator == null || modelData == null || string.IsNullOrEmpty(currentSequence)) return;
            CSMGoldSrcWeaponViewModelData.Sequence active = modelData.FindSequence(currentSequence);
            if (active == null) return;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (animator.IsInTransition(0))
            {
                AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
                if (next.IsName(currentSequence))
                    state = next;
            }
            if (!state.IsName(currentSequence))
                return;

            DispatchSequenceEvents(active, state);
            if (active.loop || state.normalizedTime < 1f) return;

            if (reloadInProgress && string.Equals(currentSequence, "start_reload", StringComparison.OrdinalIgnoreCase) && HasSequence("insert"))
            {
                PlaySequence("insert", 0f);
                return;
            }
            if (reloadInProgress && string.Equals(currentSequence, "insert", StringComparison.OrdinalIgnoreCase))
            {
                PlaySequence("insert", 0f);
                return;
            }
            if (string.Equals(currentSequence, modelData.IdleSequenceName, StringComparison.OrdinalIgnoreCase))
                return;
            if (reloadInProgress && (currentSequence.StartsWith("reload", StringComparison.OrdinalIgnoreCase)))
                return;
            PlayIdle();
        }
    }
}