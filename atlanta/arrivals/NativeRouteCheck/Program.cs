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

// Isolated readback of the exact project-authored 0.6.2 release only.
// Do not use BinaryFormatter on external or player-supplied saves.
const string pinned="CE17F87EB8C8EF7793387FE9EF83B87B424CE80BC96465FCD041AA86491C1139";
const string pinnedFord="C0E097A9929F44BDBBF957EF2B760192759B30D288AE8506A3DBA2EBF605EE0A";
string sdk=Path.GetFullPath(args[0]);
var fixtures=args.Length==3?new[]{(path:args[1],sha:pinned,ford:false),(path:args[2],sha:pinnedFord,ford:true)}:
                            new[]{(path:args[1],sha:pinned,ford:false)};
var baseline=new Dictionary<string,(Array tiles,int cost)>();
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{
    var p=Path.Combine(sdk,n.Name+".dll");
    return File.Exists(p)?ctx.LoadFromAssemblyPath(p):null;
};
var asm=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
const BindingFlags fields=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Get(object o,string f)=>o.GetType().GetProperty(f,fields)?.GetValue(o)??o.GetType().GetField(f,fields)?.GetValue(o);
int N(object o,string f)=>Convert.ToInt32(Get(o,f));
bool B(object o,string f)=>Get(o,f) is true;
string S(object o,string f)=>Convert.ToString(Get(o,f));
void Check(bool x,string label){if(!x)throw new InvalidDataException(label);}
foreach(var fixture in fixtures){
string file=Path.GetFullPath(fixture.path);
if(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))!=fixture.sha)
    throw new InvalidDataException("Archive is not a pinned authored release; no save read");
using var zip=ZipFile.OpenRead(file);
var maps=zip.Entries.Where(e=>e.FullName.StartsWith("The-Gates-of-Georgia/Maps/")&&e.Name.EndsWith(".sav")).ToList();
Check(maps.Count==2,"both authored maps");
foreach(var member in maps){
    using var data=member.Open();using var deflated=new DeflateStream(data,CompressionMode.Decompress);
    var game=new BinaryFormatter().Deserialize(deflated);var board=Get(game,"map");var tiles=(Array)Get(board,"TilesTable");
    const int width=120,height=67,total=width*height;
    Check(tiles.GetLength(0)==width&&tiles.GetLength(1)==height,"stock board dimensions");
    asm.GetType("GameData").GetField("_instance",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,game);
    asm.GetType("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
        .Invoke(null,Array.Empty<object>());
    var graph=new int[total][];var mp=new int[total];
    var ids=new Dictionary<object,int>();
    object At(int i)=>tiles.GetValue(i/height,i%height);
    for(int i=0;i<total;i++)ids.Add(At(i),i);
    for(int i=0;i<total;i++){
        var t=At(i);graph[i]=((IEnumerable)Get(t,"neighbours")).Cast<object>().Select(n=>ids[n]).ToArray();
        var k=S(t,"Type");mp[i]=k=="River"||k=="Sea"||k=="Mountain"||k=="Marsh"||B(t,"IsBridgeDestroyed")?-1:Math.Max(1,N(t,"MPCost"));
    }
    Check(graph.Sum(a=>a.Length)==47494,"actual native neighbor topology");
    int[] Remaining(int goal,IEnumerable<int> needs,int block=-1,int alsoBlock=-1)=>
        RouteProgress.Remaining(total,goal,needs,i=>graph[i],i=>i==block||i==alsoBlock?-1:mp[i]);
    Check(Remaining(6353,new[]{275,955,1566,2505})[275]!=RouteProgress.NoRoute,"Chattanooga can reach Atlanta on the actual board");
    int withBoltonClosed=Remaining(6353,new[]{5406},6014)[5406];
    if(!fixture.ford)baseline.Add(member.Name,(tiles,withBoltonClosed));
    else{
        var prior=baseline[member.Name];
        var changed=new HashSet<int>();
        for(int i=0;i<total;i++){
            var b=prior.tiles.GetValue(i/height,i%height);var t=At(i);
            foreach(var k in new[]{"Railroad","Bridge","IsVictoryPoint","IsReinforcementTile","CityName","MoneyProductionPerTurn"})
                Check(Equals(Get(b,k),Get(t,k)),"changed network/depot attribute "+k+" at "+i);
            var oldUnit=Get(b,"GroundUnit");var newUnit=Get(t,"GroundUnit");
            Check(oldUnit==null?newUnit==null:newUnit!=null&&S(oldUnit,"Name")==S(newUnit,"Name"),"changed opening unit at "+i);
            if(S(b,"Name")!=S(t,"Name")||N(b,"MPCost")!=N(t,"MPCost")||S(b,"OwnerName")!=S(t,"OwnerName"))changed.Add(i);
        }
        Check(changed.SetEquals(new[]{5147,5148,5215}),"change extends beyond the local crossing and banks ("+string.Join(",",changed)+")");
        Check(S(At(5148),"Name")=="GOG Roswell Shallow Ford"&&mp[5148]==4&&!B(At(5148),"Bridge")&&
            !B(At(5148),"Railroad")&&!B(At(5148),"IsVictoryPoint"),"ford native attributes");
        Check(mp[5215]<0&&mp[5149]<0&&graph[5148].Contains(5216),"only registered east bank exit");
        int now=Remaining(5216,new[]{5081})[5081], noFord=Remaining(5216,new[]{5081},5148)[5081];
        Check(now<noFord&&now==mp[5148]+mp[5216],"actual ford shortens native walk across both banks");
        Check(withBoltonClosed<prior.cost,"ford offers a genuine alternate when Bolton is closed");
        Check(Remaining(6353,new[]{5406},6014,5148)[5406]>withBoltonClosed,"the alternate actually depends on Roswell");
        string former=prior.cost==RouteProgress.NoRoute?"no route within 320 MP":prior.cost+" MP";
        Console.WriteLine($"{member.Name}: Roswell bank-to-bank cost {now} MP; Marietta to Atlanta with Bolton closed: {former} -> {withBoltonClosed} MP.");
    }
    foreach(var bridge in new[]{2505,4315,4457,4517,6014}){
        Check(B(At(bridge),"Bridge")&&mp[bridge]>0,"actual bridge");
        var near=graph[bridge].Where(i=>mp[i]>0).ToArray();
        bool changed=false;int largest=0;
        foreach(int a in near)foreach(int b in near.Where(i=>i>a)){
            int open=Remaining(a,new[]{b})[b];
            int destroyed=Remaining(a,new[]{b},bridge)[b];
            Check(destroyed>=open,"closing edge made a route easier");
            if(destroyed>open){
                changed=true;
                largest=Math.Max(largest,destroyed==int.MaxValue?321:destroyed-open);
            }
        }
        Check(changed,"bridge closure had no effect on any actual approach "+bridge);
        Console.WriteLine($"{member.Name}: crossing hex {bridge}, detour estimate increases {(largest>320?"beyond search budget":largest.ToString()+" movement points")}.");
    }
    Console.WriteLine($"PASS: {member.Name}: actual native board, rail-and-wagon crossings and reachable Atlanta.");
}
}
