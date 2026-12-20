using System.Collections.Generic;
using UnityEngine;
namespace CounterStrikeMemories.Match {
 [RequireComponent(typeof(Collider))] public sealed class CSMBuyZone:MonoBehaviour {
  [SerializeField] CSMTeam team=CSMTeam.None;
  readonly HashSet<CSMMatchPlayer> occupants=new HashSet<CSMMatchPlayer>();
  public CSMTeam Team=>team;
  void Awake(){GetComponent<Collider>().isTrigger=true;}
  void OnTriggerEnter(Collider c){var p=c.GetComponentInParent<CSMMatchPlayer>();if(p!=null)occupants.Add(p);}
  void OnTriggerExit(Collider c){var p=c.GetComponentInParent<CSMMatchPlayer>();if(p!=null)occupants.Remove(p);}
  public bool Contains(CSMMatchPlayer p)=>p!=null&&occupants.Contains(p)&&(team==CSMTeam.None||p.Team==team);
 }
}