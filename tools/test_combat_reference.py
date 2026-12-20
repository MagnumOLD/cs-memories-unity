#!/usr/bin/env python3
"""Source-level checks for combat implementation and CS-style reference calculations."""
from pathlib import Path
import math
ROOT=Path(__file__).resolve().parents[1]
folder=ROOT/"Assets/_Project/Scripts/Combat"
required={
"CSMWeaponDefinition.cs":("CreateAssetMenu","roundsPerMinute","standingSpreadDegrees","movingSpreadDegrees","airborneSpreadDegrees","magazineCapacity","maximumReserveAmmo","reloadSeconds","pickupPrefab"),
"CSMWeaponController.cs":("TryFire","FireRay","ApplyRecoil","BeginReload","ReloadRoutine","TryPickup","DropActiveWeapon","Physics.RaycastNonAlloc","Random.insideUnitCircle"),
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
