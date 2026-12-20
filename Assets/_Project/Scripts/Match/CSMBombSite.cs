using UnityEngine;
namespace CounterStrikeMemories.Match {
 [RequireComponent(typeof(Collider))] public sealed class CSMBombSite:MonoBehaviour {
  [SerializeField] string siteId="A";public string SiteId=>siteId;
  void Awake(){GetComponent<Collider>().isTrigger=true;}
  public bool Contains(Vector3 point)=>GetComponent<Collider>().bounds.Contains(point);
 }
}