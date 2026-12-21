#!/usr/bin/env python3
"""Source-level regression checks for round respawn and GoldSrc collision ownership."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WEAPONS = ROOT / "Assets/_Project/Scripts/Combat/CSMWeaponController.cs"
MOVEMENT = ROOT / "Assets/_Project/Scripts/Player/CSMPlayerController.cs"
HEALTH = ROOT / "Assets/_Project/Scripts/Combat/CSMHealthArmor.cs"
MATCH_PLAYER = ROOT / "Assets/_Project/Scripts/Match/CSMMatchPlayer.cs"


def method_body(source: str, signature: str) -> str:
    start = source.find(signature)
    if start < 0:
        raise AssertionError(f"Missing method: {signature}")
    opening = source.find("{", start)
    if opening < 0:
        raise AssertionError(f"Missing method body: {signature}")
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening + 1:index]
    raise AssertionError(f"Unclosed method body: {signature}")


def main() -> int:
    weapons = WEAPONS.read_text(encoding="utf-8")
    movement = MOVEMENT.read_text(encoding="utf-8")
    health = HEALTH.read_text(encoding="utf-8")
    match_player = MATCH_PLAYER.read_text(encoding="utf-8")
    reset = method_body(weapons, "public void ResetForRound()")
    on_enable = method_body(movement, "private void OnEnable()")
    movement_reset = method_body(movement, "public void ResetForSpawn()")
    place_at = method_body(match_player, "public void PlaceAt(CSMSpawnPoint spawn)")
    health_reset = method_body(health, "public void ResetForRound()")
    health_respawn = method_body(health, "IEnumerator RespawnRoutine()")
    health_helper = method_body(health, "void SetCharacterControllerEnabled(bool value)")

    required_reset = [
        "if(activeWeapon==null)",
        "AddStarting(startingPrimary)",
        "AddStarting(startingSecondary)",
        "SelectSlot(CSMWeaponSlot.Primary)",
        "SelectSlot(CSMWeaponSlot.Secondary)",
        "activeWeapon.accuracy=activeWeapon.definition.InitialAccuracy",
        "ApplyMovementSpeed()",
        "combatAllowed=false",
    ]
    missing = [item for item in required_reset if item not in reset]
    if "character.enabled = false" not in on_enable or "goldSrcCollisionWorld != null" not in on_enable:
        missing.append("re-disable CharacterController when GoldSrc collision remains authoritative")
    if "TryBindGoldSrcCollisionWorld()" not in on_enable:
        missing.append("bind GoldSrc collision when the movement component is enabled")
    if "LockCursor(true)" not in on_enable:
        missing.append("restore mouse capture when the player is re-enabled after death")
    if "UsesGoldSrcCollisionWorld" not in movement:
        missing.append("expose GoldSrc collision ownership to round/health lifecycle")
    if "movement.UsesGoldSrcCollisionWorld" not in place_at or "cc.enabled=!usesGoldSrcCollision" not in place_at:
        missing.append("preserve disabled CharacterController when placing a GoldSrc-collision player at spawn")
    if "SetCharacterControllerEnabled(true)" not in health_reset or "SetCharacterControllerEnabled(true)" not in health_respawn:
        missing.append("restore only the appropriate collision backend on round reset and respawn")
    if "movement.UsesGoldSrcCollisionWorld" not in health_helper:
        missing.append("health lifecycle must not enable CharacterController when GoldSrc owns collision")
    required_spawn_reset = [
        "planarVelocity = Vector3.zero",
        "verticalVelocity = 0f",
        "staminaTimerMilliseconds = 0f",
        "recoilPitchOffset = 0f",
        "recoilYawOffset = 0f",
        "pitch = 0f",
        "crouching = false",
        "duckTransitionActive = false",
        "activeLadder = null",
        "character.height = StandingHeightMeters",
        "playerCamera.transform.localRotation = Quaternion.identity",
        "LockCursor(true)",
    ]
    missing.extend(item for item in required_spawn_reset if item not in movement_reset)
    if "ResetForSpawn()" not in match_player or "ResetForSpawn" not in movement:
        missing.append("reset movement, crouch hull, camera pitch and recoil when a new round spawns")
    if missing:
        print("Round respawn lifecycle checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("Round respawn lifecycle checks passed: surviving loadouts are preserved, empty post-death inventory is restored, and GoldSrc collision keeps CharacterController disabled through spawn placement, health reset and respawn.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
