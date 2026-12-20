using UnityEngine;
namespace CounterStrikeMemories.Combat {
 public enum CSMWeaponSlot { Primary, Secondary }
 [CreateAssetMenu(menuName="Counter-Strike Memories/Weapon Definition", fileName="Weapon_")]
 public sealed class CSMWeaponDefinition : ScriptableObject {
  [SerializeField] string weaponId="weapon";
  [SerializeField] CSMWeaponSlot slot;
  [SerializeField] bool automatic=true;
  [SerializeField,Min(1f)] float roundsPerMinute=600f;
  [SerializeField,Min(0f)] float damage=36f;
  [SerializeField,Min(1f)] float rangeGoldSrcUnits=8192f;
  [SerializeField,Min(0f)] float standingSpreadDegrees=0.1f, movingSpreadDegrees=1f, airborneSpreadDegrees=2f;
  [SerializeField,Min(0f)] float crouchedSpreadMultiplier=0.8f;
  [SerializeField,Min(0f)] float recoilPitch=1f, recoilYaw=0.25f;
  [SerializeField,Min(1)] int magazineCapacity=30;
  [SerializeField,Min(0)] int startingReserveAmmo=90, maximumReserveAmmo=90;
  [SerializeField,Min(0.1f)] float reloadSeconds=2.4f;
  [SerializeField] CSMWeaponPickup pickupPrefab;
  public string WeaponId=>weaponId; public CSMWeaponSlot Slot=>slot; public bool Automatic=>automatic;
  public float SecondsPerShot=>60f/Mathf.Max(1f,roundsPerMinute);
  public float Damage=>damage;
  public float RangeMeters=>rangeGoldSrcUnits*CounterStrikeMemories.Player.GoldSrcMovementConstants.MetersPerUnit;
  public float StandingSpreadDegrees=>standingSpreadDegrees; public float MovingSpreadDegrees=>movingSpreadDegrees;
  public float AirborneSpreadDegrees=>airborneSpreadDegrees; public float CrouchedSpreadMultiplier=>crouchedSpreadMultiplier;
  public float RecoilPitch=>recoilPitch; public float RecoilYaw=>recoilYaw;
  public int MagazineCapacity=>magazineCapacity; public int StartingReserveAmmo=>Mathf.Min(startingReserveAmmo,maximumReserveAmmo);
  public int MaximumReserveAmmo=>maximumReserveAmmo; public float ReloadSeconds=>reloadSeconds;
  public CSMWeaponPickup PickupPrefab=>pickupPrefab;
 }
}