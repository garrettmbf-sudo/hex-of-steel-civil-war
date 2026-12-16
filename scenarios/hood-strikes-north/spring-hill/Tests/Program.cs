using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using GatesOfGeorgia.Field;
using HSN.LinePressure;
using HSN.Spring;
void Need(bool ok,string what){if(!ok)throw new Exception(what);Console.WriteLine("PASS "+what);}
var opens=JsonDocument.Parse(File.ReadAllText("Inputs/pilot.json")).RootElement;
var r=new OrderOfBattle(File.OpenText("Port/spring-order-of-battle.txt"));

foreach(var s in opens.EnumerateArray()){
 string title=s.GetProperty("title").GetString();var u=s.GetProperty("units").EnumerateArray().ToDictionary(e=>e.GetProperty("key").GetString());
 Need(HoodScope.IsSpring(title,34,30)&&HoodScope.Supports(title,34,30)&&!HoodScope.Supports(title,46,33),title+" scope");
 Need(u.Count==r.Count+1&&r.Find("wagons")==null&&u.Keys.Where(k=>k!="wagons").All(k=>r.Find(k).Side=="HSN "+(u[k].GetProperty("side").GetString()=="Union"?"Union":"Confederacy")),"roster matches "+title);
 BattleLine.Piece Piece(string id){
  var p=u[id];
  int f=p.GetProperty("facing").GetString() switch {"EAST"=>3,"WEST"=>9,"NORTH_WEST"=>10,"SOUTH_EAST"=>4,"NORTH"=>0,"SOUTH"=>6,_=>throw new Exception(id)};
  return new BattleLine.Piece(HoodScope.LineGroup(r.Find(id)),p.GetProperty("x").GetInt32(),p.GetProperty("y").GetInt32(),f);
 }
 Need(BattleLine.Link(Piece("lane"),Piece("bradley"))&&BattleLine.Link(Piece("lowrey"),Piece("govan")),"two actual opening lines");
 Need(!BattleLine.Link(Piece("lowrey"),Piece("brown"))&&HoodScope.LineGroup(r.Find("bate"))!=HoodScope.LineGroup(r.Find("brown")),"no cross-division composition");
 Need(r.ChainOfCommand("govan").SequenceEqual(new[]{"cleburne","spring-cheatham","hood"})&&r.ChainOfCommand("lane").SequenceEqual(new[]{"wagner","stanley","schofield"}),"command chains");
}
Need(HoodScope.Supports("HSN - Columbia Field Trial - Union",46,33)&&!HoodScope.Supports("HSN - Spring Hill - Night March",34,30),"legacy scope retained and draft excluded");
Need(Pressure.Seam(true,49,49)==0&&Pressure.Seam(true,49,50)==1&&Pressure.Seam(true,50,50)==2,"line has three distinct stress states");
Need(!Pressure.ShowEnemy(2,true,false)&&Pressure.ShowEnemy(2,true,true),"enemy stress respects endpoint visibility");
var p0=default(Pressure);var p1=p0.Apply(3,2,1,true,false);
Need(p1.PendingAt(2)==10&&p1.Apply(3,2,1,true,false).Apply(3,2,1,true,false).PendingAt(2)==20,"artillery stress and per-round cap");
Need(WagonReturn.Reason(false,true,true,true,true)==null,"live exit accepts actual cargo");
foreach(var test in new[]{new[]{true,true,true,true,true},new[]{false,false,true,true,true},new[]{false,true,false,true,true},new[]{false,true,true,false,true},new[]{false,true,true,true,false}}) 
 Need(WagonReturn.Reason(test[0],test[1],test[2],test[3],test[4])!=null,"repeat, wrong unit, wrong hex, hostile or blocked reject: "+string.Join(',',test));
Need(WagonReturn.TryRound(WagonReturn.Encode(5),out int round)&&round==5&&!WagonReturn.TryRound("0",out _)&&!WagonReturn.TryRound("11",out _)&&!WagonReturn.TryRound("fake",out _),"wagon certificate roundtrip and invalid data rejection");
var o=Orders.Open;
Need(!o.Issue(1,0,8,false,out _,out _)&&o.Issue(1,1,8,true,out var issued,out int n)&&n==2&&issued.Stock==2&&issued.CP==1,"ammunition stock debits exactly");
Need(o.Patrol(1,2,8,out var outPatrol)&&!outPatrol.Report(1,3,8,out _)&&outPatrol.Report(2,3,8,out var report)&&report.ReportKind==3,"next-turn contested report");
