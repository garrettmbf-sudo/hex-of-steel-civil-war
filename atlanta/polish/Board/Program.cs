using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text.Json;
using System.Security.Cryptography;

// INPUTS: only repository-built campaign archives pinned by assemble.py.
// Never run this offline stock format reader on player or third-party saves.
var root=Path.GetFullPath(args[0]);
var lib=Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving+=(_,n)=>{
    var file=Path.Combine(lib,n.Name+".dll");
    return File.Exists(file)?Assembly.LoadFrom(file):null;
};
var sdk=Assembly.LoadFrom(Path.Combine(lib,"Assembly-CSharp.dll"));
const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Get(object x,string k)=>x?.GetType().GetProperty(k,flags)?.GetValue(x)??x?.GetType().GetField(k,flags)?.GetValue(x);
bool B(object x,string k)=>Get(x,k) is true;
int I(object x,string k)=>Convert.ToInt32(Get(x,k));
string S(object x,string k)=>Get(x,k)?.ToString();
int Id(object x)=>67*I(x,"PosX")+I(x,"PosY");

void Set(object x,string f,object v)=>x.GetType().GetProperty(f,flags).SetValue(x,v);
using var design=JsonDocument.Parse(File.ReadAllText(args[3]));
var spec=design.RootElement;
var bridges=spec.GetProperty("crossings").EnumerateObject().ToDictionary(x=>int.Parse(x.Name),x=>x.Value.GetString());
var lines=spec.GetProperty("corridors").EnumerateArray().Select(x=>x.GetProperty("cells").EnumerateArray().Select(e=>e.GetInt32()).ToArray()).ToArray();
var keep=spec.GetProperty("preserve").EnumerateArray().Select(x=>x.GetInt32()).ToHashSet();
bool build=args.Length==5;
if(build)Directory.CreateDirectory(args[4]);
var approved=new Dictionary<string,string>{
    ["GOG - Atlanta 1864 - Campaign Return Preview - Confederate.sav"]="ECB44BB5311F445D13611ADF4061B9D7AC4B2CFDE664C50742D7AD716B560DDC",
    ["GOG - Atlanta 1864 - Campaign Return Preview - Union.sav"]="793BE6F289BC9CDE4D49933617AA7A41B2316ED6084E2965BA1A44C27A90AAE1"
};
var results=new List<object>();
var paths=Directory.GetFiles(Path.Combine(root,"Maps"),"*.sav").OrderBy(x=>x).ToArray();
if(paths.Length!=2)throw new InvalidDataException("Expected two audited native boards");
foreach(var path in paths){
    var bytes=File.ReadAllBytes(path);
    if(!approved.TryGetValue(Path.GetFileName(path),out var hash)||Convert.ToHexString(SHA256.HashData(bytes))!=hash)
        throw new InvalidDataException("Not a pinned, internally compiled 0.6.7 map");
    using var raw=new MemoryStream(bytes);using var deflated=new DeflateStream(raw,CompressionMode.Decompress);
    var game=new BinaryFormatter().Deserialize(deflated);
    var m=Get(game,"map");
    sdk.GetType("GameData").GetField("_instance",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,game);
    sdk.GetType("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Static|flags).Invoke(null,Array.Empty<object>());
    var tiles=(Array)Get(m,"TilesTable");
    if(tiles.GetLength(0)!=120||tiles.GetLength(1)!=67)throw new InvalidDataException("Wrong dimensions");
    object At(int i)=>tiles.GetValue(i/67,i%67);
    IEnumerable<int> Links(int i)=>((IEnumerable)Get(At(i),"neighbours")).Cast<object>()
        .Where(y=>y!=null).Select(Id);
    foreach(var line in lines)
        foreach(var (a,b) in line.Zip(line.Skip(1)))
            if(!Links(a).Contains(b))throw new InvalidDataException($"Road pair is not adjacent: {a}/{b}.");
    if(build){
        var road=At(1429);var ferry=At(2770);
        foreach(int i in lines.SelectMany(x=>x).Distinct().Except(keep)){
            var t=At(i);
            if(B(t,"IsVictoryPoint")||Get(t,"GroundUnit")!=null)
                throw new InvalidDataException("Route would replace a depot or opening deployment "+i);
            bool wet=bridges.TryGetValue(i,out string name);
            if(wet!=(S(t,"Type")=="River"))throw new InvalidDataException("Wrong bank or river cell "+i);
            if(wet&&B(t,"Railroad"))throw new InvalidDataException("Ferry would alter the railroad "+i);
            var template=wet?ferry:road;
            foreach(var f in new[]{"Type","FilterType","MPCost","DamageModificator","CanFreezeInWinter"})
                Set(t,f,Get(template,f));
            Set(t,"Name",wet?name+" destroyed":"GOG Road");
            Set(t,"Bridge",wet);Set(t,"IsBridgeDestroyed",wet);
            t.GetType().GetMethod("SetRuntimeOptimizations",flags)?.Invoke(t,null);
        }
        using var f0=File.Create(Path.Combine(args[4],Path.GetFileName(path)));
        using var z=new DeflateStream(f0,CompressionLevel.Optimal);
        new BinaryFormatter().Serialize(z,game);
    }
    var rows=new List<object>();
    var units=new List<object>();
    foreach(var x in tiles){
        int id=Id(x);
        rows.Add(new{id,name=S(x,"Name"), type=S(x,"Type"),rail=B(x,"Railroad"),
            bridge=B(x,"Bridge"),broken=B(x,"IsBridgeDestroyed"),mp=I(x,"MPCost"),town=S(x,"CityName"),
            links=((IEnumerable)Get(x,"neighbours")).Cast<object>().Where(y=>y!=null).Select(Id).OrderBy(y=>y)});
        if(Get(x,"GroundUnit") is object u)
            units.Add(new{id,name=S(u,"Name"),country=S(u,"Country"),hq=B(u,"IsCommander"),
                engineer=B(u,"IsEngineers"),cavalry=B(u,"IsCavalry"),type=S(u,"Type")});
    }
    results.Add(new{file=Path.GetFileName(path),rows,units});
}
File.WriteAllText(args[2],JsonSerializer.Serialize(results));
