using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization.Formatters.Binary;
using System.IO.Compression;
using GatesOfGeorgia;

// For compiler-authored outputs from this run only; never read imported saves.
var root=Path.GetFullPath(args[0]);
var libs=Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving+=(c,n)=>{
    var f=Path.Combine(libs,n.Name+".dll");return File.Exists(f)?c.LoadFromAssemblyPath(f):null;
};
var sdk=Assembly.LoadFrom(Path.Combine(libs,"Assembly-CSharp.dll"));
const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Get(object x,string k)=>x.GetType().GetProperty(k,flags)?.GetValue(x)??x.GetType().GetField(k,flags)?.GetValue(x);
bool B(object x,string k)=>Get(x,k) is true;
int V(object x,string k)=>Convert.ToInt32(Get(x,k));
int checks=0;
void Check(bool ok,string reason){checks++;if(!ok)throw new InvalidDataException(reason);}
var ai=new RailIntent(File.OpenText(Path.Combine(root,"source","ai-waypoints.txt")));
int Intent(bool defense=false,bool railCut=false,bool wagon=true,bool ferry=false,bool safe=true,int supply=70,string unit="GOG Sweeny [sweeny]") =>
    ai.OostanaulaCrossing(unit,4,5,supply,defense,railCut,wagon,ferry,safe);
Check(Intent()==-1,"no automatic detour on an open road");
Check(Intent(defense:true,ferry:false)==-1,"no infantry sent to an unbuilt ferry");
Check(Intent(defense:true,ferry:true)==2770,"observed works favor the usable flank");
Check(Intent(railCut:true)==2571,"cut rail favors known wagon span");
Check(Intent(railCut:true,wagon:false)==-1,"no assumption of a usable crossing");
Check(Intent(railCut:true,ferry:true)==2770,"opened ferry offers an alternative");
Check(Intent(defense:true,ferry:true,safe:false)==-1,"do not force a threatened crossing");
Check(Intent(defense:true,ferry:true,supply:30)==-1,"depleted division stays with stock behavior");
Check(Intent(defense:true,ferry:true,unit:"GOG Baird [baird]")==-1,"rail guard does not abandon logistics");
Check(EngineeringRules.NearbyWorks(new[]{new EngineeringRules.Job(2770,3,false,true,true,true,false,false)}).Single().Cell==2770,
    "engineering can target the visible ferry worksite");
var rail=new EntryRules(File.OpenText(Path.Combine(root,"source","arrivals.txt")));
var maps=Directory.GetFiles(Path.Combine(root,"A-Nation-Asunder","Maps"),"*.sav");
Check(maps.Length==2,"both native scenarios");
foreach(var f in maps){
    using var raw=File.OpenRead(f);using var data=new DeflateStream(raw,CompressionMode.Decompress);
    var game=new BinaryFormatter().Deserialize(data);
    var map=Get(game,"map");
    sdk.GetType("GameData").GetField("_instance",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,game);
    sdk.GetType("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Static|flags)
        .Invoke(null,Array.Empty<object>());
    var board=(Array)Get(map,"TilesTable");
    object At(int i)=>board.GetValue(i/67,i%67);
    int Id(object x)=>67*V(x,"PosX")+V(x,"PosY");
    IEnumerable<int> Adj(int x)=>((IEnumerable)Get(At(x),"neighbours")).Cast<object>().Where(t=>t!=null).Select(Id);
    const int track=2505,wagon=2571,ferry=2770;
    Check((string)Get(At(track),"CityName")=="Resaca" && B(At(track),"Railroad")&&B(At(track),"Bridge")&&!B(At(track),"IsBridgeDestroyed"),"Resaca rail span and depot");
    Check(B(At(wagon),"Bridge")&&!B(At(wagon),"Railroad")&&!B(At(wagon),"IsBridgeDestroyed")&&V(At(wagon),"MPCost")==2,"separate standing wagon bridge");
    Check(B(At(ferry),"Bridge")&&!B(At(ferry),"Railroad")&&B(At(ferry),"IsBridgeDestroyed"),"ferry starts without deck");
    Check(Adj(2504).Contains(wagon)&&Adj(wagon).Contains(2572)&&Adj(2703).Contains(ferry)&&Adj(ferry).Contains(2837),
          "north and south bank joins");
    bool Eligible(int i,bool ferryBuilt,int[] closed)=>!closed.Contains(i)&&
        (i==ferry?ferryBuilt:(Get(At(i),"Type").ToString()!="River"&&!B(At(i),"IsBridgeDestroyed")));
    int March(int a,int b,bool ferryBuilt,params int[] closed)=>RouteProgress.Remaining(8040,b,new[]{a},
        Adj,i=>Eligible(i,ferryBuilt,closed)?Math.Max(1,V(At(i),"MPCost")):-1)[a];
    int open=March(2504,2572,false),railOut=March(2504,2572,false,track),wagonOut=March(2504,2572,false,wagon);
    int both=March(2504,2572,false,track,wagon),withFerry=March(2504,2572,true,track,wagon);
    Check(open<=5&&railOut<=5&&wagonOut<=5,"each bridge can carry its approach independently");
    Check(both>40&&withFerry<both&&withFerry>open,"both out forces detour; built ferry changes route");
    Check(March(2703,2837,true)<=5&&March(2703,2837,false)>5,"actual alternate bank crossing only after engineering");
    bool reachesRail(int unavailable)=>rail.Connected(new[]{275},i=>B(At(i),"Railroad")&&i!=unavailable,(a,b)=>true).Contains(6353);
    Check(reachesRail(wagon)&&reachesRail(ferry)&&!reachesRail(track),"non-rail alternatives do not restore rail supply");
    Console.WriteLine($"{Path.GetFileName(f)}: intact {open} MP, rail out {railOut}, wagon out {wagonOut}, both out {both}, both out + ferry {withFerry}.");
}
Console.WriteLine($"PASS: {checks} native crossing, rail and AI checks.");
