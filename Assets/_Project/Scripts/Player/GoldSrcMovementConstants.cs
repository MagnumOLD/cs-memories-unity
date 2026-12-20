namespace CounterStrikeMemories.Player
{
    /// <summary>
    /// Reference dimensions and movement values used by the CS 1.6 / GoldSrc controller.
    /// Unity world scale: one Unity unit represents one metre.
    /// GoldSrc world units are treated as inches (1 GU = 0.0254 metres).
    /// </summary>
    public static class GoldSrcMovementConstants
    {
        public const float UnitsPerMeter = 39.3700787f;
        public const float MetersPerUnit = 1f / UnitsPerMeter;

        // GoldSrc player hull and view offsets.
        public const float StandingHullHeight = 72f;
        public const float CrouchingHullHeight = 36f;
        public const float PlayerHalfWidth = 16f;
        // CS-specific ReGameDLL offsets: standing hull half-height 36 + PM_VEC_VIEW 17;
        // crouched hull half-height 18 + PM_VEC_DUCK_VIEW 12.
        public const float StandingViewOffset = 53f;
        public const float CrouchingViewOffset = 30f;
        public const float StepHeight = 18f;
        public const float MinimumWalkableGroundNormal = 0.7f;

        // Standard CS 1.6 knife/pistol movement baseline.
        public const float PlayerMaxSpeed = 250f;
        public const float DefaultMouseSensitivity = 3f;
        public const float MouseYaw = 0.022f;
        public const float MousePitch = 0.022f;
        public const float WalkSpeedScale = 0.52f;
        public const float CrouchMoveScale = 0.333f;

        // GoldSrc movement model reference values.
        public const float Gravity = 800f;
        public const float JumpHeight = 45f;
        public const float JumpVelocity = 268.3282f;
        public const float GroundAcceleration = 10f;
        public const float AirAcceleration = 10f;
        public const float GroundFriction = 4f;
        public const float StopSpeed = 100f;
        public const float AirWishSpeedCap = 30f;
        public const float DuckTransitionSeconds = 0.4f;
        public const float LadderMaxClimbSpeed = 200f;
        public const float LadderJumpOffVelocity = 270f;

        // Counter-Strike 1.6 jump stamina and bunny-hop limiter.
        public const float JumpStaminaTimerMilliseconds = 1315.789429f;
        public const float StaminaVelocityPenalty = 19f;
        public const float BunnyJumpMaxSpeedFactor = 1.2f;
        public const float BunnyJumpSpeedScale = 0.8f;

        public static float ToMeters(float goldSrcUnits)
        {
            return goldSrcUnits * MetersPerUnit;
        }

        public static float ToGoldSrcUnits(float meters)
        {
            return meters * UnitsPerMeter;
        }
    }
}