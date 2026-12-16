using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using GatesOfGeorgia.Field;
using HSN.LinePressure;
using var src=File.OpenText("Port/hood-order-of-battle.txt");
var roster=new OrderOfBattle(src);
var scenarios=JsonDocument.Parse(File.ReadAllText(args.Length>0?args[0]:"Test/opening-fixture.json")).RootElement;
void Require(bool p,string why){if(!p)throw new Exception(why);}
foreach(var s in scenarios.EnumerateArray()){
 Require(HoodScope.Supports(s.GetProperty("title").GetString(),46,33),"Columbia scope missing");
 var units=s.GetProperty("units").EnumerateArray().ToArray();
 Require(roster.Count==units.Length,"Every Columbia counter must be in its own field command roster");
 foreach(var u in units){
  string key=u.GetProperty("key").GetString();string name="HSN Fixture ["+key+"]";
  var f=roster.FindByUnitName(name);
  Require(f!=null&&f.Side=="HSN "+(u.GetProperty("side").GetString()=="Union"?"Union":"Confederacy"),"Unmapped or wrong army: "+key);
 }
}
Require(!HoodScope.Supports("ANA - Clash of Corps 1863 - Union",46,33)&&!HoodScope.Supports("HSN - Columbia Field Trial - Union",16,19),"Cross-scenario leak");
Require(HoodScope.LineGroup(roster.Find("cheatham"))!=HoodScope.LineGroup(roster.Find("stewart")),"Unrelated corps became linked");
Require(!BattleLine.Link(new BattleLine.Piece("cox",10,10,6),new BattleLine.Piece("lee",11,10,6)),"Link crossed a command boundary.");
Require(!BattleLine.Link(new BattleLine.Piece("cox",10,10,6),new BattleLine.Piece("cox",12,10,6)),"Link crossed a gap.");
Require(BattleLine.Link(new BattleLine.Piece("cox",10,10,6),new BattleLine.Piece("cox",11,10,6)),"Lateral same-facing link missing");
Require(!BattleLine.Link(new BattleLine.Piece("cox",10,10,6),new BattleLine.Piece("cox",11,10,0)),"Reverse-facing unit retained a link");
Require(Pressure.Seam(true,50,49)==1&&Pressure.Seam(true,50,50)==2&&Pressure.Seam(false,100,100)==0,"Wrong line pressure states");
Console.WriteLine("PASS both Atlas rosters and tactical line/pressure geometry.");

int n=0;
void Check(bool b,string label){if(!b)throw new Exception(label);Console.WriteLine("PASS "+label);n++;}
Check(Pressure.Seam(true,49,49)==0 && Pressure.Seam(true,50,49)==1 && Pressure.Seam(true,50,50)==2,"solid/frayed/buckled");
Check(Pressure.Seam(false,99,99)==0,"two worn brigades without a link do not buckle");
Check(Pressure.Seam(true,87,12)==1,"fresh relief clears buckle but not remaining fray");
Check(!Pressure.ShowEnemy(2,true,false)&&!Pressure.ShowEnemy(1,false,true)&&Pressure.ShowEnemy(1,true,true)&&!Pressure.ShowEnemy(0,true,true),"both enemy endpoints must be visible");
var a=default(Pressure);
Check(a.Apply(4,3,0,true,false).Equals(a),"no actual loss means no pressure");
var b=a.Apply(4,3,1,true,false);
Check(b.PendingAt(3)==10,"first damaging barrage adds pressure");
var c=b.Apply(4,3,4,true,false).Apply(4,3,4,true,false);
Check(c.PendingAt(3)==20,"artillery cap survives repeated hits");
var d=c.Apply(4,3,1,false,true).Apply(4,3,1,false,true);
Check(d.PendingAt(3)==28,"buckled frontal hit gets pressure once per round");
Check(d.PendingAt(4)==0,"normal refresh consumes pending without double count");
Check(d.Apply(4,4,1,true,false).PendingAt(4)==0,"refresh does not reset that round's cap");
Check(d.Apply(5,4,1,true,false).PendingAt(4)==10,"new round reopens artillery allowance");
Check(d.Apply(3,3,1,true,false).Equals(d),"stale combat events cannot rewind ledger");
Check(Pressure.TryDecode(d.Encode(),out var e)&&e.Equals(d)&&!Pressure.TryDecode("4;3;900;7;9",out _),"ledger roundtrip and malformed rejection");
var flank=a.Apply(4,3,1,false,false);
Check(flank.Equals(a),"flank/rear or orderly line grants no new cohesion loss");
HexGrid.Step(10,10,1,out int x,out int y);
var p=new BattleLine.Piece("stewart",10,10,0);
Check(new BattleLine(new[]{p,new BattleLine.Piece("stewart",x,y,0)}).Joined[0,1],"actual Clash geometry accepts aligned Stewart neighbors");
Check(!new BattleLine(new[]{p,new BattleLine.Piece("preston",x,y,0)}).Joined[0,1],"actual Clash geometry rejects cross-division neighbor");
Console.WriteLine($"{n} tests passed");
foreach(var s in scenarios.EnumerateArray()){
 var fieldUnits=s.GetProperty("units").EnumerateArray().ToDictionary(u=>u.GetProperty("key").GetString());
 BattleLine.Piece For(string id){
  var u=fieldUnits[id]; bool blue=u.GetProperty("side").GetString()=="Union";
  return new BattleLine.Piece(HoodScope.LineGroup(roster.Find(id)),u.GetProperty("x").GetInt32(),u.GetProperty("y").GetInt32(),blue?6:0);
 }
 Require(BattleLine.Link(For("reilly"),For("henderson")),"Union opening line");
 Require(BattleLine.Link(For("stevenson"),For("johnson")),"Confederate opening line");
}
Console.WriteLine("PASS both sides have an actual opening line in both starts");
