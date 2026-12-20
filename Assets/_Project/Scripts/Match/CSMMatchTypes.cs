using UnityEngine;
namespace CounterStrikeMemories.Match {
 public enum CSMTeam { None, Terrorists, CounterTerrorists }
 public enum CSMRoundState { Waiting, FreezeTime, Live, RoundOver, MatchOver }
 public enum CSMRoundEndReason { TeamEliminated, BombExploded, BombDefused, HostagesRescued, TimeExpired, Draw }
 [CreateAssetMenu(menuName="Counter-Strike Memories/Match Rules",fileName="CSMMatchRules")]
 public sealed class CSMMatchRules : ScriptableObject {
  [Min(1)] public int roundsToWin=16,roundsPerSide=15;
  [Min(0)] public int freezeTimeSeconds=6,buyTimeSeconds=90;
  [Min(1)] public int roundTimeSeconds=115,bombTimerSeconds=35,defuseSeconds=10;
  [Min(0)] public int startingMoney=800,maximumMoney=16000,lossBonusStart=1400,lossBonusStep=500,lossBonusMaximum=3400;
  [Min(0)] public int winBonus=3250,bombPlantBonus=300,bombDefuseBonus=300,hostageRescueBonus=1000,killReward=300;
 }
}