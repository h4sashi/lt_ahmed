using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using SleepySailor.Economy;
using PlayFab;
using UnityEngine;

static void Equal(IEnumerable<int> actual, params int[] expected)
{
    if (!actual.SequenceEqual(expected)) throw new Exception("Expected ["+string.Join(",",expected)+"], got ["+string.Join(",",actual)+"]");
}
static void Check(bool success, string reason) { if (!success) throw new Exception(reason); }
Equal(TakedownLoadout.Equipped,0,7);
Check(TakedownLoadout.Primary==0,"Default stab must be the first starting move.");
Equal(TakedownLoadout.Normalize(new[]{8,7,7,100,-1,2},id=>id==0||id==7),0,7);
Equal(TakedownLoadout.Normalize(new[]{7,1,2,3,4},id=>true),0,7,1);
Equal(TakedownLoadout.Normalize(Array.Empty<int>(),id=>false),0);
TakedownLoadout.Save(new[]{1,2,3,7},8);
Equal(TakedownLoadout.Equipped,0,7);Check(TakedownLoadout.Primary==0,"Locked primary must fall back to stab.");
PlayFabSettings.staticPlayer.PlayFabId="account-a";
string key="TakedownLoadout.v1."+TakedownLoadout.Scope;
Check(!key.Contains("account-a"),"Preferences must not expose the raw account ID.");
PlayerPrefs.SetString(key,"8,1,2,3,4,5,6,7,0");PlayerPrefs.SetString(key+".primary","8");
Equal(TakedownLoadout.Equipped,0,7);Check(!TakedownLoadout.IsEquipped(8),"Tampered preferences must not grant ownership.");
GameShop.Entitlements.Add("account-a/takedown:blade_work");
TakedownLoadout.Save(new[]{0,7,8},8);
Equal(TakedownLoadout.Equipped,0,7,8);Check(TakedownLoadout.Primary==8,"Owned primary should persist.");
var options=Enumerable.Range(1,8).Select(id=>new PairedTakedown{animatorId=id,enabled=true}).ToList();
TakedownLoadout.Apply(options);Equal(options.Where(move=>move.enabled).Select(move=>move.animatorId),7,8);
PlayFabSettings.staticPlayer.PlayFabId="account-b";
Equal(TakedownLoadout.Equipped,0,7);Check(TakedownLoadout.Primary==0,"Account B must not inherit A's primary.");
TakedownLoadout.Save(new[]{0},7);Equal(TakedownLoadout.Equipped,0);Check(TakedownLoadout.Primary==0,"Unequipped choke cannot be primary.");
PlayFabSettings.staticPlayer.PlayFabId="account-a";Equal(TakedownLoadout.Equipped,0,7,8);
GameShop.Entitlements.Clear();Equal(TakedownLoadout.Equipped,0,7);Check(TakedownLoadout.Primary==0,"Revoked or unsynced ownership must fail closed.");
TakedownLoadout.Apply(options);Equal(options.Where(move=>move.enabled).Select(move=>move.animatorId),7);
GameShop.Entitlements.Add("account-a/takedown:blade_work");Equal(TakedownLoadout.Equipped,0,7,8);
PlayFabSettings.staticPlayer.PlayFabId=null;Equal(TakedownLoadout.Equipped,0,7);
using var json=JsonDocument.Parse(System.IO.File.ReadAllText("Assets/Resources/EconomyCatalogue.json"));
var policy=json.RootElement.GetProperty("takedownLoadout");
Check(policy.GetProperty("capacity").GetInt32()==TakedownLoadout.Capacity,"Server/client capacity differs.");
Equal(TakedownLoadout.Moves.Where(move=>move.Pack==null).Select(move=>move.Id),policy.GetProperty("freeMoves").EnumerateArray().Select(value=>value.GetInt32()).ToArray());
foreach(var pack in policy.GetProperty("packMoves").EnumerateObject())
    Equal(TakedownLoadout.Moves.Where(move=>move.Pack==pack.Name).Select(move=>move.Id),pack.Value.EnumerateArray().Select(value=>value.GetInt32()).ToArray());
Console.WriteLine("PASS: Production loadout policy: slot cap, free stab/choke, pack mapping, owned-only equipment, primary selection, tampered preferences, profile isolation, revocation and resync.");


foreach(var offer in json.RootElement.GetProperty("products").EnumerateArray())
    GameShop.Products.Add(offer.GetProperty("sku").GetString(),new GameShop.Offer {
        category=offer.GetProperty("category").GetString(),
        included=offer.GetProperty("priceKobo").ValueKind==JsonValueKind.Null && offer.GetProperty("coinPrice").ValueKind==JsonValueKind.Number && offer.GetProperty("coinPrice").GetInt32()==0
    });
PlayerPrefs.SetString("SelectedCharacterId","dial");PlayerPrefs.SetString("SelectedWeaponId","swiss_army_nomad");
PlayFabSettings.staticPlayer.PlayFabId=null;
Check(EquipmentLoadout.CharacterId=="ahmed","A startup guest must not import an authenticated profile's legacy selection.");
Check(!PlayerPrefs.HasKey("MissionEquipment.LegacyOwner"),"A startup guest must not claim the authenticated legacy migration.");
PlayFabSettings.staticPlayer.PlayFabId="equipment-a";
Check(EquipmentLoadout.CharacterId=="dial","First profile should retain its valid legacy selection.");
Check(EquipmentLoadout.WeaponId=="swiss_army_nomad","Starter weapon must be available before inventory sync.");
Check(!EquipmentLoadout.Save("kairo","swiss_army_nomad"),"Unowned characters must not be saved.");
Check(!EquipmentLoadout.Save("yaaz","natos_kunai"),"Unowned weapons must not be saved.");
Check(EquipmentLoadout.CharacterId=="dial","Failed combined save must not partially change the operative.");
GameShop.Entitlements.Add("equipment-a/character:kairo");GameShop.Entitlements.Add("equipment-a/weapon:natos_kunai");
Check(EquipmentLoadout.Save("kairo","natos_kunai",10,8),"Owned character and weapon should save together.");
Check(EquipmentLoadout.CharacterId=="kairo" && EquipmentLoadout.WeaponId=="natos_kunai","Saved stable IDs should resolve.");
Check(PlayerPrefs.GetInt("SelectedCharacterIndex",-1)==10 && PlayerPrefs.GetInt("SelectedWeaponIndex",-1)==8,"Legacy indices should remain compatible.");
PlayFabSettings.staticPlayer.PlayFabId="equipment-b";
Check(EquipmentLoadout.CharacterId=="ahmed" && EquipmentLoadout.WeaponId=="swiss_army_nomad","Another profile must not inherit the equipment selection.");
Check(EquipmentLoadout.SelectCharacter("yaaz",5),"Another profile can select an included operative.");
PlayerPrefs.SetString("MissionEquipment.v1."+TakedownLoadout.Scope+".weapon","natos_kunai");
Check(EquipmentLoadout.WeaponId=="swiss_army_nomad","Tampered preferences cannot equip an unowned weapon.");
GameShop.Entitlements.Add("equipment-b/weapon:not-a-catalogue-item");
Check(!EquipmentLoadout.SelectWeapon("not-a-catalogue-item"),"Unknown inventory strings cannot become equipment.");
PlayFabSettings.staticPlayer.PlayFabId="equipment-a";
Check(EquipmentLoadout.CharacterId=="kairo" && EquipmentLoadout.WeaponId=="natos_kunai","Returning to the first profile restores its loadout.");
GameShop.Entitlements.Clear();
Check(EquipmentLoadout.CharacterId=="ahmed" && EquipmentLoadout.WeaponId=="swiss_army_nomad","Revoked or unsynced equipment must fall back to included items.");
GameShop.Entitlements.Add("equipment-a/character:kairo");GameShop.Entitlements.Add("equipment-a/weapon:natos_kunai");
Check(EquipmentLoadout.CharacterId=="kairo" && EquipmentLoadout.WeaponId=="natos_kunai","A temporary sync gap must not erase saved preferences.");
foreach(int count in new[]{1,2,3})
{
 for(int i=0;i<count;i++)
 {
  var point=TakedownFanLayout.Position(i,count,232,136);
  Check(point.X<.01 && point.Y>-.01,"Moves must stay left of and above the button.");
  if(i==0)continue;
  var previous=TakedownFanLayout.Position(i-1,count,232,136);
  double distance=Math.Sqrt(Math.Pow(point.X-previous.X,2)+Math.Pow(point.Y-previous.Y,2));
  Check(distance>=152 && Math.Abs(Math.Sqrt(point.X*point.X+point.Y*point.Y)-232)<.01,"Every move sits 232 units away with a clear gap to the next.");
 }
}
Check(TakedownFanLayout.Radius(1,232,136)==TakedownFanLayout.Radius(3,232,136),"The starting move stays in the same place however many are equipped.");
Console.WriteLine("PASS: Equipment ownership, stable IDs, atomic draft commit, legacy migration, account isolation, revocation/resync, and fan spacing for one/two/three moves.");
