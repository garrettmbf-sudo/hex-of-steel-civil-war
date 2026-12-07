using System.Collections;
using System.Reflection;
using System.Runtime.Loader;

var sdk = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (ctx,name) => {
    var p=Path.Combine(sdk,name.Name+".dll");
    return File.Exists(p) ? ctx.LoadFromAssemblyPath(p):null;
};
var engine=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
var patch=Assembly.LoadFrom(Path.GetFullPath(args[1])).GetType("FieldRulesMod",true)!;
Type Native(string name)=>engine.GetType(name,true)!;
object Call(string name,params object[] a)=>patch.GetMethod(name)!.Invoke(null,a)!;
int tests=0;
void Check(bool okay,string test){ if(!okay) throw new Exception(test); tests++; }
int Pip(int dmg,int hp,int max,bool command)=>(int)Call("CoordinationPip",dmg,hp,max,command);
Check(Pip(3,6,10,true)==1,"supported brigade");
Check(Pip(3,5,10,true)==1&&Pip(3,4,10,true)==0,"half strength boundary");
Check(Pip(3,4,9,true)==0&&Pip(3,5,9,true)==1,"odd HP boundary");
Check(Pip(3,6,10,false)==0,"isolated brigade");
Check(Pip(0,6,10,true)==0&&Pip(-2,6,10,true)==0,"does not create damage");
Check(Pip(3,0,10,true)==0&&Pip(3,1,0,true)==0&&Pip(int.MaxValue,6,10,true)==0,"dead, invalid, overflow");
Check((bool)Call("LocalScenario",false,false,false),"local single player");
Check(!(bool)Call("LocalScenario",true,false,false)&&!(bool)Call("LocalScenario",false,true,false)&&!(bool)Call("LocalScenario",false,false,true),"not PBEM, editor or network");
var ut=Native("Unit");var tt=Native("Tile");var gt=Native("GameData");var mt=Native("Map");
var method=ut.GetMethod("ApplyCommanderDamageModifier",
    BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{Native("BattleContext")},null);
Check(method?.ReturnType==typeof(void),"native damage hook");
var game=Activator.CreateInstance(gt);
gt.GetField("map")!.SetValue(game,System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(mt));
gt.GetField("_instance",BindingFlags.NonPublic|BindingFlags.Static)!.SetValue(null,game);
object U(string name,bool hq,int hp,string side,string owner="Player",bool train=false,bool boat=false) {
  var u=Activator.CreateInstance(ut)!;
  foreach(var (k,v) in new (string,object)[]{("Name",name),("IsCommander",hq),("MaxHP",6),("CurrHP",hp),
    ("Country",side),("OwnerName",owner),("Range",(byte)2),("IsTrain",train),("IsOnBoat",boat)})
    ut.GetProperty(k)!.SetValue(u,v);
  return u;
}
object T(int x,int y) {
    var t=Activator.CreateInstance(tt)!;
    tt.GetField("PosX")!.SetValue(t,(short)x);
    tt.GetField("PosY")!.SetValue(t,(short)y);
    return t;
}
var origin=T(5,5);var near=T(6,5);var boundary=T(5,7);var outOfRange=T(5,8);
var locType=typeof(Func<,>).MakeGenericType(ut,tt);
bool Command(object brigade,params (object hq,object? tile)[] candidates) {
    var list=Array.CreateInstance(ut,candidates.Length);
    object? Locate(object hq)=>candidates.Single(x=>ReferenceEquals(x.hq,hq)).tile;
    var param=System.Linq.Expressions.Expression.Parameter(ut);
    var adapter=System.Linq.Expressions.Expression.Lambda(locType,
      System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Invoke(
       System.Linq.Expressions.Expression.Constant((Func<object,object?>)Locate),param),tt),param).Compile();
    for(int i=0;i<candidates.Length;i++)list.SetValue(candidates[i].hq,i);
    return (bool)Call("HasAssignedCommander",brigade,origin,list,adapter);
}
foreach(var (side,key,id) in new[]{("ANA Union","baird","ANA Scribner Brigade"),("ANA Confederacy","cleburne","ANA Wood Brigade")}) {
    var line=U(id+$" [{key}-1]",false,6,side);
    var hq=U($"ANA Officer [HQ {key}]",true,6,side);
    var wounded=U($"ANA Officer [HQ {key}]",true,2,side);
    var half=U($"ANA Officer [HQ {key}]",true,3,side);
    var dead=U($"ANA Officer [HQ {key}]",true,0,side);
    var other=U("ANA Other Officer [HQ other]",true,6,side);
    var wrongSide=U($"ANA Officer [HQ {key}]",true,6,side=="ANA Union"?"ANA Confederacy":"ANA Union");
    var wrongOwner=U($"ANA Officer [HQ {key}]",true,6,side,"Another");
    var aboard=U($"ANA Officer [HQ {key}]",true,6,side,boat:true);
    var train=U($"ANA Officer [HQ {key}]",true,6,side,train:true);
    Check(Command(line,(hq,near))&&Command(line,(hq,boundary))&&!Command(line,(hq,outOfRange)),$"{side}: native two-hex radius");
    Check(Command(line,(other,near),(hq,boundary))&&!Command(line,(other,near),(hq,outOfRange)),$"{side}: overlapping headquarters");
    Check(Command(line,(half,near))&&!Command(line,(wounded,near))&&!Command(line,(dead,near)),$"{side}: wounded and dead headquarters");
    Check(!Command(line,(wrongOwner,near),(wrongSide,near)),$"{side}: parent owner and faction");
    Check(!Command(line,(aboard,near),(train,near),(hq,null)),$"{side}: transport and undeployed headquarters");
}
Console.WriteLine($"PASS: {tests} SDK and coordination checks for both ANA armies. Live Harmony/Steam not exercised.");
