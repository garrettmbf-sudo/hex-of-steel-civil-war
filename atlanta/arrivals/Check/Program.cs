using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GatesOfGeorgia;

var source=Path.GetFullPath(args[0]);
var book=new EntryRules(File.OpenText(source));
var rows=book.Orders.ToArray();
var edge=File.ReadAllLines(source).Where(s=>s.StartsWith("edge|")).Select(s=>s.Split('|')).Select(f=>(int.Parse(f[1]),int.Parse(f[2]))).ToArray();
int n=0;
void Check(bool ok,string test){if(!ok)throw new InvalidOperationException(test);n++;}
var graph=new Dictionary<int,HashSet<int>>();
foreach(var (a,b) in edge){
 if(!graph.ContainsKey(a))graph[a]=new();
 if(!graph.ContainsKey(b))graph[b]=new();
 graph[a].Add(b);graph[b].Add(a);
}
Check(rows.Length==6,"all six units");
Check(rows.Select(x=>x.Due).Distinct().OrderBy(x=>x).SequenceEqual(new[]{6,10,33}),"dates");
Check(rows.Count(x=>x.Side=="GOG Confederacy")==3,"CSA roster");
Check(rows.Count(x=>x.Side=="GOG Union")==3,"US roster");
var sc=EntryRules.NamePrefix+"Union";
Check(EntryRules.IsLocalScenario(sc,120,67,false,false,false),"scope Union");
Check(EntryRules.IsLocalScenario(EntryRules.NamePrefix+"Confederate",120,67,false,false,false),"scope Confederate");
Check(!EntryRules.IsLocalScenario(sc,120,67,true,false,false),"PBEM excluded");
Check(!EntryRules.IsLocalScenario(sc,120,67,false,true,false),"multiplayer excluded");
Check(!EntryRules.IsLocalScenario(sc,120,67,false,false,true),"editor excluded");
Check(!EntryRules.IsLocalScenario("ANA - Vicksburg",120,67,false,false,false),"other campaign excluded");
Check(!EntryRules.IsLocalScenario(sc+" copy",120,67,false,false,false),"prefix alone not sufficient");
foreach(var o in rows){
 Check(book.Recognizes(o.Key,o.Side,o.Due,o.Source,out var same)&&ReferenceEquals(o,same),"known exact identity");
 Check(!book.Recognizes(o.Key,o.Side,o.Due+1,o.Source,out _),"reject wrong date");
 Check(!book.Recognizes(o.Key,o.Side,o.Due,o.Alternate,out _),"reject altered origin");
 Check(!book.Recognizes(o.Key,o.Side=="GOG Union"?"GOG Confederacy":"GOG Union",o.Due,o.Source,out _),"reject wrong side");
 Check(!book.IsDue(o,o.Due-1,1,false),"no early arrivals");
 Check(book.IsDue(o,o.Due,1,false),"due");
 Check(book.IsDue(o,o.Due+8,1,false),"retry later");
 Check(!book.IsDue(o,o.Due,0,false),"spent event");
 Check(!book.IsDue(o,o.Due,1,true),"processed event");
 Check(!book.IsDue(o,136,1,false),"past campaign");
 Check(book.Pick(o,_=>true,_=>true,(a,b)=>true)==o.Source,"source preferred");
 Check(book.Pick(o,i=>i!=o.Source,_=>true,(a,b)=>true)==-1,"captured source stops arrivals");
 var adjacent=graph[o.Source].Min();
 Check(book.Pick(o,_=>true,i=>i!=o.Source,(a,b)=>true)==adjacent,"occupied source uses first open siding");
 Check(book.Pick(o,_=>true,i=>i==o.Alternate,(a,b)=>true)==o.Alternate,"open alternate reachable");
 Check(book.Pick(o,_=>true,i=>i==o.Alternate,(a,b)=>a!=o.Source&&b!=o.Source)==-1,"rail cut denies alternate");
 Check(book.Pick(o,i=>i!=o.Alternate,i=>i==o.Alternate,(a,b)=>true)==-1,"hostile alternate");
 Check(book.Pick(o,_=>true,_=>false,(a,b)=>true)==-1,"congestion postpones");
}
var arrivals=new Dictionary<string,int>();
for(int turn=1;turn<=135;turn++){
 (string Key,int Day)[] prior=arrivals.Select(p=>(p.Key,p.Value)).ToArray(); // snapshot of already executed events
 var occupied=new HashSet<int>();
 foreach(var o in rows.Where(x=>book.IsDue(x,turn,prior.Any(y=>y.Key==x.Key)?0:1,false))){
    bool accessible=o.Side=="GOG Union"?turn>=36:turn>=12;
    int tile=book.Pick(o,i=>accessible&&(!occupied.Contains(i)||i==o.Source),i=>!occupied.Contains(i),(a,b)=>true);
    if(tile>=0){Check(occupied.Add(tile),"simultaneous stacks prohibited");arrivals.Add(o.Key,turn);}
 }
}
Check(arrivals.Count==6,"all delayed formations arrived once");
Check(rows.Where(o=>o.Side=="GOG Union").All(o=>arrivals[o.Key]>=36),"Federal closure");
Check(rows.Where(o=>o.Side=="GOG Confederacy").All(o=>arrivals[o.Key]>=12),"Confederate closure");
Console.WriteLine($"PASS: {n} entry-rule checks, {edge.Length} registered rail edges, all six formations delivered once in a 135-round closure/reopen exercise.");


var depot= new DepotBook(File.OpenText(args[1]));
var names=depot.Depots.ToDictionary(d=>d.Name,d=>d.Id);
int atl=names["Atlanta"], east=names["Stone Mountain Station"], south=names["Lovejoy’s Station"];
int decatur=names["Decatur"], jones=names["Jonesborough"], chat=names["Chattanooga"], ring=names["Ringgold"], rome=names["Rome"];
var wanted=depot.Depots.ToDictionary(d=>d.Id,d=>d.Id==chat||d.Id==ring?DepotBook.Union:DepotBook.Confederate);
string Owner(int i)=>wanted.TryGetValue(i,out var k)?k:null;
var cs=DepotBook.Confederate; var us=DepotBook.Union;
var railStops=new HashSet<int>();
HashSet<int> Reach(string side) => book.Connected(depot.Sources(side),i=>!railStops.Contains(i),(a,b)=>true);
Check(depot.Depots.Count()==14,"all registered depots");
Check(depot.Find(atl).Feed=="","Atlanta is not an infinite source");
Check(depot.Find(rome).Feed=="","Rome is not an infinite source");
Check(depot.Sources(cs).OrderBy(x=>x).SequenceEqual(new[]{east,south}.OrderBy(x=>x)),"east and south receipts");
Check(depot.Sources(us).SequenceEqual(new[]{chat}),"Union railhead");
Check(Reach(cs).Contains(atl),"baseline Atlanta supplied");
Check(Reach(us).Contains(ring),"baseline Ringgold supplied");
railStops.Add(jones);Check(Reach(cs).Contains(atl),"south line cut but east still open");
railStops.Add(decatur);Check(!Reach(cs).Contains(atl),"both east and south cut isolates Atlanta");
railStops.Remove(jones);Check(Reach(cs).Contains(atl),"east line cut but south still open");
railStops.Clear();
railStops.Add(chat);Check(!Reach(us).Contains(ring),"cut northern root prevents Ringgold delivery");
railStops.Clear();
railStops.Add(south);railStops.Add(east);Check(!Reach(cs).Contains(atl),"loss of both receipts");
railStops.Clear();
for(int i=1;i<=135;i++){
 int day=i; Check(depot.Advance(null,day,Owner,(_,_)=>true).Day==day,"legal date");
}
var state=depot.Advance(null,1,Owner,(_,_)=>true);
Check(state.At(atl).Factor==1f,"fed opening at full rate");
Check(ReferenceEquals(state,depot.Advance(state,1,Owner,(_,_)=>false)),"cannot drain twice per round");
Check(ReferenceEquals(state,depot.Advance(state,136,Owner,(_,_)=>false)),"cannot alter after deadline");
for(int day=2;day<=7;day++){
 state=depot.Advance(state,day,Owner,(i,side)=>i!=atl);
 Check(state.At(atl).Reserve==7-day && !state.At(atl).Fed,"measured isolated drain");
 Check(state.At(ring).Reserve==6,"isolation does not strip unrelated depots");
}
Check(state.At(atl).Factor==0f,"isolated stocks exhausted");
string snapshot=state.Encode();
var read=depot.Decode(snapshot);
Check(read?.Encode()==snapshot,"exact persisted state");
Check(depot.Decode(snapshot+";"+snapshot.Split('|')[1].Split(';')[0])==null,"reject duplicate saved depot");
Check(depot.Decode(snapshot.Substring(0,snapshot.LastIndexOf(';')))==null,"reject truncated saved depot");
Check(depot.Decode("new version")==null,"reject malformed ledger");
Check(depot.Decode(snapshot.Replace("7|","999|"))==null,"reject out-of-domain day");
var stages=new[]{.35f,.70f,1f};
for(int day=8;day<=10;day++){
 read=depot.Advance(read,day,Owner,(_,_)=>true);
 Check(read.At(atl).Factor==stages[day-8]&&read.At(atl).Reserve==2*(day-7),"rebuild stock gradually");
}
Check(read.At(atl).ForCurrentOwner(us)==.35f,"same-day capture limits surviving stock");
wanted[atl]=us;
read=depot.Advance(read,11,Owner,(_,_)=>true);
Check(read.At(atl).Owner=='U'&&read.At(atl).Reserve==2,"capture does not conjure stocks");
Check(read.At(atl).Factor==.35f,"salvaged stocks throttled");
wanted[atl]=cs;
var exhausted=depot.Advance(null,1,Owner,(_,_)=>false);
exhausted=depot.Advance(exhausted,4,Owner,(_,_)=>false);
wanted[atl]=us;
exhausted=depot.Advance(exhausted,5,Owner,(_,_)=>true);
Check(exhausted.At(atl).Factor==0f,"capturing an empty depot supplies nothing");
Check(read.At(atl).ForCurrentOwner(null)==0f,"an unclaimed depot has no output");
Console.WriteLine($"PASS: {n} combined reinforcement and supply checks; both Atlanta feeder cuts, alternate route, six-day depletion, stored state, capture and three-day restoration.");

using var native=System.Text.Json.JsonDocument.Parse(File.ReadAllText(args[2]));
var stage=native.RootElement[0];
var cells=stage.GetProperty("Cells").EnumerateArray().ToDictionary(c=>int.Parse(c.GetProperty("id").GetString()));
string NativeOwner(int i) => cells[i].TryGetProperty("Owner",out var label) ? label.GetString()=="us"?us:cs : null;
var owners=new[]{us,cs}.ToDictionary(side=>side,side=>book.Connected(depot.Sources(side),
    i=>NativeOwner(i)==side&&cells[i].GetProperty("Rail").GetBoolean(),(a,b)=>true));
Check(owners[cs].Contains(atl)&&owners[cs].Contains(rome),"actual opening Confederate rail connections");
Check(owners[us].Contains(ring)&&!owners[us].Contains(atl),"actual opening Union supply constrained by ownership");
var authored=stage.GetProperty("SupplyLedgerOpening").GetString();
var calculated=depot.Advance(null,1,NativeOwner,(i,side)=>owners[side].Contains(i));
Check(calculated.Encode()==authored,"compiler snapshot matches runtime rules on exact scenario data");
Console.WriteLine($"PASS: {n} total offline checks including authored opening reserve ledger and mapped opening ownership.");
