using System.Collections;
using UnityEngine;
namespace CounterStrikeMemories.Match {
 public sealed class CSMBombObjective:MonoBehaviour {
  [SerializeField] CSMMatchManager match;[SerializeField] GameObject bombVisual;[SerializeField,Min(.1f)]float interactionRange=2.2f;
  bool planted,defusing;Coroutine timerRoutine,defuseRoutine;public bool IsPlanted=>planted;
  void Awake(){if(bombVisual!=null)bombVisual.SetActive(false);}
  public bool TryPlant(CSMMatchPlayer player,CSMBombSite site){
   if(planted||player==null||!player.HasBomb||player.Team!=CSMTeam.Terrorists||!player.IsAlive||site==null||Vector3.Distance(player.transform.position,site.transform.position)>interactionRange)return false;
   planted=true;transform.position=site.transform.position;if(bombVisual!=null)bombVisual.SetActive(true);match.OnBombPlanted(player);timerRoutine=StartCoroutine(BombTimer());return true;
  }
  public bool TryDefuse(CSMMatchPlayer player){
   if(!planted||defusing||player==null||player.Team!=CSMTeam.CounterTerrorists||!player.IsAlive||Vector3.Distance(player.transform.position,transform.position)>interactionRange)return false;
   defusing=true;defuseRoutine=StartCoroutine(DefuseRoutine(player));return true;
  }
  IEnumerator BombTimer(){yield return new WaitForSeconds(match.Rules.bombTimerSeconds);if(planted)match.EndRound(CSMTeam.Terrorists,CSMRoundEndReason.BombExploded);}
  IEnumerator DefuseRoutine(CSMMatchPlayer player){
   float duration=match.HasDefuseKit(player)?match.Rules.defuseSeconds*.5f:match.Rules.defuseSeconds,elapsed=0f;
   while(elapsed<duration){if(!player.IsAlive||Vector3.Distance(player.transform.position,transform.position)>interactionRange){defusing=false;defuseRoutine=null;yield break;}elapsed+=Time.deltaTime;yield return null;}
   if(planted&&player.IsAlive){planted=false;if(bombVisual!=null)bombVisual.SetActive(false);match.OnBombDefused(player);match.EndRound(CSMTeam.CounterTerrorists,CSMRoundEndReason.BombDefused);}
   defusing=false;defuseRoutine=null;
  }
  void StopRoutines(){if(timerRoutine!=null)StopCoroutine(timerRoutine);if(defuseRoutine!=null)StopCoroutine(defuseRoutine);timerRoutine=defuseRoutine=null;}
  public void ResetObjective(){StopRoutines();planted=defusing=false;if(bombVisual!=null)bombVisual.SetActive(false);}
  public void NotifyRoundEnded(){StopRoutines();defusing=false;}
 }
}