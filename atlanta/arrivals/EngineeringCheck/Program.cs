using System;
using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization.Formatters.Binary;
using System.Security.Cryptography;
using GatesOfGeorgia;

int checks=0;
void Check(bool b,string reason){if(!b)throw new InvalidDataException(reason);checks++;}
EngineeringRules.Job J(int id,int d,bool rail=false,bool seen=true,bool damaged=true,bool owned=true,bool occupied=false,bool threat=false)
    =>new EngineeringRules.Job(id,d,rail,seen,damaged,owned,occupied,threat);
Check(EngineeringRules.NearbyWorks(new[]{J(6014,3,true),J(4315,2)}).First().Cell==6014,"nearby rail repair preferred");
Check(EngineeringRules.NearbyWorks(new[]{J(6014,8,true),J(4315,2)}).First().Cell==4315,"don't ignore close wagon bridge");
Check(!EngineeringRules.NearbyWorks(new[]{J(5148,1),J(6014,1,seen:false),J(2505,1,damaged:false),
     J(4457,1,owned:false),J(4315,1,occupied:true),J(4517,1,threat:true)}).Any(),"only known damaged unoccupied friendly approaches");
Check(!EngineeringRules.NearbyWorks(new[]{J(6014,0),J(6014,10)}).Any(),"do not redirect unit already on site or at long distance");
string crew="GOG 1st Michigan Engineers Detachment [michigan-engineers]";
bool Worksite(string who,int tile,bool registered=true,bool broken=true,bool land=true,bool listed=true)=>
    EngineeringRules.NeedsTerminalException(who,DepotBook.Union,tile,registered,broken,land,listed);
Check(Worksite(crew,2505)&&!Worksite("GOG infantry",2505),"only named engineer at a listed deck");
Check(!Worksite(crew,5148)&&!Worksite(crew,2505,land:false)&&!Worksite(crew,2505,registered:false),"no ford, river or invented bridge permission");
Check(!Worksite(crew,2505,listed:false)&&!Worksite(crew,2505,broken:false),"cannot override stock reachable list or touch intact bridge");
var source=Path.GetFullPath(args[0]);var rail=new EntryRules(File.OpenText(Path.Combine(source,"arrivals.txt")));
var build=new FieldworkRules(File.OpenText(Path.Combine(source,"fieldworks.txt")));
var start=build.Decode("0||");
var result=build.Advance(start,3,s=>s.Cell==5338?new FieldworkRules.Worker(77,'U',true):default,_=>true);
Check(result.Done(5338),"qualified specialists shorten fieldwork build for either side");
Check(!build.Advance(start,3,s=>s.Cell==5338?new FieldworkRules.Worker(77,'U'):default,_=>true).Done(5338),"ordinary infantry still needs two qualifying dawns");
if(args.Length==1){Console.WriteLine($"PASS: {checks} engineer job and construction checks.");return;}

// The only accepted input is our exact pinned 0.6.6 release ZIP.
const string pinned="11F9BD603CDFCD247BC5890868941F1E0BD3D5B0A316E47B64A6C029975EAD50";
var sdk=Path.GetFullPath(args[1]);var file=Path.GetFullPath(args[2]);
Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))==pinned,"archive mismatch; no native save read");
AssemblyLoadContext.Default.Resolving+=(ctx,a)=>{
 var path=Path.Combine(sdk,a.Name+".dll");return File.Exists(path)?ctx.LoadFromAssemblyPath(path):null;
};
var asm=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Get(object o,string k)=>o.GetType().GetProperty(k,flags)?.GetValue(o)??o.GetType().GetField(k,flags)?.GetValue(o);
int I(object o,string k)=>Convert.ToInt32(Get(o,k));
string S(object o,string k)=>Convert.ToString(Get(o,k));
bool B(object o,string k)=>Get(o,k) is true;
IEnumerable A(object o,string k)=>(IEnumerable)Get(o,k);
bool Calls(MethodInfo caller,MethodInfo target){
 var il=caller.GetMethodBody().GetILAsByteArray();
 for(int i=0;i<il.Length-4;i++)
     if((il[i]==0x28||il[i]==0x6f)&&BitConverter.ToInt32(il,i+1)==target.MetadataToken)return true;
 return false;
}
var toggle=asm.GetType("UIManager").GetMethod("BlowUpRepairBridge",flags);
var auto=asm.GetType("AI").GetMethod("RepairOrBlowupBridge",flags);
var set=asm.GetType("Tile").GetProperty("IsBridgeDestroyed").SetMethod;
var engineer=asm.GetType("Unit").GetProperty("IsEngineers").GetMethod;
Check(Calls(toggle,set)&&Calls(toggle,engineer)&&Calls(auto,set)&&Calls(auto,engineer),"native bridge switch uses exact role and tile attributes in both controllers");
using var zip=ZipFile.OpenRead(file);
var saves=zip.Entries.Where(e=>e.FullName.StartsWith("The-Gates-of-Georgia/Maps/")&&e.Name.EndsWith(".sav")).ToArray();
Check(saves.Length==2,"paired maps");
Check(zip.GetEntry("The-Gates-of-Georgia/Graphics/Tiles/Summer/GOG Bridge destroyed.png")?.Length>0,"stock Unity destroyed bridge texture key");
foreach(var save in saves){
 using var raw=save.Open();using var data=new DeflateStream(raw,CompressionMode.Decompress);
 var war=new BinaryFormatter().Deserialize(data);var map=Get(war,"map");var grid=(Array)Get(map,"TilesTable");
 object At(int i)=>grid.GetValue(i/67,i%67);
 var players=A(war,"listOfPlayers").Cast<object>().ToList();
 var units=players.SelectMany(p=>A(p,"ListOfUnits").Cast<object>()).ToArray();
 Check(units.Length==39&&units.Count(u=>B(u,"IsEngineers"))==2,"39 opening units with two specialists");
 foreach(var p in players){
    var side=S(p,"Country");var work=A(p,"ListOfUnits").Cast<object>().Single(u=>B(u,"IsEngineers"));
    Check(EngineeringRules.IsDetail(S(work,"Name"),side)&&B(work,"NoCapture")&&B(work,"PermanentDeath")&&I(work,"CustomManpowerCost")==1200,"documented support profile");
    var category=work.GetType().GetMethod("GetUnitCategory",flags).Invoke(work,null);
    Check(category.ToString()=="ENGINEER","actual native editor unit category");
    Check(zip.GetEntry($"The-Gates-of-Georgia/Graphics/Units/{side}/{S(work,"Name")}.png")?.Length>0,"exact named engineer artwork");
 }
 var events=A(map,"Events").Cast<object>().ToList();
 Check(events.Count(e=>S(e,"Name").StartsWith("GOG Reinforcement: "))==6,"six strategic arrivals unchanged");
 Check(new[]{FieldworkRules.Record,"GOG Ledger: Replacements / 1","GOG Ledger: Rail Depot Reserves / 1"}
       .All(key=>events.Any(e=>S(e,"Name")==key)),"all campaign ledgers retained");
 foreach(var id in EngineeringRules.Crossings){
    var bridge=At(id);
    Check(B(bridge,"Bridge")&&!B(bridge,"IsBridgeDestroyed"),"unchanged standing bridge "+id);
 }
 Check(!B(At(5148),"Bridge"),"Roswell stays a ford, not a destructible deck");
 bool Track(int i)=>B(At(i),"Railroad")&&!B(At(i),"IsBridgeDestroyed");
 foreach(int cross in EngineeringRules.Crossings.Where(i=>B(At(i),"Railroad"))){
    var t=At(cross);
    Check(rail.Connected(new[]{275},Track,(a,b)=>true).Contains(6353),"registered track connected");
    t.GetType().GetProperty("IsBridgeDestroyed",flags).SetValue(t,true);
    Check(!rail.Connected(new[]{275},Track,(a,b)=>true).Contains(6353),"native destruction state closes through rail");
    t.GetType().GetProperty("IsBridgeDestroyed",flags).SetValue(t,false);
    Check(rail.Connected(new[]{275},Track,(a,b)=>true).Contains(6353),"native repair state reopens through rail");
 }
 Console.WriteLine($"PASS: {save.Name}: engineer classification, existing five bridges, ford, and all three rail-span closure/reopening checks.");
}
Console.WriteLine($"PASS: {checks} editor-profile, Unity asset, fieldwork, targeting, and native crossing checks.");
