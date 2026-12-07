using System.Reflection;
using System.Text.Json;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization.Formatters.Binary;
using ANA.VicksSiege;

int checks=0;
void Check(bool ok,string what){if(!ok)throw new Exception(what);checks++;}
var sdk=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{var path=Path.Combine(sdk,n.Name+".dll");return File.Exists(path)?ctx.LoadFromAssemblyPath(path):null;};
var native=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
var plugin=Assembly.LoadFrom(Path.GetFullPath(args[1]));
var mod=plugin.GetType("VicksburgSiegeMod",true)!;
Type T(string name)=>native.GetType(name,true)!;
object Call(string name,params object[] p)=>mod.GetMethod(name)!.Invoke(null,p)!;
const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
void Api(string type,string name,Type result,params Type[] input) {
    Check(T(type).GetMethod(name,flags,null,input,null)?.ReturnType==result,"native signature "+name);
}
Api("TurnManager","ProcessEvents",typeof(void));Api("TurnManager","ProcessSingleEvent",typeof(void),T("Event"),T("EventData"));
Api("Tile","IsValidSupplySource",typeof(bool));Api("Tile","GetSuppliesOutput",typeof(float));
Api("UnitGO","CalculateSupplyRoute",typeof(void),typeof(bool));
Api("Unit","NextTurn",typeof(void));Api("Unit","Heal",typeof(void));Api("Unit","ResupplyAmmo",typeof(void));Api("Unit","ResupplyFuel",typeof(void));
Api("MapGO","CheckIfEndOfScenario",typeof(void));
Check((bool)Call("Scope","ANA - Vicksburg 1863 - Campaign - Union",63,73)&&
    (bool)Call("Scope","ANA - Vicksburg 1863 - Campaign - Confederate",63,73),"both sides");
Check(!(bool)Call("Scope","ANA - Vicksburg 1863 - Assaults - Union",60,48)&&
    !(bool)Call("Scope","ANA - Vicksburg 1863 - Campaign - Union",63,72),"battle and differently sized maps stay stock");
var book=Call("LoadCorridors");var ct=book.GetType();
var points=ct.GetProperty("NodeCount")!.GetValue(book);
int city=(int)ct.GetField("City")!.GetValue(book)!;
bool PathOpen(Func<int,bool> transit,Func<int,bool> source)=>
   (bool)ct.GetMethod("Connected")!.Invoke(book,new object[]{transit,source})!;
Check(city==1702&&Convert.ToInt32(points)>200,"actual compiled road and rail board");
foreach(var p in new[]{1956,357,1046,3371}){
 Check(PathOpen(_=>true,x=>x==p),"each registered rear depot can reach city "+p);
 Check(!PathOpen(x=>x!=p,x=>x==p),"control of depot is required "+p);
}
Check(!PathOpen(x=>x!=city,_=>true),"occupied city");
var edges=File.ReadLines(args[2]).Skip(1).Select(x=>x.Split(',').Select(int.Parse).ToArray()).ToArray();
var gates=edges.Where(e=>e.Contains(city)).Select(e=>e.Single(x=>x!=city)).ToHashSet();
Check(gates.Count>=2,"real map gives at least two exits");
Check(!PathOpen(x=>!gates.Contains(x),_=>true),"blocking the actual exits isolates the city");
Check(PathOpen(x=>x!=gates.First(),_=>true),"closing a single exit doesn't force isolation");
Check(!PathOpen(_=>true,_=>false),"no surviving friendly sources");
var manifest=Call("LoadArrivals");var bt=manifest.GetType();
Check((int)bt.GetProperty("Count")!.GetValue(manifest)! == 27,"all authored arrivals");
const string u="ANA Union",csa="ANA Confederacy";
bool Registered(string name,string side,int due,int origin)=>(bool)bt.GetMethod("Recognizes")!.Invoke(manifest,new object[]{name,side,due,origin})!;
int Origin(string name)=>(int)bt.GetMethod("Origin")!.Invoke(manifest,new object[]{name})!;
var link=edges.SelectMany(e=>new[]{(from:e[0],to:e[1]),(from:e[1],to:e[0])}).ToLookup(x=>x.from,x=>x.to);
(int anchor,int tile) Plan(string name,Func<int,bool> muster,Func<int,bool> vacant)=>
    ((int,int))bt.GetMethod("Plan")!.Invoke(manifest,new object[]{name,muster,vacant,(Func<int,IEnumerable<int>>)(x=>link[x])})!;
const int south=3881,north=3949,gulf=3371,jackson=1956,canton=357,crystal=3553;
string grant="ANA Ulysses S. Grant [HQ grant]",hovey="ANA Hovey Division [op-hovey]",
       johnston="ANA Joseph E. Johnston [HQ johnston]",gregg="ANA Gregg Brigade [op-gregg]";
Check(Plan(hovey,_=>true,_=>true)==(north,north),"preferred open pier");
Check(Origin(grant)==3875&&Plan(grant,_=>true,_=>true)==(south,south),"Grant enters using an actual Union berth");
Check(Plan(hovey,x=>x==gulf,_=>true)==(gulf,gulf),"captured Grand Gulf offers alternate");
Check(Plan(hovey,x=>x==north||x==south,x=>x==gulf)==(-1,-1),"cannot use an uncaptured Gulf site");
Check(Plan(hovey,_=>false,_=>true)==(-1,-1),"open ground cannot substitute for a lost assembly point");
int near=link[north].Min();
Check(Plan(hovey,_=>true,x=>x!=north)==(north,near),"occupied pier uses a connected approach");
Check(Plan(hovey,x=>x==north,x=>x==south)==(-1,-1),"non-adjacent tile cannot be used");
Check(Plan(johnston,x=>x==jackson,_=>true)==(jackson,jackson),"Johnston diverted to friendly Jackson");
Check(Plan(johnston,x=>x==crystal,_=>true)==(-1,-1),"northern column cannot teleport to southern entry");
Check(Plan(gregg,_=>true,_=>true)==(crystal,crystal),"Gregg keeps the original southern road");
Check(Plan(gregg,x=>x==canton,_=>true)==(canton,canton),"Gregg waits or uses a held northern entrance");
Check(!Registered(grant,csa,4,3875)&&!Registered(grant,u,3,3875)&&!Registered(grant,u,4,-1),"reject wrong side, day and coordinates");
Check(Registered(grant,u,4,south),"earlier saves with relocated positions remain eligible");
var source=JsonDocument.Parse(File.ReadAllText(args[3])).RootElement.EnumerateArray()
 .Single(x=>x.GetProperty("Key").GetString()=="Campaign");
var cells=source.GetProperty("Cells").EnumerateArray().ToDictionary(t=>t.GetProperty("id").GetString()!);
int CountID(JsonElement t)=>t.GetProperty("X").GetInt32()*73+t.GetProperty("Y").GetInt32();
var tileByIndex=cells.Values.ToDictionary(CountID);
var items=source.GetProperty("Units").EnumerateArray().Where(x=>x.GetProperty("Round").GetInt32()>1).Select(x=>(
   name:x.GetProperty("Name").GetString()!, side:x.GetProperty("Side").GetString()=="us"?u:csa,
   day:x.GetProperty("Round").GetInt32(),origin:CountID(cells[x.GetProperty("Pos").GetString()!]))).ToArray();
foreach(var e in items){
 Check(Registered(e.name,e.side,e.day,e.origin)&&Origin(e.name)==e.origin,"registered original "+e.name);
 bool Dry(int i)=>tileByIndex[i].GetProperty("Kind").GetString()!="River"&&!tileByIndex[i].GetProperty("Bridge").GetBoolean();
 var plan=Plan(e.name,_=>true,Dry);
 Check(plan.anchor>=0&&plan.tile>=0,"open sites and legal arrival "+e.name);
 Check(Plan(e.name,_=>false,Dry)==(-1,-1),"fully captured sites hold back "+e.name);
}
// Dates and original action coordinates survive a hypothetical week of closure
// and retry without a second spawn in this deterministic 70-round harness.
var queued=items.ToList();var landed=new HashSet<string>();
for(int day=1;day<=70;day++){
 var occupied=new HashSet<int>();
 foreach(var e in queued.Where(x=>x.day<=day).ToArray()){
  bool Open(int i)=>day>7||i==north||i==canton;
  bool Ground(int i)=>!occupied.Contains(i)&&tileByIndex[i].GetProperty("Kind").GetString()!="River";
  var plan=Plan(e.name,Open,Ground);
  if(plan.tile<0)continue;
  Check(landed.Add(e.name)&&occupied.Add(plan.tile),"no duplicate or overlap");
  queued.Remove(e);
 }
}
Check(landed.Count==27&&queued.Count==0,"all waves accounted for by deadline");
var a=Magazine.Opening(30);
Check(a.Advance(31,true,false,48)&&a.Loads==40&&a.SupplyCap==70,"two daily loads, large garrison");
Check(!a.Advance(31,true,true,48)&&a.Loads==40,"duplicate event / same-day load");
Check(Magazine.Demand(0)==0&&Magazine.Demand(20)==1&&Magazine.Demand(48)==2&&Magazine.Demand(84)==3,"garrison size");
var id=Magazine.Opening(29);id.Advance(30,true,false,0);
Check(id.Loads==Magazine.Capacity&&id.IsolatedDays==1,"abandoned city doesn't eat rations");
for(int d=32;d<=50;d++)a.Advance(d,true,false,48);
Check(a.Loads==2&&a.MoraleCost==6&&a.SupplyCap==35,"rationing before starvation");
a.Advance(51,true,false,48);
Check(a.Loads==0&&a.IsolatedDays==21&&a.SpentDays==1&&a.MoraleCost==11&&a.SupplyCap==0,"zero stocks stop issue and erode morale");
Check(Magazine.Decode(a.Encode(),out var restarted)&&restarted.Encode()==a.Encode(),"encoded fields round-trip");
Check(!Magazine.Decode("1|43|999|1|0|13|1|0",out _)&&!Magazine.Decode("invalid",out _),"corrupt save ledger rejected");
Check(restarted.Advance(52,true,true,48)&&restarted.Loads==2&&restarted.SupplyCap==35&&restarted.MoraleCost==6,
    "restoring the road brings a small shipment, not full restock");
Check(restarted.CanIssue&&restarted.SourceOutput==.35f,"first convoy permits limited depot issue only");
var relief=Magazine.Opening(10);
for(int day=11;day<=24;day++)relief.Advance(day,true,false,95);
Check(!relief.CanIssue&&relief.SourceOutput==0f,"an empty city cannot act as a stock supply depot");
for(int day=25;day<=32;day++){
 Check(relief.Advance(day,true,true,95)&&relief.Loads==day-24&&relief.SupplyCap==35&&relief.MoraleCost==6,
     "heavy garrison consumes most of the daily shipment, relief day "+day);
}
Check(Magazine.Decode(relief.Encode(),out var restoredRelief)&&restoredRelief.SupplyCap==35,
    "partial relief stays rationed after reload");
Check(restoredRelief.Advance(33,true,true,95)&&restoredRelief.Loads==9&&restoredRelief.SupplyCap==100&&
    restoredRelief.MoraleCost==0&&restoredRelief.SourceOutput==.82f,"normal supply resumes once reserve is rebuilt");
Check(restoredRelief.Advance(34,true,false,95)&&restoredRelief.Loads==6&&restoredRelief.SupplyCap==35,
    "losing the reopened road sends the garrison back to rationing");
restarted.Advance(53,false,false,48);
Check(restarted.Loads==0&&!restarted.Held&&restarted.MoraleCost==0,"lost city doesn't feed former garrison");
restarted.Advance(54,true,false,48);
Check(restarted.Loads==0&&!restarted.Connected,"recapture does not refill");
var brief = typeof(Magazine).Assembly.GetType("ANA.VicksSiege.SiegeDispatch");
string Report(Magazine ledger, int strength, string depot) =>
    (string)brief!.GetMethod("Describe")!.Invoke(null,new object[]{ledger,strength,depot})!;
Check(brief!=null,"dispatch gives supply forecasts from the campaign ledger");
var outlook=Magazine.Opening(40);
outlook.Advance(41,true,false,95);
outlook.Loads=5;
Check(Report(outlook,95,null!).Contains("About 2 days"),"isolated garrison sees its ration runway");
Check(!Report(outlook,0,null!).Contains("days"),"empty works do not predict consumption");
outlook.Advance(42,true,true,95);
Check(Report(outlook,95,"Jackson").Contains("from Jackson")&&
    Report(outlook,95,"Jackson").Contains("about 3 more days"),"relief report identifies depot and remaining wait");
outlook.Advance(43,false,false,0);
Check(!Report(outlook,0,"Jackson").Contains("Jackson"),"lost city does not report a depot");
var findSource=ct.GetMethod("FindSource")!;
int Find(Func<int,bool> open,Func<int,bool> eligible)=>
    (int)findSource.Invoke(book,new object[]{open,eligible})!;
Check(Find(_=>true,x=>x==1956)==1956&&Find(x=>x!=1956,x=>x==1956)==-1,"named route uses the same viable depot as logistics");
Check(Find(x=>!gates.Contains(x),_=>true)==-1,"no source reported through severed approaches");
var eventType=T("Event");
var eventActionType=T("EventAction");
// Serialize and deserialize only the new internally constructed test object. No user save is loaded.
var encodedEvent=RuntimeHelpers.GetUninitializedObject(eventType);
void Put(object o,string name,object v) => o.GetType().GetProperty(name,flags)!.SetValue(o,v);
Put(encodedEvent,"Name","ANA Ledger: Vicksburg Magazine / 1");
Put(encodedEvent,"ExecutionsLeft",1);
Put(encodedEvent,"CheckTurnCount",short.MaxValue);
var acts=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(eventActionType))!;
var evt=Activator.CreateInstance(eventActionType)!;
Put(evt,"MessageText",a.Encode());
acts.Add(evt);
Put(encodedEvent,"EventActions",acts);
Check(!(bool)eventType.GetMethod("FullyProcessed")!.Invoke(encodedEvent,null)!,"native event cleanup leaves ledger alone");
using var write=new MemoryStream();
var codec=new BinaryFormatter();codec.Serialize(write,encodedEvent);write.Position=0;
var back=codec.Deserialize(write);
var loaded=(System.Collections.IList)eventType.GetProperty("EventActions")!.GetValue(back)!;
string msg=(string)eventActionType.GetProperty("MessageText")!.GetValue(loaded[0])!;
Check(Magazine.Decode(msg,out var a2)&&a2.Encode()==a.Encode(),"stock event serialization preserves the ration ledger");
Console.WriteLine($"PASS: {checks} checks; actual board has {points} route nodes and {gates.Count} exits. Ration ledger, returning convoy, two-sided queued arrivals and native event round-trip verified. Windows Steam not exercised.");
