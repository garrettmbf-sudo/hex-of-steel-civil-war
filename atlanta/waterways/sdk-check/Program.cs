using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

var lib=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(c,n)=>{
    var f=Path.Combine(lib,n.Name+".dll");return File.Exists(f)?c.LoadFromAssemblyPath(f):null;
};
var game=Assembly.LoadFrom(Path.Combine(lib,"Assembly-CSharp.dll"));
const BindingFlags all=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
Type T(string s)=>game.GetType(s,true);
var ty=T("Unit");
int tests=0;
void Check(bool b,string why){tests++;if(!b)throw new InvalidDataException(why);}
object V(object u,string n)=>ty.GetProperty(n).GetValue(u);
bool B(object u,string n)=>(bool)V(u,n);
var table=T("CSVTables").GetField("Units").GetValue(null);
object[] input={File.ReadAllText(args[1]),Path.GetFullPath(args[1]),null};
var parsed=(IEnumerable)table.GetType().GetMethod("Parse").Invoke(table,input);
Check(!((IEnumerable<string>)input[2]).Any(),"CSV warnings");
var units=parsed.Cast<object>().Select(row=>table.GetType().GetMethod("CreateItem").Invoke(table,new[]{row})).ToList();
Check(units.Count==47,"47 actual native unit definitions");
var engines=units.Where(u=>B(u,"IsEngineers")).ToList();
Check(engines.Count==2,"each side has an engineer");
foreach(var u in engines){
    Check(B(u,"IsAmphibious")&&B(u,"IsPontoonBridge"),"native engineer attributes");
    Check((bool)ty.GetMethod("CanMoveOnRivers").Invoke(u,null),"engineer can enter river");
}
foreach(var pair in new[]{("GOG Union",8,100),("GOG Confederacy",2,150)}){
    var u=units.Single(x=>V(x,"Country").Equals(pair.Item1)&&B(x,"BuiltByEngineers")&&B(x,"IsPontoonBridge"));
    Check(!B(u,"TileBuilding")&&!B(u,"IsEngineers")&&B(u,"NoCapture"),"native reserve build type");
    Check(Convert.ToInt32(V(u,"MaxMP"))==0,"pontoon cannot march");
    Check(V(u,"FilterType").Equals("FilterBuilding"),"pontoon appears in Building shop category");
    Check(Convert.ToInt32(V(u,"MaxPurchaseTime"))==pair.Item2,"purchase limit "+pair.Item1);
    Check(Convert.ToInt32(V(u,"CustomCost"))==pair.Item3,"price "+pair.Item1);
}
var inf=units.First(u=>!B(u,"IsEngineers")&&!B(u,"BuiltByEngineers")&&V(u,"Type").Equals("Infantry"));
Check(!(bool)ty.GetMethod("CanMoveOnRivers").Invoke(inf,null),"ordinary infantry can't cross without a bridge");
foreach(var entry in new[]{("Map","get_DisablePurchases",Type.EmptyTypes,typeof(bool)),
    ("StoreGO","PopulateAllUnitSlots",Type.EmptyTypes,typeof(void)),
    ("StoreGO","OpenPanelInPurchaseMode",Type.EmptyTypes,typeof(void)),
    ("Unit","IsAvailable",new[]{T("Player")},typeof(bool)),
    ("Player","PurchaseUnit",new[]{ty,typeof(bool)},typeof(void))})
    Check(T(entry.Item1).GetMethod(entry.Item2,all,null,entry.Item3,null)?.ReturnType==entry.Item4,"SDK hook "+entry.Item2);
Console.WriteLine($"PASS: {tests} native SDK assertions; CSV, engineers, pontoon type, prices, limits, and scoped procurement hook signatures.");
