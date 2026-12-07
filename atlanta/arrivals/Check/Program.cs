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
