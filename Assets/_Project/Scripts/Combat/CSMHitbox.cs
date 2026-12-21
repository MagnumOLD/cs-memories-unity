using UnityEngine;
namespace CounterStrikeMemories.Combat {
 public enum CSMHitRegion { Generic, Head, Chest, Stomach, Arm, Leg }
 [DisallowMultipleComponent] public sealed class CSMHitbox : MonoBehaviour {
  [SerializeField] CSMHitRegion region=CSMHitRegion.Generic;
  [SerializeField,Min(0f)] float damageMultiplier=1f;
  public CSMHitRegion Region=>region; public float DamageMultiplier=>damageMultiplier;
  public bool IsHead=>region==CSMHitRegion.Head;
  public void Initialize(CSMHitRegion hitRegion,float multiplier=1f){region=hitRegion;damageMultiplier=Mathf.Max(0f,multiplier);}
 }
}