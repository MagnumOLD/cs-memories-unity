using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CounterStrikeMemories.Player;
namespace CounterStrikeMemories.Combat {
 [DisallowMultipleComponent] public sealed class CSMWeaponController : MonoBehaviour {
  [System.Serializable] sealed class WeaponState {
   public CSMWeaponDefinition definition; public int magazine,reserve;
   public WeaponState(CSMWeaponDefinition d,int clip,int ammo){definition=d;magazine=Mathf.Clamp(clip,0,d.MagazineCapacity);reserve=Mathf.Clamp(ammo,0,d.MaximumReserveAmmo);}
  }
  [SerializeField] Camera playerCamera; [SerializeField] Transform playerRoot;
  [SerializeField] LayerMask hitMask=Physics.DefaultRaycastLayers;
  [SerializeField] CSMWeaponDefinition startingPrimary,startingSecondary;
  [SerializeField,Min(0.5f)] float interactionDistance=2.5f;
  readonly List<WeaponState> inventory=new List<WeaponState>(2);
  readonly RaycastHit[] hitBuffer=new RaycastHit[32];
  WeaponState activeWeapon; float nextFireTime; Coroutine reloadRoutine;
  public string ActiveWeaponId=>activeWeapon!=null?activeWeapon.definition.WeaponId:string.Empty;
  public int MagazineAmmo=>activeWeapon!=null?activeWeapon.magazine:0;
  public int ReserveAmmo=>activeWeapon!=null?activeWeapon.reserve:0;
  public bool IsReloading=>reloadRoutine!=null;
  void Awake(){
   if(playerCamera==null)playerCamera=GetComponentInChildren<Camera>(); if(playerRoot==null)playerRoot=transform;
   AddStarting(startingPrimary);AddStarting(startingSecondary);SelectSlot(CSMWeaponSlot.Primary);
   if(activeWeapon==null)SelectSlot(CSMWeaponSlot.Secondary);
  }
  void Update(){
   if(playerCamera==null)return;
   if(Input.GetKeyDown(KeyCode.Alpha1))SelectSlot(CSMWeaponSlot.Primary);
   if(Input.GetKeyDown(KeyCode.Alpha2))SelectSlot(CSMWeaponSlot.Secondary);
   if(Input.GetKeyDown(KeyCode.R))BeginReload();
   if(Input.GetKeyDown(KeyCode.E))TryPickup();
   if(Input.GetKeyDown(KeyCode.G))DropActiveWeapon();
   if(activeWeapon==null||reloadRoutine!=null)return;
   if(activeWeapon.definition.Automatic?Input.GetMouseButton(0):Input.GetMouseButtonDown(0))TryFire();
  }
  void AddStarting(CSMWeaponDefinition d){if(d!=null&&FindSlot(d.Slot)==null)inventory.Add(new WeaponState(d,d.MagazineCapacity,d.StartingReserveAmmo));}
  WeaponState FindSlot(CSMWeaponSlot slot){return inventory.Find(w=>w.definition.Slot==slot);}
  void SelectSlot(CSMWeaponSlot slot){WeaponState selected=FindSlot(slot);if(selected==null||selected==activeWeapon)return;CancelReload();activeWeapon=selected;nextFireTime=Time.time+0.15f;}
  void TryFire(){
   CSMWeaponDefinition w=activeWeapon.definition;if(Time.time<nextFireTime||activeWeapon.magazine<=0)return;
   activeWeapon.magazine--;nextFireTime=Time.time+w.SecondsPerShot;
   CharacterController cc=GetComponent<CharacterController>();bool airborne=cc!=null&&!cc.isGrounded;
   bool crouched=Input.GetKey(KeyCode.LeftControl);Vector3 velocity=cc!=null?cc.velocity:Vector3.zero;
   float spread=airborne?w.AirborneSpreadDegrees:(velocity.sqrMagnitude>0.04f?w.MovingSpreadDegrees:w.StandingSpreadDegrees);
   if(crouched&&!airborne&&velocity.sqrMagnitude<=0.04f)spread*=w.CrouchedSpreadMultiplier;
   Vector2 jitter=Random.insideUnitCircle*Mathf.Tan(spread*Mathf.Deg2Rad);
   Vector3 dir=(playerCamera.transform.forward+playerCamera.transform.right*jitter.x+playerCamera.transform.up*jitter.y).normalized;
   FireRay(playerCamera.transform.position,dir,w);ApplyRecoil(w);
  }
  void FireRay(Vector3 origin,Vector3 direction,CSMWeaponDefinition weapon){
   int count=Physics.RaycastNonAlloc(origin,direction,hitBuffer,weapon.RangeMeters,hitMask,QueryTriggerInteraction.Ignore);
   int nearest=-1;float distance=float.MaxValue;
   for(int i=0;i<count;i++){RaycastHit h=hitBuffer[i];if(h.collider==null||h.collider.transform==transform||h.collider.transform.IsChildOf(transform))continue;if(h.distance<distance){distance=h.distance;nearest=i;}}
   if(nearest<0)return;
   RaycastHit hit=hitBuffer[nearest];CSMHitbox box=hit.collider.GetComponent<CSMHitbox>();if(box==null)box=hit.collider.GetComponentInParent<CSMHitbox>();
   CSMHealthArmor target=hit.collider.GetComponentInParent<CSMHealthArmor>();if(target!=null)target.ApplyDamage(weapon.Damage,box);
   CSMBulletImpactSurface surface=hit.collider.GetComponent<CSMBulletImpactSurface>();if(surface==null)surface=hit.collider.GetComponentInParent<CSMBulletImpactSurface>();if(surface!=null)surface.SpawnImpact(hit);
  }
  void ApplyRecoil(CSMWeaponDefinition w){
   CSMPlayerController movement=GetComponent<CSMPlayerController>();
   if(movement!=null)movement.ApplyWeaponRecoil(w.RecoilPitch,w.RecoilYaw);
   else if(playerRoot!=null)playerRoot.Rotate(Vector3.up,Random.Range(-w.RecoilYaw,w.RecoilYaw),Space.Self);
  }
  void BeginReload(){if(activeWeapon==null||reloadRoutine!=null||activeWeapon.magazine>=activeWeapon.definition.MagazineCapacity||activeWeapon.reserve<=0)return;reloadRoutine=StartCoroutine(ReloadRoutine(activeWeapon));}
  IEnumerator ReloadRoutine(WeaponState state){
   yield return new WaitForSeconds(state.definition.ReloadSeconds);
   if(state==activeWeapon){int amount=Mathf.Min(state.definition.MagazineCapacity-state.magazine,state.reserve);state.magazine+=amount;state.reserve-=amount;}
   reloadRoutine=null;
  }
  void CancelReload(){if(reloadRoutine!=null){StopCoroutine(reloadRoutine);reloadRoutine=null;}}
  void TryPickup(){
   if(!Physics.Raycast(playerCamera.transform.position,playerCamera.transform.forward,out RaycastHit hit,interactionDistance,hitMask,QueryTriggerInteraction.Collide))return;
   CSMWeaponPickup pickup=hit.collider.GetComponent<CSMWeaponPickup>();if(pickup==null)pickup=hit.collider.GetComponentInParent<CSMWeaponPickup>();
   if(pickup==null||pickup.Definition==null)return;
   CSMWeaponDefinition d=pickup.Definition;WeaponState old=FindSlot(d.Slot);
   if(old!=null&&old.definition==d){old.reserve=Mathf.Min(d.MaximumReserveAmmo,old.reserve+pickup.ReserveAmmo);old.magazine=Mathf.Min(d.MagazineCapacity,old.magazine+pickup.MagazineAmmo);Destroy(pickup.gameObject);return;}
   if(old!=null){inventory.Remove(old);DropState(old,transform.position+transform.forward*0.8f);}
   WeaponState acquired=new WeaponState(d,pickup.MagazineAmmo,pickup.ReserveAmmo);inventory.Add(acquired);Destroy(pickup.gameObject);SelectSlot(d.Slot);
  }
  void DropActiveWeapon(){
   if(activeWeapon==null||activeWeapon.definition.PickupPrefab==null)return;
   WeaponState dropped=activeWeapon;inventory.Remove(dropped);activeWeapon=null;CancelReload();
   DropState(dropped,playerCamera.transform.position+playerCamera.transform.forward*0.8f);
   if(inventory.Count>0)activeWeapon=inventory[0];
  }
  void DropState(WeaponState state,Vector3 position){
   if(state.definition.PickupPrefab==null)return;
   CSMWeaponPickup item=Instantiate(state.definition.PickupPrefab,position,Quaternion.identity);
   item.Configure(state.definition,state.magazine,state.reserve);
  }
 }
}