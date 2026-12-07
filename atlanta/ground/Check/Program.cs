using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

var sdk=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(c,n)=>{
    var path=Path.Combine(sdk,n.Name+".dll");
    return File.Exists(path)?c.LoadFromAssemblyPath(path):null;
};
var stock=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
var unity=Assembly.LoadFrom(Path.Combine(sdk,"UnityEngine.CoreModule.dll"));
var mod=Assembly.LoadFrom(Path.GetFullPath(args[1]));
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
var tileGO=stock.GetType("TileGO",true);var tile=stock.GetType("Tile",true);
void Check(bool ok,string note){if(!ok)throw new Exception(note);}
Check(tileGO.GetMethod("SetSprite",flags,null,Type.EmptyTypes,null)?.ReturnType==typeof(void),"SetSprite signature");
Check(tileGO.GetField("_spriteRenderer",flags)?.FieldType.FullName=="UnityEngine.SpriteRenderer","renderer type");
Check(tile.GetProperty("Railroad",flags)?.PropertyType==typeof(bool),"rail visual fallback");
Check(tile.GetProperty("IsBridgeDestroyed",flags)?.PropertyType==typeof(bool),"bridge visual fallback");
Check(unity.GetType("UnityEngine.Texture2D").GetMethod("Compress",new[]{typeof(bool)})!=null,"compressed pages");
var m=mod.GetType("GatesGroundMod",true);
Check(m.BaseType.Name=="GameModification","HarmonyCore entry point");
Check(m.GetMethod("Repaint",flags)?.GetParameters()[0].ParameterType==tileGO,"postfix receiver");
var mask=(bool[])m.GetField("mask",flags).GetValue(null);
Check(mask.Length==112*112&&mask[56*112+56]&&!mask[0]&&mask[56*112+111],"native-shaped sprite");
Console.WriteLine("PASS: stock renderer, artwork fallback flags, compression API, HarmonyCore entrypoint and sprite mask match pinned SDK.");
