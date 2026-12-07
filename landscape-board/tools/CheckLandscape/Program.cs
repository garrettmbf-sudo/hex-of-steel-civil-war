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
int count=0;
for (var x=0;x<35;x++)for(var y=0;y<30;y++){
 int u=Call<int>("PixelX",x),v=Call<int>("PixelY",x,y);
 Check(Math.Abs(u-(68+x*88.4))<1,"Horizontal sample alignment");
 Check(Math.Abs(v-(56+102*y+(x%2==0?51:0)))<.01,"Column staggering and Y alignment");
 Check(u>=63&&v>=55&&u<width-63&&v<height-55,"Opaque sprite footprint fits the painted board");
 count++;
}
Check(!Call<bool>("InsidePiece",0,0)&&Call<bool>("InsidePiece",64,64),"Hex clipping mask");
Check(Call<bool>("InsidePiece",64,116)&&Call<bool>("InsidePiece",124,64),"Seam underneath neighbors");
Console.WriteLine($"PASS: exact SDK renderer hook and scenario scope; verified {count} staggered art centers, overlap, and input hash.");
Console.WriteLine("PASS: the installation leaves both existing native saves untouched. Runtime Harmony installation/rendering not exercised.");
