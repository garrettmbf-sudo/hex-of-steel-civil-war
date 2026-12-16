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
var col=ScenarioOrders.For("HSN - Columbia Field Trial - Confederate",46,33);
var sh=ScenarioOrders.For("HSN - Spring Hill - Union",34,30);
Need(col!=null&&col.Prefix=="hexofiron.hsn.columbia.orders.v1."&&col.Deadline==12&&!col.HasTrain,"Columbia ledger compatibility");
Need(sh!=null&&sh.Prefix=="hexofiron.hsn.springhill.orders.v1."&&sh.Deadline==10&&sh.HasTrain,"Spring Hill ledger compatibility");
Need(ScenarioOrders.For("HSN - Spring Hill - Union",46,33)==null&&ScenarioOrders.For("Other mod",46,33)==null,"orders restricted by title and dimensions");
foreach(var spec in new[]{col,sh}){
 Need(spec.CanSendPatrol(1)&&spec.CanSendPatrol(spec.Deadline-1)&&!spec.CanSendPatrol(spec.Deadline),"no scout order without a round to return");
 Need(ScenarioOrders.Result(spec.Deadline,spec.Deadline,true,"HSN Confederacy","HSN Confederacy")==0,"not ended on final round");
 foreach(var who in new[]{"HSN Union","HSN Confederacy"}){
  Need(ScenarioOrders.Result(spec.Deadline+1,spec.Deadline,true,who,who)==1,"right side wins independent of turn owner");
  Need(ScenarioOrders.Result(spec.Deadline+1,spec.Deadline,true,who,who=="HSN Union"?"HSN Confederacy":"HSN Union")==-1,"other side loses");
 }
 Need(ScenarioOrders.Result(spec.Deadline+1,spec.Deadline,false,"HSN Union","HSN Union")==0,"invalid objective leaves stock result alone");
}
var haul=new Haul.Settings{Road=.70,Rail=.35,Bridge=1.20,UnbridgedWater=14,ByTerrain=new[]{1.25,.70},Minimum=1,Maximum=60};
Need(Haul.Penalty(haul,0,0,false,true,true,false,false,false)==0,"intact rail preserves native zero rail cost");
Need(Haul.Penalty(haul,2,1,true,false,false,false,false,false)<Haul.Penalty(haul,2,0,false,false,false,false,false,false),"wagon road is cheaper than plain");
Need(Haul.Penalty(haul,0,0,false,true,true,true,false,false)>0,"broken rail span never receives intact-rail factor");
Need(SeamEngraving.Shape(0).Any(s=>s.Along==0&&s.Width>1f),"steady seam is continuous");
Need(SeamEngraving.Shape(1).Count==3&&SeamEngraving.Shape(1).All(s=>s.Width<.4f),"strained seam is three stitches");
Need(SeamEngraving.Shape(2).Count==2&&SeamEngraving.Shape(2).All(s=>Math.Abs(s.Along)>(s.Width+SeamEngraving.Outline)/2&&s.Tilt!=0),"buckled seam has a real visible gap");
Need(SeamEngraving.Pigment(0,true)!=SeamEngraving.Pigment(0,false),"steady seam differs by army palette");
Need(SeamEngraving.Pigment(1,true)==SeamEngraving.Pigment(1,false)&&SeamEngraving.Pigment(1,true)!=SeamEngraving.Pigment(2,true),"pressure colors are consistent across sides");
for(int g=0;g<3;g++)
 foreach(var t in SeamEngraving.Shape(g))
  Need(Math.Abs(t.Along)+Math.Sqrt(Math.Pow(t.Width+SeamEngraving.Outline,2)+Math.Pow(t.Height+SeamEngraving.Outline,2))/2<1.08,"grade "+g+" stroke stays centered in the seam");
