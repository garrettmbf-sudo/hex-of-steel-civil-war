using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization.Formatters.Binary;
using System.Collections;
using System.IO.Compression;
using System.Security.Cryptography;

// Only compare these project-authored release fixtures. Never point this
// check at player uploads or external save files.
var sdk=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(c,n)=>{
    var path=Path.Combine(sdk,n.Name+".dll");
    return File.Exists(path)?c.LoadFromAssemblyPath(path):null;
};
var assembly=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
var terrainMode=args.Length==5&&args[4]=="terrain";
var pinned052="72cc1b2df3f0db62710f3d57c055905eab765ee6c5ffd21d95103fb3ca458992";
var prior=new Dictionary<string,Dictionary<(int x,int y),object>>();
var old="67bd735ad5194f6afc1c31eacf4e0580bb51060e7902b7956ab42ad62bf34d39";
string FileSha(string f)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();
const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
object Get(object o,string n)=>o.GetType().GetProperty(n,flags)?.GetValue(o)??o.GetType().GetField(n,flags)?.GetValue(o);
int N(object o,string n)=>Convert.ToInt32(Get(o,n));
bool B(object o,string n)=>Get(o,n) is bool b&&b;
string S(object o,string n)=>Convert.ToString(Get(o,n));
IEnumerable A(object o,string n)=>(IEnumerable)Get(o,n);
void Check(bool x,string note){if(!x)throw new InvalidDataException(note);}
object TrustedSave(Stream stream){
    using var zipped=new DeflateStream(stream,CompressionMode.Decompress);
    return new BinaryFormatter().Deserialize(zipped);
}
foreach(var (path,expected,updated) in new[]{(args[1],terrainMode?pinned052:old,false),(args[2],args[3],true)}){
    Check(FileSha(path)==expected,"Archive did not match the pinned release hash. No save read attempted.");
    using var zip=ZipFile.OpenRead(path);
    var saves=zip.Entries.Where(e=>e.FullName.StartsWith("The-Gates-of-Georgia/Maps/")&&e.Name.EndsWith(".sav")).ToList();
    Check(saves.Count==2,"two native maps");
    foreach(var member in saves){
        using var memberStream=member.Open();
        var g=TrustedSave(memberStream);
        var m=Get(g,"map");var people=A(g,"listOfPlayers").Cast<object>().ToList();
        var tiles=((IEnumerable)Get(m,"TilesTable")).Cast<object>().ToList();
        Check(N(m,"SizeX")==120&&N(m,"SizeY")==67&&tiles.Count==8040,"correct lattice");
        Check(people.Sum(p=>A(p,"ListOfUnits").Cast<object>().Count())==37,"37 initial units");
        Check(people.Count==2&&people.Count(p=>!B(p,"IsComputer"))==1,"exactly one human side");
        Check(people.Single(p=>!B(p,"IsComputer")).Let(p=>S(p,"Country"))==(member.Name.EndsWith("Union.sav")?"GOG Union":"GOG Confederacy"),"correct human side");
        Check(N(m,"NumberOfTurnsToWin")==135&&B(m,"DisablePurchases"),"native win schedule and purchases lock");
        Check(tiles.Count(t=>B(t,"Railroad"))==211&&tiles.Count(t=>B(t,"Bridge"))==5,"native rail and crossings");
        if(terrainMode){
            var board=(Array)Get(m,"TilesTable");
            var byCoord=(from x in Enumerable.Range(0,board.GetLength(0)) from y in Enumerable.Range(0,board.GetLength(1)) select (x,y)).ToDictionary(i=>i,i=>board.GetValue(i.x,i.y));
            if(!updated)prior.Add(member.Name,byCoord);
            else{
                var before=prior[member.Name];
                foreach(var (cell,t) in byCoord){
                    var b=before[cell];
                    foreach(var key in new[]{"Railroad","Bridge","IsVictoryPoint","IsReinforcementTile","CityName","OwnerName","MoneyProductionPerTurn"})
                        Check(Equals(Get(b,key),Get(t,key)),"terrain pass changed "+key+" at "+cell);
                    if(B(t,"Railroad")||B(t,"Bridge")||S(t,"Type")=="River")
                       Check(N(t,"MPCost")==N(b,"MPCost")&&S(t,"Type")==S(b,"Type"),"transport profile changed at "+cell);
                }
                foreach(var(name,count,mp,cover) in new[]{("GOG Woodland",1394,3,20),("GOG Wooded Ridge",935,4,24),
                        ("GOG Woodland Road",15,1,12),("GOG Open Ridge",185,3,12),("GOG Dug Gap",1,3,24)}){
                    var group=tiles.Where(t=>S(t,"Name")==name).ToList();
                    Check(group.Count==count&&group.All(t=>N(t,"MPCost")==mp&&N(t,"DamageModificator")==cover),"written cover profile "+name);
                }
                foreach(var(id,name) in new[]{(1697,"GOG Dug Gap"),(5394,"GOG Woodland Road"),(5329,"GOG Woodland"),
                        (5338,"GOG Wooded Ridge"),(2097,"GOG Woodland Road"),(1429,"GOG Road")})
                    Check(S(byCoord[(id/67,id%67)],"Name")==name,"registered control failed "+id);
            }
        }
        var events=A(m,"Events").Cast<object>().ToList();
        var arrivals=events.Where(e=>S(e,"Name").StartsWith("GOG Reinforcement: ")).ToList();
        Check(arrivals.Count==6&&arrivals.All(e=>N(e,"ExecutionsLeft")==1&&N(e,"DontCheckBeforeTurnCount")==32767),"dormant arrivals intact");
        Check(arrivals.Select(e=>N(e,"CheckTurnCount")).Distinct().OrderBy(x=>x).SequenceEqual(new[]{6,10,33}),"arrival dates unchanged");
        var bridge=tiles.First(t=>B(t,"Bridge")&&B(t,"Railroad"));
        Check(S(bridge,"Type")=="Bridge"&&N(bridge,"MPCost")==2,"real native bridge");
        foreach(var p in people){
            bool us=S(p,"Country")=="GOG Union";
            string owner=S(p,"Name");
            int sum=tiles.Where(t=>B(t,"IsVictoryPoint")&&S(t,"OwnerName")==owner).Sum(t=>N(t,"MoneyProductionPerTurn"));
            Check(sum==(us?(updated||terrainMode?57:9):35),"depot income");
            Check(N(p,"MoneyAmount")==(updated||terrainMode?(us?72:48):0),"stored treasury");
            Check(!tiles.Any(t=>B(t,"IsVictoryPoint")&&N(t,"OccupiedMoneyProductionPerTurn")>0),"no occupied-city revenue");
        }
        Console.WriteLine($"PASS: {(terrainMode?(updated?"0.6.0":"0.5.2"):(updated?"0.5.2":"0.5.0"))} {member.Name}: actual serialized treasury, native map and all six events{(terrainMode&&updated?", terrain profiles and identical transport/depot positions":"")}.");
    }
}
static class Extension {
    public static T Let<T>(this object o, Func<object,T> f)=>f(o);
}
