#nullable enable
using System.Reflection;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
var sdkPath=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(ctx,name)=>{
    var path=Path.Combine(sdkPath,name.Name+".dll");
    return File.Exists(path)?ctx.LoadFromAssemblyPath(path):null;
};
var sdk=Assembly.LoadFrom(Path.Combine(sdkPath,"Assembly-CSharp.dll"));
var rules=Assembly.LoadFrom(Path.GetFullPath(args[1])).GetType("FieldRulesMod",true)!;
const BindingFlags instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
var unit=sdk.GetType("Unit",true)!;
var tile=sdk.GetType("Tile",true)!;
var hover=sdk.GetType("HoverUnitUI",true)!;
int count=0;
void Check(bool yes,string label){if(!yes)throw new Exception(label);count++;}
object? Invoke(string name,params object[] args)=>rules.GetMethod(name)!.Invoke(null,args);
int Gain(int m,int hp,int max)=>(int)Invoke("RallyGain",m,hp,max)!;
bool Quiet(bool m,bool f,bool a,int o,int h,int s)=>(bool)Invoke("QuietTurn",m,f,a,o,h,s)!;
Check(unit.GetMethod("NextTurn",instance,null,Type.EmptyTypes,null)?.ReturnType==typeof(void),"turn hook");
Check(hover.GetMethod("Show",instance,null,new[]{sdk.GetType("UnitGO",true)!},null)?.ReturnType==typeof(void),"hover hook");
Check(hover.GetField("_unitName_text",instance)?.FieldType.FullName=="TMPro.TextMeshProUGUI","hover field");
Check((bool)Invoke("InScope","ANA - Chickamauga 1863 - Union")! && (bool)Invoke("InScope","ANA - Chickamauga 1863 - Confederate")!,"both sides");
Check(!(bool)Invoke("InScope","ANA - Vicksburg 1863")!,"other scenarios unaffected");
Check(!(bool)Invoke("LocalScenario",true,false,false)! && !(bool)Invoke("LocalScenario",false,true,false)!
   && !(bool)Invoke("LocalScenario",false,false,true)!,"local-only");
Check(Quiet(false,false,false,0,0,1),"quiet with carried supply");
Check(!Quiet(true,false,false,0,0,1),"moved flag");
Check(!Quiet(false,true,false,0,0,1),"fired flag");
Check(!Quiet(false,false,true,0,0,1),"enemy attack flag");
Check(!Quiet(false,false,false,1,0,1),"swap or move order");
Check(!Quiet(false,false,false,0,1,1),"hex movement");
Check(!Quiet(false,false,false,0,0,0),"no carried supply");
Check(Gain(40,8,10)==8,"full rally after stock morale");
Check(Gain(61,8,10)==4,"stop at 65");
Check(Gain(50,5,10)==0 && Gain(47,5,10)==3,"respect current strength");
Check(Gain(72,10,10)==0,"never reduce already-high morale");
Check(Gain(0,0,10)==0 && Gain(0,1,0)==0,"invalid health");
Check(Gain(0,int.MaxValue,int.MaxValue)==8,"overflow safe");
Check((int)Invoke("CoordinationPip",2,5,10,true)! == 1,"existing HQ coordination");
Check(!(bool)Invoke("ArrivalGate",true,false,true,false,true)!,"existing arrival remains blocked if occupied");
object New(Type type)=>RuntimeHelpers.GetUninitializedObject(type);
void Set(object o,string property,object value) {
    var info=o.GetType().GetProperty(property,instance);
    if(info==null){var field=o.GetType().GetField(property,instance)!;field.SetValue(o,Convert.ChangeType(value,field.FieldType));return;}
    info.SetValue(o,Convert.ChangeType(value,info.PropertyType));
}
var gs=sdk.GetType("GameData",true)!;var game=New(gs);
gs.GetField("map",instance)!.SetValue(game,New(sdk.GetType("Map",true)!));
gs.GetField("_instance",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)!.SetValue(null,game);
var formation=New(unit); Set(formation,"Name","ANA Wood Brigade [cleburne-1]");
Set(formation,"Country","ANA Confederacy");Set(formation,"OwnerName","Confederate player");
var hq=New(unit); Set(hq,"Name","ANA Cleburne [HQ cleburne]");
Set(hq,"Country","ANA Confederacy");Set(hq,"OwnerName","Confederate player");
Set(hq,"CurrHP",6);Set(hq,"MaxHP",10);Set(hq,"IsCommander",true);Set(hq,"Range",2);
var start=New(tile); var staff=New(tile);
Set(start,"PosX",8);Set(start,"PosY",9);
Set(staff,"PosX",8);Set(staff,"PosY",11);
var corps=Array.CreateInstance(unit,1);corps.SetValue(hq,0);
var arg=Expression.Parameter(unit);
var locate=Expression.Lambda(typeof(Func<,>).MakeGenericType(unit,tile),Expression.Constant(staff,tile),arg).Compile();
bool Assigned()=>(bool)Invoke("HasAssignedCommander",formation,start,corps,locate)!;
Check(Assigned(),"assigned command radius includes boundary");
Set(staff,"PosY",12);Check(!Assigned(),"one hex beyond native radius");
Set(staff,"PosY",11);Set(hq,"Name","ANA Cheatham [HQ cheatham]");Check(!Assigned(),"different division does not substitute");
Set(hq,"Name","ANA Cleburne [HQ cleburne]");Set(hq,"CurrHP",4);Check(!Assigned(),"depleted HQ cannot rally");
Set(hq,"CurrHP",6);Set(hq,"OwnerName","Another player");Check(!Assigned(),"different owner cannot rally");
Console.WriteLine($"{count} offline checks passed: native hooks, exact command radius and HQ eligibility, quiet-turn conditions, morale caps, existing field rules.");
