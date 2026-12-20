using System.Collections.Generic;
using UnityEngine;
using CounterStrikeMemories.Combat;
namespace CounterStrikeMemories.Match {
 [DisallowMultipleComponent] public sealed class CSMMatchManager:MonoBehaviour {
  [SerializeField] CSMMatchRules rules;[SerializeField]CSMBombObjective bomb;[SerializeField]CSMHostage[] hostages;[SerializeField]CSMBuyZone[] buyZones;[SerializeField]CSMBombSite[] bombSites;[SerializeField]CSMSpawnPoint[] spawnPoints;[SerializeField]bool autoStart=true;
  readonly List<CSMMatchPlayer> players=new List<CSMMatchPlayer>();readonly Dictionary<CSMMatchPlayer,bool> defuseKits=new Dictionary<CSMMatchPlayer,bool>();
  float stateTimer,buyTimer;int terroristScore,counterScore,roundNumber;CSMRoundState state=CSMRoundState.Waiting;
  public CSMMatchRules Rules=>rules;public CSMRoundState State=>state;public int TerroristScore=>terroristScore;public int CounterTerroristScore=>counterScore;public int RoundNumber=>roundNumber;public float RemainingTime=>Mathf.Max(0,stateTimer);public float BuyTimeRemaining=>Mathf.Max(0,buyTimer);public IReadOnlyList<CSMMatchPlayer> Players=>players;
  void Start(){foreach(var p in FindObjectsByType<CSMMatchPlayer>(FindObjectsSortMode.None)){p.Configure(this,p.Team);RegisterPlayer(p);}if(autoStart)StartMatch();}
  void Update(){
   if(state!=CSMRoundState.FreezeTime&&state!=CSMRoundState.Live)return;
   if(buyTimer>0)buyTimer-=Time.deltaTime;
   if(state==CSMRoundState.FreezeTime){stateTimer-=Time.deltaTime;if(stateTimer<=0){state=CSMRoundState.Live;stateTimer=rules.roundTimeSeconds;foreach(var p in players)p.SetFrozen(false);}}
   else if(stateTimer>0)stateTimer-=Time.deltaTime;
   if(state==CSMRoundState.Live&&stateTimer<=0&&(bomb==null||!bomb.IsPlanted))EndRound(CSMTeam.CounterTerrorists,CSMRoundEndReason.TimeExpired);
  }
  public void RegisterPlayer(CSMMatchPlayer p){if(p==null||players.Contains(p))return;players.Add(p);if(p.Team==CSMTeam.None)p.AssignTeam(CountTeam(CSMTeam.Terrorists)<=CountTeam(CSMTeam.CounterTerrorists)?CSMTeam.Terrorists:CSMTeam.CounterTerrorists);if(p.Health!=null)p.Health.Died+=OnPlayerDied;if(state==CSMRoundState.Live||state==CSMRoundState.FreezeTime)p.SetFrozen(true);}
  public void UnregisterPlayer(CSMMatchPlayer p){if(p==null)return;if(p.Health!=null)p.Health.Died-=OnPlayerDied;players.Remove(p);defuseKits.Remove(p);}
  int CountTeam(CSMTeam t){int n=0;foreach(var p in players)if(p!=null&&p.Team==t)n++;return n;}
  public void StartMatch(){if(rules==null){Debug.LogError("CSMMatchManager requires a CSMMatchRules asset.",this);return;}CancelInvoke(nameof(StartNextRound));terroristScore=counterScore=roundNumber=0;foreach(var p in players){p.ResetStats();p.SetMoney(rules.startingMoney);}StartNextRound();}
  void StartNextRound(){
   if(rules==null)return;if(terroristScore>=rules.roundsToWin||counterScore>=rules.roundsToWin){state=CSMRoundState.MatchOver;foreach(var p in players)p.SetFrozen(true);return;}
   roundNumber++;if(roundNumber>1&&(roundNumber-1)%rules.roundsPerSide==0)SwitchSides();
   if(bomb!=null)bomb.ResetObjective();foreach(var h in hostages)if(h!=null)h.ResetHostage();defuseKits.Clear();
   state=CSMRoundState.FreezeTime;stateTimer=rules.freezeTimeSeconds;buyTimer=rules.buyTimeSeconds;CSMMatchPlayer carrier=null;
   foreach(var p in players){if(p==null)continue;p.PrepareForRound(FindSpawn(p.Team));if(p.Team==CSMTeam.Terrorists&&carrier==null)carrier=p;}
   if(carrier!=null)carrier.SetBomb(true);
   if(stateTimer<=0){state=CSMRoundState.Live;stateTimer=rules.roundTimeSeconds;foreach(var p in players)p.SetFrozen(false);}
  }
  CSMSpawnPoint FindSpawn(CSMTeam team){var list=new List<CSMSpawnPoint>();foreach(var s in spawnPoints)if(s!=null&&s.Team==team)list.Add(s);return list.Count==0?null:list[Random.Range(0,list.Count)];}
  void SwitchSides(){foreach(var p in players)if(p!=null)p.AssignTeam(p.Team==CSMTeam.Terrorists?CSMTeam.CounterTerrorists:(p.Team==CSMTeam.CounterTerrorists?CSMTeam.Terrorists:CSMTeam.None));}
  public bool CanBuy(CSMMatchPlayer p){if(p==null||(state!=CSMRoundState.FreezeTime&&state!=CSMRoundState.Live)||buyTimer<=0)return false;if(buyZones==null||buyZones.Length==0)return false;foreach(var z in buyZones)if(z!=null&&z.Contains(p))return true;return false;}
  public void SetDefuseKit(CSMMatchPlayer p,bool value){defuseKits[p]=value;}public bool HasDefuseKit(CSMMatchPlayer p)=>defuseKits.TryGetValue(p,out bool value)&&value;
  public void OnBombPlanted(CSMMatchPlayer p){if(p!=null){p.SetBomb(false);p.AddMoney(rules.bombPlantBonus);}}
  public void OnBombDefused(CSMMatchPlayer p){if(p!=null)p.AddMoney(rules.bombDefuseBonus);}
  public void OnHostageRescued(CSMMatchPlayer p){if(p!=null)p.AddMoney(rules.hostageRescueBonus);int total=0,rescued=0;foreach(var h in hostages)if(h!=null){total++;if(h.IsRescued)rescued++;}if(total>0&&rescued==total)EndRound(CSMTeam.CounterTerrorists,CSMRoundEndReason.HostagesRescued);}
  public void TryInteract(CSMMatchPlayer p){
   if(p==null||!p.IsAlive||state!=CSMRoundState.Live)return;
   if(rules.objectiveMode==CSMObjectiveMode.BombDefusal&&p.Team==CSMTeam.Terrorists&&p.HasBomb&&bomb!=null){foreach(var s in bombSites)if(s!=null&&s.Contains(p.transform.position)&&bomb.TryPlant(p,s))return;}
   if(rules.objectiveMode==CSMObjectiveMode.BombDefusal&&p.Team==CSMTeam.CounterTerrorists&&bomb!=null&&bomb.IsPlanted&&bomb.TryDefuse(p))return;
   if(p.Team==CSMTeam.CounterTerrorists)foreach(var h in hostages)if(h!=null&&h.TryRescue(p))return;
  }
  void OnPlayerDied(CSMHealthArmor victim,CSMMatchPlayer attacker){
   var dead=victim!=null?victim.GetComponent<CSMMatchPlayer>():null;if(dead==null)return;bool carried=dead.HasBomb;dead.RecordDeath();
   if(attacker!=null&&attacker.Team!=dead.Team&&attacker.Team!=CSMTeam.None)attacker.RecordKill();
   if(carried)foreach(var p in players)if(p!=null&&p!=dead&&p.Team==CSMTeam.Terrorists&&p.IsAlive){p.SetBomb(true);break;}
   CheckElimination();
  }
  void CheckElimination(){if(state!=CSMRoundState.Live)return;bool t=false,ct=false;foreach(var p in players)if(p!=null&&p.IsAlive){if(p.Team==CSMTeam.Terrorists)t=true;else if(p.Team==CSMTeam.CounterTerrorists)ct=true;}if(!t&&ct)EndRound(CSMTeam.CounterTerrorists,CSMRoundEndReason.TeamEliminated);else if(!ct&&t)EndRound(CSMTeam.Terrorists,CSMRoundEndReason.TeamEliminated);else if(!t&&!ct)EndRound(CSMTeam.None,CSMRoundEndReason.Draw);}
  public void EndRound(CSMTeam winner,CSMRoundEndReason reason){
   if(state!=CSMRoundState.Live&&state!=CSMRoundState.FreezeTime)return;state=CSMRoundState.RoundOver;if(bomb!=null)bomb.NotifyRoundEnded();
   if(winner==CSMTeam.Terrorists)terroristScore++;else if(winner==CSMTeam.CounterTerrorists)counterScore++;
   foreach(var p in players){if(p==null)continue;p.SetFrozen(true);if(winner==CSMTeam.None)p.RecordRoundLoss();else if(p.Team==winner){p.RecordRoundWin();p.AddMoney(rules.winBonus);}else{p.RecordRoundLoss();p.AddMoney(p.LossBonus);}}
   CancelInvoke(nameof(StartNextRound));Invoke(nameof(StartNextRound),rules.roundRestartDelaySeconds);
  }
 }
}