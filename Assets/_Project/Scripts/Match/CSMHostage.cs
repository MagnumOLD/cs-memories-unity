using UnityEngine;
namespace CounterStrikeMemories.Match {
 [RequireComponent(typeof(Collider),typeof(Rigidbody))] public sealed class CSMHostage:MonoBehaviour {
  [SerializeField] CSMMatchManager match;[SerializeField,Min(.1f)]float rescueRange=2f;
  bool rescued,escorting;CSMMatchPlayer escorter;Rigidbody body;Vector3 startPosition;
  public bool IsRescued=>rescued;
  void Awake(){body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;GetComponent<Collider>().isTrigger=false;startPosition=transform.position;}
  void FixedUpdate(){
   if(!escorting)return;
   if(escorter==null||!escorter.IsAlive){escorter=null;escorting=false;return;}
   Vector3 target=escorter.transform.position-escorter.transform.forward*.9f;target.y=transform.position.y;
   body.MovePosition(Vector3.MoveTowards(transform.position,target,2.2f*Time.fixedDeltaTime));
  }
  public bool TryRescue(CSMMatchPlayer player){
   if(rescued||escorting||player==null||player.Team!=CSMTeam.CounterTerrorists||!player.IsAlive||Vector3.Distance(player.transform.position,transform.position)>rescueRange)return false;
   escorting=true;escorter=player;return true;
  }
  public void Rescue(){if(!escorting||rescued)return;rescued=true;escorting=false;match.OnHostageRescued(escorter);}
  public void ResetHostage(){rescued=escorting=false;escorter=null;body.position=startPosition;}
 }
}