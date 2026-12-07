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
var data=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"tools","Data","Chickamauga.json"))).RootElement;
var mod=Path.Combine(root,"A-Nation-Asunder");
var tables=T("CSVTables");var utable=tables.GetField("Units").GetValue(null);
object[] csvArgs={File.ReadAllText(Path.Combine(mod,"CSV","Units.csv")),"Units.csv",null};
var patches=((IEnumerable)utable.GetType().GetMethod("Parse").Invoke(utable,csvArgs)).Cast<object>().ToList();
if(((IEnumerable)csvArgs[2]).Cast<object>().Any())throw new InvalidDataException("Engine SDK rejected the unit table");
var maker=utable.GetType().GetMethod("CreateItem");
var byName=patches.ToDictionary(p=> {
    var unit=maker.Invoke(utable,new[]{p});
    return Get(unit,"Country")+"|"+Get(unit,"Name");
});
string J(JsonElement e,string k)=>e.GetProperty(k).GetString();
int N(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
var cells=data.GetProperty("Cells").EnumerateArray().ToDictionary(e=>J(e,"id"));
var dims=(N(data,"Columns"),N(data,"Rows"));
var required=new HashSet<string>{"Rossville road","Snodgrass Hill","Ringgold road entry","Jay’s Mill"};
var day=new DateTime(1863,9,19);
const string blue="ANA Union", gray="ANA Confederacy";
const string union="Army of the Cumberland", confed="Army of Tennessee";
bool B(object o,string field)=>(bool)Get(o,field);
int V(object o,string field)=>Convert.ToInt32(Get(o,field));
string Army(string c)=>c==blue?union:confed;
foreach(var human in new[]{blue,gray}) {
    var suffix=human==blue?"Union":"Confederate";
    var title="ANA - Chickamauga 1863 - "+suffix;
    var g=New("GameData");
    var map=RuntimeHelpers.GetUninitializedObject(T("Map")); // graphical constructor needs Unity weather services
    Set(g,"map",map);
    Set(g,"sessionID",Guid.NewGuid());
    Collection(g,"messages");
    var sides=(IList)Collection(g,"listOfPlayers");
    var options=New("GameSettings");
    Set(g,"gameSettings",options);
    foreach(var k in new[]{"fogOfWarON","zoneOfControlON","moraleON","prototypesDisabled"})Set(options,k,true);
    Set(map,"SizeX",dims.Item1);Set(map,"SizeY",dims.Item2);Set(map,"Date",day);
    Set(map,"ScenarioName",title);Set(map,"FileName",title);
    Set(map,"ScenarioDescription","September 1863. Brigade-scale conversion preview. The Union must hold its roads north while contesting the Confederate approaches. The Confederates must break through toward Rossville while protecting their own approaches. Turns are abstract, not clock hours.");
    Set(map,"ScenarioVictoryText","The army has secured the principal positions.");
    Set(map,"ScenarioDefeatText","The army has failed to secure the principal positions.");
    Set(map,"NumberOfTurnsToWin",18);
    foreach(var k in new[]{"DisablePurchases","DisableResearch","DisableUpkeep","DisableWeather","DisableManpower"})Set(map,k,true);
    Set(map,"DamageToWinFaction","Both");Set(map,"TilesToBombFaction","Both");
    Set(map,"WeatherChanceTable",new[]{35,30,35,40,15,8,5,15,35,50,35,40});
    Set(map,"BaseWeatherPredictionAccuracy",100);Set(map,"MaxTurnsPrediction",8);Set(map,"DailyWeatherPredictionAccuracyLoss",10);
    Set(map,"WeatherSeed",18630919);Set(map,"OverlayOpacity",1f);
    foreach(var k in new[]{"listOfVPThatNeedsToBeHeld","listOfUnitsThatNeedToBeKilled","generatedRailroadPairs","Notifications"})Collection(map,k);
    var events=(IList)Collection(map,"Events");
    var grid=Array.CreateInstance(T("Tile"),dims.Item1,dims.Item2);Set(map,"TilesTable",grid);
    foreach(var country in new[]{gray,blue}) {
        string name=Army(country),enemy=Army(country==blue?gray:blue);
        var p=New("Player",name);
        sides.Add(p);
        Set(p,"Country",country);Set(p,"Faction",country==blue?"Allies":"Axis");
        Set(p,"IsPlaying",country==gray);Set(p,"IsPlayingFirst",country==gray);Set(p,"IsComputer",country!=human);
        ((HashSet<string>)Collection(p,"PlayersAtWar")).Add(enemy);
        Collection(p,"AlliedPlayers");
    }
    object MakeTile(string kind,bool bridge,string owner){
        var t=New("Tile");
        string asset=kind switch{
            "Forest"=>"ANA Woods","Hill"=>"ANA Ridge","Road"=>"ANA Road",
            "River"=>bridge?"ANA Bridge":"ANA Creek",_=>"ANA Meadow"
        };
        Set(t,"Name",asset);Set(t,"IsOfficial",false);Set(t,"Type",kind);
        Set(t,"FilterType",kind switch {"Forest"=>"FilterForest","Road"=>"FilterRoad","River"=>"FilterRiver",_=>"FilterAll"});
        Set(t,"Season","Summer");Set(t,"MPCost",kind switch {"Road"=>1,"Forest" or "Hill"=>3,"River"=>4,_=>2});
        Set(t,"DamageModificator",kind=="Forest"?20:kind=="Hill"?12:0);Set(t,"Capturable",true);Set(t,"Bridge",bridge);Set(t,"Railroad",false);
        if(owner!=null){Set(t,"OwnerName",Army(owner));Set(t,"OriginalCountryOwner",owner);}
        return t;
    }
    for(int x=0;x<dims.Item1;x++)for(int y=0;y<dims.Item2;y++)grid.SetValue(MakeTile("Plain",false,null),x,y);
    foreach(var c in cells.Values){
        int x=N(c,"X"),y=N(c,"Y");var stock=J(c,"Name");
        var elevated=stock=="Plain"&&N(c,"z")>=790;
        var t=MakeTile(elevated?"Hill":stock,c.GetProperty("Bridge").GetBoolean(),J(c,"Owner"));
        if(stock=="Road"&&J(c,"t")=="woods"){Set(t,"DamageModificator",12);Set(t,"Name","ANA Woodland Road");}
        if(stock=="Forest"&&(x*17+y*13)%5<2)Set(t,"Name","ANA Deep Woods");
        if(c.TryGetProperty("Label",out var name)){
            Set(t,"CityName",name.GetString());Set(t,"IsVictoryPoint",true);
            Set(t,"PrimaryObjective",required.Contains(name.GetString()));
            Set(t,"SecondaryObjective",!required.Contains(name.GetString()));
        }
        grid.SetValue(t,x,y);
    }
    T("GameData").GetField("_instance",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,g);
    T("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,Array.Empty<object>());
    var nativeCells=cells.Values.ToDictionary(c=>grid.GetValue(N(c,"X"),N(c,"Y")));
    int totalEdges=0,wrongEdges=0;
    foreach(var c in cells.Values){
        var tile=grid.GetValue(N(c,"X"),N(c,"Y"));
        foreach(var neighbor in (IEnumerable)Get(tile,"neighbours")){
            if(!nativeCells.TryGetValue(neighbor,out var n))continue;
            var dq=N(c,"q")-N(n,"q");var dr=N(c,"r")-N(n,"r");
            totalEdges++;
            if(Math.Abs(dq)+Math.Abs(dr)+Math.Abs(dq+dr)!=2)wrongEdges++;
        }
    }
    if(totalEdges<4500||wrongEdges!=0)throw new InvalidDataException("Grid neighbors: "+wrongEdges+" mismatches out of "+totalEdges);
    Console.WriteLine("Game SDK initialized all "+totalEdges+" directed source neighbor links without a mismatch.");
    int id=0, riverChecked=0;
    foreach(var r in data.GetProperty("Units").EnumerateArray()){
        var effectives=J(r,"ModeledEffectives");
        var native=J(r,"NativeHex");var cell=cells[native];int x=N(cell,"X"),y=N(cell,"Y");
        var name=J(r,"Unit");var u=maker.Invoke(utable,new[]{byName[J(r,"Country")+"|"+name]});
        var country=J(r,"Country");Set(u,"ID",++id);Set(u,"OwnerName",Army(country));
        Set(u,"CustomName",name.Split(" [")[0].Replace("ANA ",""));Set(u,"ForcedCustomName",true);
        bool commander=B(u,"IsCommander"), battery=(string)Get(u,"Type")=="Artillery";
        if(!commander&&int.TryParse(effectives,out int strength)){
            int hp=battery?(strength>=65?8:6):Math.Max(7,Math.Min(13,(strength+85)/170));
            if(V(u,"MaxHP")!=hp)throw new InvalidDataException("CSV and native strength disagree: "+name);
        }
        Set(u,"CurrHP",Get(u,"MaxHP"));Set(u,"CurrMP",Get(u,"MaxMP"));Set(u,"CurrAmmo",Get(u,"MaxAmmo"));
        if((bool)T("Unit").GetMethod("CanMoveOnRivers",ins).Invoke(u,null))
            throw new InvalidDataException("Land formation can ford native river tiles: "+name);
        riverChecked++;
        Set(u,"CurrAutonomy",Get(u,"MaxAutonomy"));Set(u,"ActionPoints",1);Set(u,"Morale",100);
        if(J(r,"State")=="Scheduled"){
            var e=RuntimeHelpers.GetUninitializedObject(T("Event")); // editor constructor localizes the default title
            Set(e,"ID",events.Count+1);Set(e,"Group","None");Set(e,"Chance",100);
            Set(e,"CheckDate",day);Set(e,"DontCheckBeforeDate",day);
            Collection(e,"EventActions");Collection(e,"VPsToBeLost");
            Set(e,"Name","Arrival: "+Get(u,"CustomName"));Set(e,"MasterPlayer",country);Set(e,"CheckType","TURN_COUNT");Set(e,"TurnBasedEvent",true);
            Set(e,"CheckTurnCount",N(r,"Turn"));Set(e,"MaxExecutions",1);Set(e,"ExecutionsLeft",1);
            var act=New("EventAction");
            Set(act,"Type","SPAWN_UNIT");Set(act,"TargetPlayerName1",Army(country));
            Set(act,"PosX",x);Set(act,"PosY",y);Set(act,"Unit",u);Set(act,"UnitName",name);Set(act,"UnitCountry",country);
            ((IList)Get(e,"EventActions")).Add(act);
            if(!(bool)T("Event").GetMethod("IsEventReady",ins).Invoke(e,new object[]{false}))
                throw new InvalidDataException("Native engine rejects arrival: "+name);
            events.Add(e);
        }else{
            var t=grid.GetValue(x,y);
            if(Get(t,"GroundUnit")!=null||(string)Get(t,"Type")=="River")throw new InvalidDataException("Unsafe opening placement: "+name);
            Set(t,"GroundUnit",u);
            var p=sides.Cast<object>().Single(z=>(string)Get(z,"Country")==country);
            ((IList)Get(p,"ListOfUnits")).Add(u);
        }
    }
    Set(map,"EventIDs",events.Count);
    Console.WriteLine("Stock river-eligibility checks passed for all "+riverChecked+" land formations and scheduled arrivals.");
    var output=Path.Combine(mod,"Maps",title+".sav");
    using var stream=File.Create(output);
    using var compressed=new DeflateStream(stream,CompressionLevel.Optimal);
    new BinaryFormatter().Serialize(compressed,g);
    Console.WriteLine("Generated "+title+" – "+id+" formations and "+events.Count+" native arrival events");
}
