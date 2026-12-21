using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CounterStrikeMemories.Player;
using CounterStrikeMemories.Match;
namespace CounterStrikeMemories.Combat {
 [DisallowMultipleComponent] public sealed class CSMWeaponController : MonoBehaviour {
  [System.Serializable] sealed class WeaponState {
   public CSMWeaponDefinition definition; public int magazine,reserve,shotsFired;
   public float accuracy,lastShotTime=-1f; public bool recoilDirectionRight=true;
   public WeaponState(CSMWeaponDefinition d,int clip,int ammo){definition=d;magazine=Mathf.Clamp(clip,0,d.MagazineCapacity);reserve=Mathf.Clamp(ammo,0,d.MaximumReserveAmmo);accuracy=d.InitialAccuracy;}
  }
  [SerializeField] Camera playerCamera; [SerializeField] Transform playerRoot;
  [SerializeField] LayerMask hitMask=Physics.DefaultRaycastLayers;
  [SerializeField] CSMWeaponDefinition startingPrimary,startingSecondary;
  [SerializeField,Min(0.5f)] float interactionDistance=2.5f;
  readonly List<WeaponState> inventory=new List<WeaponState>(2);
  readonly RaycastHit[] hitBuffer=new RaycastHit[32];
  WeaponState activeWeapon; float nextFireTime; Coroutine reloadRoutine; bool initialized,combatAllowed=true;
  public string ActiveWeaponId=>activeWeapon!=null?activeWeapon.definition.WeaponId:string.Empty;
  public int MagazineAmmo=>activeWeapon!=null?activeWeapon.magazine:0;
  public int ReserveAmmo=>activeWeapon!=null?activeWeapon.reserve:0;
  public bool IsReloading=>reloadRoutine!=null;
  public CSMWeaponDefinition ActiveWeaponDefinition=>activeWeapon!=null?activeWeapon.definition:null;
  public event System.Action<CSMWeaponDefinition> WeaponChanged;
  public event System.Action<CSMWeaponDefinition> WeaponFired;
  public event System.Action<CSMWeaponDefinition> ReloadStarted;
  public event System.Action<CSMWeaponDefinition> ReloadFinished;
  public event System.Action<CSMWeaponDefinition> ReloadCancelled;
  void Awake(){
   if(playerCamera==null)playerCamera=GetComponentInChildren<Camera>();if(playerRoot==null)playerRoot=transform;
   AddStarting(startingPrimary);AddStarting(startingSecondary);SelectSlot(CSMWeaponSlot.Primary);
   if(activeWeapon==null)SelectSlot(CSMWeaponSlot.Secondary);
  }
  void Start(){initialized=true;ApplyMovementSpeed();}
  void Update(){
   if(playerCamera==null||!combatAllowed)return;
   if(Input.GetKeyDown(KeyCode.Alpha1))SelectSlot(CSMWeaponSlot.Primary);
   if(Input.GetKeyDown(KeyCode.Alpha2))SelectSlot(CSMWeaponSlot.Secondary);
   if(Input.GetKeyDown(KeyCode.R))BeginReload();
   if(Input.GetKeyDown(KeyCode.E))TryPickup();
   if(Input.GetKeyDown(KeyCode.G))DropActiveWeapon();
   if(activeWeapon==null||reloadRoutine!=null)return;
   if(activeWeapon.definition.Automatic?Input.GetMouseButton(0):Input.GetMouseButtonDown(0))TryFire();
  }
  public void SetCombatAllowed(bool value){combatAllowed=value;if(!value)CancelReload();}
  public bool GiveWeapon(CSMWeaponDefinition definition){if(definition==null)return false;WeaponState old=FindSlot(definition.Slot);if(old!=null)inventory.Remove(old);var state=new WeaponState(definition,definition.MagazineCapacity,definition.StartingReserveAmmo);inventory.Add(state);SelectSlot(definition.Slot);return true;}
  public bool AddReserveAmmo(int amount){if(activeWeapon==null||amount<=0)return false;int before=activeWeapon.reserve;activeWeapon.reserve=Mathf.Min(activeWeapon.definition.MaximumReserveAmmo,before+amount);return activeWeapon.reserve>before;}
  public void ResetForRound(){
   CancelReload();
   nextFireTime=Time.time;
   combatAllowed=false;

   // A player who survived the previous round keeps their inventory.
   // A player who died has an empty inventory and receives the configured
   // starting loadout again (AK-47 for the current offline prototype).
   if(activeWeapon==null){
    AddStarting(startingPrimary);
    AddStarting(startingSecondary);
    SelectSlot(CSMWeaponSlot.Primary);
    if(activeWeapon==null)SelectSlot(CSMWeaponSlot.Secondary);
   }

   if(activeWeapon!=null){
    activeWeapon.accuracy=activeWeapon.definition.InitialAccuracy;
    activeWeapon.shotsFired=0;
    activeWeapon.lastShotTime=-1f;
   }
   ApplyMovementSpeed();
  }
  public void ClearInventory(){CancelReload();inventory.Clear();activeWeapon=null;ApplyMovementSpeed();WeaponChanged?.Invoke(null);}
  public void DropAllWeapons(){
   CancelReload();
   int count=inventory.Count;
   for(int i=0;i<count;i++){
    Vector3 lateral=transform.right*((i-(count-1)*0.5f)*0.25f);
    Vector3 forward=transform.forward*(0.55f+i*0.2f);
    DropState(inventory[i],transform.position+Vector3.up*0.3f+forward+lateral);
   }
   inventory.Clear();
   activeWeapon=null;
   ApplyMovementSpeed();
   WeaponChanged?.Invoke(null);
  }
  void AddStarting(CSMWeaponDefinition d){if(d!=null&&FindSlot(d.Slot)==null)inventory.Add(new WeaponState(d,d.MagazineCapacity,d.StartingReserveAmmo));}
  WeaponState FindSlot(CSMWeaponSlot slot){return inventory.Find(w=>w.definition.Slot==slot);}
  void SelectSlot(CSMWeaponSlot slot){
   WeaponState selected=FindSlot(slot);if(selected==null||selected==activeWeapon)return;
   CancelReload();activeWeapon=selected;activeWeapon.accuracy=activeWeapon.definition.InitialAccuracy;activeWeapon.shotsFired=0;activeWeapon.lastShotTime=-1f;nextFireTime=Time.time+0.15f;if(initialized)ApplyMovementSpeed();WeaponChanged?.Invoke(activeWeapon.definition);
  }
  void ApplyMovementSpeed(){
   CSMPlayerController movement=GetComponent<CSMPlayerController>();
   if(movement!=null)movement.SetWeaponMaximumSpeed(activeWeapon!=null?activeWeapon.definition.MaximumPlayerSpeed:0f);
  }
  void TryFire(){
   WeaponState state=activeWeapon;CSMWeaponDefinition w=state.definition;
   if(Time.time<nextFireTime||state.magazine<=0)return;
   float elapsed=state.lastShotTime<0f?-1f:Time.time-state.lastShotTime;
   state.accuracy=w.RecoverAccuracy(state.accuracy,elapsed);
   CSMPlayerController movement=GetComponent<CSMPlayerController>();
   CharacterController cc=movement==null?GetComponent<CharacterController>():null;
   bool airborne=movement!=null?!movement.IsGroundedForGameplay:(cc!=null&&!cc.isGrounded);
   Vector3 velocity=movement!=null?movement.VelocityGoldSrcUnitsPerSecond:
      (cc!=null?cc.velocity*GoldSrcMovementConstants.UnitsPerMeter:Vector3.zero);
   velocity.y=0f;
   bool moving=velocity.magnitude>w.MovingThresholdGoldSrcUnits;
   bool movingForRecoil=velocity.sqrMagnitude>0.0001f;
   bool crouched=movement!=null?movement.IsCrouchedForGameplay:Input.GetKey(KeyCode.LeftControl);
   float spread=w.GetSpread(airborne,moving,crouched,state.accuracy);
   Vector2 jitter=Random.insideUnitCircle*spread;
   Vector3 direction=(playerCamera.transform.forward+playerCamera.transform.right*jitter.x+playerCamera.transform.up*jitter.y).normalized;
   state.magazine--;nextFireTime=Time.time+w.SecondsPerShot;
   FireRay(playerCamera.transform.position,direction,w);
   WeaponFired?.Invoke(w);
   if(state.lastShotTime>=0f&&elapsed>w.RecoilResetDelay)state.shotsFired=0;
   state.shotsFired++;state.accuracy=w.AdvanceAccuracyAfterShot(state.accuracy,state.shotsFired);
   ApplyRecoil(state,airborne,movingForRecoil,crouched);
   state.lastShotTime=Time.time;
  }
  void FireRay(Vector3 origin,Vector3 direction,CSMWeaponDefinition weapon){
   int count=Physics.RaycastNonAlloc(origin,direction,hitBuffer,weapon.RangeMeters,hitMask,QueryTriggerInteraction.Ignore);
   int nearest=-1;float distance=float.MaxValue;
   for(int i=0;i<count;i++){RaycastHit h=hitBuffer[i];if(h.collider==null||h.collider.transform==transform||h.collider.transform.IsChildOf(transform))continue;if(h.distance<distance){distance=h.distance;nearest=i;}}
   if(nearest<0)return;
   RaycastHit hit=hitBuffer[nearest];
   CSMHitbox box=hit.collider.GetComponent<CSMHitbox>();if(box==null)box=hit.collider.GetComponentInParent<CSMHitbox>();
   CSMHealthArmor target=hit.collider.GetComponentInParent<CSMHealthArmor>();
   if(target!=null){
    float distanceGoldSrc=GoldSrcMovementConstants.ToGoldSrcUnits(hit.distance);
    float falloff=Mathf.Pow(weapon.RangeModifier,distanceGoldSrc/500f);
    CSMMatchPlayer attacker=GetComponent<CSMMatchPlayer>();CSMMatchPlayer victim=target.GetComponent<CSMMatchPlayer>();
    if(attacker==null||victim==null||attacker.Team!=victim.Team||attacker.Team==CSMTeam.None)target.ApplyDamage(weapon.Damage*falloff,box,attacker);
   }
   CSMBulletImpactSurface surface=hit.collider.GetComponent<CSMBulletImpactSurface>();
   if(surface==null)surface=hit.collider.GetComponentInParent<CSMBulletImpactSurface>();
   if(surface!=null)surface.SpawnImpact(hit);
  }
  void ApplyRecoil(WeaponState state,bool airborne,bool moving,bool crouched){
   CSMRecoilProfile profile=state.definition.GetRecoilProfile(airborne,moving,crouched);
   int shots=state.shotsFired;
   float pitch=profile.upBase+(shots>1?shots*profile.upModifier:0f);
   float yaw=profile.lateralBase+(shots>1?shots*profile.lateralModifier:0f);
   if(profile.directionChangeChance>0&&Random.Range(0,profile.directionChangeChance+1)==0)
    state.recoilDirectionRight=!state.recoilDirectionRight;
   int direction=state.recoilDirectionRight?1:-1;
   CSMPlayerController movement=GetComponent<CSMPlayerController>();
   if(movement!=null)movement.ApplyWeaponRecoil(pitch,yaw,profile.upMaximum,profile.lateralMaximum,direction);
   else if(playerRoot!=null)playerRoot.Rotate(Vector3.up,direction*yaw,Space.Self);
  }
  void BeginReload(){if(activeWeapon==null||reloadRoutine!=null||activeWeapon.magazine>=activeWeapon.definition.MagazineCapacity||activeWeapon.reserve<=0)return;ReloadStarted?.Invoke(activeWeapon.definition);reloadRoutine=StartCoroutine(ReloadRoutine(activeWeapon));}
  IEnumerator ReloadRoutine(WeaponState state){
   yield return new WaitForSeconds(state.definition.ReloadSeconds);
   if(state==activeWeapon){int amount=Mathf.Min(state.definition.MagazineCapacity-state.magazine,state.reserve);state.magazine+=amount;state.reserve-=amount;state.accuracy=state.definition.InitialAccuracy;state.shotsFired=0;state.lastShotTime=-1f;}
   reloadRoutine=null;ReloadFinished?.Invoke(state.definition);
  }
  void CancelReload(){if(reloadRoutine!=null){CSMWeaponDefinition definition=activeWeapon!=null?activeWeapon.definition:null;StopCoroutine(reloadRoutine);reloadRoutine=null;if(definition!=null)ReloadCancelled?.Invoke(definition);}}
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
   WeaponState dropped=activeWeapon;inventory.Remove(dropped);CancelReload();activeWeapon=null;
   DropState(dropped,playerCamera.transform.position+playerCamera.transform.forward*0.8f);
   if(inventory.Count>0){
    activeWeapon=inventory[0];activeWeapon.accuracy=activeWeapon.definition.InitialAccuracy;
    activeWeapon.shotsFired=0;activeWeapon.lastShotTime=-1f;ApplyMovementSpeed();
   }else ApplyMovementSpeed();
   WeaponChanged?.Invoke(activeWeapon!=null?activeWeapon.definition:null);
  }
  void DropState(WeaponState state,Vector3 position){
   if(state.definition.PickupPrefab==null)return;
   CSMWeaponPickup item=Instantiate(state.definition.PickupPrefab,position,Quaternion.identity);
   item.Configure(state.definition,state.magazine,state.reserve);
   Rigidbody body=item.GetComponent<Rigidbody>();
   if(body!=null)body.AddForce(transform.forward*1.25f+Vector3.up*0.9f,ForceMode.Impulse);
  }
 }
}