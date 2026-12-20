using System.Collections;
using UnityEngine;
namespace CounterStrikeMemories.Match {
 public sealed class CSMBombObjective:MonoBehaviour {
  [SerializeField] CSMMatchManager match;[SerializeField,Min(0.1f)] float interactionRange=2.2f;
  bool planted,defusing;Coroutine timerRoutine,defuseRoutine;public bool IsPlanted=>planted;
  public bool TryPlant(CSMMatchPlayer p,CSMBombSite site){if(planted||p==null||!p.HasBomb||p.Team!=CSMTeam.Terrorists||!p.IsAlive||site==null||Vector3.Distance(p.transform.position,site.transform.position)>interactionRange)return false;planted=true;transform.position=site.transform.position;match.OnBombPlanted(p);timerRoutine=StartCoroutine(BombTimer());return true;}
  public bool TryDefuse(CSMMatchPlayer p){if(!planted||defusing||p==null||p.Team!=CSMTeam.CounterTerrorists||!p.IsAlive||Vector3.Distance(p.transform.position,transform.position)>interactionRange)return false;defusing=true;defuseRoutine=StartCoroutine(DefuseRoutine(p));return true;}
  IEnumerator BombTimer(){yield return new WaitForSeconds(match.Rules.bombTimerSeconds);if(planted)match.EndRound(CSMTeam.Terrorists,CSMRoundEndReason.BombExploded);}
  IEnumerator DefuseRoutine(CSMMatchPlayer p){float t=match.HasDefuseKit(p)?match.Rules.defuseSeconds*.5f:match.Rules.defuseSeconds;yield return new WaitForSeconds(t);if(planted&&p.IsAlive){planted=false;match.OnBombDefused(p);match.EndRound(CSMTeam.CounterTerrorists,CSMRoundEndReason.BombDefused);}defusing=false;defuseRoutine=null;}
  void StopRoutines(){if(timerRoutine!=null)StopCoroutine(timerRoutine);if(defuseRoutine!=null)StopCoroutine(defuseRoutine);timerRoutine=defuseRoutine=null;}
  public void ResetObjective(){StopRoutines();planted=defusing=false;}public void NotifyRoundEnded(){StopRoutines();defusing=false;}
 }
}