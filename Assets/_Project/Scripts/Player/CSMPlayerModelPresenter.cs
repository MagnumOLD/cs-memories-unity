using UnityEngine;

namespace CounterStrikeMemories.Player
{
    /// <summary>
    /// Attaches a selected classic player model to a gameplay player. Team/model selection remains
    /// owned by the match/player-selection layer; this component handles presentation only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CSMPlayerModelPresenter : MonoBehaviour
    {
        [SerializeField] private Transform modelParent;
        [SerializeField] private GameObject initialModelPrefab;
        [SerializeField] private Camera localViewCamera;
        [SerializeField, Range(0, 31)] private int firstPersonHiddenLayer = 8;
        [SerializeField] private CSMPlayerController movementController;
        [SerializeField] private int rightHandAttachmentIndex;
        [SerializeField] private Vector3 weaponLocalPosition;
        [SerializeField] private Vector3 weaponLocalEulerAngles;

        private GameObject modelObject;
        private CSMGoldSrcPlayerModelInstance modelInstance;
        private CSMGoldSrcPlayerAnimationDriver animationDriver;
        private GameObject thirdPersonWeapon;

        public CSMGoldSrcPlayerModelInstance ModelInstance => modelInstance;
        public CSMGoldSrcPlayerAnimationDriver AnimationDriver => animationDriver;

        private void Awake()
        {
            if (modelParent == null) modelParent = transform;
            if (movementController == null) movementController = GetComponent<CSMPlayerController>();
            if (initialModelPrefab != null) SetModel(initialModelPrefab);
        }

        public bool SetModel(GameObject modelPrefab)
        {
            if (modelPrefab == null) return false;
            if (modelObject != null) Destroy(modelObject);
            ClearThirdPersonWeapon();

            modelObject = Instantiate(modelPrefab, modelParent, false);
            modelObject.transform.localPosition = Vector3.zero;
            modelObject.transform.localRotation = Quaternion.identity;
            modelObject.transform.localScale = Vector3.one;
            if (localViewCamera != null)
            {
                SetLayerRecursively(modelObject, firstPersonHiddenLayer);
                localViewCamera.cullingMask &= ~(1 << firstPersonHiddenLayer);
            }

            modelInstance = modelObject.GetComponent<CSMGoldSrcPlayerModelInstance>();
            animationDriver = modelObject.GetComponent<CSMGoldSrcPlayerAnimationDriver>();
            if (animationDriver == null) animationDriver = modelObject.GetComponentInChildren<CSMGoldSrcPlayerAnimationDriver>();
            if (animationDriver != null && movementController != null)
                animationDriver.BindMovementController(movementController);
            return modelInstance != null && animationDriver != null;
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        public bool SetBodygroup(string groupName, string optionName) =>
            modelInstance != null && modelInstance.SetBodygroup(groupName, optionName);

        public bool PlaySequence(string sequenceName, float blendSeconds = -1f) =>
            animationDriver != null && animationDriver.PlaySequence(sequenceName, blendSeconds);

        public void ResumeLocomotion()
        {
            if (animationDriver != null) animationDriver.ResumeLocomotion();
        }

        public bool MountThirdPersonWeapon(GameObject weaponPrefab, int attachmentIndex = -1)
        {
            if (modelInstance == null || weaponPrefab == null) return false;
            int index = attachmentIndex >= 0 ? attachmentIndex : rightHandAttachmentIndex;
            Transform attachment = modelInstance.GetAttachment(index);
            if (attachment == null) return false;
            ClearThirdPersonWeapon();
            thirdPersonWeapon = Instantiate(weaponPrefab, attachment, false);
            thirdPersonWeapon.transform.localPosition = weaponLocalPosition;
            thirdPersonWeapon.transform.localRotation = Quaternion.Euler(weaponLocalEulerAngles);
            thirdPersonWeapon.transform.localScale = Vector3.one;
            return true;
        }

        public void ClearThirdPersonWeapon()
        {
            if (thirdPersonWeapon != null) Destroy(thirdPersonWeapon);
            thirdPersonWeapon = null;
        }
    }
}