using System;
using System.IO;
using System.Linq;
const int pool=120;
var rows=CSVTables.Units.Parse(File.ReadAllText(args[0]),"Units.csv",out var warnings).ToList();
if(warnings.Any())throw new Exception("HOS rejected unit table.");
var units=rows.Select(CSVTables.Units.CreateItem).ToList();
if(units.Count!=34)throw new Exception("wrong roster");
var reilly=units.Single(x=>x.Name.EndsWith(" [reilly]"));
reilly.CalculateAndSetManpowerCost();
reilly.CurrHP=4;
int hpPacket=(int)Math.Round(reilly.MaxHP*.35,MidpointRounding.ToEven);
int one=reilly.GetResupplyManpowerCost(1), packet=reilly.GetResupplyManpowerCost(hpPacket);
Console.WriteLine($"Reilly: one HP costs {one}; {hpPacket}-HP full-supply packet costs {packet} with {pool} available");
if(packet<=0||packet>pool)throw new Exception("A supplied brigade cannot afford one meaningful replacement action.");
if(one!=33||packet!=100||reilly.GetResupplyManpowerCost(5)<=pool)throw new Exception("incorrect replacement scale");
foreach(var u in units){
 if(u.CustomManpowerCost<=0||u.MaxHP<=1)throw new Exception("stock fallback or invalid durability: "+u.Name);
 u.CalculateAndSetManpowerCost();u.CurrHP=1;
 var n=(int)Math.Round(u.MaxHP*.35,MidpointRounding.ToEven);
 var pp=u.GetResupplyManpowerCost(n);
 if(pp<=0||pp>pool)throw new Exception("packet out of range: "+u.Name+": "+pp);
}
Console.WriteLine("PASS explicit, affordable first replacement packet for all 34 counter types; 120 cannot buy five brigade HP");
