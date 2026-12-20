#!/usr/bin/env python3
"""Check CS 1.6 movement reference values and their Unity metre conversions."""
from pathlib import Path
import math
import re

ROOT = Path(__file__).resolve().parents[1]
source = (ROOT / "Assets/_Project/Scripts/Player/GoldSrcMovementConstants.cs").read_text(encoding="utf-8")

def constant(name: str) -> float:
    match = re.search(rf"public const float {re.escape(name)}\s*=\s*([0-9.]+)f;", source)
    if not match:
        raise AssertionError(f"Missing numeric C# constant: {name}")
    return float(match.group(1))

units_per_meter = constant("UnitsPerMeter")
meters_per_unit = 1.0 / units_per_meter
assert math.isclose(units_per_meter, 39.3700787, rel_tol=0, abs_tol=1e-6)
assert math.isclose(250 * meters_per_unit, 6.35, rel_tol=0, abs_tol=1e-4)
assert math.isclose(72 * meters_per_unit, 1.8288, rel_tol=0, abs_tol=1e-4)
assert math.isclose(36 * meters_per_unit, 0.9144, rel_tol=0, abs_tol=1e-4)
assert math.isclose(18 * meters_per_unit, 0.4572, rel_tol=0, abs_tol=1e-4)
assert math.isclose(53 * meters_per_unit, 1.3462, rel_tol=0, abs_tol=1e-4)
assert constant("StandingViewOffset") == 53.0
assert constant("CrouchingViewOffset") == 30.0
assert constant("StandingViewOffset") == 72.0 * 0.5 + 17.0
assert constant("CrouchingViewOffset") == 36.0 * 0.5 + 12.0
assert math.isclose(30 * meters_per_unit, 0.762, rel_tol=0, abs_tol=1e-4)

minimum_ground_normal = constant("MinimumWalkableGroundNormal")
maximum_walkable_slope = math.degrees(math.acos(minimum_ground_normal))
assert math.isclose(minimum_ground_normal, 0.7, rel_tol=0, abs_tol=1e-9)
assert 45.57 < maximum_walkable_slope < 45.58

gravity = constant("Gravity")
jump_velocity = constant("JumpVelocity")
jump_height = constant("JumpHeight")
jump_apex_units = jump_velocity * jump_velocity / (2 * gravity)
jump_apex_meters = jump_apex_units * meters_per_unit
assert math.isclose(jump_height, 45.0, rel_tol=0, abs_tol=1e-6)
assert math.isclose(jump_apex_units, jump_height, rel_tol=0, abs_tol=1e-4)
assert math.isclose(jump_apex_meters, 1.143, rel_tol=0, abs_tol=1e-4)

assert constant("DefaultMouseSensitivity") == 3.0
assert constant("MouseYaw") == 0.022
assert constant("MousePitch") == 0.022
# GoldSrc default sensitivity 3 * m_yaw 0.022 gives 0.066 degrees per mouse count.
assert math.isclose(constant("DefaultMouseSensitivity") * constant("MouseYaw"), 0.066, rel_tol=0, abs_tol=1e-9)
assert math.isclose(constant("DefaultMouseSensitivity") * constant("MousePitch"), 0.066, rel_tol=0, abs_tol=1e-9)

assert constant("WalkSpeedScale") == 0.52
assert constant("CrouchMoveScale") == 0.333
assert constant("AirWishSpeedCap") == 30
assert constant("AirAcceleration") == 10

stamina_timer = constant("JumpStaminaTimerMilliseconds")
stamina_penalty = constant("StaminaVelocityPenalty")
stamina_scale = (100.0 - stamina_timer * 0.001 * stamina_penalty) * 0.01
# CS 1.6 applies fuser2 to grounded horizontal velocity in PM_WalkMove and to the next vertical jump impulse in PM_Jump.
assert math.isclose(stamina_scale, 0.75, rel_tol=0, abs_tol=1e-6)
assert math.isclose(250.0 * stamina_scale, 187.5, rel_tol=0, abs_tol=1e-5)
assert math.isclose(jump_velocity * stamina_scale, 201.24615, rel_tol=0, abs_tol=1e-4)

max_speed = constant("PlayerMaxSpeed")
bunny_threshold = max_speed * constant("BunnyJumpMaxSpeedFactor")
bunny_result = bunny_threshold * constant("BunnyJumpSpeedScale")
assert math.isclose(bunny_threshold, 300.0, rel_tol=0, abs_tol=1e-6)
assert math.isclose(bunny_result, 240.0, rel_tol=0, abs_tol=1e-6)
# GoldSrc checks the full pre-jump velocity before assigning the new jump impulse.
vertical_at_bhop_check = -gravity * 0.01 * 0.5
horizontal_limit = math.sqrt(bunny_threshold ** 2 - vertical_at_bhop_check ** 2)
assert math.isclose(horizontal_limit, 299.973332, rel_tol=0, abs_tol=1e-5)
assert math.sqrt(horizontal_limit ** 2 + vertical_at_bhop_check ** 2) <= bunny_threshold + 1e-8

print("CS 1.6 movement reference conversion tests passed.")
print(f"250 GU/s = {250 * meters_per_unit:.3f} m/s")
print(f"Standing hull = {72 * meters_per_unit:.4f} m; crouched hull = {36 * meters_per_unit:.4f} m")
print(f"GoldSrc walkable slope threshold = {maximum_walkable_slope:.3f} degrees (ground normal z >= 0.7)")
print(f"First jump apex = {jump_apex_meters:.4f} m; repeated-jump stamina scale = {stamina_scale:.2f}")
print(f"GoldSrc mouse default = {constant('DefaultMouseSensitivity') * constant('MouseYaw'):.3f} degrees per count")
print(f"Knife/pistol bunny-hop threshold = {bunny_threshold:.0f} GU/s; limiter output = {bunny_result:.0f} GU/s")
print(f"At 100 fps, pre-jump vertical correction = {vertical_at_bhop_check:.1f} GU/s")
print(f"First jump impulse after fuser2 = {jump_velocity * stamina_scale:.3f} GU/s")
