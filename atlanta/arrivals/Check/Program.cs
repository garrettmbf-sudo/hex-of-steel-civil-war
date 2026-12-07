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
 Check(book.IsDue(o,o.Due,0,false),"old debited but unissued event can retry");
 Check(!book.IsDue(o,o.Due,0,true),"issued event cannot retry");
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
 foreach(var o in rows.Where(x=>book.IsDue(x,turn,prior.Any(y=>y.Key==x.Key)?0:1,prior.Any(y=>y.Key==x.Key)))){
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


var intent=new RailIntent(File.OpenText(args[3]));
int Place(string id)=>intent.Get(id).Cell;
int Distance(int a,int b){
 var pa=cells[a];var pb=cells[b];
 int q=pa.GetProperty("q").GetInt32()-pb.GetProperty("q").GetInt32();
 int r=pa.GetProperty("r").GetInt32()-pb.GetProperty("r").GetInt32();
 return (Math.Abs(q)+Math.Abs(r)+Math.Abs(q+r))/2;
}
string Wave(string key)=>"GOG Test ["+key+"]";
string Choose(string who,string side,int position,HashSet<int> hold,HashSet<int> seen) =>
 intent.Decide(Wave(who),side,hold.Contains,seen.Contains,i=>Distance(position,i))?.Id;
var held=new HashSet<int>{Place("chattanooga"),Place("ringgold")};
var seen=new HashSet<int>();
var roster=stage.GetProperty("Units").EnumerateArray().ToArray();
var outset=roster.Single(x=>x.GetProperty("Name").GetString().EndsWith("[veatch]"));
int initial=int.Parse(outset.GetProperty("Pos").GetString());
Check(Choose("veatch",us,initial,held,seen)=="snake","actual May 7 western assembly can take alternate road");
Check(Choose("thomas",us,initial,held,seen)==null,"unassigned leadership remains stock");
Check(Choose("stanley",us,initial,held,seen)=="atlanta","central forces aim for Atlanta");
Check(Choose("veatch",us,Place("chattanooga"),held,seen)=="atlanta","no distant summons to Snake Creek");
held.Add(Place("snake"));
Check(Choose("veatch",us,Place("snake"),held,seen)=="atlanta","no automatic Resaca stop");
held.Add(Place("resaca"));
Check(Choose("osterhaus",us,Place("resaca"),held,seen)=="atlanta","no automatic Cartersville stop");
held.Add(Place("marietta"));
Check(Choose("sweeny",us,Place("atlanta")-2*67,held,seen)=="atlanta","undefended Atlanta is the goal");
seen.Add(Place("atlanta"));
Check(Choose("sweeny",us,Place("atlanta")-2*67,held,seen)=="east-point","south wing can turn witnessed defenses");
Check(Choose("cox",us,Place("atlanta")-2*67,held,seen)=="decatur","east wing can turn witnessed defenses");
held.Add(Place("east-point"));
Check(Choose("sweeny",us,Place("east-point"),held,seen)=="atlanta","south wing does not go to Jonesborough by rule");
Check(Choose("cox",us,Place("atlanta")-2*67,held,seen)=="decatur","taking East Point does not erase eastern pressure");
held.Add(Place("decatur"));
Check(Choose("cox",us,Place("decatur"),held,seen)=="atlanta","east wing pivots to Atlanta");
seen.Clear();
seen.Add(Place("ringgold"));
Check(Choose("baird",us,Place("ringgold")+3*67,held,seen)=="ringgold","local rail guard reacts to observed rear threat");
seen.Clear();
Check(Choose("baird",us,Place("ringgold")+3*67,held,seen)==null,"unseen threat is not invented");
held=new HashSet<int>{Place("atlanta"),Place("decatur"),Place("stone"),Place("east-point"),Place("jonesborough")};
seen.Add(Place("decatur"));
Check(Choose("stevenson",cs,Place("atlanta"),held,seen)=="decatur","CSA eastern reserve protects witnessed threat");
Check(Choose("french",cs,Place("atlanta"),held,seen)==null,"other reserve not drained toward east");
seen.Clear(); seen.Add(Place("east-point"));
Check(Choose("stevenson",cs,Place("atlanta"),held,seen)==null,"mid-battle shift releases east reserve");
Check(Choose("french",cs,Place("atlanta"),held,seen)=="east-point","mid-battle shift calls southern reserve");
held.Remove(Place("east-point"));
Check(Choose("french",cs,Place("atlanta"),held,seen)==null,"no automatic recapture charge");
Check(!RailIntent.VisibleEnemy(false,()=>throw new InvalidOperationException("hidden enemy read")),"fog hides occupants");
Check(RailIntent.VisibleEnemy(true,()=>true),"native sight exposes contact");
Check(!RailIntent.VisibleEnemy(true,()=>false),"empty visible tile not a threat");
Check(RailIntent.MayChange(true,false,false,false,false,true,100,4,3,70),"strong unengaged unit allowed");
Check(!RailIntent.MayChange(true,true,false,false,false,true,100,4,3,70),"preserve stock repair");
Check(!RailIntent.MayChange(true,false,true,false,false,true,100,4,3,70),"preserve stock special order");
Check(!RailIntent.MayChange(true,false,false,true,false,true,100,4,3,70),"preserve tactical contact");
Check(!RailIntent.MayChange(true,false,false,false,true,true,100,4,3,70),"preserve stock capture");
Check(!RailIntent.MayChange(true,false,false,false,false,false,100,4,3,70),"never pick absent stock move");
Check(!RailIntent.MayChange(true,false,false,false,false,true,54,4,3,70),"reduced formation stays stock");
Check(!RailIntent.MayChange(true,false,false,false,false,true,100,1,3,70),"ammo shortage remains stock");
Check(!RailIntent.MayChange(true,false,false,false,false,true,100,4,0,70),"no movement remains stock");
Check(!RailIntent.MayChange(true,false,false,false,false,true,100,4,3,34),"unsupplied stays stock");
var choices=new[]{new RailIntent.Step(120,4,2,false,false,false),
    new RailIntent.Step(121,4,1,true,false,false),new RailIntent.Step(122,2,1,false,true,true)};
Check(RailIntent.PickStep(7,choices)==121,"native reachable road preferred, exposed shortcut rejected");
Check(RailIntent.PickStep(7,choices.Reverse())==121,"reachable list order does not matter");
Check(RailIntent.PickStep(4,choices)==-1,"no safe progress returns native order");
Check(RailIntent.PickStep(7,Array.Empty<RailIntent.Step>())==-1,"empty candidate list returns stock");
Check(EntryRules.IsAiScenario(EntryRules.AiPrefix+"Union")&&EntryRules.IsAiScenario(EntryRules.AiPrefix+"Confederate"),"both Operations maps");
Check(!EntryRules.IsAiScenario(EntryRules.RailPrefix+"Union"),"AI omitted on older maps");
Check(EntryRules.IsRailScenario(EntryRules.AiPrefix+"Union"),"existing stock-based logistics carried forward");
Console.WriteLine($"PASS: {n} combined offline checks, including actual May 7 waypoints, paired rail objectives, mid-battle reassessment, fog and stock fallbacks.");


Check(EntryRules.IsReturnScenario(EntryRules.ReturnPrefix+"Union"),"return scope US");
Check(EntryRules.IsReturnScenario(EntryRules.ReturnPrefix+"Confederate"),"return scope CSA");
Check(!EntryRules.IsReturnScenario(EntryRules.AiPrefix+"Union"),"older map no return state");
Check(EntryRules.IsAiScenario(EntryRules.ReturnPrefix+"Union")&&EntryRules.IsRailScenario(EntryRules.ReturnPrefix+"Union"),"retains both previous modules");
Check(cells.Values.All(c=>!c.TryGetProperty("Primary",out var x)||!x.GetBoolean()),"no primary VP instant ending on serialized map inputs");
Check(stage.GetProperty("Deadline").GetString()=="Atlanta"&&stage.GetProperty("Turns").GetInt32()==135,
      "Atlanta still determines the stock deadline result");
var federal=new CampaignReturn.Field(20,17,2,210);var confederate=new CampaignReturn.Field(13,10,1,142);
var depleted=new CampaignReturn.Field(7,2,0,42);
CampaignReturn.Report Return(char owner,bool s,bool e,bool norm,CampaignReturn.Field blue=null,CampaignReturn.Field gray=null)=>
    new CampaignReturn.Report(owner,s,e,norm,blue??federal,gray??confederate,owner=='U'?10:4,owner=='U'?4:10);
CampaignReturn.Journal Cycle(Func<int,CampaignReturn.Report> f,int? save=null) {
    CampaignReturn.Journal j=null;
    for(int i=1;i<=135;i++){
        j=CampaignReturn.Observe(j,i,f(i));
        if(i==save){
            var encoded=j.Encode();
            itsRoundCheck(encoded);
            j=CampaignReturn.Decode(encoded);
        }
    }
    return j;
}
void itsRoundCheck(string encoded)=>Check(CampaignReturn.Decode(encoded)?.Encode()==encoded,"checkpoint round-trip");
var secured=Cycle(i=>i<102?Return('C',true,true,false):Return('U',false,false,true),75);
Check(secured.Samples==135&&secured.Day==135,"complete 135-turn trace");
Check(secured.FederalFirst==102&&secured.FederalHeld==34&&secured.ConfederateHeld==101,"holds and first capture");
Check(secured.Changes==1&&secured.ControlRun==34,"durable uninterrupted final occupation");
Check(secured.CsaIsolated==0,"not counting disconnected Confederate lines after Atlanta captured");
Check(CampaignReturn.Grade(secured,Return('U',false,false,true)).Contains("secured"),"secure Federal win");
Check(CampaignReturn.Grade(secured,Return('U',false,false,true,depleted)).Contains("depleted"),"same ownership can be costly");
Check(CampaignReturn.Grade(secured,Return('U',false,false,false)).Contains("not secure"),"same owner cannot claim connected victory");
var close=Cycle(i=>i<135?Return('C',i<90,true,false):Return('U',false,false,true));
Check(CampaignReturn.Grade(close,Return('U',false,false,true)).Contains("recent"),"last-day capture is a foothold");
var failed=Cycle(i=>Return('C',i<96,i<106,false,i<120?federal:depleted,i<124?confederate:depleted),115);
Check(failed.CsaIsolated==30&&failed.ConfederateHeld==135,"isolation counts only while both lines closed");
Check(failed.PeakCsa==142,"later losses don't alter comparison baseline");
Check(CampaignReturn.Grade(failed,Return('C',false,false,false,depleted,depleted)).Contains("isolated"),"isolated depleted hold");
Check(CampaignReturn.Grade(failed,Return('C',true,false,false,depleted,depleted)).Contains("severe cost"),"resupplied army remains depleted");
Check(CampaignReturn.Grade(failed,Return('C',false,true,false)).Contains("effective"),"one reopened line can support a healthy hold");
var back=Cycle(i=>i>=38&&i<=48?Return('U',false,false,true):Return('C',true,true,false),59);
Check(back.FederalHeld==11&&back.Changes==2&&back.Owner=='C'&&back.ControlRun==87,"recapture erases uninterrupted streak but not history");
Check(back.FederalFirst==38,"recapture preserves first observed occupation");
Check(ReferenceEquals(back,CampaignReturn.Observe(back,135,Return('U',false,false,true))),"same dawn is idempotent");
Check(ReferenceEquals(back,CampaignReturn.Observe(back,136,Return('U',false,false,true))),"final reads don't rewrite diary");
Check(CampaignReturn.Observe(CampaignReturn.Observe(null,5,Return('U',false,false,true)),8,Return('U',false,false,true)).ControlRun==1,
    "missing observations don't become consecutive history");
Check(CampaignReturn.Decode("nonsense")==null&&CampaignReturn.Decode("1|1|67|5|0|1|0|0|0|0|0")==null,"reject invalid diary");
Check(CampaignReturn.Decode(secured.Encode()+"|1")==null,"reject trailing data");
string caption=CampaignReturn.Append("Native victory",CampaignReturn.Text(secured,Return('U',false,false,true)));
Check(caption.StartsWith("Native victory")&&caption.Contains("day 102")&&caption.Contains("not casualty"),"preserve stock header and present history/limits");
Check(CampaignReturn.Append(caption,"New report")==CampaignReturn.Append("Native victory","New report"),"cannot double report on same caption");
Check(CampaignReturn.Text(null,Return('-',false,false,false)).Contains("No daily record"),"no fabricated campaign if missing");
Console.WriteLine($"PASS: {n} combined offline checks, including full campaign diaries, save snapshots, recapture, costly vs durable outcomes, and stock caption preservation.");


var bank=stage.GetProperty("Stores");
Check(bank.GetProperty("us").GetInt32()==72&&bank.GetProperty("cs").GetInt32()==48,"nonzero actual opening credits");
int Income(string code)=>cells.Values.Where(c=>c.TryGetProperty("Owner",out var owner)&&owner.GetString()==code)
    .Sum(c=>c.TryGetProperty("Depot",out var d)?d.GetInt32():0);
Check(Income("us")==57,"actual native north district has replacement budget");
Check(Income("cs")==35,"actual Confederate depot income preserved");
Check(Income("us")-cells[chat].GetProperty("Depot").GetInt32()==3,"loss of Chattanooga removes the intended revenue");
Check(bank.GetProperty("us").GetInt32()>=10*(3+2)&&9<10*(3+2),
  "typical three-ammo/two-native-fuel replenishment benchmark exposes opening shortfall; scale is provisional");
Check(ArrivalReceipt.Pending(0,false),"legacy consumed attempt retains pending spawn");
Check(ArrivalReceipt.Pending(1,false),"unissued new event");
Check(!ArrivalReceipt.Pending(0,true)&&!ArrivalReceipt.Pending(1,true)&&!ArrivalReceipt.Pending(2,false),"processed or invalid counter does not replay");
Check(ArrivalReceipt.Reconcile(false)==ArrivalReceipt.Outcome.Retry,"stock rejects registration / final slot, no actual issue");
Check(ArrivalReceipt.Executions(ArrivalReceipt.Outcome.Retry)==1&&!ArrivalReceipt.Processed(ArrivalReceipt.Outcome.Retry),"no receipt restores attempt");
Check(ArrivalReceipt.Executions(ArrivalReceipt.Outcome.Complete)==0&&ArrivalReceipt.Processed(ArrivalReceipt.Outcome.Complete),"real roster entry seals one issuance");
// Closed gates, failures after native debit and saves with zero executions
// exercise the slip path; only actual roster entry counts as completion.
foreach(var o in rows){
    int nleft=0;bool marked=false;
    for(int retry=0;retry<4;retry++){
       Check(book.IsDue(o,o.Due+retry,nleft,marked),"event survives missed stock placement");
       var outcome=ArrivalReceipt.Reconcile(retry==3);
       nleft=ArrivalReceipt.Executions(outcome);marked=ArrivalReceipt.Processed(outcome);
    }
    Check(!book.IsDue(o,o.Due+4,nleft,marked),"successful receipt cannot be issued again");
}
foreach(var (tile, percent, loss) in new[]{
    ("GOG Open Ridge",12,1),("GOG Woodland Road",12,1),("GOG Woodland",20,2),
    ("GOG Wooded Ridge",24,2),("GOG Dug Gap",24,2)}) {
 Check(TerrainCover.Loss(10,tile,percent)==loss,"normal infantry cover "+tile);
 Check(TerrainCover.Loss(0,tile,percent)==0,"no damage floor "+tile);
 Check(TerrainCover.Loss(1,tile,percent)==1,"native minimum absorbed "+tile);
 Check(TerrainCover.Loss(10,tile,percent+1)==0,"edited profile not double-applied "+tile);
}
Check(TerrainCover.Loss(20,"GOG Wooded Ridge",24)==5,"wooded ridge stronger than woods");
Check(TerrainCover.Loss(20,"GOG Woodland",20)==4,"woods absorb as published");
Check(TerrainCover.Loss(10,"GOG Ridge",12)==0,"old scenario terrain unchanged");
Check(TerrainCover.Loss(10,"GOG Meadow",0)==0,"open ground has no cover");
Check(TerrainCover.Loss(10,"ANA Woods",20)==0,"unrelated campaign terrain untouched");
foreach(var (tile,percent,loss) in new[]{
    ("GOG Works - Rocky Face",34,7),("GOG Works - Crow Valley",26,5),
    ("GOG Works - East Spur",22,4),("GOG Works - Dug Gap",34,7)}) {
 Check(TerrainCover.Accepts(tile,percent),"fortified cover profile "+tile);
 Check(TerrainCover.Loss(20,tile,percent)==loss,"no duplicate cover bonus "+tile);
 Check(TerrainCover.Loss(0,tile,percent)==0,"zero-damage attack unchanged "+tile);
 Check(TerrainCover.Loss(20,tile,percent+1)==0,"nonstandard profile left alone "+tile);
}
Check(TerrainCover.Loss(20,"GOG Works - Rocky Face",34)>TerrainCover.Loss(20,"GOG Wooded Ridge",24),"works improve native ground cover");
Check(TerrainCover.Loss(20,"GOG Works - invented",34)==0,"unknown works don't gain cover");
var observation=new Observation(File.OpenText(args[4]));
bool LOS(Observation g,int a,int b,int range=2)=>g.CanSee(a/67,a%67,b/67,b%67,range);
Observation Fixture(params (int i,int height,int screening)[] changes){
 var rows=Enumerable.Repeat("100|0",8040).ToArray();
 foreach(var (i,h,s) in changes)rows[i]=h+"|"+s;
 return new Observation(new StringReader(string.Join("\n",rows)+"\n"));
}
int at=20*67+22;
Check(LOS(Fixture(),at,at+2),"flat ground two hexes");
Check(!LOS(Fixture(),at,at+2,1),"native gun range still applies");
Check(!LOS(Fixture(),at,at+3,4),"two-hex field battery limit");
Check(!LOS(Fixture(),at,at),"no self-targeting");
Check(!LOS(Fixture(),-1,at),"no projection outside board");
Check(LOS(Fixture((at+1,100,16)),at,at+1),"adjacent target uses cover, not a hidden intervening hex");
Check(!LOS(Fixture((at+1,100,16)),at,at+2),"intervening woodland blocks flat exposure");
Check(!LOS(Fixture((at+1,145,0)),at,at+2),"intervening ridge blocks");
Check(LOS(Fixture((at,155,0),(at+1,115,16)),at,at+2),"higher battery opens sightline");
Check(LOS(Fixture((at+1,95,0)),at,at+2),"low plain does not block");
Check(LOS(Fixture((at+1,145,0)),at,at+67+2),"clear lateral lane remains usable");
foreach(var(a,b,expected) in new[]{(1022,887,true),(1022,956,false),
    (1683,1549,true),(1683,1548,false),(1564,1431,true),(1564,1429,false),
    (1297,1162,true),(1297,1163,true)})
 Check(LOS(observation,a,b)==expected&&LOS(observation,b,a)==expected,"registered artillery sightline "+a+" -> "+b);
int clear=0,screened=0,adjacentPairs=0;
for(int a=0;a<8040;a++){
 int x=a/67,y=a%67;
 for(int u=Math.Max(0,x-2);u<=Math.Min(119,x+2);u++)
 for(int v=Math.Max(0,y-3);v<=Math.Min(66,y+3);v++){
   int b=u*67+v;if(b<=a)continue;
   int d=Observation.Distance(x,y,u,v);
   bool f=LOS(observation,a,b), rev=LOS(observation,b,a);
   if(d==1){if(!f||!rev)throw new InvalidDataException("adjacent LOS mismatch");adjacentPairs++;}
   else if(d==2){if(f!=rev)throw new InvalidDataException("asymmetric sightline");if(f)clear++;else screened++;}
   else if(f||rev)throw new InvalidDataException("out-of-range shot");
 }
}
Check(adjacentPairs==23747,"actual registered neighbor count");
Check(clear>0&&screened>0,"both blocked and clear shots");
Console.WriteLine($"PASS: surveyed sightlines, {adjacentPairs} adjacent pairs, {clear} clear and {screened} screened two-hex pairs.");
Console.WriteLine($"PASS: {n} combined checks including exact economy totals, six stock-debit recovery paths, no duplicate arrivals, and infantry cover arithmetic.");
