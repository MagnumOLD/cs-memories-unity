using System;
using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>Dispatches QC animation events at their declared GoldSrc frame positions.</summary>
    public sealed class CSMGoldSrcSequenceEventBehaviour : StateMachineBehaviour
    {
        [SerializeField] private CSMGoldSrcPlayerModelData.Event[] events = Array.Empty<CSMGoldSrcPlayerModelData.Event>();
        [SerializeField, Min(1f)] private float durationFrames = 1f;
        [SerializeField] private bool loop;

        [NonSerialized] private bool[] fired;
        [NonSerialized] private int currentLoop;

        public void Initialize(CSMGoldSrcPlayerModelData.Event[] sourceEvents, float frameCount, bool isLooping)
        {
            events = sourceEvents ?? Array.Empty<CSMGoldSrcPlayerModelData.Event>();
            durationFrames = Mathf.Max(1f, frameCount);
            loop = isLooping;
        }

        public void Initialize(CounterStrikeMemories.Combat.CSMGoldSrcWeaponViewModelData.Event[] sourceEvents, float frameCount, bool isLooping)
        {
            if (sourceEvents == null) events = Array.Empty<CSMGoldSrcPlayerModelData.Event>();
            else
            {
                events = new CSMGoldSrcPlayerModelData.Event[sourceEvents.Length];
                for (int i = 0; i < sourceEvents.Length; i++)
                    events[i] = new CSMGoldSrcPlayerModelData.Event
                    {
                        id = sourceEvents[i].id, frame = sourceEvents[i].frame, options = sourceEvents[i].options
                    };
            }
            durationFrames = Mathf.Max(1f, frameCount);
            loop = isLooping;
        }

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            fired = new bool[events.Length];
            currentLoop = 0;
            FireDueEvents(animator, 0f);
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (events == null || events.Length == 0) return;
            float normalized = Mathf.Max(0f, stateInfo.normalizedTime);
            int loopIndex = loop ? Mathf.FloorToInt(normalized) : 0;
            if (loop && loopIndex != currentLoop)
            {
                currentLoop = loopIndex;
                fired = new bool[events.Length];
            }
            float progress = loop ? normalized - loopIndex : Mathf.Clamp01(normalized);
            FireDueEvents(animator, progress * durationFrames);
        }

        private void FireDueEvents(Animator animator, float currentFrame)
        {
            if (events == null || events.Length == 0) return;
            if (fired == null || fired.Length != events.Length) fired = new bool[events.Length];
            CSMGoldSrcPlayerAnimationDriver playerReceiver = animator.GetComponent<CSMGoldSrcPlayerAnimationDriver>();
            CounterStrikeMemories.Combat.CSMGoldSrcViewModelAnimator weaponReceiver =
                animator.GetComponent<CounterStrikeMemories.Combat.CSMGoldSrcViewModelAnimator>();
            if (playerReceiver == null && weaponReceiver == null) return;
            for (int i = 0; i < events.Length; i++)
            {
                if (fired[i] || events[i] == null || events[i].frame > currentFrame) continue;
                fired[i] = true;
                playerReceiver?.DispatchGoldSrcAnimationEvent(events[i].id, events[i].options);
                weaponReceiver?.DispatchGoldSrcAnimationEvent(events[i].id, events[i].options);
            }
        }
    }
}