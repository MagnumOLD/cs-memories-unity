using System.Collections.Generic;
using UnityEngine;
namespace CounterStrikeMemories.Match {
 [RequireComponent(typeof(Collider))] public sealed class CSMBuyZone:MonoBehaviour {
  readonly HashSet<CSMMatchPlayer> occupants=new HashSet<CSMMatchPlayer>();
  void Awake(){GetComponent<Collider>().isTrigger=true;}
  void OnTriggerEnter(Collider c){var p=c.GetComponentInParent<CSMMatchPlayer>();if(p!=null)occupants.Add(p);}
  void OnTriggerExit(Collider c){var p=c.GetComponentInParent<CSMMatchPlayer>();if(p!=null)occupants.Remove(p);}
  public bool Contains(CSMMatchPlayer p)=>p!=null&&occupants.Contains(p);
 }
}