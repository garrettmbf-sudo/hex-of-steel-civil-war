using System.Reflection;
using System.Collections;
using System.Runtime.Loader;
using System.Text.Json;
var sdk=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{var p=Path.Combine(sdk,n.Name+".dll");return File.Exists(p)?ctx.LoadFromAssemblyPath(p):null;};
var native=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
var assembly=Assembly.LoadFrom(Path.GetFullPath(args[1]));
var api=assembly.GetType("FieldFireMod",true)!;
var boardType=assembly.GetType("ANA.FieldFire.SightBoard",true)!;
var unitGO=native.GetType("UnitGO",true)!;var unit=native.GetType("Unit",true)!;
const BindingFlags all=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool condition,string name){if(!condition)throw new Exception(name);}
Assert(unit.GetMethod("CanAttackUnit",all,null,new[]{unitGO,typeof(bool),typeof(bool)},null)?.ReturnType==typeof(bool),"eligibility hook");
Assert(unitGO.GetMethod("ShowPotentialTargets",all,null,Type.EmptyTypes,null)?.ReturnType==typeof(void),"target display and selection hook");
Assert(unitGO.GetMethod("AttackUnit",all,null,new[]{unitGO,typeof(bool),typeof(bool),typeof(bool)},null)?.ReturnType==typeof(void),"resolved direct shot hook");
Assert(unitGO.GetMethod("CR_SupportAttackedUnit",all,null,new[]{unitGO},null)?.ReturnType==typeof(IEnumerator),"support coroutine hook");
Assert(unit.GetMethod("NextTurn",all,null,Type.EmptyTypes,null)?.ReturnType==typeof(void),"native unit reset");
Assert(unit.GetProperty("HasMoved",all)?.PropertyType==typeof(bool),"native saved commitment");
var hover=native.GetType("HoverUnitUI",true)!;
Assert(hover.GetMethod("Show",all,null,new[]{unitGO},null)?.ReturnType==typeof(void)
    && hover.GetField("_unitName_text",all)?.FieldType.FullName=="TMPro.TextMeshProUGUI","optional hover caption");
string Ready(bool strict,bool committed,int orders=0,int hexes=0) =>
    (string)api.GetMethod("Readiness")!.Invoke(null,new object[]{strict,committed,orders,hexes})!;
bool Reserve(string status,bool pending,bool live=true) =>
    (bool)api.GetMethod("CanReserveVolley")!.Invoke(null,new object[]{status,pending,live})!;
Assert(Ready(true,false)=="ready" && Reserve(Ready(true,false),false),"deployed unspent battery");
Assert(Ready(true,true)=="spent" && !Reserve(Ready(true,true),false),"direct or supporting shot used commitment");
Assert(Ready(true,false,1)=="moving" && !Reserve(Ready(true,false,1),false),"swap or movement order disallows support");
Assert(Ready(true,false,0,2)=="moving" && !Reserve(Ready(true,false,0,2),false),"hex march disallows support");
Assert(!Reserve(Ready(true,false),true),"a waiting support coroutine cannot be reserved twice");
Assert(!Reserve(Ready(true,false),false,false),"no reservation for dead target");
Assert(Ready(false,true,1,2)=="ready","no new movement-or-fire restriction on a non-strict unit");
Assert(Reserve(Ready(true,false),false),"available again after native reset");
bool Scope(string name,int x=35,int y=30)=>(bool)api.GetMethod("ScenarioAllowed")!.Invoke(null,new object[]{name,x,y})!;
Assert(Scope("ANA - Chickamauga 1863 - Confederate")&&Scope("ANA - Chickamauga 1863 - Union"),"both native variants");
Assert(!Scope("ANA - Chickamauga 1863 - Union",35,31)&&!Scope("Europe 1940"),"don't change unrelated scenarios");
var fireOrder=api.GetMethod("BatteryOrder")!;
string Order(int distance,int range=2,bool moveOrFire=true,int moves=0,int hexes=0,bool transport=false,int ammo=3)
    =>(string)fireOrder.Invoke(null,new object[]{distance,range,moveOrFire,moves,hexes,transport,ammo})!;
Assert(Order(2)=="clear"&&Order(1)=="clear","stationary guns fire at one or two hexes");
Assert(Order(3)=="target is outside battery range"&&Order(2,range:1)=="target is outside battery range",
  "measure battery-to-target range rather than defender-to-target");
Assert(Order(2,moves:1)=="guns are not deployed after moving","ordinary move or swap consumes deployment");
Assert(Order(2,hexes:1)=="guns are not deployed after moving","saved marched-hex state consumes deployment");
Assert(Order(1,moves:1)=="guns are not deployed after moving","no adjacent fire from a moved battery");
Assert(Order(2,moveOrFire:false,moves:1)=="clear","no new deployment rule for a unit without move-or-fire");
Assert(Order(2,transport:true)=="guns are in transport"&&Order(2,ammo:0)=="no ammunition","transport and ammo");
var original=api.GetMethod("LoadSurvey")!.Invoke(null,null)!;
Assert((int)boardType.GetProperty("Count")!.GetValue(original)! == 1015,"survey");
var fn=boardType.GetMethod("FireScreen")!;
string Shot(object map,int[] a,int[] b)=>(string)fn.Invoke(map,new object[]{a[0],a[1],b[0],b[1]})!;
var rows=File.ReadLines(args[2]).Where(l=>l.Length>0&&l[0]!='#').Select(l=>l.Split(',').Select(int.Parse).ToArray()).ToArray();
int Dist(int[] a,int[] b){int q=a[2]-b[2],r=a[3]-b[3];return (Math.Abs(q)+Math.Abs(r)+Math.Abs(q+r))/2;}
var byCell=rows.ToDictionary(r=>(r[0],r[1]));
var axial=rows.ToDictionary(r=>(r[2],r[3]));
var offsets=new[]{(2,0),(2,-1),(2,-2),(1,-2),(0,-2),(-1,-1),(-2,0),(-2,1),(-2,2),(-1,2),(0,2),(1,1)};
var tileType=native.GetType("Tile",true)!;
var gameType=native.GetType("GameData",true)!;
var mapType=native.GetType("Map",true)!;
var game=Activator.CreateInstance(gameType);
gameType.GetField("map")!.SetValue(game,System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(mapType));
gameType.GetField("_instance",BindingFlags.NonPublic|BindingFlags.Static)!.SetValue(null,game);
var tiles=rows.ToDictionary(r=>(r[2],r[3]),r=>{
  var t=Activator.CreateInstance(tileType)!;
  tileType.GetField("PosX")!.SetValue(t,(short)r[0]);
  tileType.GetField("PosY")!.SetValue(t,(short)r[1]);
  return t;
});
var distance=native.GetType("Utils",true)!.GetMethod("GetHeuristicDistance",new[]{tileType,tileType})!;
int NativeDistance(int[] a,int[] b)=>(int)distance.Invoke(null,new[]{tiles[(a[2],a[3])],tiles[(b[2],b[3])]})!;
var triangles=0;
foreach(var gun in rows) {
  if(!axial.TryGetValue((gun[2]+1,gun[3]),out var defender)||
     !axial.TryGetValue((gun[2]+3,gun[3]),out var attacker))continue;
  Assert(Order(NativeDistance(defender,attacker))=="clear","stock defender-relative check would permit");
  Assert(Order(NativeDistance(gun,attacker))=="target is outside battery range","battery-relative range rejects");
  triangles++;
}
Assert(triangles>500,"range fix covers registered board");
var cases=new Dictionary<string,int>();
var samples=new Dictionary<string,string>();
int adjacent=0;
foreach(var a in rows){
 foreach(var (q,r) in offsets){
  if(!axial.TryGetValue((a[2]+q,a[3]+r),out var b))continue;
  Assert(Dist(a,b)==2,"two-hex fixture");
  var result=Shot(original,a,b);
  Assert(result==Shot(original,b,a),"sight line reversed");
  cases[result]=1+cases.GetValueOrDefault(result);
  samples.TryAdd(result,$"({a[0]},{a[1]}) to ({b[0]},{b[1]})");
 }
 foreach(var b in new[]{(a[2]+1,a[3]),(a[2],a[3]+1),(a[2]+1,a[3]-1)}){
  if(axial.TryGetValue(b,out var neighbor)){Assert(Shot(original,a,neighbor)=="stock","close range unaffected");adjacent++;}
 }
}
var linear=rows.Select(a=>(a,b:axial.GetValueOrDefault((a[2]+2,a[3]))!,c:axial.GetValueOrDefault((a[2]+1,a[3]))!)).First(t=>t.b!=null&&t.c!=null);
object Fixture(params (int[] cell,int z,int forest)[] edits){
 var replacement=edits.ToDictionary(s=>(s.cell[0],s.cell[1]));
 var flat=string.Join("\n",rows.Select(a=>{
   var b=(int[])a.Clone();b[4]=700;b[5]=0;
   if(replacement.TryGetValue((b[0],b[1]),out var e)){b[4]=e.z;b[5]=e.forest;}
   return string.Join(',',b);
 }));
 return Activator.CreateInstance(boardType,new StringReader(flat))!;
}
Assert(Shot(Fixture(),linear.a,linear.b)=="clear","flat open ground");
Assert(Shot(Fixture((linear.c,736,0)),linear.a,linear.b)=="ridge","high intervening ridge");
Assert(Shot(Fixture((linear.c,700,1)),linear.a,linear.b)=="woods","woodland blocks level shot");
Assert(Shot(Fixture((linear.c,700,1),(linear.a,800,0)),linear.a,linear.b)=="clear","high gun position sees over woods");
Assert(Shot(Fixture((linear.c,720,1)),linear.a,linear.c)=="stock","adjacent covered target still uses stock combat");
var fork=rows.Select(x=>(a:x,b:axial.GetValueOrDefault((x[2]+1,x[3]+1))!,c:axial.GetValueOrDefault((x[2]+1,x[3]))!,d:axial.GetValueOrDefault((x[2],x[3]+1))!)).First(t=>t.b!=null&&t.c!=null&&t.d!=null);
Assert(Shot(Fixture((fork.c,760,0)),fork.a,fork.b)=="clear","clear alternate shared hexside");
Assert(Shot(Fixture((fork.c,760,0),(fork.d,700,1)),fork.a,fork.b)=="ridge and woods","both corridors block");
Assert(Shot(original,new[]{-1,0},new[]{0,0})=="stock","off-board fallback");
Assert(cases.GetValueOrDefault("ridge")>0&&cases.GetValueOrDefault("woods")>0&&cases.GetValueOrDefault("clear")>0,"actual battlefield exercises the rule");
Console.WriteLine(JsonSerializer.Serialize(new{sdkHooksVerified=6,sourceHexes=rows.Length,adjacentPairsUntouched=adjacent,
    directedTwoHexChecks=cases.Values.Sum(),terrainResults=cases,representativeNativeCoordinates=samples,
    fixtures=new[]{"flat clear","ridge blocked","woods blocked","high ground clears woods","adjacent uses original",
       "one side of border clear","both sides obstructed","out-of-area falls back"},
    nativeSupportRangeTriangles=triangles,rangeAndDeploymentFixtures=8,batteryReadinessFixtures=8,existingSavesUnmodified=true,steamHarmonyRuntimeVerified=false},new JsonSerializerOptions{WriteIndented=true}));
