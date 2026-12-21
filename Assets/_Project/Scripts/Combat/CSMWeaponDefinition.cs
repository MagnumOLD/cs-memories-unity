using UnityEngine;
namespace CounterStrikeMemories.Combat {
 public enum CSMWeaponSlot { Primary, Secondary }
 public enum CSMWeaponAccuracyModel { Fixed, ShotCountGrowth, TimedRecovery }
 public enum CSMSpreadAccuracyMode { MultiplyAccuracy, MultiplyInaccuracy }
 [System.Serializable] public struct CSMRecoilProfile {
  public float upBase,lateralBase,upModifier,lateralModifier,upMaximum,lateralMaximum;
  public int directionChangeChance;
 }
 [CreateAssetMenu(menuName="Counter-Strike Memories/Weapon Definition", fileName="Weapon_")]
 public sealed class CSMWeaponDefinition : ScriptableObject {
  [Header("Identity")]
  [SerializeField] string weaponId="weapon";
  [SerializeField] CSMWeaponSlot slot;
  [SerializeField] bool automatic=true;
  [Header("Firing")]
  [SerializeField,Min(1f)] float roundsPerMinute=600f;
  [SerializeField,Min(0f)] float damage=36f;
  [SerializeField,Min(1f)] float rangeGoldSrcUnits=8192f;
  [SerializeField,Range(0f,1f)] float rangeModifier=0.98f;
  [SerializeField,Min(1f)] float maximumPlayerSpeed=250f;
  [Header("Accuracy and spread (GoldSrc FireBullets3 spread units)")]
  [SerializeField] CSMWeaponAccuracyModel accuracyModel=CSMWeaponAccuracyModel.Fixed;
  [SerializeField] CSMSpreadAccuracyMode spreadAccuracyMode=CSMSpreadAccuracyMode.MultiplyAccuracy;
  [SerializeField,Range(0f,2f)] float startingAccuracy=1f;
  [SerializeField,Min(0f)] float minimumAccuracy=0.5f, maximumAccuracy=1.25f;
  [SerializeField,Min(0f)] float accuracyGrowthBase=0.35f, accuracyGrowthDivisor=200f;
  [SerializeField,Min(0f)] float accuracyRecoveryWindow=0.4f, accuracyRecoveryAmount=0.35f;
  [SerializeField,Min(0f)] float movingThresholdGoldSrcUnits=140f;
  [SerializeField] Vector2 standingSpread=new Vector2(0f,0.0275f);
  [SerializeField] Vector2 movingSpread=new Vector2(0.04f,0.07f);
  [SerializeField] Vector2 airborneSpread=new Vector2(0.04f,0.4f);
  [SerializeField] Vector2 crouchedSpread=new Vector2(0f,0.0275f);
  [Header("KickBack recoil profiles by movement state")]
  [SerializeField] CSMRecoilProfile standingRecoil=new CSMRecoilProfile { upBase=1f,lateralBase=0.375f,upModifier=0.175f,lateralModifier=0.0375f,upMaximum=5.75f,lateralMaximum=1.75f,directionChangeChance=8 };
  [SerializeField] CSMRecoilProfile movingRecoil=new CSMRecoilProfile { upBase=1.5f,lateralBase=0.45f,upModifier=0.225f,lateralModifier=0.05f,upMaximum=6.5f,lateralMaximum=2.5f,directionChangeChance=7 };
  [SerializeField] CSMRecoilProfile airborneRecoil=new CSMRecoilProfile { upBase=2f,lateralBase=1f,upModifier=0.5f,lateralModifier=0.35f,upMaximum=9f,lateralMaximum=6f,directionChangeChance=5 };
  [SerializeField] CSMRecoilProfile crouchedRecoil=new CSMRecoilProfile { upBase=0.9f,lateralBase=0.35f,upModifier=0.15f,lateralModifier=0.025f,upMaximum=5.5f,lateralMaximum=1.5f,directionChangeChance=9 };
  [SerializeField,Min(0f)] float recoilResetDelay=0.4f;
  [Header("Ammunition")]
  [SerializeField,Min(1)] int magazineCapacity=30;
  [SerializeField,Min(0)] int startingReserveAmmo=90, maximumReserveAmmo=90;
  [SerializeField,Min(0.1f)] float reloadSeconds=2.4f;
  [Header("World")]
  [SerializeField] CSMWeaponPickup pickupPrefab;
  [Header("First-person presentation (optional)")]
  [SerializeField] GameObject viewModelPrefab;
  [SerializeField] Vector3 viewModelLocalPosition;
  [SerializeField] Vector3 viewModelLocalEulerAngles;
  [SerializeField] Vector3 viewModelLocalScale=Vector3.one;
  [SerializeField] string viewModelModeSuffix="";
  [SerializeField] AudioClip fireAudio,fireAudioAlternate,reloadAudio,drawAudio;
  public string WeaponId=>weaponId; public CSMWeaponSlot Slot=>slot; public bool Automatic=>automatic;
  public float SecondsPerShot=>60f/Mathf.Max(1f,roundsPerMinute);
  public float Damage=>damage; public float RangeModifier=>rangeModifier;
  public float RangeMeters=>rangeGoldSrcUnits*CounterStrikeMemories.Player.GoldSrcMovementConstants.MetersPerUnit;
  public float MaximumPlayerSpeed=>maximumPlayerSpeed; public float MovingThresholdGoldSrcUnits=>movingThresholdGoldSrcUnits;
  public CSMWeaponAccuracyModel AccuracyModel=>accuracyModel;
  public float InitialAccuracy=>startingAccuracy;
  public float AccuracyRecoveryWindow=>accuracyRecoveryWindow;
  public float AccuracyRecoveryAmount=>accuracyRecoveryAmount;
  public float RecoilResetDelay=>recoilResetDelay;
  public CSMRecoilProfile GetRecoilProfile(bool airborne,bool moving,bool crouched) =>
   moving?movingRecoil:(airborne?airborneRecoil:(crouched?crouchedRecoil:standingRecoil));
  public int MagazineCapacity=>magazineCapacity; public int StartingReserveAmmo=>Mathf.Min(startingReserveAmmo,maximumReserveAmmo);
  public int MaximumReserveAmmo=>maximumReserveAmmo; public float ReloadSeconds=>reloadSeconds;
  public CSMWeaponPickup PickupPrefab=>pickupPrefab;
  public GameObject ViewModelPrefab=>viewModelPrefab;
  public Vector3 ViewModelLocalPosition=>viewModelLocalPosition;
  public Vector3 ViewModelLocalEulerAngles=>viewModelLocalEulerAngles;
  public Vector3 ViewModelLocalScale=>viewModelLocalScale;
  public string ViewModelModeSuffix=>viewModelModeSuffix;
  public AudioClip FireAudio=>fireAudio;
  public AudioClip FireAudioAlternate=>fireAudioAlternate;
  public AudioClip ReloadAudio=>reloadAudio;
  public AudioClip DrawAudio=>drawAudio;
  public float GetSpread(bool airborne,bool moving,bool crouched,float accuracy) {
   Vector2 profile=airborne?airborneSpread:(moving?movingSpread:(crouched?crouchedSpread:standingSpread));
   float factor=spreadAccuracyMode==CSMSpreadAccuracyMode.MultiplyInaccuracy?1f-accuracy:accuracy;
   return Mathf.Max(0f,profile.x+profile.y*factor);
  }
  public float RecoverAccuracy(float current,float elapsed) {
   if(accuracyModel!=CSMWeaponAccuracyModel.TimedRecovery||elapsed<0f)return current;
   return Mathf.Clamp(current-(accuracyRecoveryWindow-elapsed)*accuracyRecoveryAmount,minimumAccuracy,maximumAccuracy);
  }
  public float AdvanceAccuracyAfterShot(float current,int shotsFired) {
   if(accuracyModel!=CSMWeaponAccuracyModel.ShotCountGrowth)return current;
   float divisor=Mathf.Max(1f,accuracyGrowthDivisor);
   return Mathf.Min(maximumAccuracy,Mathf.Pow(shotsFired,3f)/divisor+accuracyGrowthBase);
  }
 }
}