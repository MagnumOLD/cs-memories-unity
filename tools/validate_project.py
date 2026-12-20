#!/usr/bin/env python3
"""Fast repository checks; this does not replace Unity Editor compilation or Play Mode."""
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
errors = []

def require(path: str, description: str) -> str:
    file_path = ROOT / path
    if not file_path.is_file():
        errors.append(f"Missing {description}: {path}")
        return ""
    return file_path.read_text(encoding="utf-8")

manifest_text = require("Packages/manifest.json", "Unity package manifest")
if manifest_text:
    try:
        manifest = json.loads(manifest_text)
        if not isinstance(manifest.get("dependencies"), dict):
            errors.append("Packages/manifest.json must contain a dependencies object")
    except json.JSONDecodeError as exc:
        errors.append(f"Invalid package manifest JSON: {exc}")

version = require("ProjectSettings/ProjectVersion.txt", "Unity editor version")
if version and not re.search(r"m_EditorVersion:\s*6000\.6\.12f1\b", version):
    errors.append("Unity editor version does not match the pinned 6000.6.12f1")

constants = require("Assets/_Project/Scripts/Player/GoldSrcMovementConstants.cs", "GoldSrc movement constants")
for token in ("UnitsPerMeter", "StandingHullHeight = 72f", "CrouchingHullHeight = 36f", "StandingViewOffset = 53f", "CrouchingViewOffset = 30f", "MinimumWalkableGroundNormal = 0.7f",
              "PlayerMaxSpeed = 250f", "LadderMaxClimbSpeed = 200f", "LadderJumpOffVelocity = 270f", "DefaultMouseSensitivity = 3f", "MouseYaw = 0.022f", "MousePitch = 0.022f", "Gravity = 800f", "JumpVelocity = 268.3282f", "JumpHeight = 45f", "JumpStaminaTimerMilliseconds = 1315.789429f", "BunnyJumpMaxSpeedFactor = 1.2f", "BunnyJumpSpeedScale = 0.8f",
              "GroundAcceleration = 10f", "AirAcceleration = 10f", "GroundFriction = 4f", "AirWishSpeedCap = 30f"):
    if constants and token not in constants:
        errors.append(f"GoldSrc reference constants are missing: {token}")

controller = require("Assets/_Project/Scripts/Player/CSMPlayerController.cs", "player controller")
for token in ("using CounterStrikeMemories.Maps;", "using UnityEngine.SceneManagement;", "SceneManager.sceneLoaded += HandleSceneLoaded;", "SceneManager.sceneLoaded -= HandleSceneLoaded;", "HandleSceneLoaded(Scene scene, LoadSceneMode mode)", "ladderOverlapBuffer = new Collider[32]", "Physics.OverlapCapsuleNonAlloc(", "TryBindGoldSrcCollisionWorld", "MoveWithGoldSrcCollision", "SlideMove", "CategorizeGoldSrcGround", "TryTracePlayerCenter", "IsPlayerCenterSolid", "MaximumSlideBumps", "MaximumClipPlanes", "SetWeaponMaximumSpeed", "ApplyWeaponRecoil", "recoilYawOffset", "CharacterController", "HandleLook", "SimulateMovement", "SimulateMovementStep", "MaxMovementStepSeconds", "Mathf.CeilToInt", "UpdateCrouch", "duckTransitionActive", "Mathf.SmoothStep", "crouching = character.height < StandingHeightMeters - 0.001f;", "GoldSrcMovementConstants.StandingViewOffset", "GoldSrcMovementConstants.CrouchingViewOffset", "Input.GetKey(KeyCode.LeftControl) || crouching", "FinishCrouch", "FixPlayerCrouchStuck", "MovePlayerCenterTo(originalCenter)", "SetStandingHull", "HasStandingClearance(bool preserveCenter)", "FinishCrouch(true)", "SetStandingHull(!grounded)", "MinimumWalkableGroundNormal", "Mathf.Acos",
              "ApplyGroundFriction", "AccelerateGround", "AccelerateAir", "airAcceleration",
              "jumpWasHeld", "staminaTimerMilliseconds", "mouseSensitivity * mouseYaw", "mouseSensitivity * mousePitch", "ApplyBunnyHopSpeedPenalty", "GetStaminaVelocityScale", "SimulateLadderMovement", "OnTriggerEnter", "OnTriggerStay", "OnTriggerExit", "UpdateActiveLadder", "jumpHeld, grounded", "if (onFloor && intoLadder > 0f)", "LadderJumpOffVelocity", "including the first movement command immediately after a jump", "HasGroundAhead", "HasStandingClearance", "resolvedVelocity"):
    if controller and token not in controller:
        errors.append(f"Player controller is missing expected implementation marker: {token}")
if controller:
    if "character.enabled = false;" not in controller:
        errors.append("GoldSrc BSP collision binding must disable the fallback CharacterController to avoid double collision resolution")
    if "float deltaTime = Time.deltaTime;" not in controller:
        errors.append("Controller must simulate the full Unity frame delta instead of silently dropping time at low frame rates")
    if "Mathf.Min(Time.deltaTime, 0.1f)" in controller:
        errors.append("Controller must not cap frame delta before fixed-size movement substeps")
    friction_at = controller.find("ApplyGroundFriction(deltaTime, frictionMultiplier);")
    acceleration_at = controller.find("AccelerateGround(wishDirection, wishSpeed, deltaTime);")
    if not (0 <= friction_at < acceleration_at):
        errors.append("Ground friction must be applied before ground acceleration")
    stamina_at = controller.find("ApplyGroundStaminaPenalty();")
    if not (0 <= friction_at < stamina_at < acceleration_at):
        errors.append("Ground stamina penalty must be applied after friction and before ground acceleration, as in PM_WalkMove")
    bunny_at = controller.find("ApplyBunnyHopSpeedPenalty();")
    jump_impulse_at = controller.find("verticalVelocity = jumpVelocity * GetStaminaVelocityScale();")
    if not (0 <= bunny_at < jump_impulse_at):
        errors.append("Bunny-hop limiter must run before the new jump impulse is assigned")
    if "airAcceleration * wishSpeed * deltaTime" not in controller:
        errors.append("Air acceleration must use its dedicated GoldSrc cvar value")
    if "Vector3 velocity = planarVelocity + Vector3.up * verticalVelocity;" not in controller:
        errors.append("Bunny-hop limiter must check full 3D velocity")

input_manager = require("ProjectSettings/InputManager.asset", "Legacy Input Manager configuration")
for axis in ("Horizontal", "Vertical", "Mouse X", "Mouse Y"):
    if input_manager and f"m_Name: {axis}" not in input_manager:
        errors.append(f"Legacy Input Manager is missing the {axis} axis")

if input_manager:
    for axis_name in ("Mouse X", "Mouse Y"):
        axis_block = input_manager.split(f"m_Name: {axis_name}", 1)[1].split("- serializedVersion: 3", 1)[0]
        if "sensitivity: 1" not in axis_block:
            errors.append(f"Legacy Input Manager {axis_name} must use sensitivity 1; GoldSrc scaling belongs in the controller")

builder = require("Assets/_Project/Editor/CSMPrototypeSceneBuilder.cs", "prototype scene builder")
for token in ("MovementPrototype.unity", "Build Movement Prototype Scene", "CharacterController",
              "CreatePrimitive", "GoldSrcMovementConstants.ToMeters", "18 GU Step Test",
              "JumpHeight", "Crouch Tunnel Roof", "BuildEdgeFrictionTest",
              "BuildSlopeTests", "30 Degree Slope Test", "45 Degree Slope Limit Test", "46 Degree Steep Slope Test", "BuildLadderTest", "GoldSrc Ladder Test", "Quaternion.Euler(0f, 180f, 0f)", "body.isKinematic = true", "body.useGravity = false",
              "camera.fieldOfView = 74f"):
    if builder and token not in builder:
        errors.append(f"Scene builder is missing expected implementation marker: {token}")

baseline = require("docs/PLAYER_CONTROLLER_BASELINE.md", "controller baseline documentation")
for token in ("250 GU/s", "0.333", "0.52", "268.3282 GU/s", "World scale", "Verification still required"):
    if baseline and token not in baseline:
        errors.append(f"Controller baseline documentation is missing: {token}")
scene_validator = require("Assets/_Project/Editor/CSMPrototypeSceneValidator.cs", "prototype scene validator")
for token in ("CSMLadderVolume", "ladderCollider.isTrigger", "ladderBody.isKinematic", "ladderObject.transform.forward", "Vector3.back", "Standing camera eye height"):
    if scene_validator and token not in scene_validator:
        errors.append(f"Prototype scene validator is missing ladder validation: {token}")
ladder_volume = require("Assets/_Project/Scripts/Player/CSMLadderVolume.cs", "ladder trigger volume")
for token in ("class CSMLadderVolume", "GetComponent<BoxCollider>()", "volume.isTrigger = true"):
    if ladder_volume and token not in ladder_volume:
        errors.append(f"Ladder trigger volume is missing expected implementation marker: {token}")

combatDefinition = require("Assets/_Project/Scripts/Combat/CSMWeaponDefinition.cs", "weapon definition");
combatController = require("Assets/_Project/Scripts/Combat/CSMWeaponController.cs", "weapon controller");
healthArmor = require("Assets/_Project/Scripts/Combat/CSMHealthArmor.cs", "health and armor");
hitbox = require("Assets/_Project/Scripts/Combat/CSMHitbox.cs", "combat hitbox");
weaponPickup = require("Assets/_Project/Scripts/Combat/CSMWeaponPickup.cs", "weapon pickup");
viewModel = require("Assets/_Project/Scripts/Combat/CSMWeaponViewModel.cs", "first-person weapon presentation");
mdlInspector = require("tools/inspect_goldsrc_mdl.py", "GoldSrc MDL v10 inspector");
mdlInspectorTests = require("tools/test_goldsrc_mdl_inspector.py", "GoldSrc MDL inspector tests");
impactSurface = require("Assets/_Project/Scripts/Combat/CSMBulletImpactSurface.cs", "bullet impact surface");
for source, tokens, label in (
    (combatDefinition, ("CreateAssetMenu", "SecondsPerShot", "RangeMeters", "RangeModifier", "MaximumPlayerSpeed", "GetSpread", "ShotCountGrowth", "TimedRecovery", "MagazineCapacity", "MaximumReserveAmmo"), "weapon definition"),
    (combatController, ("TryFire", "FireRay", "ApplyRecoil", "ReloadRoutine", "TryPickup", "DropActiveWeapon", "Physics.RaycastNonAlloc", "RangeModifier", "SetWeaponMaximumSpeed", "GetSpread", "AdvanceAccuracyAfterShot"), "weapon controller"),
    (healthArmor, ("ApplyDamage", "armorDamage", "healthDamage", "Die", "RespawnRoutine", "hasHelmet"), "health and armor"),
    (hitbox, ("CSMHitRegion", "Head", "DamageMultiplier"), "hitbox"),
    (weaponPickup, ("Configure", "MagazineAmmo", "ReserveAmmo"), "weapon pickup"),
    (combatDefinition, ("viewModelPrefab", "ViewModelLocalPosition", "FireAudio", "ReloadAudio", "DrawAudio"), "weapon presentation definition"),
    (combatController, ("WeaponChanged?.Invoke", "WeaponFired?.Invoke", "ReloadStarted?.Invoke", "ReloadFinished?.Invoke", "ReloadCancelled?.Invoke", "ActiveWeaponDefinition"), "weapon presentation notifications"),
    (viewModel, ("WeaponChanged +=", "WeaponFired +=", "ReloadStarted +=", "ReloadFinished +=", "ReloadCancelled +=", "reloadFinishedTrigger", "reloadCancelledTrigger", "OnReloadFinished", "OnReloadCancelled", "Instantiate(definition.ViewModelPrefab, playerCamera.transform, false)", "SetTrigger", "PlayOneShot", "OnDisable"), "first-person weapon presentation"),
    (impactSurface, ("SpawnImpact", "impactPrefab"), "impact surface"),
):
    for token in tokens:
        if source and token not in source:
            errors.append(f"{label} is missing expected implementation marker: {token}")
require("docs/COMBAT_FOUNDATION.md", "combat foundation documentation")
for source, tokens, label in (
    (mdlInspector, ("def inspect_bytes", "GoldSrc Studio Model", "version != VERSION", "triangle command list", "skin family table", "inspect_archive", "inspect_audio_bytes", "add_identity_check", "archive_sha256", "sha256"), "GoldSrc MDL inspector"),
    (mdlInspectorTests, ("test_reads_header_geometry_sequences_and_skin", "test_audits_zip_models_and_pcm_wav_without_extracting", "test_rejects_bad_magic_and_version", "test_rejects_invalid_internal_offsets", "test_rejects_triangle_command_count_mismatch", "identity_check"), "GoldSrc MDL inspector tests"),
):
    for token in tokens:
        if source and token not in source:
            errors.append(f"{label} is missing expected implementation marker: {token}")

weaponPresetBuilder = require("Assets/_Project/Editor/CSMWeaponReferencePresetBuilder.cs", "CS 1.6 weapon reference preset builder");
for token in ("AK47", "M4A1", "Deagle", "Glock18", "Create CS 1.6 Weapon Reference Presets", "CSMRecoilProfile", "accuracyRecoveryWindow"):
    if weaponPresetBuilder and token not in weaponPresetBuilder:
        errors.append(f"Weapon reference preset builder is missing: {token}")



matchRules = require("Assets/_Project/Scripts/Match/CSMMatchTypes.cs", "match rules")
matchManager = require("Assets/_Project/Scripts/Match/CSMMatchManager.cs", "offline match manager")
matchPlayer = require("Assets/_Project/Scripts/Match/CSMMatchPlayer.cs", "match player state")
bombObjective = require("Assets/_Project/Scripts/Match/CSMBombObjective.cs", "bomb objective")
hostage = require("Assets/_Project/Scripts/Match/CSMHostage.cs", "hostage objective")
buyItem = require("Assets/_Project/Scripts/Match/CSMBuyItem.cs", "buy item")
for source, tokens, label in (
    (matchRules, ("CSMObjectiveMode", "roundsToWin=16", "roundsPerSide=15", "freezeTimeSeconds=6", "buyTimeSeconds=90", "roundTimeSeconds=300", "bombTimerSeconds=45", "defuseSeconds=10", "startingMoney=800", "maximumMoney=16000", "lossBonusStart=1400", "lossBonusStep=500", "lossBonusMaximum=3400"), "match rules"),
    (matchManager, ("RegisterPlayer", "StartMatch", "StartNextRound", "SwitchSides", "CanBuy", "TryInteract", "CheckElimination", "EndRound", "BombPlanted", "HostagesRescued", "MatchWinner", "roundNumber>=Mathf.Max(1,rules.roundsPerSide)*2"), "match manager"),
    (matchPlayer, ("HasBomb", "TryBuyWeapon", "TryBuyArmor", "TryBuyDefuseKit", "RecordKill", "RecordDeath", "LossBonus"), "match player"),
    (bombObjective, ("TryPlant", "TryDefuse", "BombTimer", "DefuseRoutine", "ResetObjective"), "bomb objective"),
    (hostage, ("TryRescue", "escorter", "MovePosition", "ResetHostage"), "hostage objective"),
    (buyItem, ("CSMBuyItemType", "TryPurchase", "ArmorAndHelmet", "DefuseKit"), "buy item"),
):
    for token in tokens:
        if source and token not in source:
            errors.append(f"{label} is missing expected implementation marker: {token}")
require("Assets/_Project/Scripts/Match/CSMSpawnPoint.cs", "team spawn point")
require("Assets/_Project/Scripts/Match/CSMBuyZone.cs", "buy zone")
require("Assets/_Project/Scripts/Match/CSMBombSite.cs", "bomb site")
require("Assets/_Project/Scripts/Match/CSMHostageRescueZone.cs", "hostage rescue zone")
entityMetadata = require("Assets/_Project/Scripts/Maps/CSMGoldSrcBrushEntityMetadata.cs", "GoldSrc brush entity metadata")
for token in ("KeyValue", "IsTriggerOnlyBreakable", "GetValue", "GetInt", "GetFloat", "Configure"):
    if entityMetadata and token not in entityMetadata:
        errors.append(f"GoldSrc brush entity metadata is missing: {token}")
dust2_builder = require("Assets/_Project/Editor/CSMDust2SceneBuilder.cs", "Dust2 reference scene builder")
for token in ("CSMGoldSrcBrushEntityMetadata", "record.properties", "AttachStaticRaycastColliders", "breakableCount != 10", "breakableEntityColliderCount != 10", "func_illusionary must remain non-solid", "goldsrc_bounds", "TryBuildUnityBounds", "collisionWorld.RegisterEntityBounds", "breakableTargetNames.SetEquals(bombTargetNames)", "bombTargetCount != 2"):
    if dust2_builder and token not in dust2_builder:
        errors.append(f"Dust2 scene builder is missing entity metadata validation: {token}")

require("DEVELOPMENT_RULES.md", "development rules")
require("docs/APPROVED_PROJECT_DECISIONS.md", "approved project decisions")
require("docs/PROJECT_ROADMAP.md", "project roadmap")

lighting_tool = require("tools/analyze_goldsrc_bsp_lighting.py", "GoldSrc BSP lighting analyzer")
pipeline_tool = require("tools/build_dust2_reference_pipeline.py", "Dust2 reference pipeline")
lighting_tests = require("tools/test_dust2_lighting_pipeline.py", "Dust2 lighting analyzer tests")
pipeline_doc = require("docs/maps/DE_DUST2_ACCELERATED_PIPELINE.md", "Dust2 accelerated pipeline documentation")
for token in ("lightmap_luxel_size_gu", "light_data_range_valid", "EXPECTED_SHA256", "world_lighting_entities"):
    if lighting_tool and token not in lighting_tool:
        errors.append(f"Dust2 lighting analyzer is missing: {token}")
for token in ("EXPECTED", "analyze_goldsrc_bsp_lighting.py", "pipeline_manifest.json", "Refusing unapproved BSP"):
    if pipeline_tool and token not in pipeline_tool:
        errors.append(f"Dust2 reference pipeline is missing: {token}")
for token in ("test_face_extents_styles_and_rgb_sample_range", "test_rejects_bad_expected_hash"):
    if lighting_tests and token not in lighting_tests:
        errors.append(f"Dust2 lighting tests are missing: {token}")

if errors:
    print("Repository validation failed:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("Repository validation passed.")
print("GoldSrc movement constants and required project input axes are present.")
print("Note: Unity Editor compilation, Play Mode, and Windows build are not tested by this script.")
