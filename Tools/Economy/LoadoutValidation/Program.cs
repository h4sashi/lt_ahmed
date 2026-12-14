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
