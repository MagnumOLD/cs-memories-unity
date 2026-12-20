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
expected=("roundsToWin=16","roundsPerSide=15","freezeTimeSeconds=6","buyTimeSeconds=90","roundTimeSeconds=300","bombTimerSeconds=45","defuseSeconds=10","startingMoney=800","maximumMoney=16000","lossBonusStart=1400","lossBonusStep=500","lossBonusMaximum=3400")
for token in expected:
    assert token in rules, f"Missing CS match rule default: {token}"
for token in ("RegisterPlayer","StartMatch","StartNextRound","SwitchSides","CanBuy","TryInteract","CheckElimination","EndRound","BombPlanted","HostagesRescued","MatchWinner"):
    assert token in manager, f"Match manager missing {token}"
assert "SetRoundManaged" in read("Assets/_Project/Scripts/Combat/CSMHealthArmor.cs")
for token in ("HasBomb","TryBuyWeapon","TryBuyArmor","TryBuyDefuseKit","RecordKill","RecordDeath","LossBonus"):
    assert token in player, f"Player match state missing {token}"
for token in ("TryPlant","TryDefuse","BombTimer","DefuseRoutine","ResetObjective"):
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
print("Offline match source checks passed.")
print("Unity compilation, Play Mode, and live gameplay are not tested by this script.")
