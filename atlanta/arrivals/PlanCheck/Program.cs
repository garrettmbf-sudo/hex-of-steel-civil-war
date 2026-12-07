using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GatesOfGeorgia;

var root=Path.GetFullPath(args[0]);
var routeFile=Path.Combine(root,"arrivals.txt");
var plan=new RailIntent(File.OpenText(Path.Combine(root,"ai-waypoints.txt")));
var rail=new EntryRules(File.OpenText(routeFile));
int tested=0;
void Check(bool x,string reason){if(!x)throw new InvalidOperationException(reason);tested++;}
int Id(string n)=>plan.Get(n).Cell;
int D(int a,int b)=>Observation.Distance(a/67,a%67,b/67,b%67);
string Key(string n)=>"GOG Test ["+n+"]";
var owned=new HashSet<int>{Id("chattanooga"),Id("ringgold")};
var contact=new HashSet<int>();var gains=new Dictionary<int,int>();
string Choose(string unit,int at,int supply)=>plan.Federal(Key(unit),owned.Contains,contact.Contains,i=>D(at,i),
    supply,i=>gains.GetValueOrDefault(i))?.Id;
Check(Choose("stanley",Id("dalton")-1,93)=="atlanta","main body aims for Atlanta without taking Dalton");
Check(Choose("veatch",Id("snake"),92)=="atlanta","western wing may pass Resaca without owning it");
Check(Choose("veatch",Id("snake")-2*67,92)=="snake","western wing uses available detour");
Check(Choose("veatch",Id("dallas")-67,80)=="atlanta","no unobserved Kennesaw threat");
contact.Add(Id("kennesaw"));
Check(Choose("veatch",Id("dallas")-67,80)=="dallas","western wing can turn observed Kennesaw position");
Check(Choose("veatch",Id("dallas")-67,45)=="atlanta","low supply rules out wide Dallas detour");
Check(Choose("cox",Id("atlanta")-2*67,80)=="atlanta","no obligatory east waypoint");
contact.Add(Id("atlanta"));
Check(Choose("cox",Id("atlanta")-2*67,80)=="decatur","eastern pressure on observed defenses");
Check(Choose("sweeny",Id("atlanta")-2*67,80)=="east-point","south pressure is independent");
owned.Add(Id("decatur"));
Check(Choose("cox",Id("atlanta")-2*67,80)=="atlanta","east wing returns attention to Atlanta");
Check(Choose("cox",Id("atlanta")-2*67,30)==null,"stock recovery in poor supply");
owned.Add(Id("atlanta"));
Check(Choose("stanley",Id("atlanta"),90)==null,"stock holds captured objective");
owned.Remove(Id("atlanta"));
contact.Clear();contact.Add(Id("ringgold"));
Check(Choose("baird",Id("ringgold")+67,90)=="ringgold","separate rail guard still protects rear");
gains[Id("dalton")]=4;
Check(Choose("stanley",Id("dalton")-1,55)=="dalton","short supply favors a real advance depot");
Check(Choose("stanley",Id("dalton")-1,80)=="atlanta","sound supply prevents rail town fixation");
Check(Choose("veatch",Id("dalton")-1,55)=="snake","supplied flank does not turn back with central force");
Check(Choose("veatch",Id("dalton")-1,45)=="dalton","western wing may need its rail head as well");
Check(AtlantaApproach.ChooseRail(new[]{new AtlantaApproach.SupplyGain(Id("dalton"),7,20)},55)==-1,"no long rail detours");
gains.Clear();
Check(Choose("stanley",Id("dalton")-1,55)=="atlanta","no supply value in a disconnected town");

var net=new Dictionary<int,List<int>>();
foreach(var row in File.ReadLines(routeFile).Where(x=>x.StartsWith("edge|"))){
 var fields=row.Split('|');int a=int.Parse(fields[1]),b=int.Parse(fields[2]);
 foreach(var (s,t) in new[]{(a,b),(b,a)}){
    if(!net.TryGetValue(s,out var links))net[s]=links=new List<int>();
    links.Add(t);
 }
}
List<int> PathTo(int a,int b){
 var pending=new Queue<int>();var prior=new Dictionary<int,int>{{a,-1}};pending.Enqueue(a);
 while(pending.TryDequeue(out int x)){
   if(x==b){var ret=new List<int>();for(int z=b;z>=0;z=prior[z])ret.Add(z);ret.Reverse();return ret;}
   foreach(int y in net[x])if(prior.TryAdd(y,x))pending.Enqueue(y);
 }
 throw new InvalidDataException("track disconnected");
}
var working=PathTo(Id("chattanooga"),Id("resaca")).ToHashSet();
Check(working.Contains(Id("dalton"))&&working.Contains(Id("resaca")),"published rail graph through both targets");
working.Remove(Id("dalton"));working.Remove(Id("resaca"));
var heads=new[]{Id("chattanooga")};
HashSet<int> Now()=>rail.Connected(heads,working.Contains,(a,b)=>true);
Check(AtlantaApproach.TrackGain(rail,heads,Now(),Id("dalton"),true,false,true,working.Contains)>1,"taking Dalton can reconnect track that already exists");
Check(AtlantaApproach.TrackGain(rail,heads,Now(),Id("resaca"),true,false,true,working.Contains)==0,"isolated Resaca cannot bypass a break");
Check(AtlantaApproach.TrackGain(rail,heads,Now(),Id("dalton"),false,false,true,_=>throw new Exception("hidden rail consulted"))==0,"unseen occupation never evaluated");
Check(AtlantaApproach.TrackGain(rail,heads,Now(),Id("dalton"),true,false,false,working.Contains)==0,"damage outside the capture isn't wished away");
working.Add(Id("dalton"));
Check(AtlantaApproach.TrackGain(rail,heads,Now(),Id("resaca"),true,false,true,working.Contains)==1,"intact Resaca restores the last link after connected advance");
Check(AtlantaApproach.TrackGain(rail,heads,Now(),Id("resaca"),true,false,false,working.Contains)==0,"capturing broken Resaca bridge is not repairing it");
working.Remove(Id("ringgold"));
Check(AtlantaApproach.TrackGain(rail,heads,Now(),Id("resaca"),true,false,true,working.Contains)==0,"cut rear ruins the claimed rail benefit");
Check(!RailIntent.MayChange(true,false,false,true,false,true,90,4,4,70),"never overrule nearby contact");
Check(RailIntent.PickStep(4,new[]{new RailIntent.Step(7,2,2,true,false,true),new RailIntent.Step(8,3,2,false,false,false)})==8,"bypass uses stock legal and safe progress");
Console.WriteLine($"PASS: {tested} Atlanta objective checks: alternative routes, native legal steps, and the actual Chattanooga–Dalton–Resaca rail graph.");
