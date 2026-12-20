using UnityEngine;
using CounterStrikeMemories.Combat;
namespace CounterStrikeMemories.Match {
 public enum CSMBuyItemType { Weapon, Armor, ArmorAndHelmet, DefuseKit, Ammunition }
 [CreateAssetMenu(menuName="Counter-Strike Memories/Buy Item",fileName="Buy_")]
 public sealed class CSMBuyItem:ScriptableObject {
  public string itemId="item";public CSMBuyItemType type;[Min(0)]public int price;public CSMWeaponDefinition weapon;[Min(1)]public int ammunitionAmount=30;public CSMTeam requiredTeam=CSMTeam.None;
  public bool TryPurchase(CSMMatchPlayer p){if(p==null||(requiredTeam!=CSMTeam.None&&p.Team!=requiredTeam))return false;switch(type){case CSMBuyItemType.Weapon:return p.TryBuyWeapon(weapon,price);case CSMBuyItemType.Armor:return p.TryBuyArmor(price,false);case CSMBuyItemType.ArmorAndHelmet:return p.TryBuyArmor(price,true);case CSMBuyItemType.DefuseKit:return p.TryBuyDefuseKit(price);case CSMBuyItemType.Ammunition:return p.TryBuyAmmo(price,ammunitionAmount);default:return false;}}
 }
}