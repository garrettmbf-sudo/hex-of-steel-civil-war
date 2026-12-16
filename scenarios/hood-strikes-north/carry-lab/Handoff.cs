using System;

namespace HSN.CarryLab {
 public sealed class Return {
  internal readonly Map Source;
  internal readonly bool Alive;
  internal readonly int HP;
  internal readonly short Ammo;
  internal Return(Map map, Unit unit) {
   Source=map;Alive=unit!=null&&!unit.IsDead&&unit.CurrHP>0;
   if(Alive){HP=unit.CurrHP;Ammo=unit.CurrAmmo;}
  }
 }
 public static class Handoff {
  public const string Source="HSN - Columbia Field Trial - Union", Destination="HSN - Spring Hill - Union";
  public const string SourceFile="HSN Carry Lab - 1 Columbia", DestinationFile="HSN Carry Lab - 2 Spring Hill";
  public const string Marker="hexofiron.hsn.carry-lab.reilly.v1";
  const string Country="HSN Union", Key="HSN Reilly's Brigade [reilly]";
  internal static bool Match(Unit u)=>u!=null&&u.Country==Country&&u.Name==Key;
  internal static bool Spring(Map m)=>m!=null&&m.ScenarioName==Destination&&m.FileName==DestinationFile&&m.SizeX==34&&m.SizeY==30;
  static bool Human(Player p)=>p!=null&&!p.IsComputer&&p.Country==Country&&p.ListOfUnits!=null;
  public static Return Capture(Map m,Player p,string target) {
   if(m==null||m.ScenarioName!=Source||m.FileName!=SourceFile||m.SizeX!=46||m.SizeY!=33||target!=DestinationFile||
     m.NextMap!=target||m.NextMapDefeat!=target||!Human(p))return null;
   Unit unit=null;
   foreach(Unit u in p.ListOfUnits)if(Match(u)){
    if(unit!=null)return null;
    unit=u;
   }
   return new Return(m,unit);
  }
  public static bool Apply(Map m,Player p,ModPropertyBag bag,Return data) {
   if(data==null||!Spring(m)||ReferenceEquals(data.Source,m)||!Human(p)||bag==null||m.turnCount!=1||
     m.TilesTable==null||m.TilesTable.GetLength(0)!=34||m.TilesTable.GetLength(1)!=30||
     bag.TryGet(Marker,out string _))return false;
   Unit unit=null;
   foreach(Unit u in p.ListOfUnits)if(Match(u)){
    if(unit!=null)return false;
    unit=u;
   }
   Tile t=m.TilesTable[15,27];
   if(unit==null||t?.GroundUnit!=unit||unit.IsDead||unit.IsReserve||unit.MaxHP<1||unit.MaxAmmo<0||
      (m.listOfUnitsThatNeedToBeKilled?.ContainsKey(unit)??false))return false;
   int count=0;
   foreach(Tile tile in m.TilesTable)if(tile!=null) {
    if(tile.GroundUnit==unit)count++;
    if(tile.AirUnit==unit)return false;
   }
   if(count!=1)return false;
   int hp=Math.Min(unit.MaxHP,data.HP);
   short ammo=(short)Math.Max(0,Math.Min((int)unit.MaxAmmo,data.Ammo));
   if(!bag.TrySet(Marker,data.Alive?FormattableString.Invariant($"{hp}:{ammo}"):"absent",true))return false;
   if(data.Alive){unit.CurrHP=hp;unit.CurrAmmo=ammo;}
   else {t.GroundUnit=null;p.ListOfUnits.Remove(unit);}
   return true;
  }
 }
}
