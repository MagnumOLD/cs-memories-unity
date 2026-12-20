using UnityEngine;
namespace CounterStrikeMemories.Match {
 [RequireComponent(typeof(Collider))] public sealed class CSMHostageRescueZone:MonoBehaviour {
  void Awake(){GetComponent<Collider>().isTrigger=true;}
  void OnTriggerEnter(Collider other){var hostage=other.GetComponentInParent<CSMHostage>();if(hostage!=null)hostage.Rescue();}
 }
}