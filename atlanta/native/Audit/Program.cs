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
var observationMode=args.Length==5&&args[4]=="observation";
const string Pinned061="3323979c18e1f4ce8a7bd54a84c881536107299133137a88296eaeff0fb86ab1";
var worksMode=args.Length==5&&args[4]=="works";
var terrainMode=args.Length==5&&args[4]=="terrain";
const string Pinned060="3fd361bd24e03083a37c69dd380060f27157a4ef427b04d2be7f17745ef1ece5";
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
foreach(var (path,expected,updated) in new[]{(args[1],observationMode?Pinned061:worksMode?Pinned060:terrainMode?pinned052:old,false),(args[2],args[3],true)}){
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
        if(terrainMode||worksMode||observationMode){
            var board=(Array)Get(m,"TilesTable");
            var byCoord=(from x in Enumerable.Range(0,board.GetLength(0)) from y in Enumerable.Range(0,board.GetLength(1)) select (x,y)).ToDictionary(i=>i,i=>board.GetValue(i.x,i.y));
            if(!updated)prior.Add(member.Name,byCoord);
            else{
                var before=prior[member.Name];
                var expectedWorks=new Dictionary<(int x,int y),(string previous,string label,int cost,int cover)>{
                    {(1362/67,1362%67),("GOG Wooded Ridge","GOG Works - Rocky Face",4,34)},
                    {(1296/67,1296%67),("GOG Open Ridge","GOG Works - Crow Valley",3,26)},
                    {(1297/67,1297%67),("GOG Meadow","GOG Works - East Spur",2,22)},
                    {(1697/67,1697%67),("GOG Dug Gap","GOG Works - Dug Gap",3,34)}
                };
                foreach(var (cell,t) in byCoord){
                    var b=before[cell];
                    foreach(var key in new[]{"Railroad","Bridge","IsVictoryPoint","IsReinforcementTile","CityName","OwnerName","MoneyProductionPerTurn"})
                        Check(Equals(Get(b,key),Get(t,key)),"terrain pass changed "+key+" at "+cell);
                    if(observationMode)foreach(var k in new[]{"Name","Type","MPCost","DamageModificator"})
                         Check(Equals(Get(t,k),Get(b,k)),"observation pass changed terrain at "+cell);
                    if(worksMode){
                        Check(S(t,"Type")==S(b,"Type")&&N(t,"MPCost")==N(b,"MPCost"),"works changed movement at "+cell);
                        if(expectedWorks.TryGetValue(cell,out var w)){
                            Check(S(b,"Name")==w.previous&&S(t,"Name")==w.label&&N(t,"DamageModificator")==w.cover&&
                                N(t,"MPCost")==w.cost&&!B(t,"Railroad")&&!B(t,"Bridge")&&!B(t,"IsVictoryPoint"),"wrong work profile "+w.label);
                        }else{
                            Check(S(b,"Name")==S(t,"Name")&&N(b,"DamageModificator")==N(t,"DamageModificator"),"unintended terrain change at "+cell);
                        }
                    }
                    if(B(t,"Railroad")||B(t,"Bridge")||S(t,"Type")=="River")
                       Check(N(t,"MPCost")==N(b,"MPCost")&&S(t,"Type")==S(b,"Type"),"transport profile changed at "+cell);
                }
                if(observationMode){
                    var beforeUnits=before.Where(kv=>Get(kv.Value,"GroundUnit")!=null)
                        .ToDictionary(kv=>S(Get(kv.Value,"GroundUnit"),"Name"),kv=>kv.Key);
                    int checkedCav=0,checkedGuns=0,total=0;
                    foreach(var (cell,t) in byCoord){
                        var u=Get(t,"GroundUnit");if(u==null)continue;
                        total++;
                        string key=S(u,"Name");
                        Check(beforeUnits.ContainsKey(key),"invented opening formation "+key);
                        if(key.EndsWith("[hood-guns]"))Check(cell==(1297/67,1297%67),"Crow Valley battery placement");
                        else Check(cell==beforeUnits[key],"unrelated unit moved: "+key);
                        if(B(u,"IsCavalry")){
                            bool scout=key.EndsWith("[stoneman]");
                            Check(B(u,"IsRecon")==scout&&N(u,"Visibility")== (scout?4:3),"native mounted profile "+key);
                            checkedCav++;
                        }
                        if(S(u,"Type")=="Artillery"){
                            Check(N(u,"Visibility")==1&&N(u,"Range")==2&&B(u,"MoveOrAttack"),"native battery profile "+key);
                            checkedGuns++;
                        }
                    }
                    Check(checkedCav==3&&checkedGuns==4&&total==37,"all opening profiles checked");
                }
                if(worksMode){
                    Dictionary<string,(int,int)> Order(Dictionary<(int,int),object> cells)=>
                       cells.Where(kv=>Get(kv.Value,"GroundUnit")!=null)
                            .ToDictionary(kv=>S(Get(kv.Value,"GroundUnit"),"Name"),kv=>kv.Key);
                    var oldArmy=Order(before);var army=Order(byCoord);
                    Check(oldArmy.Count==37&&army.Count==37&&oldArmy.Keys.All(army.ContainsKey),"opening roster");
                    foreach(var (formation,cell) in army){
                        if(formation.EndsWith("[cheatham]"))Check(cell==(1362/67,1362%67),"Cheatham on crest");
                        else if(formation.EndsWith("[stevenson]"))Check(cell==(1296/67,1296%67),"Stevenson on line");
                        else Check(cell==oldArmy[formation],"unrelated unit moved: "+formation);
                    }
                    Check(Get(byCoord[(1697/67,1697%67)],"GroundUnit")==null,"Dug Gap not assigned a division");
                    foreach(int id in new[]{1362,1296,1297,1697}){
                        var z=zip.GetEntry("The-Gates-of-Georgia/Landscape/Works/"+id+".png");
                        Check(z!=null&&z.Length>0&&z.Length<256*1024,"visual plate "+id);
                        using var ms=z.Open();
                        using var reader=new BinaryReader(ms);
                        Check(reader.ReadBytes(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),"PNG plate "+id);
                        Check(reader.ReadBytes(4).SequenceEqual(new byte[]{0,0,0,13})&&
                            reader.ReadBytes(4).SequenceEqual(System.Text.Encoding.ASCII.GetBytes("IHDR"))&&
                            reader.ReadBytes(8).SequenceEqual(new byte[]{0,0,2,0,0,0,2,0}),"512px plate "+id);
                    }
                }
                if(terrainMode)foreach(var(name,count,mp,cover) in new[]{("GOG Woodland",1394,3,20),("GOG Wooded Ridge",935,4,24),
                        ("GOG Woodland Road",15,1,12),("GOG Open Ridge",185,3,12),("GOG Dug Gap",1,3,24)}){
                    var group=tiles.Where(t=>S(t,"Name")==name).ToList();
                    Check(group.Count==count&&group.All(t=>N(t,"MPCost")==mp&&N(t,"DamageModificator")==cover),"written cover profile "+name);
                }
                if(terrainMode)foreach(var(id,name) in new[]{(1697,"GOG Dug Gap"),(5394,"GOG Woodland Road"),(5329,"GOG Woodland"),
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
            Check(sum==(us?(updated||terrainMode||worksMode||observationMode?57:9):35),"depot income");
            Check(N(p,"MoneyAmount")==(updated||terrainMode||worksMode||observationMode?(us?72:48):0),"stored treasury");
            Check(!tiles.Any(t=>B(t,"IsVictoryPoint")&&N(t,"OccupiedMoneyProductionPerTurn")>0),"no occupied-city revenue");
        }
        Console.WriteLine($"PASS: {(observationMode?(updated?"0.6.2":"0.6.1"):worksMode?(updated?"0.6.1":"0.6.0"):terrainMode?(updated?"0.6.0":"0.5.2"):(updated?"0.5.2":"0.5.0"))} {member.Name}: actual serialized treasury, native map and all six events{(observationMode&&updated?", three mounted profiles, four batteries and preserved terrain":worksMode&&updated?", four works, two documented garrisons and every unchanged movement cost":terrainMode&&updated?", terrain profiles and identical transport/depot positions":"")}.");
    }
}
static class Extension {
    public static T Let<T>(this object o, Func<object,T> f)=>f(o);
}
