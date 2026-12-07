using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization.Formatters.Binary;
using System.Security.Cryptography;
using GatesOfGeorgia;

int n=0;
void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);n++;}
var rules=new FieldworkRules(File.OpenText(args[0]));
var initial=rules.Decode("0||");
var sites=rules.Sites.ToArray();
Check(sites.Length==8&&initial.Day==0,"opening ledger");
Check(rules.Decode("0||5394")==null&&rules.Decode("39|1,20,U|")==null&&rules.Decode("3|5394,7,U|5394")==null,
    "invalid ledger entries rejected");
int calls=0;
bool Build(FieldworkRules.Site s){calls++;return true;}
var empty=initial;
for(int day=1;day<=135;day++)empty=rules.Advance(empty,day,_=>default,Build);
Check(empty.Day==135&&calls==0&&sites.All(s=>!empty.Done(s.Cell)),"calendar never builds an unoccupied historical line");

const int k=5338;
FieldworkRules.Worker C(FieldworkRules.Site s)=>s.Cell==k?new FieldworkRules.Worker(12,'C'):default;
FieldworkRules.Worker U(FieldworkRules.Site s)=>s.Cell==k?new FieldworkRules.Worker(12,'U'):default;
FieldworkRules.Worker Swap(FieldworkRules.Site s)=>s.Cell==k?new FieldworkRules.Worker(13,'C'):default;
var a=rules.Advance(initial,39,C,Build);
Check(a.InProgress(k)&&!a.Done(k)&&calls==0,"first qualifying dawn only begins the work");
var duplicate=rules.Advance(a,39,C,Build);
Check(ReferenceEquals(a,duplicate)&&calls==0,"repeat native callback cannot finish it");
var skipped=rules.Advance(a,41,C,Build);
Check(skipped.InProgress(k)&&!skipped.Done(k),"skipped days cannot fabricate completion");
var interrupted=rules.Advance(a,40,_=>default,Build);
Check(!interrupted.InProgress(k),"moving or losing supply interrupts progress");
Check(!rules.Advance(interrupted,41,C,Build).Done(k),"must restart after interruption");
Check(!rules.Advance(a,40,U,Build).Done(k),"same ID on other side doesn't inherit unfinished work");
Check(!rules.Advance(a,40,Swap,Build).Done(k),"different division doesn't finish same work slot");
Check(!rules.Advance(a,40,C,_=>false).Done(k),"invalid terrain does not record completion");
var reload=rules.Decode(a.Encode());
var finished=rules.Advance(reload,40,C,Build);
Check(finished.Done(k)&&!finished.InProgress(k)&&calls==1,"reload between dawns retains valid work");
var later=rules.Advance(rules.Decode(finished.Encode()),41,U,Build);
Check(later.Done(k)&&calls==1,"finished ground lasts after capture and cannot stack");
var across=rules.Advance(initial,100,_=>new FieldworkRules.Worker(20,'U'),Build);
across=rules.Advance(across,101,_=>new FieldworkRules.Worker(20,'U'),Build);
Check(sites.All(s=>across.Done(s.Cell))&&calls==9,"both sides use the same rule, all eight sectors can finish");
foreach(var s in sites){
 Check(TerrainCover.Accepts(s.Artwork,s.Cover)&&s.Cover-s.BaseCover==10,"approved cover "+s.Title);
 Check(TerrainCover.Loss(30,s.Artwork,s.Cover)>TerrainCover.Loss(30,s.Original,s.BaseCover),"improved foot cover "+s.Title);
}
Console.WriteLine($"PASS: {n} fieldwork persistence and cover checks.");
if(args.Length==1)return;

// Only the pinned, authored build is eligible; no reader for player saves.
const string pinned="06AF6E5C47E1A5E0F11655BE7E39F337C6109294BE6CBB0D7B5372E11CF8E0C4";
var file=Path.GetFullPath(args[2]);var sdk=Path.GetFullPath(args[1]);
Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))==pinned,"untrusted ZIP; no save read");
AssemblyLoadContext.Default.Resolving+=(c,a)=>{
 var p=Path.Combine(sdk,a.Name+".dll");return File.Exists(p)?c.LoadFromAssemblyPath(p):null;
};
Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Get(object o,string k)=>o.GetType().GetProperty(k,flags)?.GetValue(o)??o.GetType().GetField(k,flags)?.GetValue(o);
void Set(object o,string k,object value){
 var prop=o.GetType().GetProperty(k,flags);prop.SetValue(o,Convert.ChangeType(value,prop.PropertyType));
}
string S(object o,string k)=>Convert.ToString(Get(o,k));
int I(object o,string k)=>Convert.ToInt32(Get(o,k));
bool B(object o,string k)=>Get(o,k) is true;
IEnumerable A(object o,string k)=>(IEnumerable)Get(o,k);
using var zip=ZipFile.OpenRead(file);
var maps=zip.Entries.Where(e=>e.FullName.StartsWith("The-Gates-of-Georgia/Maps/")&&e.Name.EndsWith(".sav")).ToList();
Check(maps.Count==2,"paired authored saves");
foreach(var entry in maps){
 using var raw=entry.Open();using var deflate=new DeflateStream(raw,CompressionMode.Decompress);
 var g=new BinaryFormatter().Deserialize(deflate);var map=Get(g,"map");var tiles=(Array)Get(map,"TilesTable");
 Check(tiles.Length==8040,"registered map");
 var events=A(map,"Events").Cast<object>().ToList();
 var record=events.Single(e=>S(e,"Name")==FieldworkRules.Record);
 var payload=A(record,"EventActions").Cast<object>().Single();
 Check(S(payload,"MessageText")=="0||"&&I(record,"CheckTurnCount")==32767&&I(record,"DontCheckBeforeTurnCount")==32767,"new inert fieldwork marker");
 Check(events.Count(e=>S(e,"Name").StartsWith("GOG Reinforcement: "))==6&&
       events.Any(e=>S(e,"Name")=="GOG Ledger: Replacements / 1")&&
       events.Any(e=>S(e,"Name")=="GOG Ledger: Rail Depot Reserves / 1"),"unrelated ledgers preserved");
 int Pos(int v)=>v/67;int Row(int v)=>v%67;object Land(int v)=>tiles.GetValue(Pos(v),Row(v));
 Check(S(Land(5148),"Name")=="GOG Roswell Shallow Ford"&&I(Land(5148),"MPCost")==4,"Roswell unchanged");
 foreach(var s in sites){
    var t=Land(s.Cell);int mp=I(t,"MPCost");var type=S(t,"Type");
    Check(S(t,"Name")==s.Original&&I(t,"DamageModificator")==s.BaseCover&&
        !B(t,"Railroad")&&!B(t,"Bridge")&&!B(t,"IsVictoryPoint")&&Get(t,"GroundUnit")==null,"site starts unbuilt "+s.Title);
    var nativeArt=zip.GetEntry("The-Gates-of-Georgia/Graphics/Tiles/Summer/"+s.Artwork+".png");
    var plate=zip.GetEntry("The-Gates-of-Georgia/Landscape/Works/"+s.Cell+".png");
    Check(nativeArt?.Length>0&&plate?.Length>0,"both art paths shipped "+s.Title);
    // Test the exact two metadata changes on a stock tile, in a detached
    // serialization round trip; this does not launch the Unity client.
    Set(t,"Name",s.Artwork);Set(t,"DamageModificator",s.Cover);
    using var resumed=new MemoryStream();new BinaryFormatter().Serialize(resumed,t);resumed.Position=0;
    var restored=new BinaryFormatter().Deserialize(resumed);
    Check(S(restored,"Name")==s.Artwork&&I(restored,"DamageModificator")==s.Cover&&
          I(restored,"MPCost")==mp&&S(restored,"Type")==type,"native finished works survive serialization "+s.Title);
 }
 Console.WriteLine($"PASS: {entry.Name}: six unbuilt openings, finished native tile round-trips, art and campaign state.");
}
