using System;
using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization.Formatters.Binary;
using System.Security.Cryptography;
using GatesOfGeorgia;

int n=0;
string us=DepotBook.Union, cs=DepotBook.Confederate;
void Check(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);n++;}
Check(ReplacementRules.Week(1)==0&&ReplacementRules.Week(7)==0&&ReplacementRules.Week(8)==1,"opening stock not granted twice");
Check(ReplacementRules.Week(134)==19&&ReplacementRules.Week(135)==19,"last receipt slot");
Check(!ReplacementRules.Decode("-1",out _)&&!ReplacementRules.Decode("XX",out _)&&!ReplacementRules.Decode("20",out _),"bad saved ledger not accepted");
Check(ReplacementRules.Grant(136,18,us,true)==0,"no receipt beyond the campaign");
Check(ReplacementRules.Grant(15,0,us,true)==250,"skipped weeks not backfilled");
Check(ReplacementRules.Grant(8,0,cs,false)==0&&ReplacementRules.Grant(8,1,cs,true)==0,"lost entry costs the slot");
Check(ReplacementRules.Grant(15,1,cs,true)==125,"held entry resumes next slot");
foreach(var country in new[]{us,cs}){
 int pool=ReplacementRules.Opening(country),mark=0,total=pool;
 for(int day=1;day<=135;day++){
    int grant=ReplacementRules.Grant(day,mark,country,true);
    int again=ReplacementRules.Week(day);
    if(again>mark)mark=again;
    pool+=grant;total+=grant;
    Check(ReplacementRules.Decode(mark.ToString(),out int loaded)&&ReplacementRules.Grant(day,loaded,country,true)==0,
          "no duplicate receipt after reloading day "+day);
    int heal=ReplacementRules.Affordable(4,pool,x=>x*100);
    pool-=heal*100;
    Check(pool>=0,"native paid healing never overspends the bank");
 }
 Check(total==(country==us?9550:4975),"strict campaign maximum with all weekly slots received");
}
Check(ReplacementRules.Affordable(4,250,x=>100*x)==2,"partial replacement with remainder");
Check(ReplacementRules.Affordable(4,99,x=>100*x)==0,"no replacement below a unit point");
Check(ReplacementRules.Affordable(4,0,x=>100*x)==0,"empty reserve cannot heal");
Check(ReplacementRules.Affordable(4,10000,_=>0)==0,"malformed cost cannot give free healing");
Check(ReplacementTriage.Critical(true,6,12)&&!ReplacementTriage.Critical(true,7,12),"urgent threshold matches policy");
Check(!ReplacementTriage.Critical(false,1,7)&&!ReplacementTriage.Critical(true,0,12),"not a field claim or no survivors");
var routine=new ReplacementTriage.Claim(false,100,1);
var urgent=new ReplacementTriage.Claim(true,200,2);
Check(ReplacementTriage.Defer(routine,250,4,new[]{urgent}),"save manpower for ready critical refit");
Check(ReplacementTriage.Defer(routine,400,2,new[]{urgent}),"save the credits a critical refit also needs");
Check(!ReplacementTriage.Defer(routine,300,3,new[]{urgent}),"pay both when the budget permits");
Check(!ReplacementTriage.Defer(routine,199,4,new[]{urgent}),"unaffordable claim cannot block relief");
Check(!ReplacementTriage.Defer(routine,250,1,new[]{urgent}),"candidate that lacks cash cannot take priority");
Check(!ReplacementTriage.Defer(routine,250,4,Array.Empty<ReplacementTriage.Claim>()),"isolated or played unit not an eligible candidate");
Check(!ReplacementTriage.Defer(routine,250,4,new[]{routine}),"routine refits do not stall each other");
Check(!ReplacementTriage.Defer(urgent,250,4,new[]{urgent}),"two critical units still make a stock decision");
Check(!ReplacementTriage.Defer(routine,250,4,new[]{new ReplacementTriage.Claim(true,0,0)}),"invalid zero claim does not reserve funds");
int SimulatedRefits(params ReplacementTriage.Claim[] order){
    int bank=250,cash=4,spentOnCritical=0;
    for(int i=0;i<order.Length;i++){
        var claim=order[i];
        if(!claim.Fits(bank,cash)||ReplacementTriage.Defer(claim,bank,cash,order.Skip(i+1)))continue;
        bank-=claim.Manpower;cash-=claim.Credits;
        if(claim.Critical)spentOnCritical+=claim.Manpower;
    }
    return spentOnCritical;
}
Check(SimulatedRefits(routine,urgent)==200&&SimulatedRefits(urgent,routine)==200,
    "low-bank critical refit succeeds in either stock traversal order");
Console.WriteLine("PASS: AI reserves preserve a payable critical refit without giving the AI extra manpower.");
Console.WriteLine($"PASS: {n} schedule, save-marker and native-price affordability checks.");
if(args.Length==0)return;

// Only the project-authored, hash-pinned 0.6.4 release may reach the
// native save reader. This is not a general-purpose save inspection tool.
const string pinned="24DF5B87C1916182080E62655CDB6CC0104992A9E9510D5FAEF208ADD4BA3ACB";
var file=Path.GetFullPath(args[1]);var sdk=Path.GetFullPath(args[0]);
Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))==pinned,"untrusted archive; no save read");
AssemblyLoadContext.Default.Resolving+=(ctx,a)=>{
 var p=Path.Combine(sdk,a.Name+".dll");return File.Exists(p)?ctx.LoadFromAssemblyPath(p):null;
};
var assembly=Assembly.LoadFrom(Path.Combine(sdk,"Assembly-CSharp.dll"));
const BindingFlags f=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
object Get(object o,string key)=>o.GetType().GetProperty(key,f)?.GetValue(o)??o.GetType().GetField(key,f)?.GetValue(o);
bool B(object o,string key)=>Get(o,key) is true;
string S(object o,string key)=>Convert.ToString(Get(o,key));
int I(object o,string key)=>Convert.ToInt32(Get(o,key));
IEnumerable A(object o,string key)=>(IEnumerable)Get(o,key);
using var zip=ZipFile.OpenRead(file);
var maps=zip.Entries.Where(e=>e.FullName.StartsWith("The-Gates-of-Georgia/Maps/")&&e.Name.EndsWith(".sav")).ToList();
Check(maps.Count==2,"two published saves");
foreach(var saved in maps){
 using var payload=saved.Open();using var deflate=new DeflateStream(payload,CompressionMode.Decompress);
 var war=new BinaryFormatter().Deserialize(deflate);
 var map=Get(war,"map");var options=Get(war,"gameSettings");
 Check(B(options,"manpowerON")&&B(options,"finiteManpower")&&B(options,"complexSuppliesON")&&B(options,"fogOfWarON")&&B(options,"zoneOfControlON")&&!B(options,"infiniteAmmoAndFuelON"),"authored stock settings persisted");
 Check(B(map,"InitializedManpower")&&!B(map,"DisableManpower")&&B(map,"DisablePurchases"),"map does not reset reserve or sell new units");
 var book=A(map,"Events").Cast<object>().ToList();
 var entry=book.Single(e=>S(e,"Name")==ReplacementRules.Record);
 Check(I(entry,"DontCheckBeforeTurnCount")==32767&&I(entry,"CheckTurnCount")==32767&&
     A(entry,"EventActions").Cast<object>().Select(a=>S(a,"MessageText")).Single()=="0","inert once-per-week save record");
 Check(book.Count(e=>S(e,"Name").StartsWith("GOG Reinforcement: "))==6,"all six arrivals retained");
 var board=(Array)Get(map,"TilesTable");
 Check(board.Length==8040&&S(board.GetValue(5148/67,5148%67),"Name")=="GOG Roswell Shallow Ford","registered map and Roswell crossing intact");
 foreach(var p in A(war,"listOfPlayers").Cast<object>()){
    var country=S(p,"Country");int funds=country==us?72:48;
    Check(I(p,"ManpowerAvailable")==ReplacementRules.Opening(country)&&I(p,"MoneyAmount")==funds,"separate native replacement pool and treasury");
    var units=A(p,"ListOfUnits").Cast<object>().ToArray();
    foreach(var u in units){
       int expected=B(u,"IsCommander")?400:B(u,"IsCavalry")?3600:S(u,"Type")=="Artillery"?1200:4800;
       Check(I(u,"CustomManpowerCost")==expected,"each unit uses role-specific native cost");
    }
    var infantry=units.First(u=>I(u,"CustomManpowerCost")==4800);
    infantry.GetType().GetMethod("CalculateAndSetManpowerCost").Invoke(infantry,null);
    var hp=infantry.GetType().GetProperty("CurrHP");
    hp.SetValue(infantry,Convert.ChangeType(7,hp.PropertyType));
    int Charge(int points)=>(int)infantry.GetType().GetMethod("GetResupplyManpowerCost").Invoke(infantry,new object[]{points});
    Check(Charge(1)==100&&Charge(4)==400&&ReplacementRules.Affordable(4,250,Charge)==2,"actual stock price and partial healing");
 }
 Console.WriteLine($"PASS: {saved.Name}: native reserves, no reset, formation prices, untouched crossing and six arrivals.");
}
