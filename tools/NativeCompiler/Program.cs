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
var logistics=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"tools","Data","ChickamaugaLogistics.json"))).RootElement;
var depotSites=logistics.GetProperty("sites").EnumerateArray().ToDictionary(j=>j.GetProperty("id").GetString());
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
const string corridor="Rossville road";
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
    Set(map,"ScenarioDescription",human==blue
        ?"ARMY OF THE CUMBERLAND\nKeep Rossville Road open through round 18. Snodgrass Hill guards the approach; Kelly Field and the crossings shape the battle, but do not replace the road objective. The Confederates move first. Guard the marked wagon depots to sustain ammunition and marching supplies. The rounds are abstract, not clock hours."
        :"ARMY OF TENNESSEE\nTake Rossville Road and hold it at the close of round 18. The approaches through Kelly Field and Snodgrass Hill leave more than one way north. Guard the crossings and your own roads. Guard the marked wagon depots to sustain ammunition and marching supplies. The rounds are abstract, not clock hours.");
    Set(map,"ScenarioVictoryText",human==blue?"The army kept its road to Rossville open.":"The army cut the Union road to Rossville.");
    Set(map,"ScenarioDefeatText",human==blue?"The army lost its road to Rossville.":"The Union kept its road to Rossville open.");
    Set(map,"NumberOfTurnsToWin",18);
    foreach(var k in new[]{"DisablePurchases","DisableResearch","DisableUpkeep","DisableWeather","DisableManpower"})Set(map,k,true);
    Set(map,"DamageToWinFaction","Both");Set(map,"TilesToBombFaction","Both");
    Set(map,"WeatherChanceTable",new[]{35,30,35,40,15,8,5,15,35,50,35,40});
    Set(map,"BaseWeatherPredictionAccuracy",100);Set(map,"MaxTurnsPrediction",8);Set(map,"DailyWeatherPredictionAccuracyLoss",10);
    Set(map,"WeatherSeed",18630919);Set(map,"OverlayOpacity",1f);
    foreach(var k in new[]{"listOfVPThatNeedsToBeHeld","listOfUnitsThatNeedToBeKilled","generatedRailroadPairs","Notifications"})Collection(map,k);
    var held=(IDictionary)Get(map,"listOfVPThatNeedsToBeHeld");
    var depots=new List<object>();
    var events=(IList)Collection(map,"Events");
    var grid=Array.CreateInstance(T("Tile"),dims.Item1,dims.Item2);Set(map,"TilesTable",grid);
    foreach(var country in new[]{gray,blue}) {
        string name=Army(country),enemy=Army(country==blue?gray:blue);
        var p=New("Player",name);
        sides.Add(p);
        Set(p,"Country",country);Set(p,"MoneyAmount",logistics.GetProperty("openingStores").GetProperty(country).GetInt32());Set(p,"Faction",country==blue?"Allies":"Axis");
        Set(p,"IsPlaying",country==gray);Set(p,"IsPlayingFirst",country==gray);Set(p,"IsComputer",country!=human);
        ((HashSet<string>)Collection(p,"PlayersAtWar")).Add(enemy);
        Collection(p,"AlliedPlayers");
    }
    object MakeTile(string kind,bool bridge,string owner){
        var t=New("Tile");
        string asset=kind switch{
            "Forest"=>"ANA Woods","Hill"=>"ANA Ridge","Road"=>"ANA Road",
            "Bridge"=>"ANA Bridge","River"=>"ANA Creek",_=>"ANA Meadow"
        };
        Set(t,"Name",asset);Set(t,"IsOfficial",false);Set(t,"Type",kind);
        Set(t,"FilterType",kind switch {"Forest"=>"FilterForest","Road" or "Bridge"=>"FilterRoad","River"=>"FilterRiver",_=>"FilterAll"});
        Set(t,"Season","Summer");Set(t,"MPCost",kind switch {"Road"=>1,"Forest" or "Hill"=>3,"River"=>4,_=>2});
        Set(t,"DamageModificator",kind=="Forest"?20:kind=="Hill"?12:0);Set(t,"Capturable",true);Set(t,"Bridge",bridge);Set(t,"Railroad",false);
        if(owner!=null){Set(t,"OwnerName",Army(owner));Set(t,"OriginalCountryOwner",owner);}
        return t;
    }
    for(int x=0;x<dims.Item1;x++)for(int y=0;y<dims.Item2;y++)grid.SetValue(MakeTile("Plain",false,null),x,y);
    foreach(var c in cells.Values){
        int x=N(c,"X"),y=N(c,"Y");var stock=J(c,"Name");
        var elevated=stock=="Plain"&&N(c,"z")>=790;
        bool crossing=c.GetProperty("Bridge").GetBoolean();
        var t=MakeTile(crossing?"Bridge":elevated?"Hill":stock,crossing,J(c,"Owner"));
        if(stock=="Road"&&J(c,"t")=="woods"){Set(t,"DamageModificator",12);Set(t,"Name","ANA Woodland Road");}
        if(stock=="Forest"&&(x*17+y*13)%5<2)Set(t,"Name","ANA Deep Woods");
        if(c.TryGetProperty("Artwork",out var art))Set(t,"Name",art.GetString());
        if(c.TryGetProperty("Label",out var name)){
            Set(t,"CityName",name.GetString());Set(t,"IsVictoryPoint",true);
            Set(t,"PrimaryObjective",required.Contains(name.GetString()));
            Set(t,"SecondaryObjective",!required.Contains(name.GetString()));
            if(name.GetString()==corridor){
                if(J(c,"Owner")!=blue || stock=="River")
                    throw new InvalidDataException("Rossville must start on the Union bank.");
                held.Add(t,"Allies");
            }
        }
        if(depotSites.TryGetValue(J(c,"id"),out var site)){
            if(stock!="Road"||c.TryGetProperty("Label",out _)||J(c,"Owner")!=J(site,"country"))
                throw new InvalidDataException("Depot shall be on a separate friendly road hex: "+J(c,"id"));
            Set(t,"CityName",J(site,"label"));Set(t,"IsVictoryPoint",true);Set(t,"IsReinforcementTile",true);
            Set(t,"MoneyProductionPerTurn",N(site,"receipts"));Set(t,"OccupiedMoneyProductionPerTurn",0);
            depots.Add(t);
        }
        grid.SetValue(t,x,y);
    }
    T("GameData").GetField("_instance",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,g);
    T("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,Array.Empty<object>());
    foreach(var c in cells.Values.Where(c=>J(c,"Name")=="River")) {
        var tile=grid.GetValue(N(c,"X"),N(c,"Y"));
        tile.GetType().GetMethod("SetRuntimeOptimizations").Invoke(tile,null);
        bool bridge=c.GetProperty("Bridge").GetBoolean();
        var classification=Get(tile,"enumType").ToString();
        if(bridge ? classification!="PLAIN" || V(tile,"MPCost")!=2 || !B(tile,"Bridge")
                  : classification!="RIVER" || B(tile,"Bridge"))
            throw new InvalidDataException("SDK water-passability classification changed: "+J(c,"id"));
    }
    Console.WriteLine("PASS: all four crossing hexes classify as native passable bridge terrain (2 MP); remaining creek hexes are native river.");
    if(depots.Count!=4)throw new InvalidDataException("Expected four rear supply sites.");
    var tileSdk=T("Tile");var supplied=tileSdk.GetMethod("IsValidSupplySource",ins);
    var stockOwner=tileSdk.GetField("ownerPlayer",ins);
    foreach(var depot in depots) {
        var owner=sides.Cast<object>().Single(p=>Get(p,"Name").Equals(Get(depot,"OwnerName")));
        stockOwner.SetValue(depot,owner);
        try {
            Set(owner,"isAlliedWithGivenPlayer",true);
            if(!(bool)supplied.Invoke(depot,null))throw new InvalidDataException("Friendly depot not recognized.");
            Set(owner,"isAlliedWithGivenPlayer",false);
            if((bool)supplied.Invoke(depot,null))throw new InvalidDataException("Enemy depot supplies the wrong army.");
        } finally {
            Set(owner,"isAlliedWithGivenPlayer",false);stockOwner.SetValue(depot,null);
        }
        if(!B(depot,"Capturable")||B(depot,"PrimaryObjective")||B(depot,"SecondaryObjective")||V(depot,"OccupiedMoneyProductionPerTurn")!=0)
            throw new InvalidDataException("A depot changed victory scoring or grants captured receipts.");
    }
    Console.WriteLine("PASS: four native supply sources accept friendly ownership, reject enemy ownership and grant no captured receipts.");

    if(held.Count!=1)throw new InvalidDataException("Native turn limit needs exactly one held objective.");
    var objective=held.Keys.Cast<object>().Single();
    int ox=V(objective,"PosX"),oy=V(objective,"PosY");
    if(!ReferenceEquals(objective,grid.GetValue(ox,oy)))throw new InvalidDataException("Held objective does not refer to the board hex.");
    Console.WriteLine($"Native deadline: 18 rounds; Union-held {corridor} at {ox},{oy}.");
    // Evaluate the exact SDK deadline gates using the actual generated Tile key.
    // Both sides have completed round 18 when the first player (Axis) resumes on round 19.
    var tm=T("TurnManager");
    var first=sides.Cast<object>().Single(p=>B(p,"IsPlayingFirst"));
    var player=sides.Cast<object>().Single(p=>!B(p,"IsComputer"));
    var blueSide=sides.Cast<object>().Single(p=>(string)Get(p,"Country")==blue);
    tm.GetField("humanPlayer").SetValue(null,player);
    tm.GetField("currPlayer").SetValue(null,first);
    var mapLogic=T("MapGO");
    string Stock(string method)=>mapLogic.GetMethod(method).Invoke(null,null).ToString();
    var ownerField=objective.GetType().GetField("ownerPlayer",ins);
    try {
        Set(map,"turnCount",18);ownerField.SetValue(objective,blueSide);
        if(Stock("HasReachedTurnLimit")!="ONGOING" || Stock("CheckEndOfScenarioHoldingVPs")!="ONGOING")
            throw new InvalidDataException("Deadline ended prematurely.");
        Set(map,"turnCount",19);
        if(Stock("HasReachedTurnLimit")!="TURN_LIMIT_REACHED" ||
           Stock("CheckEndOfScenarioHoldingVPs")!=(human==blue?"VICTORY":"DEFEAT"))
            throw new InvalidDataException("Incorrect Union-held outcome.");
        ownerField.SetValue(objective,first);
        if(Stock("CheckEndOfScenarioHoldingVPs")!=(human==gray?"VICTORY":"DEFEAT"))
            throw new InvalidDataException("Incorrect Confederate-held outcome.");
        Console.WriteLine("PASS: stock SDK: playable through round 18; both Rossville ownership outcomes at round rollover.");
    } finally {
        Set(map,"turnCount",0);ownerField.SetValue(objective,null);
        tm.GetField("humanPlayer").SetValue(null,null);tm.GetField("currPlayer").SetValue(null,null);
    }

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
        var movement=Get(u,"MovementSound") as string;
        var attack=Get(u,"AttackSound") as string;
        if(!File.Exists(Path.Combine(mod,"Sounds","Movement",movement+".wav"))
           || !File.Exists(Path.Combine(mod,"Sounds","Attack",attack+".wav")))
           throw new InvalidDataException("Native sound missing: "+name+" "+movement+" / "+attack);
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
