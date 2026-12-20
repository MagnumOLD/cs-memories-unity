using UnityEngine;
namespace CounterStrikeMemories.Match {
 [RequireComponent(typeof(Collider),typeof(Rigidbody))] public sealed class CSMHostage:MonoBehaviour {
  [SerializeField] CSMMatchManager match;[SerializeField,Min(.1f)] float rescueRange=2f;bool rescued;public bool IsRescued=>rescued;
  public bool TryRescue(CSMMatchPlayer p){if(rescued||p==null||p.Team!=CSMTeam.CounterTerrorists||!p.IsAlive||Vector3.Distance(p.transform.position,transform.position)>rescueRange)return false;rescued=true;match.OnHostageRescued(p);return true;}
  public void ResetHostage(){rescued=false;}
 }
}