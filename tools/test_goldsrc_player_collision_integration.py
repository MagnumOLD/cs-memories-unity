#!/usr/bin/env python3
"""Static integration checks for the source-driven Dust2 player collision path."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
controller = (ROOT / "Assets/_Project/Scripts/Player/CSMPlayerController.cs").read_text(encoding="utf-8")
collision = (ROOT / "Assets/_Project/Scripts/Maps/CSMGoldSrcBspCollisionWorld.cs").read_text(encoding="utf-8")
baseline = (ROOT / "docs/PLAYER_CONTROLLER_BASELINE.md").read_text(encoding="utf-8")
scene_builder = (ROOT / "Assets/_Project/Editor/CSMDust2SceneBuilder.cs").read_text(encoding="utf-8")

required_controller = (
    "using CounterStrikeMemories.Maps;",
    "using UnityEngine.SceneManagement;",
    "SceneManager.sceneLoaded += HandleSceneLoaded;",
    "SceneManager.sceneLoaded -= HandleSceneLoaded;",
    "HandleSceneLoaded(Scene scene, LoadSceneMode mode)",
    "ladderOverlapBuffer = new Collider[32]",
    "Physics.OverlapCapsuleNonAlloc(",
    "TryBindGoldSrcCollisionWorld();",
    "character.enabled = false;",
    "MoveWithGoldSrcCollision(ref velocity, deltaTime, grounded);",
    "SlideMove(ref downPosition, ref downVelocity, deltaTime);",
    "SlideMove(ref upPosition, ref upVelocity, deltaTime);",
    "primalVelocity = velocity",
    "allFraction += trace.Fraction",
    "ClipVelocity(originalVelocity, collisionPlanes[i])",
    "Vector3.Cross(collisionPlanes[0], collisionPlanes[1])",
    "Vector3.Dot(velocity, primalVelocity) <= 0f",
    "allFraction == 0f",
    "CategorizeGoldSrcGround();",
    "FixPlayerCrouchStuck();",
    "CrouchingHullHeight * 0.5f",
    "ToMeters(1f)",
    "MovePlayerCenterTo(originalCenter)",
    "crouching = character.height < StandingHeightMeters - 0.001f;",
    "Input.GetKey(KeyCode.LeftControl) || crouching",
    "GoldSrcMovementConstants.StandingViewOffset",
    "GoldSrcMovementConstants.CrouchingViewOffset",
    "Mathf.SmoothStep(",
    "if (!trace.StartSolid && !trace.AllSolid)",
    "IsPlayerCenterSolid(candidateCenter, false, out bool isSolid)",
    "trace.PlaneNormal.y < GoldSrcMovementConstants.MinimumWalkableGroundNormal",
    "GoldSrcMovementConstants.ToMeters(2f)",
    "GoldSrcMovementConstants.ToMeters(stepHeight)",
)
for marker in required_controller:
    assert marker in controller, f"Missing controller collision integration: {marker}"

# Combat must consume the authoritative player movement state. The GoldSrc
# clipnode path disables CharacterController, so its velocity/grounded values
# cannot be used to select spread and recoil profiles.
weapon_controller = (ROOT / "Assets/_Project/Scripts/Combat/CSMWeaponController.cs").read_text(encoding="utf-8")
for marker in (
    "movement.IsGroundedForGameplay",
    "movement.VelocityGoldSrcUnitsPerSecond",
    "movement.IsCrouchedForGameplay",
    "cc.velocity*GoldSrcMovementConstants.UnitsPerMeter",
):
    assert marker in weapon_controller, f"Weapon controller movement-state integration missing: {marker}"

required_scene_builder = (
    "AttachStaticRaycastColliders",
    'record.classname == "func_breakable"',
    "func_illusionary must remain non-solid for weapon raycasts",
    "breakableEntityColliderCount != 10",
    "goldsrc_bounds",
    "TryBuildUnityBounds",
    "collisionWorld.RegisterEntityBounds",
)
for marker in required_scene_builder:
    assert marker in scene_builder, f"Missing imported brush raycast collision behavior: {marker}"

required_collision = (
    "TryTracePlayerCenter(",
    "IsPlayerCenterSolid(",
    "SetEntityCollisionEnabled(",
    "RegisterEntityBounds(",
    "entityLocalBounds.TryGetValue",
    "SegmentIntersectsExpandedBounds",
    "ExpandedBoundsContains",
    "ExpandForPlayerHull",
    "IntersectRay(new Ray(start, delta / distance)",
    "ExpectedSourceSha256",
    "CSMDHUL1",
)
for marker in required_collision:
    assert marker in collision, f"Missing GoldSrc collision query capability: {marker}"

assert "PM_FlyMove" in baseline
assert "PM_WalkMove" in baseline
assert "Unity Editor compilation" in baseline
assert "Play Mode" in baseline

print("Dust2 GoldSrc clipnode-to-player-controller integration checks passed.")
print("This is source-structure validation only; Unity compilation and runtime movement remain untested.")


# Serialized breakable bounds are restored when the collision world initializes.
collision_source = (ROOT / "Assets/_Project/Scripts/Maps/CSMGoldSrcBspCollisionWorld.cs").read_text(encoding="utf-8")
metadata_source = (ROOT / "Assets/_Project/Scripts/Maps/CSMGoldSrcBrushEntityMetadata.cs").read_text(encoding="utf-8")
assert "RegisterSerializedBreakableBounds" in collision_source
assert "TryGetSourceBounds" in collision_source
assert "TryGetSourceBounds" in metadata_source
