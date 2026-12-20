using UnityEngine;

namespace CounterStrikeMemories.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CSMPlayerController : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [Header("Movement — provisional values; tune against CS 1.6")]
        [SerializeField, Min(0f)] private float walkSpeed = 2.5f;
        [SerializeField, Min(0f)] private float runSpeed = 3.2f;
        [SerializeField, Min(0f)] private float groundAcceleration = 10f;
        [SerializeField, Min(0f)] private float airAcceleration = 1f;
        [SerializeField, Min(0f)] private float groundFriction = 6f;
        [SerializeField, Min(0f)] private float stopSpeed = 2.5f;
        [SerializeField, Min(0f)] private float jumpHeight = 0.45f;
        [SerializeField] private float gravity = -20f;
        [Header("Crouch")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchingHeight = 1.15f;
        [SerializeField] private float heightChangeSpeed = 8f;
        [Header("Mouse")]
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField] private float minimumPitch = -89f;
        [SerializeField] private float maximumPitch = 89f;

        private CharacterController character;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private float pitch;
        private float standingCameraY;
        private bool cursorLocked;

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            standingCameraY = standingHeight * 0.9f;
            character.height = standingHeight;
            character.center = Vector3.up * (standingHeight * 0.5f);
            character.stepOffset = 0.3f;
            character.slopeLimit = 45f;
            LockCursor(true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) LockCursor(false);
            if (Input.GetMouseButtonDown(0)) LockCursor(true);
            if (cursorLocked) HandleLook();
            HandleMovement();
            HandleCrouch();
        }

        private void LockCursor(bool value)
        {
            cursorLocked = value;
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }

        private void HandleLook()
        {
            if (playerCamera == null) return;
            float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
            transform.Rotate(Vector3.up, mouseX, Space.Self);
            pitch = Mathf.Clamp(pitch - mouseY, minimumPitch, maximumPitch);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            bool grounded = character.isGrounded;
            Vector2 input = Vector2.ClampMagnitude(
                new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
            Vector3 wishDirection = transform.right * input.x + transform.forward * input.y;
            wishDirection.y = 0f;
            if (wishDirection.sqrMagnitude > 1f) wishDirection.Normalize();
            float wishSpeed = (Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed) * input.magnitude;

            if (grounded)
            {
                ApplyFriction();
                Accelerate(wishDirection, wishSpeed, groundAcceleration);
                if (verticalVelocity < 0f) verticalVelocity = -2f;
                if (Input.GetKeyDown(KeyCode.Space) && !Input.GetKey(KeyCode.LeftControl))
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            else
            {
                Accelerate(wishDirection, wishSpeed, airAcceleration);
                verticalVelocity += gravity * Time.deltaTime;
            }
            character.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        private void ApplyFriction()
        {
            float speed = planarVelocity.magnitude;
            if (speed < 0.001f) { planarVelocity = Vector3.zero; return; }
            float control = Mathf.Max(speed, stopSpeed);
            float newSpeed = Mathf.Max(speed - control * groundFriction * Time.deltaTime, 0f);
            planarVelocity *= newSpeed / speed;
        }

        private void Accelerate(Vector3 direction, float wishSpeed, float acceleration)
        {
            if (wishSpeed <= 0f || direction.sqrMagnitude < 0.0001f) return;
            float addSpeed = wishSpeed - Vector3.Dot(planarVelocity, direction);
            if (addSpeed <= 0f) return;
            float amount = Mathf.Min(acceleration * Time.deltaTime * wishSpeed, addSpeed);
            planarVelocity += direction * amount;
        }

        private void HandleCrouch()
        {
            bool crouching = Input.GetKey(KeyCode.LeftControl);
            float targetHeight = crouching ? crouchingHeight : standingHeight;
            character.height = Mathf.MoveTowards(character.height, targetHeight, heightChangeSpeed * Time.deltaTime);
            character.center = Vector3.up * (character.height * 0.5f);
            if (playerCamera == null) return;
            float targetY = crouching ? standingCameraY * (crouchingHeight / standingHeight) : standingCameraY;
            Vector3 local = playerCamera.transform.localPosition;
            local.y = Mathf.MoveTowards(local.y, targetY, heightChangeSpeed * Time.deltaTime);
            playerCamera.transform.localPosition = local;
        }
    }
}