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
assert math.isclose(64 * meters_per_unit, 1.6256, rel_tol=0, abs_tol=1e-4)
assert math.isclose(30 * meters_per_unit, 0.762, rel_tol=0, abs_tol=1e-4)

gravity = constant("Gravity")
jump_velocity = constant("JumpVelocity")
jump_height = constant("JumpHeight")
jump_apex_units = jump_velocity * jump_velocity / (2 * gravity)
jump_apex_meters = jump_apex_units * meters_per_unit
assert math.isclose(jump_height, 45.0, rel_tol=0, abs_tol=1e-6)
assert math.isclose(jump_apex_units, jump_height, rel_tol=0, abs_tol=1e-4)
assert math.isclose(jump_apex_meters, 1.143, rel_tol=0, abs_tol=1e-4)

assert constant("WalkSpeedScale") == 0.52
assert constant("CrouchMoveScale") == 0.333
assert constant("AirWishSpeedCap") == 30

stamina_timer = constant("JumpStaminaTimerMilliseconds")
stamina_penalty = constant("StaminaVelocityPenalty")
stamina_scale = (100.0 - stamina_timer * 0.001 * stamina_penalty) * 0.01
assert math.isclose(stamina_scale, 0.75, rel_tol=0, abs_tol=1e-6)

max_speed = constant("PlayerMaxSpeed")
bunny_threshold = max_speed * constant("BunnyJumpMaxSpeedFactor")
bunny_result = bunny_threshold * constant("BunnyJumpSpeedScale")
assert math.isclose(bunny_threshold, 300.0, rel_tol=0, abs_tol=1e-6)
assert math.isclose(bunny_result, 240.0, rel_tol=0, abs_tol=1e-6)

print("CS 1.6 movement reference conversion tests passed.")
print(f"250 GU/s = {250 * meters_per_unit:.3f} m/s")
print(f"Standing hull = {72 * meters_per_unit:.4f} m; crouched hull = {36 * meters_per_unit:.4f} m")
print(f"First jump apex = {jump_apex_meters:.4f} m; repeated-jump stamina scale = {stamina_scale:.2f}")
print(f"Knife/pistol bunny-hop threshold = {bunny_threshold:.0f} GU/s; limiter output = {bunny_result:.0f} GU/s")
