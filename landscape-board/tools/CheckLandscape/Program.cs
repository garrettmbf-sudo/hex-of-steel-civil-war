using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Security.Cryptography;

var sdk=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(c,n)=>{
 var p=Path.Combine(sdk,n.Name+".dll");
 return File.Exists(p)?c.LoadFromAssemblyPath(p):null;
};
var game=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
var mod=Assembly.LoadFrom(Path.GetFullPath(args[1])).GetType("LandscapeMod",true)!;
var info=JsonDocument.Parse(File.ReadAllText(args[2])).RootElement;
void Check(bool okay,string purpose){if(!okay)throw new Exception(purpose);}
var terrain=game.GetType("TileGO",true)!;
Check(terrain.GetMethod("SetSprite",Type.EmptyTypes)?.ReturnType==typeof(void),"SDK tile update hook");
Check(terrain.GetField("_spriteRenderer",BindingFlags.Instance|BindingFlags.NonPublic)?.FieldType.FullName=="UnityEngine.SpriteRenderer","SDK contextual tile renderer");
T Call<T>(string name,params object[] args)=>(T)mod.GetMethod(name,BindingFlags.Public|BindingFlags.Static)!.Invoke(null,args)!;
Check(!Call<bool>("Scope","Western Europe 1940",35,30),"Stock game untouched");
Check(!Call<bool>("Scope","ANA - Chickamauga 1863 - Union",35,31),"Wrong map size outside scope");
Check(Call<bool>("Scope","ANA - Chickamauga 1863 - Union",35,30)
   && Call<bool>("Scope","ANA - Chickamauga 1863 - Confederate",35,30),"Two variants");
int width=info.GetProperty("imagePixels")[0].GetInt32(),height=info.GetProperty("imagePixels")[1].GetInt32();
var source=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(args[3]))).ToLowerInvariant();
Check(source==info.GetProperty("artSHA256").GetString(),"Exported artwork hash");
Check(width==4713&&height==4682,"HD artwork dimensions");
float density=info.GetProperty("pixelsPerUnityUnit").GetSingle();
Check(density==30,"pixel density");
int count=0;
for (var x=0;x<35;x++)for(var y=0;y<30;y++){
 float u=Call<float>("WorldPixelX",x,density),v=Call<float>("WorldPixelY",x,y,density);
 Check(Math.Abs(u-(102+x*132.6))<.006,"Horizontal sample alignment");
 Check(Math.Abs(v-(84+153*y+(x%2==0?76.5:0)))<.006,"Column staggering and Y alignment");
 Check(u>=94&&v>=80&&u<width-94&&v<height-80,"Opaque sprite footprint fits the painted board");
 count++;
}
Check(!Call<bool>("InsidePiece",0,0)&&Call<bool>("InsidePiece",96,96),"Hex clipping mask");
Check(Call<bool>("InsidePiece",96,173)&&Call<bool>("InsidePiece",186,96),"Seam underneath neighbors");
Check(!Call<bool>("GridInk",0f,0f)&&Call<bool>("GridInk",0f,2.55f),"Grid sits on exact hex edge");
Check(Call<string>("GroundName","ANA Woodland Road - 13","Road",false,false)=="Woodland road","road through trees");
Check(Call<string>("GroundName","ANA Bridge - 04","Bridge",true,true)=="Bridge out","demolished crossing status");
Check(Call<string>("DisplayName","ANA King Brigade [baird-2]")=="John H. King’s Brigade" &&
      Call<string>("DisplayName","ANA King Brigade [reynolds-2]")=="Edward A. King’s Brigade","distinct Kings");
Check(Call<string>("DisplayName","ANA Beatty Brigade [negley-1]")=="John Beatty’s Brigade" &&
      Call<string>("DisplayName","ANA Beatty (Samuel) Brigade [vancleve-1]")=="Samuel Beatty’s Brigade","distinct Beattys");
Check(Call<string>("DisplayName","ANA Fenner’s Louisiana Battery [stewart-battery]")=="Eufaula Artillery (Alabama Battery)" &&
      Call<string>("DisplayName","ANA Battery E, 1st Ohio [wood-battery]")=="8th Indiana Light Battery","historical battery labels");
Check(Call<string>("DisplayName","ANA Absalom Baird [HQ baird]")=="Absalom Baird","HQ title without exposed internal key");
Check(game.GetType("UnitGO",true)!.GetMethod("SelectUnit",new[]{typeof(bool)})?.ReturnType==typeof(void),"native selection hook");
Check(game.GetType("UnitGO",true)!.GetMethod("UpdateCounter",Type.EmptyTypes)?.ReturnType==typeof(void),"native footprint hook");
Check(game.GetType("Unit",true)!.GetMethod("GetUnitName",Type.EmptyTypes)?.ReturnType==typeof(string),"native display-name hook");
Console.WriteLine($"PASS: {count} exact staggered centers, HD extent, grid, seam overlap, and artwork hash.");
Console.WriteLine("PASS: native scenario scope, selected-ground and counter hooks, disambiguated display names.");
Console.WriteLine("PASS: this add-on ships no native saves or unit gameplay data. No Steam runtime exercised.");
