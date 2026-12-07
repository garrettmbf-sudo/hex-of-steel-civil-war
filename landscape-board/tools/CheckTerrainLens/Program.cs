#nullable enable
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

if (args.Length != 4) throw new ArgumentException("SDK_LIBRARIES MOD_DLL BOARD_JSON TILES_CSV");
AssemblyLoadContext.Default.Resolving+= (context,name) => {
    var path=Path.Combine(Path.GetFullPath(args[0]),name.Name+".dll");
    return File.Exists(path)?context.LoadFromAssemblyPath(path):null;
};
var plugin=Assembly.LoadFrom(Path.GetFullPath(args[1])).GetType("LandscapeMod",true)!;
var sdk=Assembly.LoadFrom(Path.Combine(Path.GetFullPath(args[0]),"Assembly-CSharp.dll"));
object? Invoke(string method,params object[] values) => plugin.GetMethod(method)!.Invoke(null,values);
var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
void Check(bool yes,string message) { if(!yes)throw new Exception(message); }
Type Native(string name)=>sdk.GetType(name,true)!;
Check(Native("TileGO").GetMethod("OnMouseEnter",flags,null,Type.EmptyTypes,null)?.ReturnType==typeof(void),"native tile hook");
var tileList=typeof(List<>).MakeGenericType(Native("TileGO"));
Check(Native("UnitGO").GetMethod("ShowMovementPath",flags,null,new[]{tileList},null)?.ReturnType==typeof(void),"native path hook");
foreach(var f in new[]{"tileMPCost_Text","tileType_Text"})
    Check(Native("UIManager").GetField(f,flags)?.FieldType.FullName=="TMPro.TextMeshProUGUI",f);
using var map=JsonDocument.Parse(File.ReadAllText(args[2]));
var tiles=File.ReadLines(args[3]).Skip(1).Select(line=>line.Split(','))
    .Where(c=>c.Length==9).ToDictionary(c=>c[1],c=>c);
var expected=new Dictionary<string,(int mp,int cover)> {
    ["Plain"]=(2,0),["Forest"]=(3,20),["Hill"]=(3,12),
    ["Road"]=(1,0),["Woodland"]=(1,12),["Bridge"]=(2,0),["River"]=(4,0)
};
int cells=0, crossings=0;
foreach(var c in map.RootElement.GetProperty("Cells").EnumerateArray()) {
    int x=c.GetProperty("X").GetInt32(),y=c.GetProperty("Y").GetInt32();
    int z=c.GetProperty("z").GetInt32();
    string key=c.GetProperty("Artwork").GetString()!;
    var data=tiles[key];
    bool crossing=c.GetProperty("Bridge").GetBoolean();
    Check((int)Invoke("SurveyHeight",x,y)! == z,$"elevation {x}:{y}");
    var type=crossing?"Bridge":key.StartsWith("ANA Woodland Road")?"Woodland":data[2];
    if(expected.TryGetValue(type,out var val)) {
        Check(int.Parse(data[4])==val.mp && int.Parse(data[5])==val.cover,$"rules {key}");
    }
    string label=(string)Invoke("DescribeTerrain",key,data[2],crossing,false,z,x,y)!;
    Check(label.EndsWith($"{z} ft") && !label.StartsWith("ANA "),label);
    var named=Invoke("NamedCrossing",x,y);
    Check((named!=null)==crossing,$"crossing gate {x}:{y}");
    if(crossing) {
        string route=c.GetProperty("Routes")[0].GetString()!;
        Check(route.Contains(named!.ToString()!.Split(' ')[0],StringComparison.Ordinal),route);
        Check(((string)Invoke("DescribeTerrain",key,data[2],true,true,z,x,y)!).EndsWith("bridge out"),"crossing out");
        crossings++;
    }
    cells++;
}
Check(cells==1015 && crossings==4,"playable coordinates and bridges");
Check((float)Invoke("MarchWidth",1f,false)! < (float)Invoke("MarchWidth",1f,true)!,"small destination marker");
Check((float)Invoke("MarchWidth",.1f,false)! == .1f,"existing thin line is not widened");
Check((bool)Invoke("Scope","ANA - Chickamauga 1863 - Union",35,30)!,"Union scope");
Check((bool)Invoke("Scope","ANA - Chickamauga 1863 - Confederate",35,30)!,"Confederate scope");
Check(!(bool)Invoke("Scope","ANA - Vicksburg",35,30)!,"reject other campaign");
Console.WriteLine("SDK signatures, 1,015 terrain labels and elevations, 4 named bridge cells, terrain values, route widths, and scenario scope passed.");
