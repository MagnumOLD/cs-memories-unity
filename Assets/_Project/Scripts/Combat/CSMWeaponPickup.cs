using UnityEngine;
namespace CounterStrikeMemories.Combat {
 [RequireComponent(typeof(Collider))] public sealed class CSMWeaponPickup : MonoBehaviour {
  [SerializeField] CSMWeaponDefinition definition;
  [SerializeField] int magazineAmmo=-1,reserveAmmo=-1;
  public CSMWeaponDefinition Definition=>definition;
  public int MagazineAmmo=>magazineAmmo<0&&definition!=null?definition.MagazineCapacity:magazineAmmo;
  public int ReserveAmmo=>reserveAmmo<0&&definition!=null?definition.StartingReserveAmmo:reserveAmmo;
  public void Configure(CSMWeaponDefinition weapon,int clip,int reserve){definition=weapon;magazineAmmo=clip;reserveAmmo=reserve;}
  void OnValidate(){Collider c=GetComponent<Collider>();if(c!=null)c.isTrigger=true;}
 }
}