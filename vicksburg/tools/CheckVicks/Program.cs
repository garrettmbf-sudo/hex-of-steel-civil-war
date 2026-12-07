using System.Reflection;
using System.Runtime.Loader;
var sdk=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{var p=Path.Combine(sdk,n.Name+".dll");return File.Exists(p)?ctx.LoadFromAssemblyPath(p):null;};
var sdkAssm=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
Type TypeOf(string file,string t)=>Assembly.LoadFrom(Path.GetFullPath(file)).GetType(t,true)!;
var desk=TypeOf(args[1],"FieldDeskMod");var rules=TypeOf(args[2],"FieldRulesMod");var fire=TypeOf(args[3],"FieldFireMod");
object Call(Type t,string f,params object[] a)=>t.GetMethod(f)!.Invoke(null,a)!;
void Test(bool pass,string what){if(!pass)throw new Exception(what);}
const string pfx="ANA - Vicksburg 1863 - ";
foreach(var scenario in new[]{"Campaign","Assaults"})foreach(var side in new[]{"Union","Confederate"}){
  bool small=scenario=="Assaults";string title=pfx+scenario+" - "+side;
  Test((bool)Call(fire,"ScenarioAllowed",title,small?60:63,small?48:73),"Fire scope");
  Test((string)Call(desk,"Objective",title,small?60:63,small?48:73)==(small?"Vicksburg Courthouse":"Vicksburg"),"Desk scope");
  Test((bool)Call(rules,"InScope",title),"Rules scope");
}
Test(!(bool)Call(fire,"ScenarioAllowed",pfx+"Campaign - Union",60,48),"Incorrect board is not patched");
Test(!(bool)Call(rules,"InScope","ANA - Chickamauga 1863 - Union"),"Chickamauga left alone");
foreach(var holder in new[]{"Allies","Axis"})foreach(var player in new[]{"Allies","Axis"}){
 Test((string)Call(desk,"FieldResult",70,70,player,holder)=="STOCK","ends early");
 Test((string)Call(desk,"FieldResult",71,70,player,holder)==(holder==player?"VICTORY":"DEFEAT"),"wrong holder");
}
Test(!(bool)Call(rules,"ArrivalGate",true,false,true,true,false),"enemy reserve entry");
Test(!(bool)Call(rules,"ArrivalGate",true,false,true,false,true),"occupied reserve entry");
Test((bool)Call(rules,"ArrivalGate",true,false,true,false,false),"eligible reserve entry");
Test((string)Call(fire,"BatteryOrder",2,1,true,0,0,false,5)=="target is outside battery range","operational range");
Test((string)Call(fire,"BatteryOrder",1,2,true,1,0,false,5)=="guns are not deployed after moving","battery repositioning");
foreach(var (isTactical,count) in new[]{(false,4599),(true,2850)}){
 var b=Call(fire,"LoadSurvey",isTactical);var t=b.GetType();
 Test((int)t.GetProperty("Count")!.GetValue(b)! == count,"embedded registered survey count");
 if(!isTactical)continue;
 var points=File.ReadLines(args[4]).Select(q=>q.Split(',').Select(int.Parse).ToArray()).ToDictionary(x=>(x[2],x[3]));
 var dist=new[]{(2,0),(2,-1),(2,-2),(1,-2),(0,-2),(-1,-1),(-2,0),(-2,1),(-2,2),(-1,2),(0,2),(1,1)};
 var f=t.GetMethod("FireScreen");
 var counts=new Dictionary<string,int>();
 foreach(var a in points.Values)foreach(var (q,r) in dist){
  if(!points.TryGetValue((a[2]+q,a[3]+r),out var n))continue;
  var s=(string)f!.Invoke(b,new object[]{a[0],a[1],n[0],n[1]})!;
  Test(s==(string)f!.Invoke(b,new object[]{n[0],n[1],a[0],a[1]})!,"sight not reciprocal");
  counts[s]=counts.GetValueOrDefault(s)+1;
 }
 Test(counts.TryGetValue("clear",out var clear)&&clear>0&&counts.ContainsKey("ridge")&&counts.ContainsKey("woods"),"board lacks covered cases");
 Console.WriteLine($"Tactical sight {counts.Values.Sum()} directed pairs: "+string.Join(", ",counts.Select(x=>$"{x.Key} {x.Value}")));
}
Console.WriteLine("PASS: four scoped scenario titles, both deadline outcomes, occupied/hostile arrival, battery range and deployment. Managed checks; Steam not run.");
