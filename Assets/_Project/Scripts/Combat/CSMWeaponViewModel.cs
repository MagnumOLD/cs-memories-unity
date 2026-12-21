using System;
using System.Collections.Generic;
using UnityEngine;

namespace CounterStrikeMemories.Combat
{
    /// <summary>
    /// First-person weapon presentation only. CSMWeaponController remains the sole
    /// owner of inventory, ammunition, firing, reload timing, and weapon selection.
    /// Attach this component to the player root and assign the same camera used by combat.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CSMWeaponViewModel : MonoBehaviour
    {
        [SerializeField] private CSMWeaponController weaponController;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private string drawTrigger = "Draw";
        [SerializeField] private string fireTrigger = "Fire";
        [SerializeField] private string reloadTrigger = "Reload";
        [SerializeField] private string reloadFinishedTrigger = "ReloadFinished";
        [SerializeField] private string reloadCancelledTrigger = "ReloadCancelled";

        private GameObject viewModelInstance;
        private Animator viewModelAnimator;
        private CSMGoldSrcViewModelAnimator viewModelSequenceDriver;
        private bool hasStarted;
        private readonly Dictionary<string, AudioClip> goldSrcAudioCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> missingGoldSrcAudioWarnings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public event Action<int, string> GoldSrcAnimationEvent;

        public bool PlayViewModelSequence(string sequenceName) =>
            viewModelSequenceDriver != null && viewModelSequenceDriver.PlaySequence(sequenceName);

        public void SetViewModelModeSuffix(string suffix) =>
            viewModelSequenceDriver?.SetModeSuffix(suffix);

        public Transform GetViewModelAttachment(int index) =>
            viewModelSequenceDriver != null ? viewModelSequenceDriver.GetAttachment(index) : null;

        private void Awake()
        {
            if (weaponController == null)
                weaponController = GetComponent<CSMWeaponController>();
            if (playerCamera == null && weaponController != null)
                playerCamera = GetComponentInChildren<Camera>();
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (weaponController == null)
                weaponController = GetComponent<CSMWeaponController>();
            if (weaponController == null)
                return;

            weaponController.WeaponChanged += OnWeaponChanged;
            weaponController.WeaponFired += OnWeaponFired;
            weaponController.ReloadStarted += OnReloadStarted;
            weaponController.ReloadFinished += OnReloadFinished;
            weaponController.ReloadCancelled += OnReloadCancelled;
            if (hasStarted)
                SetWeapon(weaponController.ActiveWeaponDefinition);
        }

        private void Start()
        {
            hasStarted = true;
            if (weaponController != null)
                SetWeapon(weaponController.ActiveWeaponDefinition);
        }

        private void OnDisable()
        {
            if (weaponController != null)
            {
                weaponController.WeaponChanged -= OnWeaponChanged;
                weaponController.WeaponFired -= OnWeaponFired;
                weaponController.ReloadStarted -= OnReloadStarted;
                weaponController.ReloadFinished -= OnReloadFinished;
                weaponController.ReloadCancelled -= OnReloadCancelled;
            }

            DestroyViewModel();
        }

        private void OnWeaponChanged(CSMWeaponDefinition definition)
        {
            SetWeapon(definition);
        }

        private void SetWeapon(CSMWeaponDefinition definition)
        {
            DestroyViewModel();

            if (definition == null || definition.ViewModelPrefab == null || playerCamera == null)
                return;

            viewModelInstance = Instantiate(definition.ViewModelPrefab, playerCamera.transform, false);
            Transform modelTransform = viewModelInstance.transform;
            modelTransform.localPosition = definition.ViewModelLocalPosition;
            modelTransform.localRotation = Quaternion.Euler(definition.ViewModelLocalEulerAngles);
            modelTransform.localScale = definition.ViewModelLocalScale;

            viewModelAnimator = viewModelInstance.GetComponentInChildren<Animator>();
            viewModelSequenceDriver = viewModelInstance.GetComponentInChildren<CSMGoldSrcViewModelAnimator>();
            if (viewModelSequenceDriver != null)
            {
                viewModelSequenceDriver.GoldSrcAnimationEvent += OnGoldSrcAnimationEvent;
                viewModelSequenceDriver.SetModeSuffix(definition.ViewModelModeSuffix);
                if (!viewModelSequenceDriver.PlayDraw()) Trigger(drawTrigger);
            }
            else Trigger(drawTrigger);
            if (!HasGoldSrcAudioForSequence("draw", "deploy"))
                PlayAudio(definition.DrawAudio);
        }

        private void OnWeaponFired(CSMWeaponDefinition definition)
        {
            if (definition == null)
                return;

            if (viewModelSequenceDriver == null || !viewModelSequenceDriver.PlayFire())
                Trigger(fireTrigger);
            if (!HasGoldSrcAudioForSequence("shoot", "fire"))
            {
                AudioClip fireClip = definition.FireAudio;
                if (definition.FireAudioAlternate != null && UnityEngine.Random.value >= 0.5f)
                    fireClip = definition.FireAudioAlternate;
                PlayAudio(fireClip);
            }
        }

        private void OnReloadStarted(CSMWeaponDefinition definition)
        {
            if (definition == null)
                return;

            if (viewModelSequenceDriver == null || !viewModelSequenceDriver.PlayReload())
                Trigger(reloadTrigger);
            if (!HasGoldSrcAudioForSequence("reload", "start_reload"))
                PlayAudio(definition.ReloadAudio);
        }

        private void OnReloadFinished(CSMWeaponDefinition definition)
        {
            if (definition != null && definition == weaponController.ActiveWeaponDefinition)
            {
                if (viewModelSequenceDriver != null) viewModelSequenceDriver.PlayReloadFinished();
                else Trigger(reloadFinishedTrigger);
            }
        }

        private void OnReloadCancelled(CSMWeaponDefinition definition)
        {
            if (definition != null)
            {
                if (viewModelSequenceDriver != null) viewModelSequenceDriver.PlayReloadCancelled();
                else Trigger(reloadCancelledTrigger);
            }
        }

        private void OnGoldSrcAnimationEvent(int eventId, string options)
        {
            AudioClip sourceAudio = LoadGoldSrcAudio(options);
            if (sourceAudio != null)
                PlayAudio(sourceAudio);
            GoldSrcAnimationEvent?.Invoke(eventId, options);
        }

        private bool HasGoldSrcAudioForSequence(params string[] prefixes)
        {
            CSMGoldSrcWeaponViewModelData data = viewModelSequenceDriver != null
                ? viewModelSequenceDriver.ModelData : null;
            if (data == null || data.Sequences == null)
                return false;

            foreach (CSMGoldSrcWeaponViewModelData.Sequence sequence in data.Sequences)
            {
                if (sequence == null || string.IsNullOrEmpty(sequence.name))
                    continue;
                bool matches = false;
                foreach (string prefix in prefixes)
                    if (sequence.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        matches = true;
                        break;
                    }
                if (!matches || sequence.events == null)
                    continue;
                foreach (CSMGoldSrcWeaponViewModelData.Event animationEvent in sequence.events)
                    if (animationEvent != null && LoadGoldSrcAudio(animationEvent.options) != null)
                        return true;
            }
            return false;
        }

        private AudioClip LoadGoldSrcAudio(string options)
        {
            if (string.IsNullOrWhiteSpace(options) ||
                !options.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                return null;

            string resourcePath = "Sounds/" + options.Substring(0, options.Length - 4).TrimStart('/');
            if (goldSrcAudioCache.TryGetValue(resourcePath, out AudioClip cached))
                return cached;

            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            goldSrcAudioCache[resourcePath] = clip;
            if (clip == null && missingGoldSrcAudioWarnings.Add(resourcePath))
                Debug.LogWarning("GoldSrc animation references an unavailable archive sound: " + options);
            return clip;
        }

        private void Trigger(string triggerName)
        {
            if (viewModelAnimator == null || string.IsNullOrEmpty(triggerName)) return;
            foreach (AnimatorControllerParameter parameter in viewModelAnimator.parameters)
            {
                if (parameter.type != AnimatorControllerParameterType.Trigger ||
                    !string.Equals(parameter.name, triggerName, StringComparison.Ordinal)) continue;
                viewModelAnimator.SetTrigger(triggerName);
                return;
            }
        }

        private void PlayAudio(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }

        private void DestroyViewModel()
        {
            if (viewModelInstance != null)
                Destroy(viewModelInstance);

            if (viewModelSequenceDriver != null)
                viewModelSequenceDriver.GoldSrcAnimationEvent -= OnGoldSrcAnimationEvent;
            viewModelInstance = null;
            viewModelAnimator = null;
            viewModelSequenceDriver = null;
        }
    }
}
