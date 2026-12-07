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
