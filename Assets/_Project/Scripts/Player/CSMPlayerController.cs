using UnityEngine;
using UnityEngine.SceneManagement;
using CounterStrikeMemories.Maps;

namespace CounterStrikeMemories.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CSMPlayerController : MonoBehaviour
    {
        private const float GroundContactSpeedMetersPerSecond = 2f;
        private const float EdgeFrictionMultiplier = 2f;
        private const float MaxMovementStepSeconds = 0.01f;
        private const int MaximumSlideBumps = 4;
        private const int MaximumClipPlanes = 5;
        private const float CollisionStopEpsilon = 0.1f;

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
        [Header("GoldSrc camera")]
        [SerializeField, Range(1f, 179f)] private float horizontalFieldOfView = 90f;

        private CharacterController character;
        private CSMGoldSrcBspCollisionWorld goldSrcCollisionWorld;
        private readonly Vector3[] collisionPlanes = new Vector3[MaximumClipPlanes];
        private readonly Collider[] ladderOverlapBuffer = new Collider[32];
        private bool goldSrcGrounded;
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

        // The GoldSrc clipnode path disables CharacterController; expose the
        // authoritative movement state to combat and other gameplay consumers.
        public Vector3 VelocityGoldSrcUnitsPerSecond => goldSrcCollisionWorld != null
            ? planarVelocity + Vector3.up * verticalVelocity
            : character != null
                ? character.velocity * GoldSrcMovementConstants.UnitsPerMeter
                : planarVelocity + Vector3.up * verticalVelocity;

        public bool IsGroundedForGameplay => IsGrounded;
        public bool IsCrouchedForGameplay => crouching;
        public bool UsesGoldSrcCollisionWorld => goldSrcCollisionWorld != null;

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
                ApplyGoldSrcHorizontalFieldOfView();
                Vector3 cameraPosition = playerCamera.transform.localPosition;
                cameraPosition.y = GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset);
                playerCamera.transform.localPosition = cameraPosition;
                pitch = NormalizePitch(playerCamera.transform.localEulerAngles.x);
            }

            LockCursor(true);
            TryBindGoldSrcCollisionWorld();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            LockCursor(true);
            if (character == null)
                return;

            // The GoldSrc clipnode solver owns collision whenever it is bound.
            // Health/respawn toggles CharacterController, so enforce this again
            // when the movement component is re-enabled after a round reset.
            if (goldSrcCollisionWorld != null)
                character.enabled = false;
            else
                TryBindGoldSrcCollisionWorld();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            LockCursor(false);
        }

        private void LateUpdate()
        {
            ApplyGoldSrcHorizontalFieldOfView();
        }

        private void ApplyGoldSrcHorizontalFieldOfView()
        {
            if (playerCamera == null || playerCamera.aspect <= 0f)
                return;

            float halfHorizontalRadians = horizontalFieldOfView * 0.5f * Mathf.Deg2Rad;
            float verticalRadians = 2f * Mathf.Atan(Mathf.Tan(halfHorizontalRadians) / playerCamera.aspect);
            float verticalDegrees = Mathf.Clamp(verticalRadians * Mathf.Rad2Deg, 1f, 179f);
            if (!Mathf.Approximately(playerCamera.fieldOfView, verticalDegrees))
                playerCamera.fieldOfView = verticalDegrees;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryBindGoldSrcCollisionWorld();
        }

        private void Update()
        {
            if (goldSrcCollisionWorld != null)
                RefreshActiveLadder();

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

            if (!movementLocked)
            {
                if (goldSrcCollisionWorld != null)
                    goldSrcGrounded = CategorizeGoldSrcGround();
                UpdateCrouch(deltaTime);
                SimulateMovement(deltaTime, jumpPressed, jumpHeld);
            }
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

        public void ResetForSpawn()
        {
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            staminaTimerMilliseconds = 0f;
            recoilPitchOffset = 0f;
            recoilYawOffset = 0f;
            pitch = 0f;
            jumpWasHeld = false;
            crouching = false;
            duckTransitionActive = false;
            duckTransitionElapsed = 0f;
            activeLadder = null;
            goldSrcGrounded = false;
            lastCollisionFlags = CollisionFlags.None;

            if (character != null)
            {
                character.height = StandingHeightMeters;
                character.center = Vector3.up * (StandingHeightMeters * 0.5f);
            }

            if (playerCamera != null)
            {
                Vector3 cameraPosition = playerCamera.transform.localPosition;
                cameraPosition.y = GoldSrcMovementConstants.ToMeters(GoldSrcMovementConstants.StandingViewOffset);
                playerCamera.transform.localPosition = cameraPosition;
                playerCamera.transform.localRotation = Quaternion.identity;
            }

            LockCursor(true);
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
            bool grounded = IsGrounded;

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

            // The collision hull changes only when GoldSrc finishes the duck transition.
            // While the view offset animates, the player remains on standing hull 0.
            crouching = character.height < StandingHeightMeters - 0.001f;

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

            if (!preserveCenter && goldSrcCollisionWorld != null)
                FixPlayerCrouchStuck();
        }

        private void FixPlayerCrouchStuck()
        {
            Vector3 originalCenter = CollisionCenter;
            if (!goldSrcCollisionWorld.IsPlayerCenterSolid(originalCenter, true, out bool startSolid) || !startSolid)
                return;

            float oneUnit = GoldSrcMovementConstants.ToMeters(1f);
            int maximumMoveUnits = Mathf.RoundToInt(GoldSrcMovementConstants.CrouchingHullHeight * 0.5f);
            for (int i = 0; i < maximumMoveUnits; i++)
            {
                Vector3 candidate = CollisionCenter + Vector3.up * oneUnit;
                if (!goldSrcCollisionWorld.IsPlayerCenterSolid(candidate, true, out bool isSolid))
                    break;

                MovePlayerCenterTo(candidate);
                if (!isSolid)
                    return;
            }

            MovePlayerCenterTo(originalCenter);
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

            if (goldSrcCollisionWorld != null)
            {
                Vector3 candidateFeet = transform.position;
                if (preserveCenter)
                    candidateFeet += Vector3.up * ((character.height - StandingHeightMeters) * 0.5f);
                Vector3 candidateCenter = candidateFeet + Vector3.up * (StandingHeightMeters * 0.5f);
                return goldSrcCollisionWorld.IsPlayerCenterSolid(candidateCenter, false, out bool isSolid) && !isSolid;
            }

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

            bool grounded = IsGrounded;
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
            if (Input.GetKey(KeyCode.LeftControl) || crouching)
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
                verticalVelocity = goldSrcCollisionWorld != null
                    ? 0f
                    : -GroundContactSpeedMetersPerSecond * GoldSrcMovementConstants.UnitsPerMeter;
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

            if (goldSrcCollisionWorld != null)
            {
                Vector3 velocity = planarVelocity + Vector3.up * verticalVelocity;
                MoveWithGoldSrcCollision(ref velocity, deltaTime, grounded);
                planarVelocity = new Vector3(velocity.x, 0f, velocity.z);
                verticalVelocity = velocity.y;

                goldSrcGrounded = CategorizeGoldSrcGround();
                if (goldSrcGrounded && verticalVelocity < 0f)
                    verticalVelocity = 0f;
                else if (!goldSrcGrounded && !grounded)
                    verticalVelocity -= gravity * deltaTime * 0.5f;
            }
            else
            {
                Vector3 velocityMeters = (planarVelocity + Vector3.up * verticalVelocity) *
                                         GoldSrcMovementConstants.MetersPerUnit;
                lastCollisionFlags = character.Move(velocityMeters * deltaTime);

                Vector3 resolvedVelocity = character.velocity * GoldSrcMovementConstants.UnitsPerMeter;
                planarVelocity = new Vector3(resolvedVelocity.x, 0f, resolvedVelocity.z);

                if ((lastCollisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                    verticalVelocity = 0f;
                else if ((lastCollisionFlags & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
                    verticalVelocity = 0f;
                else if (!grounded)
                    verticalVelocity -= gravity * deltaTime * 0.5f;
            }
        }

        private void SimulateLadderMovement(Vector2 input, float deltaTime, bool jumpHeld, bool onFloor)
        {
            // The test volume's forward axis represents GoldSrc's outward ladder-plane normal.
            Vector3 normal = activeLadder.transform.forward.normalized;

            if (jumpHeld)
            {
                Vector3 launchVelocity = normal * GoldSrcMovementConstants.LadderJumpOffVelocity;
                if (goldSrcCollisionWorld != null)
                {
                    MoveWithGoldSrcCollision(ref launchVelocity, deltaTime, false);
                    planarVelocity = new Vector3(launchVelocity.x, 0f, launchVelocity.z);
                    verticalVelocity = launchVelocity.y;
                }
                else
                {
                    lastCollisionFlags = character.Move(
                        launchVelocity * GoldSrcMovementConstants.MetersPerUnit * deltaTime);
                    Vector3 resolvedLaunchVelocity = character.velocity * GoldSrcMovementConstants.UnitsPerMeter;
                    planarVelocity = new Vector3(resolvedLaunchVelocity.x, 0f, resolvedLaunchVelocity.z);
                    verticalVelocity = resolvedLaunchVelocity.y;
                }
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

            if (goldSrcCollisionWorld != null)
            {
                MoveWithGoldSrcCollision(ref ladderVelocity, deltaTime, false);
                planarVelocity = new Vector3(ladderVelocity.x, 0f, ladderVelocity.z);
                verticalVelocity = ladderVelocity.y;
                goldSrcGrounded = CategorizeGoldSrcGround();
            }
            else
            {
                lastCollisionFlags = character.Move(
                    ladderVelocity * GoldSrcMovementConstants.MetersPerUnit * deltaTime);
                Vector3 resolvedVelocity = character.velocity * GoldSrcMovementConstants.UnitsPerMeter;
                planarVelocity = new Vector3(resolvedVelocity.x, 0f, resolvedVelocity.z);
                verticalVelocity = resolvedVelocity.y;
            }
        }

        private bool IsGrounded => goldSrcCollisionWorld != null
            ? goldSrcGrounded
            : character.isGrounded || (lastCollisionFlags & CollisionFlags.Below) != 0;

        private void TryBindGoldSrcCollisionWorld()
        {
            if (goldSrcCollisionWorld != null || character == null)
                return;

            CSMGoldSrcBspCollisionWorld candidate = FindFirstObjectByType<CSMGoldSrcBspCollisionWorld>();
            if (candidate == null || !candidate.Initialize())
                return;

            goldSrcCollisionWorld = candidate;
            character.enabled = false;
            goldSrcGrounded = CategorizeGoldSrcGround();
        }

        private void RefreshActiveLadder()
        {
            Vector3 feet = transform.position;
            float radius = PlayerRadiusMeters;
            Vector3 bottom = feet + Vector3.up * radius;
            Vector3 top = feet + Vector3.up * Mathf.Max(radius, character.height - radius);
            int overlapCount = Physics.OverlapCapsuleNonAlloc(
                bottom, top, radius, ladderOverlapBuffer, collisionMask, QueryTriggerInteraction.Collide);

            activeLadder = null;
            for (int i = 0; i < overlapCount; i++)
            {
                CSMLadderVolume ladder = ladderOverlapBuffer[i].GetComponentInParent<CSMLadderVolume>();
                if (ladder != null)
                {
                    activeLadder = ladder;
                    return;
                }
            }
        }

        private bool CategorizeGoldSrcGround()
        {
            if (goldSrcCollisionWorld == null || verticalVelocity > 180f)
                return false;

            Vector3 center = CollisionCenter;
            Vector3 end = center - Vector3.up * GoldSrcMovementConstants.ToMeters(2f);
            if (!goldSrcCollisionWorld.TryTracePlayerCenter(center, end, crouching, out CSMGoldSrcBspCollisionWorld.TraceResult trace))
                return false;

            if (trace.Fraction >= 1f ||
                trace.PlaneNormal.y < GoldSrcMovementConstants.MinimumWalkableGroundNormal)
                return false;

            if (!trace.StartSolid && !trace.AllSolid)
                MovePlayerCenterTo(trace.EndPosition);
            return true;
        }

        private void MoveWithGoldSrcCollision(ref Vector3 velocity, float deltaTime, bool grounded)
        {
            if (goldSrcCollisionWorld == null || deltaTime <= 0f)
                return;

            Vector3 start = CollisionCenter;
            Vector3 end = start + velocity * (GoldSrcMovementConstants.MetersPerUnit * deltaTime);

            if (grounded && velocity.magnitude < 1f)
            {
                velocity = Vector3.zero;
                return;
            }

            if (grounded)
            {
                if (!goldSrcCollisionWorld.TryTracePlayerCenter(
                    start, end, crouching, out CSMGoldSrcBspCollisionWorld.TraceResult directTrace))
                    return;

                if (!directTrace.AllSolid && directTrace.Fraction >= 1f)
                {
                    MovePlayerCenterTo(end);
                    return;
                }

                Vector3 downPosition = start;
                Vector3 downVelocity = velocity;
                SlideMove(ref downPosition, ref downVelocity, deltaTime);

                Vector3 upPosition = start;
                Vector3 upVelocity = velocity;
                Vector3 upEnd = start + Vector3.up * GoldSrcMovementConstants.ToMeters(stepHeight);
                if (!goldSrcCollisionWorld.TryTracePlayerCenter(
                    start, upEnd, crouching, out CSMGoldSrcBspCollisionWorld.TraceResult upTrace))
                {
                    MovePlayerCenterTo(downPosition);
                    velocity = downVelocity;
                    return;
                }

                if (!upTrace.StartSolid && !upTrace.AllSolid)
                    upPosition = upTrace.EndPosition;

                SlideMove(ref upPosition, ref upVelocity, deltaTime);

                Vector3 downEnd = upPosition - Vector3.up * GoldSrcMovementConstants.ToMeters(stepHeight);
                if (!goldSrcCollisionWorld.TryTracePlayerCenter(
                    upPosition, downEnd, crouching, out CSMGoldSrcBspCollisionWorld.TraceResult downTrace) ||
                    downTrace.PlaneNormal.y < GoldSrcMovementConstants.MinimumWalkableGroundNormal)
                {
                    MovePlayerCenterTo(downPosition);
                    velocity = downVelocity;
                    return;
                }

                if (!downTrace.StartSolid && !downTrace.AllSolid)
                    upPosition = downTrace.EndPosition;

                Vector3 downOffset = downPosition - start;
                Vector3 upOffset = upPosition - start;
                float downDistance = downOffset.x * downOffset.x + downOffset.z * downOffset.z;
                float upDistance = upOffset.x * upOffset.x + upOffset.z * upOffset.z;

                if (downDistance > upDistance)
                {
                    MovePlayerCenterTo(downPosition);
                    velocity = downVelocity;
                }
                else
                {
                    MovePlayerCenterTo(upPosition);
                    velocity.y = downVelocity.y;
                }
                return;
            }

            Vector3 airPosition = start;
            SlideMove(ref airPosition, ref velocity, deltaTime);
            MovePlayerCenterTo(airPosition);
        }

        private void SlideMove(ref Vector3 center, ref Vector3 velocity, float deltaTime)
        {
            Vector3 primalVelocity = velocity;
            Vector3 originalVelocity = velocity;
            float timeLeft = deltaTime;
            float allFraction = 0f;
            int planeCount = 0;

            for (int bump = 0; bump < MaximumSlideBumps; bump++)
            {
                if (velocity.sqrMagnitude < 0.000001f)
                    break;

                Vector3 end = center + velocity * (GoldSrcMovementConstants.MetersPerUnit * timeLeft);
                if (!goldSrcCollisionWorld.TryTracePlayerCenter(
                    center, end, crouching, out CSMGoldSrcBspCollisionWorld.TraceResult trace))
                    break;

                allFraction += trace.Fraction;
                if (trace.AllSolid)
                {
                    velocity = Vector3.zero;
                    return;
                }

                if (trace.Fraction > 0f)
                {
                    center = trace.EndPosition;
                    originalVelocity = velocity;
                    planeCount = 0;
                }

                if (trace.Fraction >= 1f)
                    break;

                timeLeft -= timeLeft * trace.Fraction;
                if (planeCount >= MaximumClipPlanes)
                {
                    velocity = Vector3.zero;
                    break;
                }

                Vector3 hitNormal = trace.PlaneNormal.normalized;
                if (hitNormal.sqrMagnitude < 0.5f)
                {
                    velocity = Vector3.zero;
                    break;
                }
                collisionPlanes[planeCount++] = hitNormal;

                bool foundValidClipPlane = false;
                for (int i = 0; i < planeCount; i++)
                {
                    Vector3 candidate = ClipVelocity(originalVelocity, collisionPlanes[i]);
                    bool entersAnotherPlane = false;
                    for (int j = 0; j < planeCount; j++)
                    {
                        if (j != i && Vector3.Dot(candidate, collisionPlanes[j]) < 0f)
                        {
                            entersAnotherPlane = true;
                            break;
                        }
                    }

                    if (entersAnotherPlane)
                        continue;

                    velocity = candidate;
                    foundValidClipPlane = true;
                    break;
                }

                if (!foundValidClipPlane)
                {
                    if (planeCount != 2)
                    {
                        velocity = Vector3.zero;
                        break;
                    }

                    Vector3 crease = Vector3.Cross(collisionPlanes[0], collisionPlanes[1]);
                    if (crease.sqrMagnitude < 0.000001f)
                    {
                        velocity = Vector3.zero;
                        break;
                    }

                    crease.Normalize();
                    velocity = crease * Vector3.Dot(crease, velocity);
                }

                if (Vector3.Dot(velocity, primalVelocity) <= 0f)
                {
                    velocity = Vector3.zero;
                    break;
                }
            }

            if (allFraction == 0f)
                velocity = Vector3.zero;
        }

        private static Vector3 ClipVelocity(Vector3 input, Vector3 normal)
        {
            Vector3 output = input - normal * Vector3.Dot(input, normal);
            if (Mathf.Abs(output.x) < CollisionStopEpsilon) output.x = 0f;
            if (Mathf.Abs(output.y) < CollisionStopEpsilon) output.y = 0f;
            if (Mathf.Abs(output.z) < CollisionStopEpsilon) output.z = 0f;
            return output;
        }

        private void MovePlayerCenterTo(Vector3 center)
        {
            transform.position += center - CollisionCenter;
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