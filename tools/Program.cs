using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Collections;
using System.Linq;

string sdk=args[0], root=args[1];
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{var p=Path.Combine(sdk,n.Name+".dll");return File.Exists(p)?ctx.LoadFromAssemblyPath(p):null;};
var dll=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
var tables=dll.GetType("CSVTables",true);
string unitsText=File.ReadAllText(Path.Combine(root,"CSV","Units.csv"));
string countriesText=File.ReadAllText(Path.Combine(root,"CSV","Countries.csv"));
var flags=BindingFlags.Public|BindingFlags.Static|BindingFlags.NonPublic;
object[] classify={unitsText,null};
var kind=tables.GetMethod("DetectKind",flags).Invoke(null,classify);
if(kind.ToString()!="Units" || classify[1]!=null)throw new Exception("Units classification: "+kind+" "+classify[1]);
classify[0]=countriesText;
kind=tables.GetMethod("DetectKind",flags).Invoke(null,classify);
if(kind.ToString()!="Countries" || classify[1]!=null)throw new Exception("Countries classification: "+kind+" "+classify[1]);
var table=tables.GetField("Units",flags).GetValue(null);
object[] par={unitsText,"Units.csv",null};
var rows=((IEnumerable)table.GetType().GetMethod("Parse").Invoke(table,par)).Cast<object>().ToArray();
var errors=((IEnumerable)par[2]).Cast<object>().ToArray();
if(rows.Length!=111||errors.Length!=0)throw new Exception(rows.Length+" parsed, "+String.Join("; ",errors));
Console.WriteLine("PASS: official Hex of Steel SDK CSV parser identified both native tables and parsed all 111 unit rows without errors.");
var unitFactory=table.GetType().GetMethod("CreateItem");
foreach(var row in rows) {
 var native=unitFactory.Invoke(table,new[]{row});
 foreach(var (prop,folder) in new[]{("MovementSound","Movement"),("AttackSound","Attack")}) {
  var key=native.GetType().GetProperty(prop)?.GetValue(native) as string;
  if(string.IsNullOrWhiteSpace(key)||!File.Exists(Path.Combine(root,"Sounds",folder,key+".wav")))
   throw new Exception("Missing period sound binding: "+key+" ("+folder+")");
 }
}
Console.WriteLine("PASS: all 111 SDK unit definitions have both a period movement and attack clip.");

var tilePath=Path.Combine(root,"CSV","Tiles.csv");
if(File.Exists(tilePath)){
 var tileText=File.ReadAllText(tilePath);
 object[] test={tileText,null};
 var tileKind=tables.GetMethod("DetectKind",flags).Invoke(null,test);
 if(tileKind.ToString()!="Tiles"||test[1]!=null)throw new Exception("Terrain table not recognized");
 var tiles=tables.GetField("Tiles",flags).GetValue(null);
 object[] tp={tileText,"Tiles.csv",null};
 var tr=((IEnumerable)tiles.GetType().GetMethod("Parse").Invoke(tiles,tp)).Cast<object>().ToArray();
 if(tr.Length<=8||((IEnumerable)tp[2]).Cast<object>().Any())throw new Exception("Terrain parser rejected the new rows.");
 foreach(var row in tr){
  var tile=tiles.GetType().GetMethod("CreateItem").Invoke(tiles,new[]{row});
  string n=(string)tile.GetType().GetProperty("Name").GetValue(tile);
  if(!File.Exists(Path.Combine(root,"Graphics","Tiles","Summer",n+".png")))throw new Exception("Missing terrain art: "+n);
 }
 Console.WriteLine("PASS: official SDK parsed the summer terrain library and every directional road key has a matching PNG.");
}
if(args.Length>2) {
 var mod=Assembly.LoadFrom(args[2]);var guard=mod.GetType("TransportMod",true).GetMethod("RejectModernTransport");
 var u=dll.GetType("Unit",true);var country=u.GetProperty("Country");
 foreach(var key in new[]{"ANA Union","ANA Confederacy","USA","Great Britain"}) {
  // Bypass Unity initialization; this test only exercises the prefix's pure eligibility.
  var instance=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(u);country.SetValue(instance,key);
  object[] z={instance,true};var allow=(bool)guard.Invoke(null,z);
  var untouched=!key.StartsWith("ANA ");
  if(allow!=untouched||(bool)z[1]!=untouched)throw new Exception("Guard scoping: "+key);
 }
 Console.WriteLine("PASS: era-guard prefix denies both ANA factions and defers to the base game for unrelated factions. Runtime patch application not exercised.");
}

if(args.Length>3) {
 var mod=Assembly.LoadFrom(args[3]);var field=mod.GetType("FieldRulesMod",true);
 object Call(string name, params object[] p)=>field.GetMethod(name).Invoke(null,p);
 void Assert(bool condition,string why){if(!condition)throw new Exception(why);}
 Assert((bool)Call("InScope","ANA - Chickamauga 1863 - Union")&&!(bool)Call("InScope","Europe 1939"),"Scope");
 Assert((int)Call("ExertionPenalty",1,8)==0&&(int)Call("ExertionPenalty",3,8)>0&&(int)Call("ExertionPenalty",8,2)==1,"Exertion cap");
 Assert(!(bool)Call("SupplyAllowed",true,true,"Kelly Field",false)&&(bool)Call("SupplyAllowed",true,true,"Rossville road",false)&&
      !(bool)Call("SupplyAllowed",false,true,"Rossville road",false)&&(bool)Call("SupplyAllowed",true,true,"Kelly Field",true),"Supply eligibility");
 Assert((bool)Call("ArrivalGate",false,false,false,true,true),"Early arrival must defer to original engine");
 Assert(!(bool)Call("ArrivalGate",true,false,true,true,false),"Enemy control blocks arrivals");
 Assert(!(bool)Call("ArrivalGate",true,false,true,false,true),"Occupied entry delays arrivals");
 Assert(!(bool)Call("ArrivalGate",true,false,false,false,false),"Invalid entry coordinates never spawn");
 Assert((bool)Call("ArrivalGate",true,false,true,false,false),"Open entry resumes existing event");
 Assert((bool)Call("ArrivalGate",true,true,true,true,true),"Already processed event stays under stock handling");
 Assert((bool)Call("SupplyAllowed",true,true,"Mills Wagon Park",false),"Added wagon depots survive Field Rules");
 var events=dll.GetType("TurnManager",true).GetMethod("ProcessSingleEvent",new[]{dll.GetType("Event",true),dll.GetType("EventData",true)});
 Assert(events?.ReturnType==typeof(void),"Native engine arrival hook signature");
 Console.WriteLine("PASS: optional arrival gate refuses closed entries; an open entry uses the original saved one-shot event.");
 var ut=dll.GetType("Unit",true);var tt=dll.GetType("Tile",true);
 object Unit(string name, bool commander, int hp, string owner){
  var u=Activator.CreateInstance(ut);
  foreach(var (k,v) in new (string, object)[]{("Name",name),("Country","ANA Union"),("OwnerName",owner),("IsCommander",commander),("CurrHP",hp),("MaxHP",6),("Range",(byte)2)})ut.GetProperty(k).SetValue(u,v);
  return u;
 }
 object Tile(int x,int y){var t=Activator.CreateInstance(tt);tt.GetField("PosX").SetValue(t,(short)x);tt.GetField("PosY").SetValue(t,(short)y);return t;}
 var infantry=Unit("ANA Scribner Brigade [baird-1]",false,10,"Union");
 var assigned=Unit("ANA Absalom Baird [HQ baird]",true,6,"Union");
 var others=Unit("ANA Richard Johnson [HQ johnson]",true,6,"Union");
 var dead=Unit("ANA Absalom Baird [HQ baird]",true,0,"Union");
 var wrongOwner=Unit("ANA Absalom Baird [HQ baird]",true,6,"Other");
 var arrayType=typeof(Func<,>).MakeGenericType(ut,tt);
 Delegate At(object tile) {
  var p=System.Linq.Expressions.Expression.Parameter(ut);
  return System.Linq.Expressions.Expression.Lambda(arrayType,System.Linq.Expressions.Expression.Constant(tile,tt),p).Compile();
 }
 var gt=dll.GetType("GameData",true);var mt=dll.GetType("Map",true);
 var map=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(mt);
 var game=Activator.CreateInstance(gt);gt.GetField("map").SetValue(game,map);
 gt.GetField("_instance",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,game);
 var own=Tile(5,5);var near=Tile(6,5);var far=Tile(18,18);
 bool Command(object hq,object tile) {var list=Array.CreateInstance(ut,1);list.SetValue(hq,0);return (bool)Call("HasAssignedCommander",infantry,own,list,At(tile));}
 Assert(Command(assigned,near)&&!Command(assigned,far)&&!Command(dead,near)&&!Command(others,near)&&!Command(wrongOwner,near),"Branch-specific command");
 Console.WriteLine("PASS: scoped Field Rules assembly; assigned living nearby HQ only (SDK radius), bounded march exertion, and no new supply eligibility conferred by the depot rule.");
}

if(args.Length>4) {
 var deskAsm=Assembly.LoadFrom(args[4]);var desk=deskAsm.GetType("FieldDeskMod",true);
 object Call(string name,params object[] a)=>desk.GetMethod(name).Invoke(null,a);
 void Require(bool pass,string failure){if(!pass)throw new Exception(failure);}
 Require((bool)Call("InScope","ANA - Chickamauga 1863 - Confederate")&&(bool)Call("InScope","ANA - Chickamauga 1863 - Union")&&
    !(bool)Call("InScope","Europe 1939")&&!(bool)Call("InScope","ANA - Chickamauga 1863 - Other"),"Field Desk scope");
 foreach(var player in new[]{"Allies","Axis"})foreach(var held in new[]{"Allies","Axis"}){
   Require((string)Call("FieldResult",18,18,player,held)=="STOCK","Early deadline");
   Require((string)Call("FieldResult",19,18,player,held)==(player==held?"VICTORY":"DEFEAT"),"Incorrect deadline victor");
 }
 Require((string)Call("FieldResult",19,18,"Allies","Neutral")=="STOCK","Unknown faction should defer");
 Require((string)Call("BranchGlyph",true,false,false,false)=="staff"&&(string)Call("BranchGlyph",false,true,false,true)=="artillery"&&
         (string)Call("BranchGlyph",false,false,false,true)=="mounted"&&(string)Call("BranchGlyph",false,false,false,false)=="infantry","Branch icon priority");
 var glyphs=new[]{"strength","march","ammo","wagon","works","supply","scout","range","infantry","mounted","artillery","staff","return","orders","rank1","rank2","rank3","rank4","rank5"};
 Require(glyphs.All(n=>deskAsm.GetManifestResourceNames().Contains("FieldDesk."+n+".png")),"Missing icon resource");
 var uiFlags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 foreach(var (type,method,parameters) in new[]{("UIManager","Start",Type.EmptyTypes),("UIManager","Update",Type.EmptyTypes),
  ("SelectedUnitUI","RefreshInfos",Type.EmptyTypes),("HoverUnitUI","Show",new[]{dll.GetType("UnitGO",true)}),
  ("SelectedUnitExtraStatsUI","RefreshInfos",Type.EmptyTypes),("UnitGO","SetSprite",Type.EmptyTypes),("UnitStatsPanelUI","Open",new[]{dll.GetType("UnitGO",true)})})
    Require(dll.GetType(type,true).GetMethod(method,uiFlags,null,parameters,null)?.ReturnType==typeof(void),"Missing interface hook "+type+"."+method);
 Require(dll.GetType("MapGO",true).GetMethod("CheckEndOfScenarioHoldingVPs",flags)?.ReturnType==dll.GetType("GameStates",true),"Missing native deadline hook");
 Console.WriteLine("PASS: Field Desk scoped to two scenarios; 19 embedded art glyphs; seven SDK UI hooks and native deadline hook; correct winners regardless of active side.");
}
