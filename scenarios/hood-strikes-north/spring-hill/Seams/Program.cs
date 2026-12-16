using System;
using System.Reflection;
using GatesOfGeorgia.Field;
using UnityEngine;
const BindingFlags B=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
var marks=typeof(Board).Assembly.GetType("GatesOfGeorgia.Field.MapMarks",true);
void Need(Type t,string n,Type r,params Type[] p){
 if(t.GetMethod(n,B,null,p,null)?.ReturnType!=r)throw new Exception(t.Name+"."+n);
 Console.WriteLine("PASS "+t.Name+"."+n);
}
Need(typeof(UnitGO),"Attack",typeof(void),typeof(UnitGO));
Need(typeof(ModStore),"Strain",typeof(int),typeof(int));
Need(marks,"Bar",typeof(void),typeof(UnitGO),typeof(Vector3),typeof(float),typeof(float),typeof(float),typeof(Color),typeof(int));
Need(marks,"Report",typeof(string),typeof(Unit),typeof(Formation));
Need(typeof(UIManager),"Update",typeof(void));
if(marks.GetField("settings",B)?.FieldType!=typeof(FieldSettings))throw new Exception("settings");
if(!typeof(GameModification).IsAssignableFrom(typeof(HoodFieldCommandMod))||typeof(HoodFieldCommandMod).GetConstructor(new[]{typeof(Mod)})==null)throw new Exception("loader");
Console.WriteLine("PASS Columbia settings and native mod loader contract");
var audit = new SeamAudit(); 
foreach(var spec in new[]{("CombatMod","combat"),("CohesionMod","cohesion"),("CommandMod","command"),("HaulMod","haul"),("ConductMod","march"),("FacingWatch","facing")}) {
 var t=typeof(Board).Assembly.GetType("GatesOfGeorgia.Field."+spec.Item1,true);
 t.GetMethod("Declare",B).Invoke(null,new object[]{audit});
}
Console.WriteLine(audit.Report());
foreach(var owner in new[]{"combat","cohesion","command","haul","march","discipline","facing"})
 if(!audit.Holds(owner))throw new Exception("Native seam did not resolve: "+owner);
Need(typeof(MapGO),"CheckEndOfScenarioHoldingVPs",typeof(GameStates));
if(!typeof(GameModification).IsAssignableFrom(typeof(HSN.Spring.FieldMod))||typeof(HSN.Spring.FieldMod).GetConstructor(new[]{typeof(Mod)})==null)throw new Exception("Spring Hill loader");
Console.WriteLine("PASS Spring Hill order and result hooks");
// Construct a native Tile and perform the same runtime initialization as MapGO.
Tile relay=new Tile{Type="Road",Name="HSN Test Relay",Season="Summer",FilterType="FilterRoad",CityName=HSN.Spring.WagonReturn.ExitName,PosX=14,PosY=1};
relay.SetRuntimeOptimizations();
if(relay.enumType!=TileTypes.PLAIN)throw new Exception("Unexpected 8.5.2 Road runtime classification; revisit the adapter");
if(!NativeOrderTile.Relay(relay)||!Board.IsRoad(relay)||Board.Terrain(relay)!=1)throw new Exception("real native road got rejected");
relay.IsBridgeDestroyed=true;
if(NativeOrderTile.Relay(relay))throw new Exception("Closed relay was accepted");
relay.IsBridgeDestroyed=false;relay.PosX=13;
if(NativeOrderTile.Relay(relay))throw new Exception("Wrong road coordinate accepted");
relay.PosX=14;relay.Type="Plain";relay.SetRuntimeOptimizations();
if(NativeOrderTile.Relay(relay)||Board.IsRoad(relay)||Board.Terrain(relay)!=0)throw new Exception("Plain mistaken for native road");
Console.WriteLine("PASS native Road→PLAIN relay, haul classification, wrong-tile and blocked guards");
var bag=new ModPropertyBag();
var a=HSN.Spring.ScenarioOrders.Columbia.Prefix+"union";
var b=HSN.Spring.ScenarioOrders.Spring.Prefix+"union";
if(!bag.TrySet(a,HSN.Spring.Orders.Open.Encode(),true)||
   !bag.TrySet(b,new HSN.Spring.Orders(1,2,2,0,0,0,0,0).Encode(),true)||
   !bag.TryGet(a,out string old)||!HSN.Spring.Orders.TryParse(old,out var oldState)||oldState.CP!=2||
   !bag.TryGet(b,out string cur)||!HSN.Spring.Orders.TryParse(cur,out var newState)||newState.CP!=1)
  throw new Exception("Scenario order ledgers clash");
Console.WriteLine("PASS SDK ModPropertyBag reads independently keyed Columbia and Spring Hill ledgers");
// Deserialize only the fresh in-memory fixture made in this test, not a saved game.
var trainKey=HSN.Spring.ScenarioOrders.Spring.Prefix+"union.train.arrival";
if(!bag.TrySet(trainKey,HSN.Spring.WagonReturn.Encode(4),true))throw new Exception("wagon receipt write");
using var memory=new System.IO.MemoryStream();
var fmt=new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
fmt.Serialize(memory,bag);memory.Position=0;
var reloaded=(ModPropertyBag)fmt.Deserialize(memory);
if(!reloaded.TryGet(trainKey,out string stamp)||!HSN.Spring.WagonReturn.TryRound(stamp,out int filed)||filed!=4||
   !reloaded.TryGet(a,out string cf)||cf!=old||!reloaded.TryGet(b,out string sf)||sf!=cur)
 throw new Exception("Independent field orders or wagon receipt did not survive save fixture");
Console.WriteLine("PASS SDK-serialized property bag retains both spending ledgers and the wagon receipt");
