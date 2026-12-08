using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

var libraries=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(ctx,name)=>{
    string file=Path.Combine(libraries,name.Name+".dll");
    return File.Exists(file)?ctx.LoadFromAssemblyPath(file):null;
};
var sdk=Assembly.LoadFrom(Path.Combine(libraries,"Assembly-CSharp.dll"));
const BindingFlags members=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
var hooks=new (string type,string[] methods)[]{
    ("CameraGO",new[]{"Start","Update","CheckKeyboardInput","MoveCameraWithEdge","JumpUpSideMap","JumpDownSideMap","JumpLeftSideMap","JumpRightSideMap"}),
    ("NewMinimap",new[]{"Awake","Update"}),
    ("TileGO",new[]{"SetVPFlag","SetCityName"}),
    ("MapGO",new[]{"DrawBordersOnMap"})
};
foreach(var row in hooks){
    var ty=sdk.GetType(row.type,true);
    foreach(string name in row.methods)
        if(ty.GetMethod(name,members,null,Type.EmptyTypes,null)?.ReturnType!=typeof(void))
            throw new MissingMethodException(row.type,name);
}
Console.WriteLine($"PASS: all {hooks.Sum(x=>x.methods.Length)} north-up Harmony hook signatures resolve on the pinned game SDK.");
