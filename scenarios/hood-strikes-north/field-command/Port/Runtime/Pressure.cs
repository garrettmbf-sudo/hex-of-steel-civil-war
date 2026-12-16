using System;
using System.Globalization;
namespace HSN.LinePressure {
 public readonly struct Pressure : IEquatable<Pressure> {
  public readonly int Round, BaseRound, Pending, Shell, Assault;
  public Pressure(int round,int baseRound,int pending,int shell,int assault) {
   Round=round;BaseRound=baseRound;Pending=pending;Shell=shell;Assault=assault;
  }
  public static int Seam(bool joined,int a,int b)=>!joined ? 0 : (a>=50?1:0)+(b>=50?1:0);
  public static bool ShowEnemy(int seam,bool aVisible,bool bVisible)=>seam>0&&aVisible&&bVisible;
  public int PendingAt(int baseRound)=>baseRound==BaseRound?Pending:0;
  public Pressure Apply(int round,int baseRound,int hpLost,bool shell,bool buckledFrontal) {
   if(hpLost<=0||round<=0||round<Round||(!shell&&!buckledFrontal))return this;
   int oldShell=round==Round?Shell:0, oldAssault=round==Round?Assault:0;
   int deltaShell=shell?Math.Min(10,20-oldShell):0;
   int deltaAssault=!shell&&buckledFrontal&&oldAssault==0?8:0;
   if(deltaShell+deltaAssault==0)return this;
   return new Pressure(round,baseRound,Math.Min(100,PendingAt(baseRound)+deltaShell+deltaAssault),oldShell+deltaShell,oldAssault+deltaAssault);
  }
  public string Encode()=>FormattableString.Invariant($"1;{Round};{BaseRound};{Pending};{Shell};{Assault}");
  public static bool TryDecode(string text,out Pressure p){
   p=default;if(string.IsNullOrEmpty(text))return false;
   var s=text.Split(';');if(s.Length!=6||s[0]!="1")return false;
   int[] v=new int[5];
   for(int i=0;i<v.Length;i++)if(!int.TryParse(s[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out v[i]))return false;
   if(v[0]<1||v[1]>v[0]||v[2]>100||(v[3]!=0&&v[3]!=10&&v[3]!=20)||(v[4]!=0&&v[4]!=8))return false;
   p=new Pressure(v[0],v[1],v[2],v[3],v[4]);return true;
  }
  public bool Equals(Pressure p)=>Round==p.Round&&BaseRound==p.BaseRound&&Pending==p.Pending&&Shell==p.Shell&&Assault==p.Assault;
 }
}
