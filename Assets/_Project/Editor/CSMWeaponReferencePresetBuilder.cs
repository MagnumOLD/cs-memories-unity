#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using CounterStrikeMemories.Combat;

namespace CounterStrikeMemories.Editor {
 public static class CSMWeaponReferencePresetBuilder {
  const string Root="Assets/_Project/Data";
  const string Folder=Root+"/Weapons";
  [MenuItem("Counter-Strike Memories/Create CS 1.6 Weapon Reference Presets")]
  public static void CreatePresets() {
   if(!AssetDatabase.IsValidFolder(Root))AssetDatabase.CreateFolder("Assets/_Project","Data");
   if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Root,"Weapons");
   Create("AK47",CSMWeaponSlot.Primary,true,628.2723f,36f,0.98f,221f,CSMWeaponAccuracyModel.ShotCountGrowth,CSMSpreadAccuracyMode.MultiplyAccuracy,0.2f,0.35f,1.25f,0.35f,200f,0.4f,0.35f,140f,
    new Vector2(0f,0.0275f),new Vector2(0.04f,0.07f),new Vector2(0.04f,0.4f),new Vector2(0f,0.0275f),
    Profile(1f,0.375f,0.175f,0.0375f,5.75f,1.75f,8),
    Profile(1.5f,0.45f,0.225f,0.05f,6.5f,2.5f,7),
    Profile(2f,1f,0.5f,0.35f,9f,6f,5),
    Profile(0.9f,0.35f,0.15f,0.025f,5.5f,1.5f,9),30,90,90,2.45f);
   Create("M4A1",CSMWeaponSlot.Primary,true,685.7143f,32f,0.97f,230f,CSMWeaponAccuracyModel.ShotCountGrowth,CSMSpreadAccuracyMode.MultiplyAccuracy,0.2f,0.3f,1f,0.3f,220f,0.4f,0.35f,140f,
    new Vector2(0f,0.02f),new Vector2(0.035f,0.07f),new Vector2(0.035f,0.4f),new Vector2(0f,0.02f),
    Profile(0.65f,0.35f,0.25f,0.015f,3.5f,2.25f,7),
    Profile(1f,0.45f,0.28f,0.045f,3.75f,3f,7),
    Profile(1.2f,0.5f,0.23f,0.15f,5.5f,3.5f,6),
    Profile(0.6f,0.3f,0.2f,0.0125f,3.25f,2f,7),30,90,90,3.05f);
   Create("Deagle",CSMWeaponSlot.Secondary,false,266.6667f,54f,0.81f,250f,CSMWeaponAccuracyModel.TimedRecovery,CSMSpreadAccuracyMode.MultiplyInaccuracy,0.9f,0.55f,0.9f,0f,0f,0.4f,0.35f,0f,
    new Vector2(0f,0.13f),new Vector2(0f,0.25f),new Vector2(0f,1.5f),new Vector2(0f,0.115f),
    Profile(2f,0f,0f,0f,0f,0f,0),Profile(2f,0f,0f,0f,0f,0f,0),
    Profile(2f,0f,0f,0f,0f,0f,0),Profile(2f,0f,0f,0f,0f,0f,0),7,35,35,2.2f);
   Create("Glock18",CSMWeaponSlot.Secondary,false,400f,25f,0.75f,250f,CSMWeaponAccuracyModel.TimedRecovery,CSMSpreadAccuracyMode.MultiplyInaccuracy,0.9f,0.6f,0.9f,0f,0f,0.325f,0.275f,0f,
    new Vector2(0f,0.1f),new Vector2(0f,0.165f),new Vector2(0f,1f),new Vector2(0f,0.075f),
    Profile(0f,0f,0f,0f,0f,0f,0),Profile(0f,0f,0f,0f,0f,0f,0),
    Profile(0f,0f,0f,0f,0f,0f,0),Profile(0f,0f,0f,0f,0f,0f,0),20,100,120,2.2f);
   AssetDatabase.SaveAssets();AssetDatabase.Refresh();
   Debug.Log("CS 1.6 AK-47, M4A1, Desert Eagle and Glock 18 reference weapon definitions are ready.");
  }
  static void Create(string id,CSMWeaponSlot slot,bool automatic,float rpm,float damage,float rangeModifier,float maxSpeed,
   CSMWeaponAccuracyModel accuracyModel,CSMSpreadAccuracyMode spreadMode,float initialAccuracy,float minAccuracy,float maxAccuracy,
   float growthBase,float growthDivisor,float recoveryWindow,float recoveryAmount,float movingThreshold,
   Vector2 standing,Vector2 moving,Vector2 airborne,Vector2 crouched,
   CSMRecoilProfile standingKick,CSMRecoilProfile movingKick,CSMRecoilProfile airborneKick,CSMRecoilProfile crouchedKick,
   int clip,int reserve,int maxReserve,float reload) {
   string path=Folder+"/Weapon_"+id+".asset";
   if(AssetDatabase.LoadAssetAtPath<CSMWeaponDefinition>(path)!=null)return;
   CSMWeaponDefinition asset=ScriptableObject.CreateInstance<CSMWeaponDefinition>();
   SerializedObject so=new SerializedObject(asset);
   so.FindProperty("weaponId").stringValue="weapon_"+id.ToLowerInvariant();Set(so,"slot",(int)slot);Set(so,"automatic",automatic);
   Set(so,"roundsPerMinute",rpm);Set(so,"damage",damage);Set(so,"rangeGoldSrcUnits",8192f);
   Set(so,"rangeModifier",rangeModifier);Set(so,"maximumPlayerSpeed",maxSpeed);
   Set(so,"accuracyModel",(int)accuracyModel);Set(so,"spreadAccuracyMode",(int)spreadMode);
   Set(so,"startingAccuracy",initialAccuracy);Set(so,"minimumAccuracy",minAccuracy);Set(so,"maximumAccuracy",maxAccuracy);
   Set(so,"accuracyGrowthBase",growthBase);Set(so,"accuracyGrowthDivisor",growthDivisor);
   Set(so,"accuracyRecoveryWindow",recoveryWindow);Set(so,"accuracyRecoveryAmount",recoveryAmount);
   Set(so,"movingThresholdGoldSrcUnits",movingThreshold);
   Set(so,"standingSpread",standing);Set(so,"movingSpread",moving);Set(so,"airborneSpread",airborne);Set(so,"crouchedSpread",crouched);
   SetProfile(so,"standingRecoil",standingKick);SetProfile(so,"movingRecoil",movingKick);
   SetProfile(so,"airborneRecoil",airborneKick);SetProfile(so,"crouchedRecoil",crouchedKick);
   Set(so,"magazineCapacity",clip);Set(so,"startingReserveAmmo",reserve);Set(so,"maximumReserveAmmo",maxReserve);Set(so,"reloadSeconds",reload);
   so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(asset,path);
  }
  static CSMRecoilProfile Profile(float up,float lateral,float upMod,float lateralMod,float upMax,float lateralMax,int directionChange) {
   return new CSMRecoilProfile { upBase=up,lateralBase=lateral,upModifier=upMod,lateralModifier=lateralMod,upMaximum=upMax,lateralMaximum=lateralMax,directionChangeChance=directionChange };
  }
  static void SetProfile(SerializedObject so,string name,CSMRecoilProfile profile) {
   SerializedProperty p=so.FindProperty(name);
   p.FindPropertyRelative("upBase").floatValue=profile.upBase;
   p.FindPropertyRelative("lateralBase").floatValue=profile.lateralBase;
   p.FindPropertyRelative("upModifier").floatValue=profile.upModifier;
   p.FindPropertyRelative("lateralModifier").floatValue=profile.lateralModifier;
   p.FindPropertyRelative("upMaximum").floatValue=profile.upMaximum;
   p.FindPropertyRelative("lateralMaximum").floatValue=profile.lateralMaximum;
   p.FindPropertyRelative("directionChangeChance").intValue=profile.directionChangeChance;
  }
  static void Set(SerializedObject so,string name,float value){so.FindProperty(name).floatValue=value;}
  static void Set(SerializedObject so,string name,int value){so.FindProperty(name).intValue=value;}
  static void Set(SerializedObject so,string name,bool value){so.FindProperty(name).boolValue=value;}
  static void Set(SerializedObject so,string name,Vector2 value){so.FindProperty(name).vector2Value=value;}
 }
}
#endif
