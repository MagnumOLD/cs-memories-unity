using UnityEngine;

namespace CounterStrikeMemories.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CSMPlayerController : MonoBehaviour
    {
        private const float GroundContactSpeedMetersPerSecond = 2f;
        private const float EdgeFrictionMultiplier = 2f;
        private const float MaxMovementStepSeconds = 0.01f;

        [SerializeField] private Camera playerCamera;

        [Header("GoldSrc movement values (GoldSrc units)")]
        [SerializeField, Min(0f)] private float maximumSpeed = GoldSrcMovementConstants.PlayerMaxSpeed;
        [SerializeField, Min(0f)] private float groundAcceleration = GoldSrcMovementConstants.GroundAcceleration;
        [SerializeField, Min(0f)] private float airAcceleration = GoldSrcMovementConstants.AirAcceleration;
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
        [SerializeField, Min(0f)] private float mouseSensitivity = GoldSrcMovementConstants.DefaultMouseSensitivity;
        [SerializeField, Min(0f)] private float mouseYaw = GoldSrcMovementConstants.MouseYaw;
        [SerializeField, Min(0f)] private float mousePitch = GoldSrcMovementConstants.MousePitch;
        [SerializeField] private float minimumPitch = -89f;
        [SerializeField] private float maximumPitch = 89f;

        private CharacterController character;
        private Vector3 planarVelocity; // GoldSrc units per second.
        private float verticalVelocity; // GoldSrc units per second.
        private float staminaTimerMilliseconds;
        private float pitch;
        private bool movementLocked;
        private float recoilPitchOffset;
        private float recoilYawOffset;
        private float defaultMaximumSpeed;
        [SerializeField, Min(0f)] private float recoilRecoverySpeed = 20f;
        private bool cursorLocked;
        private bool jumpWasHeld;
        private bool crouching;
        private bool duckTransitionActive;
        private float duckTransitionElapsed;
        private CollisionFlags lastCollisionFlags;
        private CSMLadderVolume activeLadder;

        private float StandingHeightMeters => GoldSrcMovementConstants.ToMeters(standingHullHeight);
        private float CrouchingHeightMeters => GoldSrcMovementConstants.ToMeters(crouchingHullHeight);
        private float PlayerRadiusMeters => GoldSrcMovementConstants.ToMeters(playerHalfWidth);

        public Vector3 CollisionCenter => character != null
            ? transform.TransformPoint(character.center)
            : transform.position;

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            defaultMaximumSpeed = maximumSpeed;
            if (playerCamera == null)
                playerCamera = GetComponentInChildren<Camera>();

            character.height = StandingHeightMeters;
            character.radius = PlayerRadiusMeters;
            character.center = Vector3.up * (StandingHeightMeters * 0.5f);
            character.stepOffset = GoldSrcMovementConstants.ToMeters(stepHeight);
            character.slopeLimit = Mathf.Acos(GoldSrcMovementConstants.MinimumWalkableGroundNormal) * Mathf.Rad2Deg;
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
            float deltaTime = Time.deltaTime;
            recoilPitchOffset = Mathf.MoveTowards(recoilPitchOffset, 0f, recoilRecoverySpeed * deltaTime);
            float previousYawOffset = recoilYawOffset;
            recoilYawOffset = Mathf.MoveTowards(recoilYawOffset, 0f, recoilRecoverySpeed * deltaTime);
            transform.Rotate(Vector3.up, recoilYawOffset - previousYawOffset, Space.Self);

            if (Input.GetKeyDown(KeyCode.Escape))
                LockCursor(false);
            if (Input.GetMouseButtonDown(0))
                LockCursor(true);

            if (cursorLocked)
                HandleLook();

            bool jumpHeld = Input.GetKey(KeyCode.Space);
            bool jumpPressed = jumpHeld && !jumpWasHeld;
            jumpWasHeld = jumpHeld;

            if (!movementLocked){UpdateCrouch(deltaTime);SimulateMovement(deltaTime,jumpPressed,jumpHeld);}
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

            // GoldSrc input scale: sensitivity multiplied by m_yaw / m_pitch.
            // Mouse-axis sensitivity is set to 1 in InputManager to avoid a second scale.
            float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity * mouseYaw;
            float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity * mousePitch;

            transform.Rotate(Vector3.up, mouseX, Space.Self);
            pitch = Mathf.Clamp(pitch - mouseY, minimumPitch, maximumPitch);
            playerCamera.transform.localRotation = Quaternion.Euler(Mathf.Clamp(pitch - recoilPitchOffset, minimumPitch, maximumPitch), 0f, 0f);
        }

        public void SetMovementLocked(bool value){movementLocked=value;if(value){planarVelocity=Vector3.zero;verticalVelocity=0f;}}

        public void ApplyWeaponRecoil(float pitchImpulse, float yawImpulse, float maximumPitch, float maximumYaw, int yawDirection)
        {
            float pitchTarget = recoilPitchOffset + Mathf.Max(0f, pitchImpulse);
            recoilPitchOffset = maximumPitch > 0f ? Mathf.Min(pitchTarget, maximumPitch) : pitchTarget;
            float previousYawOffset = recoilYawOffset;
            float yawTarget = previousYawOffset + Mathf.Abs(yawImpulse) * Mathf.Clamp(yawDirection, -1, 1);
            recoilYawOffset = maximumYaw > 0f ? Mathf.Clamp(yawTarget, -maximumYaw, maximumYaw) : yawTarget;
            transform.Rotate(Vector3.up, recoilYawOffset - previousYawOffset, Space.Self);
        }

        public void SetWeaponMaximumSpeed(float speed)
        {
            maximumSpeed = speed > 0f ? speed : defaultMaximumSpeed;
        }

        private void OnTriggerEnter(Collider other)
        {
            UpdateActiveLadder(other);
        }

        private void OnTriggerStay(Collider other)
        {
            UpdateActiveLadder(other);
        }

        private void UpdateActiveLadder(Collider other)
        {
            CSMLadderVolume ladder = other.GetComponent<CSMLadderVolume>();
            if (ladder != null)
                activeLadder = ladder;
        }

        private void OnTriggerExit(Collider other)
        {
            CSMLadderVolume ladder = other.GetComponent<CSMLadderVolume>();
            if (ladder != null && activeLadder == ladder)
                activeLadder = null;
        }

        private void UpdateCrouch(float deltaTime)
        {
            bool wantsCrouch = Input.GetKey(KeyCode.LeftControl);
            bool grounded = character.isGrounded || (lastCollisionFlags & CollisionFlags.Below) != 0;

            if (wantsCrouch)
            {
                if (!crouching && !duckTransitionActive)
                {
                    duckTransitionActive = true;
                    duckTransitionElapsed = 0f;
                }

                if (duckTransitionActive)
                {
                    if (!grounded)
                    {
                        // In the air GoldSrc changes hulls without moving the player origin.
                        FinishCrouch(true);
                    }
                    else
                    {
                        duckTransitionElapsed += deltaTime;
                        if (duckTransitionElapsed >= duckTransitionSeconds)
                            FinishCrouch(false);
                    }
                }
            }
            else if (duckTransitionActive)
            {
                // GoldSrc cancels an unfinished duck transition immediately on release.
                SetStandingHull(!grounded);
            }
            else if (crouching && HasStandingClearance(!grounded))
            {
                // PM_UnDuck restores the standing hull as soon as the space is clear.
                SetStandingHull(!grounded);
            }

            crouching = wantsCrouch || duckTransitionActive ||
                        character.height < StandingHeightMeters - 0.001f;

            if (playerCamera == null)
                return;

            float crouchT = duckTransitionActive
                ? Mathf.Clamp01(duckTransitionElapsed / Mathf.Max(duckTransitionSeconds, 0.001f))
                : (crouching ? 1f : 0f);
            float eyeHeight = Mathf.SmoothStep(
                GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset),
                GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.CrouchingViewOffset),
                crouchT);

            Vector3 localPosition = playerCamera.transform.localPosition;
            localPosition.y = eyeHeight;
            playerCamera.transform.localPosition = localPosition;
        }

        private void FinishCrouch(bool preserveCenter)
        {
            float oldHeight = character.height;
            if (preserveCenter)
                transform.position += Vector3.up * ((oldHeight - CrouchingHeightMeters) * 0.5f);

            character.height = CrouchingHeightMeters;
            character.center = Vector3.up * (CrouchingHeightMeters * 0.5f);
            duckTransitionActive = false;
            duckTransitionElapsed = duckTransitionSeconds;
            crouching = true;
        }

        private void SetStandingHull(bool preserveCenter)
        {
            float oldHeight = character.height;
            if (preserveCenter)
                transform.position += Vector3.up * ((oldHeight - StandingHeightMeters) * 0.5f);

            character.height = StandingHeightMeters;
            character.center = Vector3.up * (StandingHeightMeters * 0.5f);
            duckTransitionActive = false;
            duckTransitionElapsed = 0f;
            crouching = false;
        }

        private bool HasStandingClearance(bool preserveCenter)
        {
            float queryRadius = Mathf.Max(0.01f, character.radius - character.skinWidth);
            Vector3 feet = transform.position;
            if (preserveCenter)
                feet += Vector3.up * ((character.height - StandingHeightMeters) * 0.5f);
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

        private void SimulateMovement(float deltaTime, bool jumpPressed, bool jumpHeld)
        {
            if (deltaTime <= 0f)
                return;

            // Keep movement integration near GoldSrc's common 100 Hz command cadence.
            // Substeps reduce frame-rate-dependent acceleration and gravity error.
            int stepCount = Mathf.CeilToInt(deltaTime / MaxMovementStepSeconds);
            float stepDeltaTime = deltaTime / stepCount;
            for (int step = 0; step < stepCount; step++)
                SimulateMovementStep(stepDeltaTime, jumpPressed && step == 0, jumpHeld);
        }

        private void SimulateMovementStep(float deltaTime, bool jumpPressed, bool jumpHeld)
        {
            // CS 1.6 stores jump stamina in fuser2 and reduces it by command time in milliseconds.
            // Unity frame substeps approximate that command-time countdown.
            staminaTimerMilliseconds = Mathf.Max(0f, staminaTimerMilliseconds - deltaTime * 1000f);

            bool grounded = character.isGrounded || (lastCollisionFlags & CollisionFlags.Below) != 0;
            Vector2 input = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));

            // GoldSrc resolves ladder movement before normal walking/jumping physics.
            // IN_JUMP is checked as a held button by PM_LadderMove, unlike PM_Jump's edge.
            if (activeLadder != null)
            {
                SimulateLadderMovement(input, deltaTime, jumpHeld, grounded);
                return;
            }

            if (jumpPressed && grounded)
            {
                // GoldSrc's bunny-hop limiter runs before the new jump impulse is assigned.
                // Its half-frame gravity correction leaves a small downward component
                // in the velocity vector checked by PM_PreventMegaBunnyJumping.
                verticalVelocity = -gravity * deltaTime * 0.5f;
                ApplyBunnyHopSpeedPenalty();

                // PM_Jump scales the new vertical impulse; PM_WalkMove's horizontal penalty is handled separately.
                verticalVelocity = jumpVelocity * GetStaminaVelocityScale();
                staminaTimerMilliseconds = GoldSrcMovementConstants.JumpStaminaTimerMilliseconds;
                grounded = false;
            }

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
                // A small downward bias is only a Unity CharacterController grounding aid.
                verticalVelocity = -GroundContactSpeedMetersPerSecond * GoldSrcMovementConstants.UnitsPerMeter;
                float frictionMultiplier = HasGroundAhead() ? 1f : EdgeFrictionMultiplier;
                ApplyGroundFriction(deltaTime, frictionMultiplier);
                ApplyGroundStaminaPenalty();
                AccelerateGround(wishDirection, wishSpeed, deltaTime);
            }
            else
            {
                // GoldSrc applies the first half-frame gravity correction before displacement,
                // including the first movement command immediately after a jump.
                verticalVelocity -= gravity * deltaTime * 0.5f;
                AccelerateAir(wishDirection, wishSpeed, deltaTime);
            }

            Vector3 velocityMeters = (planarVelocity + Vector3.up * verticalVelocity) *
                                     GoldSrcMovementConstants.MetersPerUnit;
            lastCollisionFlags = character.Move(velocityMeters * deltaTime);

            // Use the CharacterController's resolved displacement for the next frame.
            // This preserves horizontal motion when stepping up and clips it when blocked.
            Vector3 resolvedVelocity = character.velocity * GoldSrcMovementConstants.UnitsPerMeter;
            planarVelocity = new Vector3(resolvedVelocity.x, 0f, resolvedVelocity.z);

            if ((lastCollisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;
            else if ((lastCollisionFlags & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
                verticalVelocity = 0f;
            else if (!grounded)
                verticalVelocity -= gravity * deltaTime * 0.5f;
        }

        private void SimulateLadderMovement(Vector2 input, float deltaTime, bool jumpHeld, bool onFloor)
        {
            // The test volume's forward axis represents GoldSrc's outward ladder-plane normal.
            Vector3 normal = activeLadder.transform.forward.normalized;

            if (jumpHeld)
            {
                Vector3 launchVelocity = normal * GoldSrcMovementConstants.LadderJumpOffVelocity;
                lastCollisionFlags = character.Move(
                    launchVelocity * GoldSrcMovementConstants.MetersPerUnit * deltaTime);
                Vector3 resolvedLaunchVelocity = character.velocity * GoldSrcMovementConstants.UnitsPerMeter;
                planarVelocity = new Vector3(resolvedLaunchVelocity.x, 0f, resolvedLaunchVelocity.z);
                verticalVelocity = resolvedLaunchVelocity.y;
                activeLadder = null;
                return;
            }

            float climbSpeed = Mathf.Min(GoldSrcMovementConstants.LadderMaxClimbSpeed, maximumSpeed);
            if (crouching)
                climbSpeed *= crouchMoveScale;

            Vector3 viewForward = playerCamera != null ? playerCamera.transform.forward : transform.forward;
            Vector3 requestedVelocity = viewForward * (input.y * climbSpeed) +
                                        transform.right * (input.x * climbSpeed);
            Vector3 perpendicular = Vector3.Cross(Vector3.up, normal).normalized;
            float intoLadder = Vector3.Dot(requestedVelocity, normal);
            Vector3 lateralVelocity = requestedVelocity - normal * intoLadder;
            Vector3 climbAxis = Vector3.Cross(normal, perpendicular).normalized;
            Vector3 ladderVelocity = lateralVelocity - intoLadder * climbAxis;

            if (input.sqrMagnitude < 0.0001f)
                ladderVelocity = Vector3.zero;
            else if (onFloor && intoLadder > 0f)
                ladderVelocity += normal * GoldSrcMovementConstants.LadderMaxClimbSpeed;

            lastCollisionFlags = character.Move(
                ladderVelocity * GoldSrcMovementConstants.MetersPerUnit * deltaTime);
            Vector3 resolvedVelocity = character.velocity * GoldSrcMovementConstants.UnitsPerMeter;
            planarVelocity = new Vector3(resolvedVelocity.x, 0f, resolvedVelocity.z);
            verticalVelocity = resolvedVelocity.y;
        }

        private bool HasGroundAhead()
        {
            if (planarVelocity.sqrMagnitude < 1f)
                return true;

            Vector3 direction = planarVelocity.normalized;
            Vector3 origin = transform.position +
                             direction * GoldSrcMovementConstants.ToMeters(16f) +
                             Vector3.up * 0.02f;

            return Physics.Raycast(
                origin,
                Vector3.down,
                GoldSrcMovementConstants.ToMeters(34f),
                collisionMask,
                QueryTriggerInteraction.Ignore);
        }

        private float GetStaminaVelocityScale()
        {
            if (staminaTimerMilliseconds <= 0f)
                return 1f;

            return Mathf.Clamp01(
                (100f - staminaTimerMilliseconds * 0.001f * GoldSrcMovementConstants.StaminaVelocityPenalty) *
                0.01f);
        }

        private void ApplyBunnyHopSpeedPenalty()
        {
            // GoldSrc tests the complete 3D velocity vector after its first
            // half-frame gravity adjustment, then scales every component.
            Vector3 velocity = planarVelocity + Vector3.up * verticalVelocity;
            float speed = velocity.magnitude;
            float maximumScaledSpeed = maximumSpeed * GoldSrcMovementConstants.BunnyJumpMaxSpeedFactor;
            if (maximumScaledSpeed <= 0f || speed <= maximumScaledSpeed)
                return;

            velocity *= (maximumScaledSpeed / speed) * GoldSrcMovementConstants.BunnyJumpSpeedScale;
            planarVelocity = new Vector3(velocity.x, 0f, velocity.z);
            verticalVelocity = velocity.y;
        }

        private void ApplyGroundStaminaPenalty()
        {
            // ReGameDLL PM_WalkMove scales horizontal velocity while fuser2 is active.
            // PM_AirMove does not apply this ground-only penalty.
            planarVelocity *= GetStaminaVelocityScale();
        }

        private void ApplyGroundFriction(float deltaTime, float frictionMultiplier)
        {
            float speed = planarVelocity.magnitude;
            if (speed < 1f)
            {
                planarVelocity = Vector3.zero;
                return;
            }

            float control = Mathf.Max(speed, stopSpeed);
            float drop = control * groundFriction * frictionMultiplier * deltaTime;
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
            float accelerationSpeed = airAcceleration * wishSpeed * deltaTime;
            accelerationSpeed = Mathf.Min(accelerationSpeed, addSpeed);
            planarVelocity += wishDirection * accelerationSpeed;
        }

        private static float NormalizePitch(float value)
        {
            return value > 180f ? value - 360f : value;
        }
    }
}