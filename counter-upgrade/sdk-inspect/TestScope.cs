using System;
using System.IO;
using System.Reflection;
class TestScope {
 static void Main(string[] args){string sdk=args[0];AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{string p=Path.Combine(sdk,new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
 var dll=Assembly.LoadFrom(args[1]);var t=dll.GetType("CounterIdentityMod",true);var m=t.GetMethod("InScope");
 Func<string,string,string,string,bool> check=(title,country,unit,sprite)=>(bool)m.Invoke(null,new object[]{title,country,unit,sprite});
 string title1="ANA - Chickamauga 1863 - Union",title2="ANA - Chickamauga 1863 - Confederate",country1="ANA Union",country2="ANA Confederacy",name="ANA King Brigade [baird-2]";
 int checks=0;
 foreach(var title in new[]{title1,title2,"Europe 1939",title1+" custom",null})foreach(var country in new[]{country1,country2,"USA",null})foreach(var sprite in new[]{country+" "+name,"NATO Infantry",null}) {
  bool expected=(title==title1||title==title2)&&country==country1&&sprite==country+" "+name;
  if(check(title,country,name,sprite)!=expected)throw new Exception("Scope failed");checks++;
 }
 if(check(title1,country1,null,country1+" "))throw new Exception("Null unit name accepted");
 if(check(title1,country1,"Unrelated add-on unit",country1+" Unrelated add-on unit"))throw new Exception("Unrelated custom artwork was accepted");
 if(!check(title2,country2,"ANA Wood Brigade [cleburne-1]",country2+" ANA Wood Brigade [cleburne-1]"))throw new Exception("Known Confederate counter excluded");
 Console.WriteLine("PASS: "+(checks+3)+" facing guard cases, exact scenarios/factions/111-key allowlist. Runtime hook not exercised.");
 }
}
