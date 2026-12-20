#!/usr/bin/env python3
"""Source-level checks for the offline match foundation; not a Unity runtime test."""
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT / path).read_text(encoding="utf-8")
rules=read("Assets/_Project/Scripts/Match/CSMMatchTypes.cs")
manager=read("Assets/_Project/Scripts/Match/CSMMatchManager.cs")
player=read("Assets/_Project/Scripts/Match/CSMMatchPlayer.cs")
bomb=read("Assets/_Project/Scripts/Match/CSMBombObjective.cs")
hostage=read("Assets/_Project/Scripts/Match/CSMHostage.cs")
buy=read("Assets/_Project/Scripts/Match/CSMBuyItem.cs")
buy_zone=read("Assets/_Project/Scripts/Match/CSMBuyZone.cs")
dust2_builder=read("Assets/_Project/Editor/CSMDust2GameplayLayoutBuilder.cs")
expected=("roundsToWin=16","roundsPerSide=15","freezeTimeSeconds=6","buyTimeSeconds=90","roundTimeSeconds=300","bombTimerSeconds=45","defuseSeconds=10","startingMoney=800","maximumMoney=16000","lossBonusStart=1400","lossBonusStep=500","lossBonusMaximum=3400")
for token in expected:
    assert token in rules, f"Missing CS match rule default: {token}"
for token in ("RegisterPlayer","StartMatch","StartNextRound","SwitchSides","CanBuy","TryInteract","CheckElimination","EndRound","BombPlanted","HostagesRescued","MatchWinner"):
    assert token in manager, f"Match manager missing {token}"
assert "SetRoundManaged" in read("Assets/_Project/Scripts/Combat/CSMHealthArmor.cs")
for token in ("HasBomb","TryBuyWeapon","TryBuyArmor","TryBuyDefuseKit","RecordKill","RecordDeath","LossBonus"):
    assert token in player, f"Player match state missing {token}"
for token in ("TryPlant","TryDefuse","BombTimer","DefuseRoutine","ResetObjective","site.Contains(player.CollisionCenter)","player.CollisionCenter"):
    assert token in bomb, f"Bomb objective missing {token}"
for token in ("TryRescue","escorter","MovePosition","ResetHostage"):
    assert token in hostage, f"Hostage escort missing {token}"
for token in ("CSMBuyItemType","TryPurchase","ArmorAndHelmet","DefuseKit"):
    assert token in buy, f"Buy system missing {token}"
assert "roundNumber>=Mathf.Max(1,rules.roundsPerSide)*2" in manager
assert "stateTimer=rules.roundTimeSeconds" in manager
assert "buyTimer=rules.buyTimeSeconds" in manager
assert "bomb==null||!bomb.IsPlanted" in manager
assert "SetMovementLocked" in player
for token in ("CSMTeam team=CSMTeam.None", "public CSMTeam Team=>team", "p.Team==team"):
    assert token in buy_zone, f"Team-specific buy-zone behavior missing {token}"
for token in ('record.team == "CounterTerrorists"', 'record.team == "Terrorists"'):
    assert token in dust2_builder, f"Dust2 team buy-zone assignment missing {token}"
for token in ("CreateBombObjective", 'FindProperty("bomb")', 'FindProperty("match")', "ValidateReferenceArray", "HasExistingReferences", "Refusing to overwrite them"):
    assert token in dust2_builder, f"Dust2 C4 objective wiring or validation missing {token}"
print("Offline match source checks passed.")
print("Unity compilation, Play Mode, and live gameplay are not tested by this script.")
