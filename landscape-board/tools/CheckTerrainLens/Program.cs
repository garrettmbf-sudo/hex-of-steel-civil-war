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
foreach(var f in new[]{"tileMPCost_Text","tileType_Text","tileCoordinates_Text"})
    Check(Native("UIManager").GetField(f,flags)?.FieldType.FullName=="TMPro.TextMeshProUGUI",f);
using var map=JsonDocument.Parse(File.ReadAllText(args[2]));
var tiles=File.ReadLines(args[3]).Skip(1).Select(line=>line.Split(','))
    .Where(c=>c.Length==9).ToDictionary(c=>c[1],c=>c);
var expected=new Dictionary<string,(int mp,int cover)> {
    ["Plain"]=(2,0),["Forest"]=(3,20),["Hill"]=(3,12),
    ["Road"]=(1,0),["Woodland"]=(1,12),["Bridge"]=(2,0),["River"]=(4,0)
};
var byId=map.RootElement.GetProperty("Cells").EnumerateArray()
    .ToDictionary(c=>c.GetProperty("id").GetString()!);
Dictionary<string,List<string>> registered=new();
int edges=0;
foreach(var road in map.RootElement.GetProperty("RoadChains").EnumerateObject()) {
    JsonElement? prev=null;
    foreach(var node in road.Value.EnumerateArray()) {
        var id=node.GetString()!;
        var cell=byId[id];
        if(!registered.TryGetValue(id,out var roads)) registered[id]=roads=new();
        roads.Add(road.Name);
        if(prev.HasValue) {
            int dx=Math.Abs(cell.GetProperty("q").GetInt32()-prev.Value.GetProperty("q").GetInt32());
            int dy=Math.Abs(cell.GetProperty("r").GetInt32()-prev.Value.GetProperty("r").GetInt32());
            int ds=Math.Abs(cell.GetProperty("q").GetInt32()+cell.GetProperty("r").GetInt32()
                -prev.Value.GetProperty("q").GetInt32()-prev.Value.GetProperty("r").GetInt32());
            Check(Math.Max(dx,Math.Max(dy,ds))==1,$"broken road edge: {road.Name} {id}");
            edges++;
        }
        prev=cell;
    }
}
int cells=0, crossings=0, landmarks=0;
foreach(var c in map.RootElement.GetProperty("Cells").EnumerateArray()) {
    int x=c.GetProperty("X").GetInt32(),y=c.GetProperty("Y").GetInt32();
    int z=c.GetProperty("z").GetInt32();
    var id=c.GetProperty("id").GetString()!;
    string? roadsLabel=registered.TryGetValue(id,out var roads)?string.Join(" / ",roads):null;
    Check(Equals(Invoke("RoadAt",x,y),roadsLabel),$"road at {id}");
    string? place=c.TryGetProperty("Label",out var labelData)?labelData.GetString():null;
    Check(Equals(Invoke("LandmarkAt",x,y),place),$"landmark at {id}");
    if(place!=null) landmarks++;
    if(roads?.Count>1 && place==null && !c.GetProperty("Bridge").GetBoolean())
        Check(Equals(Invoke("HoverCaption","Road",x,y,false,false),"Road junction"),$"junction at {id}");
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
Check(registered.Count==151 && edges==158 && landmarks==11,"roads and landmarks");
Check(cells==1015 && crossings==4,"playable coordinates and bridges");
Check((float)Invoke("MarchWidth",1f,false)! < (float)Invoke("MarchWidth",1f,true)!,"small destination marker");
Check((float)Invoke("MarchWidth",.1f,false)! == .1f,"existing thin line is not widened");
Check((bool)Invoke("Scope","ANA - Chickamauga 1863 - Union",35,30)!,"Union scope");
Check((bool)Invoke("Scope","ANA - Chickamauga 1863 - Confederate",35,30)!,"Confederate scope");
Check(!(bool)Invoke("Scope","ANA - Vicksburg",35,30)!,"reject other campaign");
Check(Invoke("RoadAt",-1,0)==null && Invoke("LandmarkAt",1,30)==null,"off-board captions");
Check(Equals(Invoke("ProjectedMarch",3,5,6),"3 hex · 5 base MP / 6 available"),"base vs allowance");
Check(Invoke("ProjectedMarch",0,1,4)==null,"no march without movement");
Check(Invoke("ProjectedMarch",1,0,4)==null,"unknown cost not advertised");
Console.WriteLine("Roadbook: 9 roads, 158 links, 151 road cells and 11 landmarks match the registered board.");
Console.WriteLine("SDK signatures, 1,015 terrain labels and elevations, 4 named bridge cells, terrain values, route widths, and scenario scope passed.");
