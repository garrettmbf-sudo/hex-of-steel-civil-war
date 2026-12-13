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
using System.Globalization;
// Only constructs fresh authored data. Deserialization below is restricted to this invocation's own output.
var sdk=Path.GetFullPath(args[0]); var root=Path.GetFullPath(args[1]);
var mod=Path.Combine(root,"candidate","ANA-Shiloh-Corinth");
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{var path=Path.Combine(sdk,n.Name+".dll");return File.Exists(path)?ctx.LoadFromAssemblyPath(path):null;};
var asm=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
Type T(string n)=>asm.GetType(n,true);
object New(string n,params object[] a)=>Activator.CreateInstance(T(n),a);
const BindingFlags ins=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
object Get(object o,string n)=>o.GetType().GetProperty(n,ins)?.GetValue(o)??o.GetType().GetField(n,ins)?.GetValue(o);
object ConvertTo(object v,Type t){if(v==null||t.IsInstanceOfType(v))return v;if(t.IsEnum)return Enum.Parse(t,(string)v);if(v is Array src&&t.IsArray){var a=Array.CreateInstance(t.GetElementType(),src.Length);for(int i=0;i<src.Length;i++)a.SetValue(ConvertTo(src.GetValue(i),t.GetElementType()),i);return a;}return Convert.ChangeType(v,t,CultureInfo.InvariantCulture);}
void Set(object o,string n,object v){var t=o.GetType();var f=t.GetField("<"+n+">k__BackingField",ins)??t.GetField(n,ins);if(f!=null){f.SetValue(o,ConvertTo(v,f.FieldType));return;}var p=t.GetProperty(n,ins)??throw new InvalidDataException(t.Name+"."+n);p.SetValue(o,ConvertTo(v,p.PropertyType));}
object Collection(object o,string n){var t=o.GetType().GetField(n,ins)?.FieldType??o.GetType().GetProperty(n,ins)?.PropertyType;var c=Activator.CreateInstance(t??throw new InvalidDataException(n));Set(o,n,c);return c;}
void Verify(bool b,string s){if(!b)throw new InvalidDataException(s);}
var data=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"data","terrain.json"))).RootElement;
int width=data.GetProperty("columns").GetInt32(),height=data.GetProperty("rows").GetInt32();string title=data.GetProperty("title").GetString();
var tables=T("CSVTables");var table=tables.GetField("Tiles").GetValue(null);
object[] pa={File.ReadAllText(Path.Combine(mod,"CSV","Tiles.csv")),"Corinth Tiles.csv",null};
var patches=((IEnumerable)table.GetType().GetMethod("Parse").Invoke(table,pa)).Cast<object>().ToList();
var errors=((IEnumerable)pa[2]).Cast<object>().ToList();Verify(errors.Count==0,"CSV parse: "+string.Join(";",errors));
var make=table.GetType().GetMethod("CreateItem");
var profiles=patches.ToDictionary(p=>(string)Get(make.Invoke(table,new[]{p}),"Name"));
var g=New("GameData");var map=RuntimeHelpers.GetUninitializedObject(T("Map"));Set(g,"map",map);Set(g,"sessionID",Guid.NewGuid());Collection(g,"messages");
var sides=(IList)Collection(g,"listOfPlayers");var settings=New("GameSettings");Set(g,"gameSettings",settings);
foreach(var key in new[]{"fogOfWarON","zoneOfControlON","moraleON","prototypesDisabled"})Set(settings,key,true);
Set(map,"SizeX",width);Set(map,"SizeY",height);Set(map,"Date",new DateTime(1862,4,3));Set(map,"NumberOfDaysThatGoesByPerTurn",0);Set(map,"NumberOfTurnsToWin",0);
Set(map,"ScenarioName",title);Set(map,"FileName",title);
Set(map,"ScenarioDescription","TERRAIN / EDITOR STUDY — not a playable battle yet. Corinth, 3 April 1862. 150 yards per hex, north up. Original continuous illustrated spring terrain. Regional routes inherited from the supplied Shiloh reference; relief uses modern USGS elevation. Field/wood boundaries, town streets and individual buildings are estimates. No later siege works or redoubts. Creeks are passable land with extra MP cost. Native hills/defense do not claim terrain elevation LOS. No deployed forces, victory conditions, or campaign links in this version.");
Set(map,"ScenarioVictoryText","Terrain study only.");Set(map,"ScenarioDefeatText","Terrain study only.");
foreach(var key in new[]{"DisablePurchases","DisableResearch","DisableUpkeep","DisableWeather","DisableManpower"})Set(map,key,true);
Set(map,"DamageToWinFaction","Both");Set(map,"TilesToBombFaction","Both");
Set(map,"WeatherChanceTable",new[]{35,30,35,40,15,8,5,15,35,50,35,40});Set(map,"BaseWeatherPredictionAccuracy",100);Set(map,"MaxTurnsPrediction",8);Set(map,"DailyWeatherPredictionAccuracyLoss",10);Set(map,"WeatherSeed",18620403);
var ov=data.GetProperty("overlay");Set(map,"OverlayOpacity",1f);Set(map,"OverlayPath",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","War Frogs Studio","Hex of Steel","MODS","ANA-Shiloh-Corinth","Overlays",ov.GetProperty("file").GetString()));Set(map,"OverlayPosX",ov.GetProperty("posX").GetSingle());Set(map,"OverlayPosY",ov.GetProperty("posY").GetSingle());Set(map,"OverlayScale",ov.GetProperty("scale").GetSingle());
foreach(var key in new[]{"listOfVPThatNeedsToBeHeld","listOfUnitsThatNeedToBeKilled","generatedRailroadPairs","Notifications","Events"})Collection(map,key);
Set(map,"EventIDs",0);
var ownerByName=new Dictionary<string,object>();
foreach(var side in new[]{"Confederacy","Union"}){var p=New("Player","SH26 "+side);sides.Add(p);ownerByName[side]=p;Set(p,"Country","SH26 "+side);Set(p,"Faction",side=="Union"?"Allies":"Axis");Set(p,"IsComputer",side=="Union");Set(p,"IsPlaying",side=="Confederacy");Set(p,"IsPlayingFirst",side=="Confederacy");((HashSet<string>)Collection(p,"PlayersAtWar")).Add("SH26 "+(side=="Union"?"Confederacy":"Union"));Collection(p,"AlliedPlayers");}
var grid=Array.CreateInstance(T("Tile"),width,height);Set(map,"TilesTable",grid);int creek=0,rail=0,road=0;
foreach(var c in data.GetProperty("cells").EnumerateArray()){
 int x=c.GetProperty("x").GetInt32(),y=c.GetProperty("y").GetInt32();string name=c.GetProperty("profile").GetString();var tile=make.Invoke(table,new[]{profiles[name]});
 Set(tile,"IsOfficial",false);Set(tile,"SeasonNeverChanges",true);Set(tile,"OwnerName","SH26 Confederacy");Set(tile,"OriginalCountryOwner","SH26 Confederacy");
 grid.SetValue(tile,x,y);Verify(File.Exists(Path.Combine(mod,"Graphics","Tiles","Summer",name+".png")),"missing art");
 Verify((int)Convert.ChangeType(Get(tile,"MPCost"),typeof(int))==c.GetProperty("mp").GetInt32(),"persistent cost mismatch");
 if(c.GetProperty("creek").GetBoolean()){creek++;Verify(Get(tile,"Type").ToString()!="River"&&Get(tile,"Type").ToString()!="Sea","creek water barrier");}
 if(c.GetProperty("rail").GetBoolean())rail++;if(c.GetProperty("road").GetBoolean())road++;
}
foreach(var group in data.GetProperty("landmarks").EnumerateArray().GroupBy(lm=>(lm.GetProperty("cell")[0].GetInt32(),lm.GetProperty("cell")[1].GetInt32()))){var tile=grid.GetValue(group.Key.Item1,group.Key.Item2);Set(tile,"CityName",string.Join(" / ",group.Select(lm=>lm.GetProperty("name").GetString())));Verify(!(bool)Get(tile,"IsVictoryPoint"),"decorative place became VP");}
T("GameData").GetField("_instance",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,g);
T("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,Array.Empty<object>());
int links=0;
for(int x=0;x<width;x++)for(int y=0;y<height;y++){
 var tile=grid.GetValue(x,y);T("Tile").GetMethod("SetRuntimeOptimizations").Invoke(tile,null);Verify(Convert.ToInt32(Get(tile,"PosX"))==x&&Convert.ToInt32(Get(tile,"PosY"))==y,"native position mismatch");
 foreach(var n in (IEnumerable)Get(tile,"neighbours")){
  int nx=Convert.ToInt32(Get(n,"PosX")),ny=Convert.ToInt32(Get(n,"PosY"));
  double a=x*4.416729559300637,b=(y+(x%2==0?.5:0))*5.1,aa=nx*4.416729559300637,bb=(ny+(nx%2==0?.5:0))*5.1;
  Verify(Math.Abs(Math.Sqrt((a-aa)*(a-aa)+(b-bb)*(b-bb))-5.1)<.001,"geometry disagrees with native neighbor");links++;
 }
}
Directory.CreateDirectory(Path.Combine(mod,"Maps"));var output=Path.Combine(mod,"Maps",title+".sav");
using(var f=File.Create(output))using(var zip=new DeflateStream(f,CompressionLevel.Optimal))new BinaryFormatter().Serialize(zip,g);
using(var f=File.OpenRead(output))using(var zip=new DeflateStream(f,CompressionMode.Decompress)){
 var back=new BinaryFormatter().Deserialize(zip);var bg=(Array)Get(Get(back,"map"),"TilesTable");Verify(bg.Length==width*height,"roundtrip hexes");Verify(((IList)Get(back,"listOfPlayers")).Count==2,"roundtrip players");
 Verify(bg.Cast<object>().Count(t=>Get(t,"GroundUnit")!=null)==0,"unexpected troops");Verify(bg.Cast<object>().Count(t=>(bool)Get(t,"IsVictoryPoint"))==0,"unexpected objectives");Verify(bg.Cast<object>().All(t=>(bool)Get(t,"SeasonNeverChanges")),"season lock lost");Verify(bg.Cast<object>().All(t=>(string)Get(t,"OwnerName")=="SH26 Confederacy"),"invented Union occupation in departure map");
}
var report=new{hexes=grid.Length,profiles=profiles.Count,creekHexes=creek,railHexes=rail,roadHexes=road,nativeNeighborLinks=links,csvErrors=errors.Count,authoredSaveRoundtrip=true,units=0,objectives=0,gameAssemblySHA256=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(sdk,"Assembly-CSharp.dll")))),nativeClientAcceptance="NOT RUN"};
File.WriteAllText(Path.Combine(root,"evidence","native-checks.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine(JsonSerializer.Serialize(report));
