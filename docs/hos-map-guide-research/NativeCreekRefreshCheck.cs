// Inert Tile instances only. No Unity/game launch and no save writes.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
class NativeCreekRefreshCheck {
 static int Main(string[] args) {
  string dir=args[0];
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var p=Path.Combine(dir,new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
  var game=Assembly.LoadFrom(Path.Combine(dir,"Assembly-CSharp.dll"));
  var type=game.GetType("Tile"); var mp=type.GetProperty("MPCost");
  var refresh=game.GetType("Utils").GetMethod("UpdateTileProperties",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
  int failures=0,checks=0;
  foreach(bool nonDestructive in new[]{true,false}) foreach(byte templateCost in new byte[]{2,3}) {
   var target=FormatterServices.GetUninitializedObject(type);var template=FormatterServices.GetUninitializedObject(type);
   mp.SetValue(target,(byte)3,null);mp.SetValue(template,templateCost,null);
   refresh.Invoke(null,new[]{target,template,(object)nonDestructive});
   byte actual=(byte)mp.GetValue(target,null);checks++;
   if(actual!=templateCost)failures++;
   Console.WriteLine("nonDestructive="+nonDestructive+" targetBefore=3 template="+templateCost+" targetAfter="+actual);
  }
  Console.WriteLine("Native MP refresh checks: "+(checks-failures)+"/"+checks+" passed. Tests property-copy method only; not full load/reload.");
  return failures==0?0:1;
 }
}
