namespace HSN.Spring {
 public readonly struct Site {
  public readonly int X,Y;public readonly string Label;
  public Site(int x,int y,string label){X=x;Y=y;Label=label;}
 }
 public sealed class ScenarioOrders {
  const string ColumbiaTitle="HSN - Columbia Field Trial - ", SpringTitle="HSN - Spring Hill - ";
  public readonly string Name,Prefix;
  public readonly int Width,Height,Deadline;
  public readonly Site Objective,FirstPatrol,SecondPatrol,BluePark,GrayPark;
  public readonly bool HasTrain;
  ScenarioOrders(string name,string area,int w,int h,int turns,Site objective,Site first,Site second,Site blue,Site gray,bool train){
   Name=name;Prefix="hexofiron.hsn."+area+".orders.v1.";Width=w;Height=h;Deadline=turns;
   Objective=objective;FirstPatrol=first;SecondPatrol=second;BluePark=blue;GrayPark=gray;HasTrain=train;
  }
  public static readonly ScenarioOrders Columbia=new ScenarioOrders("Columbia","columbia",46,33,12,
   new Site(38,3,"Franklin Pike - North Road"),new Site(19,6,"Railroad span"),new Site(33,20,"Columbia road bridge"),
   new Site(38,8,"Union wagon park"),new Site(17,28,"Lee’s issue point"),false);
  public static readonly ScenarioOrders Spring=new ScenarioOrders("Spring Hill","springhill",34,30,10,
   new Site(15,21,"Columbia Pike - South Approach"),new Site(15,21,"South Approach"),new Site(26,22,"Rally Hill Approach"),
   new Site(16,15,WagonReturn.ParkName),new Site(26,23,"Cheatham’s issue point"),true);
  public static ScenarioOrders For(string title,int w,int h){
   if(w==Columbia.Width&&h==Columbia.Height&&(title==ColumbiaTitle+"Union"||title==ColumbiaTitle+"Confederate"))return Columbia;
   return w==Spring.Width&&h==Spring.Height&&(title==SpringTitle+"Union"||title==SpringTitle+"Confederate")?Spring:null;
  }
  public static bool Side(string s)=>s=="HSN Union"||s=="HSN Confederacy";
  public static int Result(int round,int last,bool validObjective,string holder,string human){
   if(round<=last||!validObjective||!Side(holder)||!Side(human))return 0;
   return holder==human?1:-1;
  }
  public bool CanSendPatrol(int round)=>round>0&&round<Deadline;
  public Site Sector(int which)=>which==1?FirstPatrol:SecondPatrol;
  public Site Park(bool blue)=>blue?BluePark:GrayPark;
 }
}
