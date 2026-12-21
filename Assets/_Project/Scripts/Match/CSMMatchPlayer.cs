using UnityEngine;
using CounterStrikeMemories.Combat;
using CounterStrikeMemories.Player;
namespace CounterStrikeMemories.Match {
 [DisallowMultipleComponent] public sealed class CSMMatchPlayer:MonoBehaviour {
  [SerializeField] CSMTeam team=CSMTeam.None;[SerializeField,Min(0)]int money=800;[SerializeField]CSMMatchManager match;
  CSMHealthArmor health;CSMWeaponController weapons;CSMPlayerController movement;int kills,deaths,assists,consecutiveLosses;
  public bool HasBomb{get;private set;}public CSMTeam Team=>team;public int Money=>money;public int Kills=>kills;public int Deaths=>deaths;public int Assists=>assists;
  public CSMHealthArmor Health=>health;public CSMWeaponController Weapons=>weapons;public bool IsAlive=>health!=null&&health.IsAlive;
  public Vector3 CollisionCenter=>movement!=null?movement.CollisionCenter:transform.position;
  void Awake(){health=GetComponent<CSMHealthArmor>();weapons=GetComponent<CSMWeaponController>();movement=GetComponent<CSMPlayerController>();if(health!=null)health.SetRoundManaged();}
  void Update(){if(match!=null&&Input.GetKeyDown(KeyCode.F))match.TryInteract(this);}
  void OnEnable(){if(match!=null)match.RegisterPlayer(this);}void OnDisable(){if(match!=null)match.UnregisterPlayer(this);}
  public void Configure(CSMMatchManager owner,CSMTeam assigned){match=owner;team=assigned;}
  public void AssignTeam(CSMTeam value){team=value;}public void SetBomb(bool value){HasBomb=value;}
  public void SetMoney(int value){money=match==null?Mathf.Max(0,value):Mathf.Clamp(value,0,match.Rules.maximumMoney);}
  public void SetFrozen(bool value){if(movement!=null)movement.SetMovementLocked(value);if(weapons!=null)weapons.SetCombatAllowed(!value&&match!=null&&match.State==CSMRoundState.Live);}
  public void PlaceAt(CSMSpawnPoint spawn){
   if(spawn==null)return;
   var cc=GetComponent<CharacterController>();
   bool usesGoldSrcCollision=movement!=null&&movement.UsesGoldSrcCollisionWorld;
   if(cc!=null)cc.enabled=false;
   transform.SetPositionAndRotation(spawn.Position,spawn.Rotation);
   if(cc!=null)cc.enabled=!usesGoldSrcCollision;
  }
  public void PrepareForRound(CSMSpawnPoint spawn){
   PlaceAt(spawn);
   if(health!=null)health.ResetForRound();
   if(movement!=null)movement.ResetForSpawn();
   if(weapons!=null)weapons.ResetForRound();
   SetBomb(false);
   SetFrozen(true);
  }
  public bool TryBuyWeapon(CSMWeaponDefinition d,int price){if(d==null||price<0||money<price||match==null||!match.CanBuy(this)||weapons==null||!weapons.GiveWeapon(d))return false;Spend(price);return true;}
  public bool TryBuyArmor(int price,bool helmet){if(price<0||money<price||match==null||!match.CanBuy(this)||health==null)return false;health.SetArmor(100f,helmet);Spend(price);return true;}
  public bool TryBuyDefuseKit(int price){if(team!=CSMTeam.CounterTerrorists||price<0||money<price||match==null||!match.CanBuy(this))return false;match.SetDefuseKit(this,true);Spend(price);return true;}
  public bool TryBuyAmmo(int price,int amount){if(price<0||money<price||match==null||!match.CanBuy(this)||weapons==null||!weapons.AddReserveAmmo(amount))return false;Spend(price);return true;}
  void Spend(int amount){money=Mathf.Max(0,money-amount);}public void AddMoney(int amount){if(match!=null)money=Mathf.Clamp(money+amount,0,match.Rules.maximumMoney);}
  public void RecordKill(){kills++;AddMoney(match!=null?match.Rules.killReward:300);}public void RecordDeath(){deaths++;HasBomb=false;if(weapons!=null)weapons.ClearInventory();}public void RecordAssist(){assists++;}
  public void RecordRoundLoss(){consecutiveLosses++;}public void RecordRoundWin(){consecutiveLosses=0;}
  public int LossBonus=>match==null?0:Mathf.Min(match.Rules.lossBonusMaximum,match.Rules.lossBonusStart+Mathf.Max(0,consecutiveLosses-1)*match.Rules.lossBonusStep);
  public void ResetStats(){kills=deaths=assists=consecutiveLosses=0;}
 }
}