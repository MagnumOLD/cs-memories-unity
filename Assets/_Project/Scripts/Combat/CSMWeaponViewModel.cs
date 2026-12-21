using System;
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
            PlayAudio(definition.DrawAudio);
        }

        private void OnWeaponFired(CSMWeaponDefinition definition)
        {
            if (definition == null)
                return;

            if (viewModelSequenceDriver == null || !viewModelSequenceDriver.PlayFire())
                Trigger(fireTrigger);
            PlayAudio(definition.FireAudio);
        }

        private void OnReloadStarted(CSMWeaponDefinition definition)
        {
            if (definition == null)
                return;

            if (viewModelSequenceDriver == null || !viewModelSequenceDriver.PlayReload())
                Trigger(reloadTrigger);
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

        private void OnGoldSrcAnimationEvent(int eventId, string options) =>
            GoldSrcAnimationEvent?.Invoke(eventId, options);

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
