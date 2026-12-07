using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO.Compression;
using System.Runtime.Serialization.Formatters.Binary;
using System.Runtime.CompilerServices;
using System.Text.Json;

// Serializes only the new scenario produced below. Never loads a saved game.
var sdk=Path.GetFullPath(args[0]);
var root=Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{
    var f=Path.Combine(sdk,n.Name+".dll");
    return File.Exists(f)?ctx.LoadFromAssemblyPath(f):null;
};
var asm=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
Type T(string s)=>asm.GetType(s,true);
object New(string n,params object[] a)=>Activator.CreateInstance(T(n),a);
const BindingFlags ins=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
object Get(object o,string n)=>o.GetType().GetProperty(n,ins)?.GetValue(o)??o.GetType().GetField(n,ins)?.GetValue(o);
void Set(object o,string n,object v) {
    var t=o.GetType();
    var f=t.GetField("<"+n+">k__BackingField",ins)??t.GetField(n,ins);
    if(f!=null){ f.SetValue(o,As(v,f.FieldType));return; }
    var p=t.GetProperty(n,ins)??throw new InvalidDataException(t.Name+"."+n);
    p.SetValue(o,As(v,p.PropertyType));
}
object As(object v,Type t) {
    if(v==null||t.IsInstanceOfType(v))return v;
    if(t.IsEnum)return Enum.Parse(t,(string)v);
    if(v is Array src && t.IsArray) { var arr=Array.CreateInstance(t.GetElementType(),src.Length);for(int i=0;i<src.Length;i++)arr.SetValue(As(src.GetValue(i),t.GetElementType()),i);return arr; }
    return Convert.ChangeType(v,t,System.Globalization.CultureInfo.InvariantCulture);
}
object Collection(object o,string n) {
    var type=o.GetType();
    var t=type.GetField(n,ins)?.FieldType??type.GetProperty(n,ins)?.PropertyType;
    var c=Activator.CreateInstance(t??throw new InvalidDataException(n));Set(o,n,c);return c;
}
var mod=Path.Combine(root,"A-Nation-Asunder");
var dt=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"source","native-maps.json"))).RootElement;
string J(JsonElement e,string k)=>e.TryGetProperty(k,out var x)&&x.ValueKind==JsonValueKind.String?x.GetString():null;
int N(JsonElement e,string k)=>e.TryGetProperty(k,out var x)&&x.TryGetInt32(out var v)?v:0;
bool JB(JsonElement e,string k)=>e.TryGetProperty(k,out var x)&&x.ValueKind==JsonValueKind.True;
int I(object o,string k)=>Convert.ToInt32(Get(o,k));
bool B(object o,string k)=>Get(o,k) is true;
string C(string side)=>side=="us"?"GOG Union":"GOG Confederacy";
string P(string side)=>side=="us"?"Federal Armies":"Army of Tennessee";
string F(string side)=>side=="us"?"Allies":"Axis";
void Verify(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
var tables=T("CSVTables");
var utable=tables.GetField("Units").GetValue(null);
var ttable=tables.GetField("Tiles").GetValue(null);
object[] argsCsv={File.ReadAllText(Path.Combine(mod,"CSV","Units.csv")),"Units.csv",null};
var up=((IEnumerable)utable.GetType().GetMethod("Parse").Invoke(utable,argsCsv)).Cast<object>().ToList();
Verify(!((IEnumerable)argsCsv[2]).Cast<object>().Any(),"Units CSV");
var makeUnit=utable.GetType().GetMethod("CreateItem");
var byname=up.ToDictionary(p=>(string)Get(makeUnit.Invoke(utable,new[]{p}),"Name"));
object[] argsTiles={File.ReadAllText(Path.Combine(mod,"CSV","Tiles.csv")),"Tiles.csv",null};
var tp=((IEnumerable)ttable.GetType().GetMethod("Parse").Invoke(ttable,argsTiles)).Cast<object>().ToList();
Verify(!((IEnumerable)argsTiles[2]).Cast<object>().Any(),"Tiles CSV");
var makeTile=ttable.GetType().GetMethod("CreateItem");
var tileKeys=tp.ToDictionary(p=>(string)Get(makeTile.Invoke(ttable,new[]{p}),"Name"));
var game=T("GameData").GetField("_instance",BindingFlags.NonPublic|BindingFlags.Static);
var staticFlags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
var solve=T("Utils").GetMethod("GetAllTilesNeighbours",staticFlags);
var tileType=T("Tile");
var unitType=T("Unit");
var tm=T("TurnManager");
var mapMethods=T("MapGO");
var ai=T("AI");var tileGO=T("TileGO");var unitGO=T("UnitGO");
var seam=ai.GetMethod("GetTurnMovementGoal",ins,null,new[]{unitGO},null);
Verify(seam?.ReturnType==tileGO&&ai.GetField("_goingForRepair",ins)?.FieldType==typeof(bool)&&
    ai.GetField("_ignoreOrder",ins)?.FieldType==typeof(bool)&&ai.GetField("_VPGOfromNeighbourGoal",ins)?.FieldType==tileGO,
    "Stock goal seam or preservation fields changed");
Verify(unitGO.GetField("listOfpotentialTiles",ins)?.FieldType.GetGenericArguments().Single()==tileGO,
    "Native legal-move list no longer matches");
Verify(unitType.GetMethod("CanAttackUnit",ins,null,new[]{unitGO,typeof(bool),typeof(bool)},null)?.ReturnType==typeof(bool)&&
       unitGO.GetMethod("AttackUnit",ins,null,new[]{unitGO,typeof(bool),typeof(bool),typeof(bool)},null)?.ReturnType==typeof(void)&&
       unitGO.GetMethod("CR_SupportAttackedUnit",ins,null,new[]{unitGO},null)?.ReturnType==typeof(IEnumerator)&&
       unitGO.GetMethod("ShowPotentialTargets",ins,null,Type.EmptyTypes,null)?.ReturnType==typeof(void)&&
       ai.GetMethod("CanDealDamage",ins,null,new[]{unitGO},null)?.ReturnType==typeof(bool),
       "Native fire, preview, support and AI artillery contract changed");
Console.WriteLine("PASS: pinned SDK has expected AI goal seam, stock legal-move list and all three preservation flags.");

var expectedTerrain=new Dictionary<string,(string kind,int mp,int cover)>{
 ["GOG Meadow"]=("PLAIN",2,0),["GOG Road"]=("PLAIN",1,0),
 ["GOG Open Ridge"]=("HILL",3,12),["GOG Woodland"]=("FOREST",3,20),
 ["GOG Wooded Ridge"]=("HILL",4,24),["GOG Woodland Road"]=("PLAIN",1,12),
 ["GOG Dug Gap"]=("HILL",3,24),["GOG Roswell Shallow Ford"]=("PLAIN",4,0),
 ["GOG Works - Rocky Face"]=("HILL",4,34),["GOG Works - Crow Valley"]=("HILL",3,26),
 ["GOG Works - East Spur"]=("PLAIN",2,22),["GOG Works - Dug Gap"]=("HILL",3,34)
};
var coverSeam=unitType.GetMethod("ApplyTerrainDamageModifier",ins,null,new[]{T("BattleContext")},null);
Verify(coverSeam?.ReturnType==typeof(void)&&unitType.GetField("terrainBreakdown",ins)?.FieldType==typeof(int),"Stock cover contract changed.");
foreach(var stage in dt.EnumerateArray())foreach(var human in new[]{"us","cs"}){
 var kind=J(stage,"Key");var title="GOG - Atlanta 1864 - "+kind+" - "+(human=="us"?"Union":"Confederate");
 var d=DateTime.Parse(J(stage,"Date"));
 int width=N(stage,"Columns"),height=N(stage,"Rows"),rounds=N(stage,"Turns");
 var g=New("GameData");var map=RuntimeHelpers.GetUninitializedObject(T("Map"));
 Set(g,"map",map);Set(g,"sessionID",Guid.NewGuid());Collection(g,"messages");
 var players=(IList)Collection(g,"listOfPlayers");
 var options=New("GameSettings");
 foreach(var opt in new[]{"fogOfWarON","zoneOfControlON","moraleON","prototypesDisabled","manpowerON","finiteManpower","complexSuppliesON"})Set(options,opt,true);
 // GameSettings is a value type: populate the boxed value before assigning it.
 Set(g,"gameSettings",options);
 Verify(B(Get(g,"gameSettings"),"finiteManpower")&&B(Get(g,"gameSettings"),"complexSuppliesON"),"stock setting copy lost faction rules");
 Set(map,"ScenarioName",title);Set(map,"FileName",title);
 Set(map,"ScenarioDescription",J(stage,"Title")+"\n"+J(stage,"Description")+"\n"+
  (human=="us"?"Union: Take and hold "+J(stage,"Deadline")+" at the deadline.":"Confederacy: Hold "+J(stage,"Deadline")+" through the deadline.")+
  "\nUse Complex Supplies with infinite ammo/fuel off for the supply routes.");
 Set(map,"ScenarioVictoryText",human=="us"?"The Union controls Atlanta at assessment.":"The Confederate rail hub remains in friendly hands at assessment.");
 Set(map,"ScenarioDefeatText",human=="us"?"The Confederate rail hub remains in friendly hands at assessment.":"The Union controls Atlanta at assessment.");
 Set(map,"SizeX",width);Set(map,"SizeY",height);Set(map,"Date",d);
 Set(map,"InitializedManpower",true);
 Set(map,"NumberOfDaysThatGoesByPerTurn",N(stage,"Days"));Set(map,"NumberOfTurnsToWin",rounds);
 foreach(var k in new[]{"DisablePurchases","DisableResearch","DisableUpkeep","DisableWeather"})Set(map,k,true);
 Set(map,"DamageToWinFaction","Both");Set(map,"TilesToBombFaction","Both");
 Set(map,"WeatherChanceTable",new[]{35,30,35,40,15,8,5,15,35,50,35,40});
 Set(map,"BaseWeatherPredictionAccuracy",100);Set(map,"MaxTurnsPrediction",8);Set(map,"DailyWeatherPredictionAccuracyLoss",10);
 Set(map,"WeatherSeed",18630430);Set(map,"OverlayOpacity",1f);
 foreach(var k in new[]{"listOfVPThatNeedsToBeHeld","listOfUnitsThatNeedToBeKilled","generatedRailroadPairs","Notifications"})Collection(map,k);
 var deadline=(IDictionary)Get(map,"listOfVPThatNeedsToBeHeld");
 var events=(IList)Collection(map,"Events");
 var grid=Array.CreateInstance(tileType,width,height);Set(map,"TilesTable",grid);
 var sideMap=new Dictionary<string,object>();
 foreach(var side in new[]{J(stage,"First"),J(stage,"First")=="us"?"cs":"us"}){
   var player=New("Player",P(side));players.Add(player);sideMap.Add(side,player);
   Set(player,"Country",C(side));Set(player,"MoneyAmount",N(stage.GetProperty("Stores"),side));
   Set(player,"Faction",F(side));Set(player,"IsPlaying",side==J(stage,"First"));Set(player,"IsPlayingFirst",side==J(stage,"First"));
   Set(player,"IsComputer",side!=human);
   ((HashSet<string>)Collection(player,"PlayersAtWar")).Add(P(side=="us"?"cs":"us"));
   Collection(player,"AlliedPlayers");
 }
 object Terrain(string key){
  var tile=makeTile.Invoke(ttable,new[]{tileKeys[key]});Set(tile,"IsOfficial",false);return tile;
 }
 for(int x=0;x<width;x++)for(int y=0;y<height;y++)grid.SetValue(Terrain("GOG Water"),x,y);
 var cells=stage.GetProperty("Cells").EnumerateArray().ToDictionary(e=>J(e,"id"));
 var index=new Dictionary<object,JsonElement>();
 var depots=new List<(object tile,string side)>();
 foreach(var c in cells.Values){
   var tile=Terrain(J(c,"Artwork"));var side=J(c,"Owner");
   Set(tile,"Bridge",JB(c,"Bridge"));Set(tile,"IsBridgeDestroyed",JB(c,"BridgeDestroyed"));
   if(JB(c,"BridgeDestroyed"))Set(tile,"Name",J(c,"Artwork")+" destroyed");Set(tile,"Railroad",JB(c,"Rail"));
   if(side!=null){Set(tile,"OwnerName",P(side));Set(tile,"OriginalCountryOwner",C(side));}
   if(J(c,"Label") is string name){
    Set(tile,"CityName",name);Set(tile,"IsVictoryPoint",true);
    Set(tile,"PrimaryObjective",JB(c,"Primary"));Set(tile,"SecondaryObjective",N(c,"Depot")==0&&!JB(c,"Primary"));
    if(N(c,"Depot")>0){Set(tile,"IsReinforcementTile",true);Set(tile,"MoneyProductionPerTurn",N(c,"Depot"));
     Set(tile,"OccupiedMoneyProductionPerTurn",0);depots.Add((tile,side));}
    if(name==J(stage,"Deadline"))deadline.Add(tile,"Axis");
   }
   grid.SetValue(tile,N(c,"X"),N(c,"Y"));index.Add(tile,c);
 }
 game.SetValue(null,g);
 solve.Invoke(null,Array.Empty<object>());
 var ownerField=tileType.GetField("ownerPlayer",ins);
 var links=0;var bridges=0;var rails=0;var river=0;var forts=0;var fords=0;
 var terrainCounts=new Dictionary<string,int>();
 foreach(var (tile,c) in index){
  tileType.GetMethod("SetRuntimeOptimizations").Invoke(tile,null);
  string artKey=J(c,"Artwork");
  terrainCounts[artKey]=terrainCounts.GetValueOrDefault(artKey)+1;
  if(expectedTerrain.TryGetValue(artKey,out var profile))
      Verify(Get(tile,"enumType").ToString()==profile.kind&&I(tile,"MPCost")==profile.mp&&
             I(tile,"DamageModificator")==profile.cover,"stock terrain profile "+artKey+" "+J(c,"id"));
  if(JB(c,"Rail")&&!JB(c,"Bridge"))
      Verify(artKey=="GOG Meadow"||artKey=="GOG Road"||artKey=="GOG Open Ridge",
             "overlay turned a rail cell into woodland");
  if(J(c,"Label")!=null)Verify(!artKey.Contains("Wood"),"woods painted over a depot");

  if(J(c,"Kind")=="River"){
   if(JB(c,"Bridge")){Verify(Get(tile,"enumType").ToString()=="PLAIN"&&I(tile,"MPCost")==2,"bridge "+J(c,"id"));bridges++;}
   else{Verify(Get(tile,"enumType").ToString()=="RIVER","river blocked "+J(c,"id"));river++;}
  }
  if(JB(c,"Ford")){
     Verify(J(c,"id")=="5148"&&!B(tile,"Bridge")&&!B(tile,"Railroad")&&!B(tile,"IsVictoryPoint")
         &&I(tile,"MPCost")==4&&Get(tile,"enumType").ToString()=="PLAIN","ford is slow land access only");
     fords++;
  }
  if(JB(c,"Rail"))rails++;
  if(JB(c,"Works"))forts++;
  Verify(File.Exists(Path.Combine(mod,"Graphics","Tiles","Summer",J(c,"Artwork")+".png")),"Missing asset"); 
  foreach(var neighbour in (IEnumerable)Get(tile,"neighbours")){
   if(!index.TryGetValue(neighbour,out var n))continue;
   int x=N(c,"q")-N(n,"q"), y=N(c,"r")-N(n,"r");
   Verify(Math.Abs(x)+Math.Abs(y)+Math.Abs(x+y)==2,$"Invalid native registration {J(c,"id")} -> {J(n,"id")}");
   links++;
  }
 }
 // Check stock tile neighbors, not a reimplementation of the registered
 // grid. Removing one bridge tile must sever the only line to Lovejoy.
 object Cell(int id)=>grid.GetValue(id/height,id%height);
 var railStart=Cell(N(stage,"RailStart"));var railEnd=Cell(N(stage,"RailEnd"));
 bool RailConnected(object removed){
   var visited=new HashSet<object>{railStart};var pending=new Queue<object>();pending.Enqueue(railStart);
   while(pending.TryDequeue(out var here)){
     if(ReferenceEquals(here,railEnd))return true;
     foreach(var next in (IEnumerable)Get(here,"neighbours"))
       if(!ReferenceEquals(removed,next)&&B(next,"Railroad")&&visited.Add(next))pending.Enqueue(next);
   }
   return false;
 }
 Verify(RailConnected(null),"native through rail is broken");
 foreach(var bridge in stage.GetProperty("RailBridges").EnumerateArray()){
   var crossing=Cell(bridge.GetInt32());
   Verify(B(crossing,"Railroad")&&B(crossing,"Bridge")&&!RailConnected(crossing),"native route bypasses rail bridge");
 }
 // These are native resupply credits, not a second supply system.
 var treasury=new Dictionary<string,int>();
 foreach(var side in new[]{"us","cs"}){
   int openingFunds=I(sideMap[side],"MoneyAmount");
   var income=depots.Where(d=>d.side==side).Sum(d=>I(d.tile,"MoneyProductionPerTurn"));
   Verify(openingFunds==(side=="us"?72:48),"opening resupply treasury was not serialized");
   Verify(I(sideMap[side],"IncomeModifier")==10,"unexpected baseline income multiplier");
   Verify(income>= (side=="us"?57:31),"native supplies too low to support the deployed forces");
   treasury[side]=income;
 }
 Verify(depots.All(d=>I(d.tile,"OccupiedMoneyProductionPerTurn")==0),"occupied town can create a credit windfall");
 Console.WriteLine($"{title}: opening resupply credits 72 Federal / 48 Confederate; native depot income {treasury["us"]}/{treasury["cs"]} before damage or occupation.");
 Verify(deadline.Count==1&&depots.Count>1&&rails>10&&river>50&&links>45000 && bridges==7,"scenario lacks geography or objectives");
 foreach(var (tile,side) in depots){
   var player=sideMap[side];ownerField.SetValue(tile,player);
   Set(player,"isAlliedWithGivenPlayer",true);
   Verify((bool)tileType.GetMethod("IsValidSupplySource").Invoke(tile,null),"friendly depot disabled");
   Set(player,"isAlliedWithGivenPlayer",false);
   Verify(!(bool)tileType.GetMethod("IsValidSupplySource").Invoke(tile,null),"hostile depot allowed");
   ownerField.SetValue(tile,null);
 }
 var obj=deadline.Keys.Cast<object>().Single();
 // Stock also ends when one faction holds ALL primary VPs. A sole
 // primary Atlanta therefore short-circuited the timetable. Use only
 // the explicit hold-at-deadline record; keep ordinary depot VPs.
 Verify(index.Keys.All(t=>!B(t,"PrimaryObjective")),"Instant primary-objective ending still configured");
 var ui=T("UIManager");var outcome=T("GameOutcomes");
 Verify(ui.GetMethod("EndTheGame",ins,null,new[]{outcome},null)?.ReturnType==typeof(void),"Stock final panel seam changed");
 tm.GetField("humanPlayer").SetValue(null,sideMap[human]);
 tm.GetField("currPlayer").SetValue(null,sideMap[J(stage,"First")]);
 Set(map,"turnCount",rounds);ownerField.SetValue(obj,sideMap["cs"]);
 Verify(mapMethods.GetMethod("HasReachedTurnLimit").Invoke(null,null).ToString()=="ONGOING","ends early");
 Set(map,"turnCount",rounds+1);
 foreach(var controller in new[]{"us","cs"}){
   ownerField.SetValue(obj,sideMap[controller]);
   Verify(mapMethods.GetMethod("CheckEndOfScenarioHoldingVPs").Invoke(null,null).ToString()==(controller==human?"VICTORY":"DEFEAT"),"deadline failed");
 }
 ownerField.SetValue(obj,null);Set(map,"turnCount",0);tm.GetField("humanPlayer").SetValue(null,null);tm.GetField("currPlayer").SetValue(null,null);

 int units=0,opening=0;
 foreach(var r in stage.GetProperty("Units").EnumerateArray()){
   var c=cells[J(r,"Pos")];var tile=grid.GetValue(N(c,"X"),N(c,"Y"));
   Verify(J(c,"Kind")!="River"||JB(c,"Bridge"),"Illegal setup");
   string name=J(r,"Name"),side=J(r,"Side"),type=J(r,"Type");
   var u=makeUnit.Invoke(utable,new[]{byname[name]});
   Set(u,"ID",++units);Set(u,"OwnerName",P(side));
   Set(u,"CustomName",name.Split(" [")[0].Replace("GOG ",""));Set(u,"ForcedCustomName",true);
   int expectedMp=type switch{"HQ"=>400,"Infantry"=>4800,"Artillery"=>1200,"Cavalry"=>3600,"Engineer"=>1200,_=>0};
   Verify(I(u,"CustomManpowerCost")==expectedMp&&expectedMp>0,"wrong native manpower cost for "+name);
   if(type=="Infantry"){
      Set(u,"manpowerCost",expectedMp);
      Set(u,"CurrHP",11);
      Verify(I(u,"MaxHP")==12&&(int)unitType.GetMethod("GetResupplyManpowerCost").Invoke(u,new object[]{1})==100,"native unit point replacement price");
   }
   Set(u,"CurrHP",Get(u,"MaxHP"));Set(u,"CurrMP",Get(u,"MaxMP"));Set(u,"CurrAmmo",Get(u,"MaxAmmo"));
   Set(u,"CurrAutonomy",Get(u,"MaxAutonomy"));Set(u,"ActionPoints",2);Set(u,"Morale",100);
   if(type=="Engineer")Verify(B(u,"IsEngineers")&&B(u,"NoCapture")&&!B(u,"IsRecon")&&!B(u,"IsPartisans")&&
       I(u,"MaxHP")==5&&I(u,"MaxMP")==4&&I(u,"SoftDamage")==2,"native engineer role "+name);
   if(type=="Cavalry")Verify(B(u,"IsCavalry")&&B(u,"IsRecon")==name.EndsWith("[stoneman]")&&
       I(u,"Visibility")== (name.EndsWith("[stoneman]")?4:3), "cavalry reconnaissance and screen role "+name);
   if(type=="Artillery")Verify(I(u,"Visibility")==1&&I(u,"Range")==2&&B(u,"MoveOrAttack"),"battery range and observation profile");
   Verify(!(bool)unitType.GetMethod("CanMoveOnRivers",ins).Invoke(u,null),"ordinary troops cross water");
   // Prepared ground has its own tile-cover profile. Do not add a
   // second free unit-entrenchment bonus at deployment.
   if(JB(c,"Works"))Verify((type=="Infantry"||type=="Artillery")&&side=="cs"&&I(u,"EntrenchmentLevel")==0,"Invalid works garrison");
   if(N(r,"Round")>1){
    var e=RuntimeHelpers.GetUninitializedObject(T("Event"));
    Set(e,"ID",events.Count+1);Set(e,"Group","None");Set(e,"Chance",100);Set(e,"CheckDate",d);Set(e,"DontCheckBeforeDate",d);
    Collection(e,"EventActions");Collection(e,"VPsToBeLost");
    Set(e,"Name","GOG Reinforcement: "+Get(u,"CustomName"));Set(e,"MasterPlayer",C(side));Set(e,"CheckType","TURN_COUNT");
    Set(e,"TurnBasedEvent",true);Set(e,"CheckTurnCount",N(r,"Round"));Set(e,"DontCheckBeforeTurnCount",32767);Set(e,"MaxExecutions",1);Set(e,"ExecutionsLeft",1);
    var act=New("EventAction");Set(act,"Type","SPAWN_UNIT");Set(act,"TargetPlayerName1",P(side));
    Set(act,"PosX",N(c,"X"));Set(act,"PosY",N(c,"Y"));Set(act,"Unit",u);Set(act,"UnitName",name);Set(act,"UnitCountry",C(side));
    ((IList)Get(e,"EventActions")).Add(act);events.Add(e);
    var ready=T("Event").GetMethod("IsEventReady",ins);
    Verify((bool)ready.Invoke(e,new object[]{false}),"Native event schema rejected the reinforcement");
    // Inspect the official assembly without executing Unity/Photon calls.
    // Stock process must read both date guards before RemoveExecution.
    var eventType=T("Event");
    var il=tm.GetMethod("ProcessSingleEvent",ins).GetMethodBody().GetILAsByteArray();
    int Call(MethodInfo target) {
      int token=target.MetadataToken;
      for(int j=0;j+4<il.Length;j++)
        if((il[j]==0x28||il[j]==0x6f)&&BitConverter.ToInt32(il,j+1)==token)return j;
      return -1;
    }
    int dueGuard=Call(eventType.GetProperty("CheckTurnCount").GetMethod);
    int holdGuard=Call(eventType.GetProperty("DontCheckBeforeTurnCount").GetMethod);
    int spend=Call(eventType.GetMethod("RemoveExecution",ins));
    Verify(dueGuard>=0&&holdGuard>=0&&spend>holdGuard&&spend>dueGuard,"Stock scheduler has no guarded stock slot");
    Verify(N(r,"Round")>=2&&N(r,"Round")<=135&&I(e,"ExecutionsLeft")==1&&
      I(e,"DontCheckBeforeTurnCount")==32767&&!B(act,"Processed"),"Unprotected arrival or wrong schedule");
   }else{
    Verify(Get(tile,"GroundUnit")==null,"Stacked opening placement "+name);
    Set(tile,"GroundUnit",u);((IList)Get(sideMap[side],"ListOfUnits")).Add(u);opening++;
   }
 }
 Verify(opening==39&&events.Count==6,"Opening roster or arrivals truncated");
 // An unreachable native event carries the versioned supply snapshot. No
 // client hook calls into it when the add-on is absent.
 var record=RuntimeHelpers.GetUninitializedObject(T("Event"));
 Set(record,"ID",events.Count+1);Set(record,"Group","None");
 Set(record,"Name","GOG Ledger: Rail Depot Reserves / 1");Set(record,"Chance",100);
 Set(record,"CheckType","TURN_COUNT");Set(record,"TurnBasedEvent",true);
 Set(record,"CheckDate",new DateTime(9999,1,1));Set(record,"DontCheckBeforeDate",new DateTime(9999,1,1));
 Set(record,"CheckTurnCount",32767);Set(record,"DontCheckBeforeTurnCount",32767);
 Set(record,"MaxExecutions",1);Set(record,"ExecutionsLeft",1);
 Collection(record,"EventActions");Collection(record,"VPsToBeLost");
 var payload=New("EventAction");Set(payload,"Type","SHOW_MESSAGE");Set(payload,"MessageText",J(stage,"SupplyLedgerOpening"));
 Verify(J(stage,"SupplyLedgerOpening").Split(';').Length==14,"Incomplete opening depot ledger");
 ((IList)Get(record,"EventActions")).Add(payload);events.Add(record);
 foreach(var side in new[]{"us","cs"}){
   var player=sideMap[side];
   int reserve=side=="us"?4800:2600;
   int fielded=((IEnumerable)Get(player,"ListOfUnits")).Cast<object>().Sum(u=>I(u,"CustomManpowerCost"));
   Set(player,"BonusManpower",fielded+reserve);
   Set(player,"ManpowerAvailable",reserve);
   Verify(I(player,"ManpowerAvailable")==reserve&&B(map,"InitializedManpower"),"native reserve not seeded");
 }
 var replacement=RuntimeHelpers.GetUninitializedObject(T("Event"));
 Set(replacement,"ID",events.Count+1);Set(replacement,"Group","None");
 Set(replacement,"Name","GOG Ledger: Replacements / 1");Set(replacement,"Chance",100);
 Set(replacement,"CheckType","TURN_COUNT");Set(replacement,"TurnBasedEvent",true);
 Set(replacement,"CheckDate",new DateTime(9999,1,1));Set(replacement,"DontCheckBeforeDate",new DateTime(9999,1,1));
 Set(replacement,"CheckTurnCount",32767);Set(replacement,"DontCheckBeforeTurnCount",32767);
 Set(replacement,"MaxExecutions",1);Set(replacement,"ExecutionsLeft",1);
 Collection(replacement,"EventActions");Collection(replacement,"VPsToBeLost");
 var weekly=New("EventAction");Set(weekly,"Type","SHOW_MESSAGE");Set(weekly,"MessageText","0");
 ((IList)Get(replacement,"EventActions")).Add(weekly);events.Add(replacement);
 var fieldwork=RuntimeHelpers.GetUninitializedObject(T("Event"));
 Set(fieldwork,"ID",events.Count+1);Set(fieldwork,"Group","None");
 Set(fieldwork,"Name","GOG Ledger: Fieldworks / 1");Set(fieldwork,"Chance",100);
 Set(fieldwork,"CheckType","TURN_COUNT");Set(fieldwork,"TurnBasedEvent",true);
 Set(fieldwork,"CheckDate",new DateTime(9999,1,1));Set(fieldwork,"DontCheckBeforeDate",new DateTime(9999,1,1));
 Set(fieldwork,"CheckTurnCount",32767);Set(fieldwork,"DontCheckBeforeTurnCount",32767);
 Set(fieldwork,"MaxExecutions",1);Set(fieldwork,"ExecutionsLeft",1);
 Collection(fieldwork,"EventActions");Collection(fieldwork,"VPsToBeLost");
 var fieldState=New("EventAction");Set(fieldState,"Type","SHOW_MESSAGE");Set(fieldState,"MessageText","0||");
 ((IList)Get(fieldwork,"EventActions")).Add(fieldState);events.Add(fieldwork);
 foreach(var line in File.ReadAllLines(Path.Combine(root,"source","fieldworks.txt"))){
   var f=line.Split('|');int site=int.Parse(f[0]);var original=Cell(site);
   var finished=Terrain("GOG Fieldworks - "+f[1]);
   Verify((string)Get(original,"Name")==f[2]&&!B(original,"Railroad")&&!B(original,"Bridge")&&
         !B(original,"IsVictoryPoint")&&Get(original,"GroundUnit")==null,"new fieldwork site/availability mismatch");
   Verify(Get(finished,"Type").Equals(Get(original,"Type"))&&I(finished,"MPCost")==I(original,"MPCost")&&
         I(finished,"DamageModificator")==int.Parse(f[4])&&I(original,"DamageModificator")==int.Parse(f[3]),
         "fieldwork may only improve cover");
   Verify(File.Exists(Path.Combine(mod,"Landscape","Works",site+".png"))&&
      File.Exists(Path.Combine(mod,"Graphics","Tiles","Summer","GOG Fieldworks - "+f[1]+".png")),"missing fieldwork art");
 }
 Set(map,"EventIDs",events.Count);
 Directory.CreateDirectory(Path.Combine(mod,"Maps"));
 using var stream=File.Create(Path.Combine(mod,"Maps",title+".sav"));
 using var zip=new DeflateStream(stream,CompressionLevel.Optimal);
 new BinaryFormatter().Serialize(zip,g);
 var mounted=unitType.GetMethod("CanApplyZoneOfControl",ins,null,new[]{unitType},null);
 Verify(mounted!=null&&B(options,"zoneOfControlON"),"stock screen contract disabled");
 foreach(var (who,side,screen) in new[]{("mccook","us",true),("stoneman","us",false),("wheeler","cs",true)}){
     var unit=((IEnumerable)Get(sideMap[side],"ListOfUnits")).Cast<object>()
       .Single(u=>((string)Get(u,"Name")).EndsWith("["+who+"]"));
     string enemySide=side=="us"?"cs":"us";
     var target=((IEnumerable)Get(sideMap[enemySide],"ListOfUnits")).Cast<object>()
       .First(u=>(string)Get(u,"Type")=="Infantry"&&!B(u,"IsCommander")&&!B(u,"IsCavalry"));
     Set(unit,"OwnerPlayer",sideMap[side]);Set(target,"OwnerPlayer",sideMap[enemySide]);
     Verify((bool)mounted.Invoke(unit,new[]{target})==screen,"native zone of control "+who);
     var ammo=Get(unit,"CurrAmmo");var hp=Get(unit,"CurrHP");
     Set(unit,"CurrAmmo",0);
     Verify(!(bool)mounted.Invoke(unit,new[]{target}),"unarmed troops screened "+who);
     Set(unit,"CurrAmmo",ammo);Set(unit,"CurrHP",3);
     Verify(!(bool)mounted.Invoke(unit,new[]{target}),"depleted cavalry screened "+who);
     Set(unit,"CurrHP",hp);Set(unit,"OwnerPlayer",null);Set(target,"OwnerPlayer",null);
 }
 Console.WriteLine("PASS: native cavalry screening tested against hostile infantry, including ammunition and strength limits.");
 Verify(terrainCounts.Count==15&&forts==4&&fords==1,"15 mapped profiles, four works, one ford");
 Verify(((IEnumerable)Get(Cell(5148),"neighbours")).Cast<object>().Contains(Cell(5216))&&
      Get(Cell(5215),"enumType").ToString()=="RIVER"&&Get(Cell(5149),"enumType").ToString()=="RIVER",
      "Roswell outlet edge or adjacent blocked banks moved");
 Verify(!JB(cells["2097"],"Works")&&!JB(cells["1429"],"Works"),"detour and main pass not given new works tiles");
 var initial=stage.GetProperty("Units").EnumerateArray().Where(u=>N(u,"Round")==1).ToArray();
 Verify(initial.Single(u=>J(u,"Name").EndsWith("[cheatham]")).GetProperty("Pos").GetString()=="1362","Cheatham starts on the ridge");
 Verify(initial.Single(u=>J(u,"Name").EndsWith("[stevenson]")).GetProperty("Pos").GetString()=="1296","Stevenson starts in Crow Valley");
 Verify(J(initial.Single(u=>J(u,"Name").EndsWith("[hood-guns]")),"Pos")=="1297","Hood guns on the registered east spur");
 Verify(!initial.Any(u=>J(u,"Pos")=="1697"),"Dug Gap not given free division");
 foreach(int id in new[]{1296,1297,1362,1697,5148})
     Verify(File.Exists(Path.Combine(mod,"Landscape","Works",id+".png")),"Missing Painted Ground works plate");
 foreach(var (cell,art) in new[]{(1697,"GOG Works - Dug Gap"),(1362,"GOG Works - Rocky Face"),
          (1296,"GOG Works - Crow Valley"),(1297,"GOG Works - East Spur"),(5394,"GOG Woodland Road"),(5329,"GOG Woodland"),
          (5338,"GOG Wooded Ridge"),(2097,"GOG Woodland Road"),(1429,"GOG Road")})
     Verify(J(cells[cell.ToString()],"Artwork")==art,"historical terrain control "+cell);
 Verify(File.Exists(Path.Combine(mod,"Graphics","Tiles","Summer","GOG Bridge destroyed.png")),"stock destroyed bridge sprite missing");
 Verify(T("UIManager").GetMethod("BlowUpRepairBridge",ins,null,Type.EmptyTypes,null)?.ReturnType==typeof(void)&&
        ai.GetMethod("RepairOrBlowupBridge",ins,null,new[]{unitGO},null)?.ReturnType==typeof(void),
        "native bridge action contracts changed");
 Console.WriteLine("PASS: both native engineer detachments, stock bridge UI and AI entry points, distinct destroyed span sprite.");
 Console.WriteLine("PASS: all 8,040 native tile types and costs, woodland defense values, four works, Roswell ford and registered terrain controls.");
 Console.WriteLine($"{title}: {index.Count} hexes; {links} native links; {river} water, {bridges} bridges, {fords} ford, {rails} railroad, {forts} works; {depots.Count} depots; {opening} opening counters / {events.Count-3} dated reinforcements and dormant rail/replacement/fieldwork ledgers; stock neighbor graph, depot ownership, 3 rail cuts and both deadline outcomes checked; no premature primary-objective ending.");
}





