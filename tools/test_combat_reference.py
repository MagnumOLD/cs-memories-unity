#!/usr/bin/env python3
"""Source-level checks for combat implementation and CS-style reference calculations."""
from pathlib import Path
import math
ROOT=Path(__file__).resolve().parents[1]
folder=ROOT/"Assets/_Project/Scripts/Combat"
required={
"CSMWeaponDefinition.cs":("CreateAssetMenu","roundsPerMinute","standingSpread","movingSpread","airborneSpread","rangeModifier","maximumPlayerSpeed","accuracyModel","accuracyGrowthDivisor","accuracyRecoveryWindow","standingRecoil","movingRecoil","airborneRecoil","crouchedRecoil","GetRecoilProfile","magazineCapacity","maximumReserveAmmo","reloadSeconds","pickupPrefab"),
"CSMWeaponController.cs":("TryFire","FireRay","ApplyRecoil","BeginReload","ReloadRoutine","TryPickup","DropActiveWeapon","Physics.RaycastNonAlloc","Random.insideUnitCircle","RangeModifier","GetSpread","AdvanceAccuracyAfterShot","SetWeaponMaximumSpeed"),
"CSMHealthArmor.cs":("ApplyDamage","armorDamage","healthDamage","Die","RespawnRoutine","hasHelmet","if(headshot)damage*=4f","(!headshot||hasHelmet)","onDeath","onRespawn"),
"CSMHitbox.cs":("Head","damageMultiplier","IsHead"),
"CSMBulletImpactSurface.cs":("SpawnImpact","impactPrefab"),
"CSMWeaponPickup.cs":("Configure","MagazineAmmo","ReserveAmmo")}
for name,markers in required.items():
 source=(folder/name).read_text(encoding="utf-8")
 for marker in markers: assert marker in source,f"{name} missing {marker}"
# CS armor: 100 damage consumes 25 armor and applies 50 health damage with sufficient armor.
damage=100.0
health_damage=damage*0.5
armor_damage=(damage-health_damage)*0.5
assert math.isclose(health_damage,50.0) and math.isclose(armor_damage,25.0)
armor=10.0
armor_damage=min(armor_damage,armor)
health_damage=damage-armor_damage*2.0
assert math.isclose(health_damage,80.0)
assert math.isclose(60.0/600.0,0.1)
assert math.isclose(60.0/200.0,0.3)
print("Combat source checks and CS-style armor/fire-rate calculations passed.")

# Source-derived CS 1.6 reference values used by the initial weapon preset builder.
assert math.isclose(60.0 / 0.0955, 628.2722513, rel_tol=0, abs_tol=1e-5)  # AK-47 cycle.
assert math.isclose(60.0 / 0.0875, 685.7142857, rel_tol=0, abs_tol=1e-5)  # M4A1 cycle.
assert math.isclose(60.0 / (0.3 - 0.075), 266.6666667, rel_tol=0, abs_tol=1e-5)  # DeagleFire subtracts 75 ms.
assert math.isclose(60.0 / (0.2 - 0.05), 400.0)  # Glock18Fire subtracts 50 ms.

# Accuracy progression/recovery and distance falloff used by the source-derived presets.
ak_accuracy_after_first_shot = 0.35 + (1 ** 3) / 200.0
m4_accuracy_after_first_shot = 0.30 + (1 ** 3) / 220.0
assert math.isclose(ak_accuracy_after_first_shot, 0.355)
assert math.isclose(m4_accuracy_after_first_shot, 0.30 + 1.0 / 220.0)
deagle_accuracy_after_300ms = max(0.55, min(0.9, 0.9 - (0.4 - 0.3) * 0.35))
glock_accuracy_after_200ms = max(0.6, min(0.9, 0.9 - (0.325 - 0.2) * 0.275))
assert math.isclose(deagle_accuracy_after_300ms, 0.865)
assert math.isclose(glock_accuracy_after_200ms, 0.865625)
assert math.isclose(0.98 ** (500.0 / 500.0), 0.98)
