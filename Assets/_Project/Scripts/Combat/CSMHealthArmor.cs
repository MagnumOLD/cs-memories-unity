using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using System;
using CounterStrikeMemories.Match;
using CounterStrikeMemories.Player;
namespace CounterStrikeMemories.Combat {
 [DisallowMultipleComponent] public sealed class CSMHealthArmor : MonoBehaviour {
  [SerializeField,Min(1f)] float maximumHealth=100f;
  [SerializeField,Min(0f)] float maximumArmor=100f;
  [SerializeField] bool hasHelmet=true, autoRespawn;
  [SerializeField,Min(0f)] float respawnDelay=3f;
  [SerializeField] UnityEvent onDeath, onRespawn;
  float health, armor; Vector3 spawnPosition; Quaternion spawnRotation; bool dead;
  CharacterController character; CSMPlayerController movement; CSMWeaponController weapons;
  public event Action<CSMHealthArmor,CSMMatchPlayer> Died;
  public event Action<CSMHealthArmor> Respawned;
  public float Health=>health; public float Armor=>armor; public bool IsAlive=>!dead; public bool HasHelmet=>hasHelmet;
  void Awake() {
   health=maximumHealth; armor=maximumArmor; spawnPosition=transform.position; spawnRotation=transform.rotation;
   character=GetComponent<CharacterController>(); movement=GetComponent<CSMPlayerController>(); weapons=GetComponent<CSMWeaponController>();
  }
  public void ApplyDamage(float incomingDamage, CSMHitbox hitbox, CSMMatchPlayer attacker=null) {
   if(dead||incomingDamage<=0f)return;
   float damage=incomingDamage*(hitbox!=null?hitbox.DamageMultiplier:1f);
   bool headshot=hitbox!=null&&hitbox.IsHead;
   if(headshot)damage*=4f;
   if(armor>0f&&(!headshot||hasHelmet)) {
    float healthDamage=damage*0.5f, armorDamage=(damage-healthDamage)*0.5f;
    if(armorDamage>armor){armorDamage=armor;healthDamage=damage-armorDamage*2f;}
    armor=Mathf.Max(0f,armor-armorDamage); damage=healthDamage;
   }
   health=Mathf.Max(0f,health-damage); if(health<=0f)Die(attacker);
  }
  void Die(CSMMatchPlayer attacker) {
   if(dead)return; dead=true;
   armor=0f;hasHelmet=false;
   if(character!=null)character.enabled=false;
   if(movement!=null)movement.enabled=false;
   if(weapons!=null)weapons.enabled=false;
   onDeath?.Invoke(); Died?.Invoke(this,attacker); if(autoRespawn)StartCoroutine(RespawnRoutine());
  }
  IEnumerator RespawnRoutine() {
   yield return new WaitForSeconds(respawnDelay);
   transform.SetPositionAndRotation(spawnPosition,spawnRotation);
   health=maximumHealth; armor=maximumArmor; dead=false;
   if(movement!=null)movement.enabled=true;
   SetCharacterControllerEnabled(true);
   if(weapons!=null)weapons.enabled=true;
   onRespawn?.Invoke(); Respawned?.Invoke(this);
  }
  public void Respawn(){if(dead){StopAllCoroutines();StartCoroutine(RespawnRoutine());}}
  void SetCharacterControllerEnabled(bool value) {
   if(character==null)return;
   character.enabled=value&&(movement==null||!movement.UsesGoldSrcCollisionWorld);
  }
  public void SetArmor(float value,bool helmet){armor=Mathf.Clamp(value,0f,maximumArmor);hasHelmet=helmet;}
  public void SetRoundManaged(){autoRespawn=false;}
  public void ResetForRound(){StopAllCoroutines();dead=false;health=maximumHealth;if(movement!=null)movement.enabled=true;SetCharacterControllerEnabled(true);if(weapons!=null)weapons.enabled=true;onRespawn?.Invoke();Respawned?.Invoke(this);}
 }
}