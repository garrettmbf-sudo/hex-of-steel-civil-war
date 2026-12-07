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
var mod=Assembly.LoadFrom(Path.GetFullPath(args[1]));
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
var unit=stock.GetType("UnitGO",true);
var hook=unit.GetMethod("SetUnitRotation",flags,null,Type.EmptyTypes,null);
void Check(bool ok,string note){if(!ok)throw new Exception(note);}
Check(hook?.ReturnType==typeof(void),"stock rotation hook changed");
Check(unit.GetField("unitSprite",flags)?.FieldType.FullName=="UnityEngine.SpriteRenderer","sprite-only hook");
var m=mod.GetType("GatesCounters",true);
Check(m.GetMethod("AfterRotation",flags)?.GetParameters()[0].ParameterType==unit,"postfix receiver");
var scope=m.GetMethod("LocalMatch");
bool Active(string s,int w=120,int h=67,bool pbem=false,bool rt=false,bool editor=false,bool nato=false)=>
  (bool)scope.Invoke(null,new object[]{s,w,h,pbem,rt,editor,nato});
const string title="GOG - Atlanta 1864 - Campaign Return Preview - ";
Check(Active(title+"Union")&&Active(title+"Confederate"),"both exact native scenarios");
Check(!Active(title+"Union",119)&&!Active(title+"Union",h:66),"wrong dimensions");
Check(!Active(title+"Union",pbem:true)&&!Active(title+"Union",rt:true)&&!Active(title+"Union",editor:true)&&
      !Active(title+"Union",nato:true),"PBEM, multiplayer, editor, NATO fallback");
Check(!Active(title+"Union copy")&&!Active("ANA Vicksburg"),"other maps ignored");
Console.WriteLine("PASS: official SDK rotation and SpriteRenderer checks; exact local title scope, no NATO/PBEM/editor/multiplayer replacement.");
