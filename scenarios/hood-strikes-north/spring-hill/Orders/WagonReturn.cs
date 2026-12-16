namespace HSN.Spring {
 public static class WagonReturn {
  public const string ParkName="Union wagon park", ExitName="Toward Franklin", WagonKey=" [wagons]";
  public const int ExitX=14, ExitY=1;
  public static string Reason(bool stamped,bool correctUnit,bool atExit,bool friendly, bool passable){
   if(stamped)return "Train reported through";
   if(!correctUnit)return "Select the Army Wagon Train";
   if(!atExit)return "Move to Toward Franklin";
   return friendly&&passable?null:"Exit is not secure";
  }
  public static bool TryRound(string data,out int round) =>
    int.TryParse(data,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out round)
    && round>=1 && round<=10;
  public static string Encode(int round)=>round.ToString(System.Globalization.CultureInfo.InvariantCulture);
 }
}
