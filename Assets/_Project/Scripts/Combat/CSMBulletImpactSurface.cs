using UnityEngine;
namespace CounterStrikeMemories.Combat {
 public sealed class CSMBulletImpactSurface : MonoBehaviour {
  [SerializeField] GameObject impactPrefab;
  public void SpawnImpact(RaycastHit hit) {
   if(impactPrefab!=null)Instantiate(impactPrefab,hit.point+hit.normal*0.002f,Quaternion.LookRotation(hit.normal),hit.collider.transform);
  }
 }
}