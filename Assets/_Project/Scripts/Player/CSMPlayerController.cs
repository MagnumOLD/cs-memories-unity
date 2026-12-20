using UnityEngine;

namespace CounterStrikeMemories.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CSMPlayerController : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;

        [Header("GoldSrc movement values (GoldSrc units)")]
        [SerializeField, Min(0f)] private float maximumSpeed = GoldSrcMovementConstants.PlayerMaxSpeed;
        [SerializeField, Min(0f)] private float groundAcceleration = GoldSrcMovementConstants.GroundAcceleration;
        [SerializeField, Min(0f)] private float groundFriction = GoldSrcMovementConstants.GroundFriction;
        [SerializeField, Min(0f)] private float stopSpeed = GoldSrcMovementConstants.StopSpeed;
        [SerializeField, Min(0f)] private float airWishSpeedCap = GoldSrcMovementConstants.AirWishSpeedCap;
        [SerializeField, Min(0f)] private float gravity = GoldSrcMovementConstants.Gravity;
        [SerializeField, Min(0f)] private float jumpVelocity = GoldSrcMovementConstants.JumpVelocity;
        [SerializeField, Range(0f, 1f)] private float walkSpeedScale = GoldSrcMovementConstants.WalkSpeedScale;
        [SerializeField, Range(0f, 1f)] private float crouchMoveScale = GoldSrcMovementConstants.CrouchMoveScale;

        [Header("Player dimensions (GoldSrc units)")]
        [SerializeField, Min(1f)] private float standingHullHeight = GoldSrcMovementConstants.StandingHullHeight;
        [SerializeField, Min(1f)] private float crouchingHullHeight = GoldSrcMovementConstants.CrouchingHullHeight;
        [SerializeField, Min(0.1f)] private float playerHalfWidth = GoldSrcMovementConstants.PlayerHalfWidth;
        [SerializeField, Min(0f)] private float stepHeight = GoldSrcMovementConstants.StepHeight;
        [SerializeField, Min(0.05f)] private float duckTransitionSeconds = GoldSrcMovementConstants.DuckTransitionSeconds;
        [SerializeField] private LayerMask collisionMask = Physics.DefaultRaycastLayers;

        [Header("Mouse")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 2f;
        [SerializeField] private float minimumPitch = -89f;
        [SerializeField] private float maximumPitch = 89f;

        private CharacterController character;
        private Vector3 planarVelocity; // GoldSrc units per second.
        private float verticalVelocity; // GoldSrc units per second.
        private float pitch;
        private bool cursorLocked;
        private bool jumpLockedUntilRelease;
        private bool crouching;
        private CollisionFlags lastCollisionFlags;

        private float StandingHeightMeters => GoldSrcMovementConstants.ToMeters(standingHullHeight);
        private float CrouchingHeightMeters => GoldSrcMovementConstants.ToMeters(crouchingHullHeight);
        private float PlayerRadiusMeters => GoldSrcMovementConstants.ToMeters(playerHalfWidth);

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            if (playerCamera == null)
                playerCamera = GetComponentInChildren<Camera>();

            character.height = StandingHeightMeters;
            character.radius = PlayerRadiusMeters;
            character.center = Vector3.up * (StandingHeightMeters * 0.5f);
            character.stepOffset = GoldSrcMovementConstants.ToMeters(stepHeight);
            character.slopeLimit = 45f;
            character.skinWidth = 0.02f;
            character.minMoveDistance = 0f;

            if (playerCamera != null)
            {
                Vector3 cameraPosition = playerCamera.transform.localPosition;
                cameraPosition.y = GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset);
                playerCamera.transform.localPosition = cameraPosition;
                pitch = NormalizePitch(playerCamera.transform.localEulerAngles.x);
            }

            LockCursor(true);
        }

        private void OnDisable()
        {
            LockCursor(false);
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.1f);

            if (Input.GetKeyDown(KeyCode.Escape))
                LockCursor(false);
            if (Input.GetMouseButtonDown(0))
                LockCursor(true);

            if (cursorLocked)
                HandleLook();

            bool jumpHeld = Input.GetKey(KeyCode.Space);
            if (!jumpHeld)
                jumpLockedUntilRelease = false;

            UpdateCrouch(deltaTime);
            SimulateMovement(deltaTime, jumpHeld);
        }

        private void LockCursor(bool value)
        {
            cursorLocked = value;
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }

        private void HandleLook()
        {
            if (playerCamera == null)
                return;

            float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;

            transform.Rotate(Vector3.up, mouseX, Space.Self);
            pitch = Mathf.Clamp(pitch - mouseY, minimumPitch, maximumPitch);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void UpdateCrouch(float deltaTime)
        {
            bool wantsCrouch = Input.GetKey(KeyCode.LeftControl);
            float targetHeight = wantsCrouch ? CrouchingHeightMeters : StandingHeightMeters;

            if (!wantsCrouch && character.height < StandingHeightMeters - 0.001f && !HasStandingClearance())
                targetHeight = CrouchingHeightMeters;

            float transitionSpeed = (StandingHeightMeters - CrouchingHeightMeters) /
                                    Mathf.Max(duckTransitionSeconds, 0.05f);
            character.height = Mathf.MoveTowards(character.height, targetHeight, transitionSpeed * deltaTime);
            character.center = Vector3.up * (character.height * 0.5f);
            crouching = character.height < StandingHeightMeters - 0.001f || wantsCrouch;

            if (playerCamera == null)
                return;

            float crouchT = Mathf.InverseLerp(CrouchingHeightMeters, StandingHeightMeters, character.height);
            float eyeHeight = Mathf.Lerp(
                GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.CrouchingViewOffset),
                GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset),
                crouchT);

            Vector3 localPosition = playerCamera.transform.localPosition;
            localPosition.y = eyeHeight;
            playerCamera.transform.localPosition = localPosition;
        }

        private bool HasStandingClearance()
        {
            float queryRadius = Mathf.Max(0.01f, character.radius - character.skinWidth);
            Vector3 feet = transform.position;
            Vector3 bottom = feet + Vector3.up * (character.radius + character.skinWidth + 0.01f);
            Vector3 top = feet + Vector3.up * (StandingHeightMeters - queryRadius);

            Collider[] overlaps = Physics.OverlapCapsule(
                bottom,
                top,
                queryRadius,
                collisionMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider other = overlaps[i];
                if (other == null || other == character || other.transform.IsChildOf(transform))
                    continue;
                if (!other.isTrigger)
                    return false;
            }

            return true;
        }

        private void SimulateMovement(float deltaTime, bool jumpHeld)
        {
            if (deltaTime <= 0f)
                return;

            bool grounded = character.isGrounded || (lastCollisionFlags & CollisionFlags.Below) != 0;
            if (jumpHeld && grounded && !jumpLockedUntilRelease)
            {
                verticalVelocity = jumpVelocity;
                jumpLockedUntilRelease = true;
                grounded = false;
            }

            Vector2 input = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);

            if (crouching)
                input *= crouchMoveScale;
            if (Input.GetKey(KeyCode.LeftShift))
                input *= walkSpeedScale;

            Vector3 wishDirection = transform.right * input.x + transform.forward * input.y;
            wishDirection = Vector3.ProjectOnPlane(wishDirection, Vector3.up);
            if (wishDirection.sqrMagnitude > 1f)
                wishDirection.Normalize();

            float wishSpeed = maximumSpeed * input.magnitude;

            if (grounded)
            {
                if (verticalVelocity < 0f)
                    verticalVelocity = 0f;

                ApplyGroundFriction(deltaTime);
                AccelerateGround(wishDirection, wishSpeed, deltaTime);
            }
            else
            {
                AccelerateAir(wishDirection, wishSpeed, deltaTime);
                verticalVelocity -= gravity * deltaTime;
            }

            Vector3 velocityMeters = (planarVelocity + Vector3.up * verticalVelocity) *
                                     GoldSrcMovementConstants.MetersPerUnit;
            lastCollisionFlags = character.Move(velocityMeters * deltaTime);

            if ((lastCollisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;
            if ((lastCollisionFlags & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
                verticalVelocity = 0f;
        }

        private void ApplyGroundFriction(float deltaTime)
        {
            float speed = planarVelocity.magnitude;
            if (speed < 1f)
            {
                planarVelocity = Vector3.zero;
                return;
            }

            float control = Mathf.Max(speed, stopSpeed);
            float drop = control * groundFriction * deltaTime;
            float newSpeed = Mathf.Max(speed - drop, 0f);
            planarVelocity *= newSpeed / speed;
        }

        private void AccelerateGround(Vector3 wishDirection, float wishSpeed, float deltaTime)
        {
            if (wishSpeed <= 0f || wishDirection.sqrMagnitude < 0.0001f)
                return;

            float currentSpeed = Vector3.Dot(planarVelocity, wishDirection);
            float addSpeed = wishSpeed - currentSpeed;
            if (addSpeed <= 0f)
                return;

            float accelerationSpeed = groundAcceleration * deltaTime * wishSpeed;
            accelerationSpeed = Mathf.Min(accelerationSpeed, addSpeed);
            planarVelocity += wishDirection * accelerationSpeed;
        }

        private void AccelerateAir(Vector3 wishDirection, float wishSpeed, float deltaTime)
        {
            if (wishSpeed <= 0f || wishDirection.sqrMagnitude < 0.0001f)
                return;

            float cappedWishSpeed = Mathf.Min(wishSpeed, airWishSpeedCap);
            float currentSpeed = Vector3.Dot(planarVelocity, wishDirection);
            float addSpeed = cappedWishSpeed - currentSpeed;
            if (addSpeed <= 0f)
                return;

            // GoldSrc caps the directional wish speed at 30 units, but calculates
            // acceleration from the original wish speed. Preserve that distinction.
            float accelerationSpeed = groundAcceleration * wishSpeed * deltaTime;
            accelerationSpeed = Mathf.Min(accelerationSpeed, addSpeed);
            planarVelocity += wishDirection * accelerationSpeed;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y > 0.7f)
                return;

            Vector3 wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
            if (wallNormal.sqrMagnitude < 0.0001f)
                return;

            wallNormal.Normalize();
            float intoWall = Vector3.Dot(planarVelocity, wallNormal);
            if (intoWall < 0f)
                planarVelocity -= wallNormal * intoWall;
        }

        private static float NormalizePitch(float value)
        {
            return value > 180f ? value - 360f : value;
        }
    }
}