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
var data=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Inputs",args.Length>2?args[2]:"pilot.json"))).RootElement;
var mod=Path.Combine(root,"Package","Hood-Strikes-North-Columbia");
var utable=T("CSVTables").GetField("Units").GetValue(null);
object[] csvArgs={File.ReadAllText(Path.Combine(mod,"CSV","Units.csv")),"Units.csv",null};
var patches=((IEnumerable)utable.GetType().GetMethod("Parse").Invoke(utable,csvArgs)).Cast<object>().ToList();
if(((IEnumerable)csvArgs[2]).Cast<object>().Any())throw new InvalidDataException("Engine SDK rejected unit table: "+string.Join(",",(IEnumerable)csvArgs[2]));
var maker=utable.GetType().GetMethod("CreateItem");
var byKey=patches.ToDictionary(p=> {
    var unit=maker.Invoke(utable,new[]{p});
    var n=(string)Get(unit,"Name");return n[(n.LastIndexOf('[')+1)..^1];
});
var original=File.ReadAllLines(Path.Combine(root,"Inputs","original-ids.txt"));
var ids=original.Concat(byKey.Keys.Except(original).OrderBy(x=>x,StringComparer.Ordinal))
    .Select((s,i)=>(s,i)).ToDictionary(x=>x.s,x=>x.i+1);
string J(JsonElement e,string k)=>e.GetProperty(k).GetString();
int N(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
bool B(JsonElement e,string k)=>e.TryGetProperty(k,out var a)&&a.GetBoolean();
bool Flag(object o,string k)=>(bool)Get(o,k);
int Int(object o,string k)=>Convert.ToInt32(Get(o,k));
void Require(bool p,string why){if(!p)throw new InvalidDataException(why);}
const string blue="HSN Union", gray="HSN Confederacy";
string Country(string id)=>id=="cs"?gray:blue;
string Army(string c)=>c==blue?"Army of the Ohio":"Army of Tennessee";
var armySets=data.EnumerateArray().ToList();
var turnType=T("TurnManager");
var mapMethods=T("MapGO");
foreach(var stage in armySets){
    var title=J(stage,"title");
    var human=J(stage,"human")=="Union"?blue:gray;
    var g=New("GameData");
    var map=RuntimeHelpers.GetUninitializedObject(T("Map")); // graphical constructor needs Unity weather services
    Set(g,"map",map); Set(g,"sessionID",Guid.NewGuid()); Collection(g,"messages");
    var sides=(IList)Collection(g,"listOfPlayers");
    var options=New("GameSettings");
    foreach(var k in new[]{"fogOfWarON","zoneOfControlON","moraleON","prototypesDisabled","manpowerON","finiteManpower","complexSuppliesON","saveLocked"})Set(options,k,true);
    Set(g,"gameSettings",options);
    int w=N(stage,"w"),h=N(stage,"h"),turns=12;
    Set(map,"SizeX",w);Set(map,"SizeY",h);Set(map,"Date",new DateTime(1864,11,27));
    Set(map,"ScenarioName",title);Set(map,"FileName",title);
    Set(map,"IsCampaign",false);
    foreach(var field in new[]{"NextMap","NextMap2","NextMapDefeat","NextMap2Defeat"})Set(map,field,"");
    string obj=J(stage,"objective");
    Set(map,"ScenarioDescription",human==gray?
        "COLUMBIA, TENNESSEE | THE DUCK RIVER | ARMY OF TENNESSEE\n\nHold Franklin Pike - North Road when round 12 ends. You move first. The town is not the objective. The railroad span is northwest of town; the wagon bridge is east. Davis Ford is off this board. Select Stevenson or Johnson to see the opening brigade line.\n\nOpen Field Orders to have Forrest scout a crossing or keep those points for reserve ammunition. An intact road matters to wagons; a repaired wagon bridge does not restore the railroad.":
        "COLUMBIA, TENNESSEE | THE DUCK RIVER | ARMY OF THE OHIO\n\nHold Franklin Pike - North Road through round 12. Ruger covers the railroad bridge; keep a reserve that can reach the wagon bridge east of town. Keep an exit toward your wagon park on the pike. Select Reilly or Henderson to see the opening line; if both brigades take strain, their seam can buckle.\n\nOpen Field Orders to scout with Wilson or draw reserve ammunition. Both use the same command points.");
    Set(map,"ScenarioVictoryText",human==gray?"The Army of Tennessee cut the north road.":"The Army of the Ohio kept its road north.");
    Set(map,"ScenarioDefeatText",human==gray?"The Army of the Ohio kept its road north.":"The Army of Tennessee cut the north road.");
    Set(map,"NumberOfTurnsToWin",turns);Set(map,"NumberOfDaysThatGoesByPerTurn",0);
    foreach(var k in new[]{"DisablePurchases","DisableResearch","DisableUpkeep","DisableWeather","InitializedManpower"})Set(map,k,true);
    Set(map,"DamageToWinFaction","Both");Set(map,"TilesToBombFaction","Both");
    Set(map,"WeatherChanceTable",new[]{35,30,35,40,15,8,5,15,35,50,15,35});
    Set(map,"BaseWeatherPredictionAccuracy",100);Set(map,"MaxTurnsPrediction",8);Set(map,"DailyWeatherPredictionAccuracyLoss",10);
    Set(map,"WeatherSeed",18641127);
    foreach(var k in new[]{"listOfVPThatNeedsToBeHeld","listOfUnitsThatNeedToBeKilled","generatedRailroadPairs","Notifications","Events"})Collection(map,k);
    var deadline=(IDictionary)Get(map,"listOfVPThatNeedsToBeHeld");
    var grid=Array.CreateInstance(T("Tile"),w,h);Set(map,"TilesTable",grid);
    var pmap=new Dictionary<string,object>();
    foreach(var country in new[]{gray,blue}) {
        var enemy=country==blue?gray:blue;
        var p=New("Player",Army(country));
        sides.Add(p);pmap.Add(country,p);
        Set(p,"Country",country);Set(p,"Faction",country==blue?"Allies":"Axis");
        Set(p,"IsPlaying",country==gray);Set(p,"IsPlayingFirst",country==gray);Set(p,"IsComputer",country!=human);
        Set(p,"MoneyAmount",country==blue?75:65);
        Set(p,"FixedIncome",0);Set(p,"BonusIncome",0);Set(p,"BonusManpower",0);
        T("Player").GetMethod("SetAvailableManpower").Invoke(p,new object[]{country==blue?120:120});
        ((HashSet<string>)Collection(p,"PlayersAtWar")).Add(Army(enemy));Collection(p,"AlliedPlayers");
    }
    var places=stage.GetProperty("places").EnumerateArray().ToDictionary(p=>(p[1].GetInt32(),p[2].GetInt32()));
    foreach(var r in stage.GetProperty("cells").EnumerateArray()){
        int x=N(r,"x"),y=N(r,"y");
        bool bridge=B(r,"bridge"),rail=B(r,"rail"),road=B(r,"road"),work=B(r,"works");
        string terrain=J(r,"t"); string side=Country(J(r,"owner"));
        var t=New("Tile");
        var isWater=terrain=="water"&&!bridge;
        var kind=bridge?"Bridge":isWater?"River":road?"Road":terrain is "forest" or "woods"?"Forest":terrain=="rough"?"Hill":terrain=="town"?"City":"Plain";
        // Hex of Steel resolves artwork by Season and Name, not by Type.
        var sprite=kind switch {
            "Bridge"=>rail?"Rail Bridge":"Wagon Bridge",
            "Road"=>terrain is "forest" or "woods"?"Woodland Road":"Road",
            "River"=>"River","Forest"=>"Woodland","Hill"=>"Ridge",_=>"Meadow"
        };
        var name=r.TryGetProperty("art",out var art)?art.GetString():"GTP "+sprite;
        Require(File.Exists(Path.Combine(mod,"Graphics","Tiles","Summer",name+".png")),"Missing terrain sprite: "+name);
        Set(t,"Name",name);Set(t,"Type",kind);Set(t,"IsOfficial",false);Set(t,"Season","Summer");
        Set(t,"FilterType",kind switch{"Bridge" or "Road"=>"FilterRoad","River"=>"FilterRiver","Forest"=>"FilterForest","Hill"=>"FilterHill",_=>"FilterAll"});
        Set(t,"MPCost",isWater?4:bridge?2:road?1:kind is "Forest" or "Hill"||terrain=="creek"?3:2);
        Set(t,"DamageModificator",work?28:kind is "Forest" or "Hill"?17:0);
        Set(t,"Bridge",bridge);
        var span=bridge?J(r,"span"):null;
        bool initialClosed=false;
        Set(t,"IsBridgeDestroyed",initialClosed);Set(t,"Railroad",rail&&!isWater);
        if(bridge)Set(t,"CityName",span);
        if(initialClosed){
            Require(File.Exists(Path.Combine(mod,"Graphics","Tiles","Summer",name+" destroyed.png")),"Missing closed crossing artwork");
            Set(t,"Name",name+" destroyed");
        }
        Set(t,"Capturable",!isWater);
        Set(t,"OwnerName",Army(side));Set(t,"OriginalCountryOwner",side);
        Set(t,"PosX",x);Set(t,"PosY",y);
        if(places.TryGetValue((x,y),out var p)){
            Require(!isWater&&!bridge,"Water control");
            side=Country(p[3].GetString());Set(t,"OwnerName",Army(side));Set(t,"OriginalCountryOwner",side);
            bool strategic=p.GetArrayLength()<5||p[4].GetBoolean();
            bool depot=p[0].GetString()=="Union wagon park"||p[0].GetString()=="Lee’s issue point";
            Set(t,"IsVictoryPoint",strategic||depot);Set(t,"PrimaryObjective",strategic);Set(t,"CityName",p[0].GetString());Set(t,"IsReinforcementTile",depot);
            Set(t,"MoneyProductionPerTurn",0);Set(t,"OccupiedMoneyProductionPerTurn",0);
            if(p[0].GetString()==obj)deadline.Add(t,"Allies");
        }
        grid.SetValue(t,x,y);
    }
    T("GameData").GetField("_instance",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,g);
    T("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,Array.Empty<object>());
    Require(deadline.Count==1,"Only one hold-at-deadline target");
    var objective=deadline.Keys.Cast<object>().Single();
    var owner=T("Tile").GetField("ownerPlayer",ins);
    turnType.GetField("humanPlayer").SetValue(null,pmap[human]);turnType.GetField("currPlayer").SetValue(null,pmap[human]);
    Set(map,"turnCount",turns+1);
    foreach(var v in new[] {gray,blue}){
        owner.SetValue(objective,pmap[v]);
        var outcome=mapMethods.GetMethod("CheckEndOfScenarioHoldingVPs").Invoke(null,null).ToString();
        Require(outcome==(v==human?"VICTORY":"DEFEAT"),"Deadline did not distinguish "+v+": "+outcome);
    }
    owner.SetValue(objective,null);Set(map,"turnCount",0);
    turnType.GetField("humanPlayer").SetValue(null,null);turnType.GetField("currPlayer").SetValue(null,null);
    var used=new HashSet<(int,int)>();
    var roster=new HashSet<string>();
    foreach(var r in stage.GetProperty("units").EnumerateArray()){
        var key=J(r,"key");var country=J(r,"side")=="Union"?blue:gray;

        var unit=maker.Invoke(utable,new[]{byKey[key]});
        Set(unit,"ID",ids[key]);Set(unit,"OwnerName",Army(country));
        Set(unit,"CustomName",J(r,"name"));Set(unit,"ForcedCustomName",true);
        Set(unit,"CurrHP",Get(unit,"MaxHP"));Set(unit,"CurrMP",Get(unit,"MaxMP"));Set(unit,"CurrAmmo",Get(unit,"MaxAmmo"));
        Set(unit,"CurrAutonomy",Get(unit,"MaxAutonomy"));Set(unit,"ActionPoints",2);Set(unit,"Morale",100);
        Set(unit,"IsCoreUnit",false);
        Set(unit,"FacingRotation",country==blue?"SOUTH":"NORTH");
        int x=N(r,"x"),y=N(r,"y");
        var pos=grid.GetValue(x,y);
        Require(pos!=null&&used.Add((x,y))&&(string)Get(pos,"Type")!="River"&&!Flag(pos,"Bridge")&&!Flag(pos,"IsVictoryPoint"),"Invalid starting hex: "+key);
        Set(pos,"GroundUnit",unit);
        Set(pos,"OwnerName",Army(country));Set(pos,"OriginalCountryOwner",country);
        ((IList)Get(pmap[country],"ListOfUnits")).Add(unit);
        roster.Add(key);
    }
    var tiles=grid.Cast<object>().ToList();
    Require(tiles.Count(x=>Flag(x,"Bridge"))==2,"Expected two survey crossings");
    Require(tiles.Count(x=>Flag(x,"Bridge")&&Flag(x,"Railroad"))==1,"Expected only one rail crossing");
    Require(tiles.Where(x=>Flag(x,"IsReinforcementTile")).All(x=>Int(x,"MoneyProductionPerTurn")==0),"Depot credits not finite");
    Require(tiles.Count==1518 && roster.Count==19,"Map/roster count");
    foreach(var t in tiles.Where(x=>Flag(x,"Bridge")||(string)Get(x,"Type")=="River")){
        t.GetType().GetMethod("SetRuntimeOptimizations").Invoke(t,null);
        var k=Get(t,"enumType").ToString();
        Require(Flag(t,"Bridge")?k=="PLAIN"&&Int(t,"MPCost")==2:k=="RIVER","SDK river/bridge classification");
    }
    Require(tiles.All(x=>!Flag(x,"IsBridgeDestroyed")) && Flag(grid.GetValue(19,6),"Bridge") && Flag(grid.GetValue(33,20),"Bridge"),"Survey opening expects its two sites open");
    Require(tiles.Count(x=>Get(x,"GroundUnit") is object u&&Flag(u,"IsEngineers"))==2,"One engineer each");
    string output=Path.Combine(mod,"Maps",title+".sav");
    Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    using var stream=File.Create(output);
    using var compressed=new DeflateStream(stream,CompressionLevel.Optimal);
    new BinaryFormatter().Serialize(compressed,g);
    Console.WriteLine($"Wrote {title}: {w}×{h} / {roster.Count} placed / {tiles.Count(x=>Flag(x,"Bridge"))} bridge hexes / native result checks pass");
}
