#!/usr/bin/env python3
"""Source-level regression checks for round respawn and GoldSrc collision ownership."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WEAPONS = ROOT / "Assets/_Project/Scripts/Combat/CSMWeaponController.cs"
MOVEMENT = ROOT / "Assets/_Project/Scripts/Player/CSMPlayerController.cs"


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
    reset = method_body(weapons, "public void ResetForRound()")
    on_enable = method_body(movement, "private void OnEnable()")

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
    if missing:
        print("Round respawn lifecycle checks failed:")
        for item in missing:
            print(" - " + item)
        return 1
    print("Round respawn lifecycle checks passed: surviving loadouts are preserved, empty post-death inventory is restored, and GoldSrc collision keeps CharacterController disabled after respawn.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
