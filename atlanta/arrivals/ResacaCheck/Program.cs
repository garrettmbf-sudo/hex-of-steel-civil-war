using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.Serialization.Formatters.Binary;
using System.IO.Compression;
using GatesOfGeorgia;

// For compiler-authored outputs from this run only; never read imported saves.
var root=Path.GetFullPath(args[0]);
var libs=Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving+=(c,n)=>{
    var f=Path.Combine(libs,n.Name+".dll");return File.Exists(f)?c.LoadFromAssemblyPath(f):null;
};
var sdk=Assembly.LoadFrom(Path.Combine(libs,"Assembly-CSharp.dll"));
const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Get(object x,string k)=>x.GetType().GetProperty(k,flags)?.GetValue(x)??x.GetType().GetField(k,flags)?.GetValue(x);
bool B(object x,string k)=>Get(x,k) is true;
int V(object x,string k)=>Convert.ToInt32(Get(x,k));
int checks=0;
void Check(bool ok,string reason){checks++;if(!ok)throw new InvalidDataException(reason);}
var ai=new RailIntent(File.OpenText(Path.Combine(root,"source","ai-waypoints.txt")));
int Intent(bool defense=false,bool railCut=false,bool wagon=true,bool ferry=false,bool safe=true,int supply=70,string unit="GOG Sweeny [sweeny]") =>
    ai.OostanaulaCrossing(unit,4,5,supply,defense,railCut,wagon,ferry,safe);
Check(Intent()==-1,"no automatic detour on an open road");
Check(Intent(defense:true,ferry:false)==-1,"no infantry sent to an unbuilt ferry");
Check(Intent(defense:true,ferry:true)==2770,"observed works favor the usable flank");
Check(Intent(railCut:true)==2571,"cut rail favors known wagon span");
Check(Intent(railCut:true,wagon:false)==-1,"no assumption of a usable crossing");
Check(Intent(railCut:true,ferry:true)==2770,"opened ferry offers an alternative");
Check(Intent(defense:true,ferry:true,safe:false)==-1,"do not force a threatened crossing");
Check(Intent(defense:true,ferry:true,supply:30)==-1,"depleted division stays with stock behavior");
Check(Intent(defense:true,ferry:true,unit:"GOG Baird [baird]")==-1,"rail guard does not abandon logistics");
Check(EngineeringRules.NearbyWorks(new[]{new EngineeringRules.Job(2770,3,false,true,true,true,false,false)}).Single().Cell==2770,
    "engineering can target the visible ferry worksite");
bool Supplied(int carried,float pct,bool bank,bool complex=true)=>BridgeSupplyRules.Allows(carried,pct,bank,complex);
Check(!Supplied(0,100,true),"crew with empty train cannot build");
Check(!Supplied(3,34.9f,true)&&Supplied(3,35,true),"explicit live supply threshold");
Check(!Supplied(3,85,false),"blocked bank or own broken depot cannot feed worksite");
Check(Supplied(3,100,false,false),"respect optional simple supply rules");
Check(!Supplied(3,float.NaN,true),"invalid supply never passes");
usingWorkTests();
void usingWorkTests(){
    EngineeringRules.Bank B(int id,int cost=1,bool adjacent=true,bool reachable=true,
        bool friendly=true,bool clear=true,bool near=false)=>new(id,cost,adjacent,reachable,friendly,clear,near);
    Check(EngineeringRules.ClearDeck(new[]{B(1,near:true),B(2)})==1,"crew clears deck toward its friendly approach");
    Check(EngineeringRules.ClearDeck(new[]{B(1,near:true,clear:false),B(2)})==2,"clear opposite friendly bank is valid");
    Check(EngineeringRules.ClearDeck(new[]{B(1,reachable:false),B(2,friendly:false),B(3,adjacent:false),B(4,clear:false)})==-1,
        "crew never displaces a unit, enters fog, leaves friendly land, or creates a move");
    Check(EngineeringRules.ClearDeck(new[]{B(9,2),B(8),B(7)})==7,"take cheaper bank, stable tie breaker");
    var ready=BridgeSupplyRules.Work.Ready;
    Check(BridgeSupplyRules.Assess(0,100,true,true)==BridgeSupplyRules.Work.OutOfStores,"empty stores diagnosed");
    Check(BridgeSupplyRules.Assess(4,50,false,true)==BridgeSupplyRules.Work.NoBankRoute,"missing bank route diagnosed");
    Check(BridgeSupplyRules.Assess(4,34,true,true)==BridgeSupplyRules.Work.WeakRoute,"weak line diagnosed separately");
    Check(BridgeSupplyRules.Assess(4,float.PositiveInfinity,true,true)==BridgeSupplyRules.Work.Unavailable &&
          BridgeSupplyRules.Assess(4,101,true,true)==BridgeSupplyRules.Work.Unavailable,"invalid trace fails closed");
    Check(BridgeSupplyRules.Assess(4,100,false,false)==ready,"simple supply requires no trace but still honors supply");
    bool Enter(int ap=2,int mp=2,int stores=3,int cost=2,bool infinite=false,float supply=35,
        bool bank=true,bool safe=true)=>BridgeSupplyRules.MayEnterFromBank(ap,mp,stores,cost,infinite,supply,bank,safe);
    Check(Enter(),"one move leaves an action and stores to open the span");
    Check(!Enter(ap:1)&&!Enter(ap:0),"never burn the last action entering closed span");
    Check(!Enter(mp:1),"cannot take final step without movement points");
    Check(!Enter(stores:2)&&!Enter(stores:1),"movement cannot burn the final wagon stores");
    Check(!Enter(stores:0,infinite:true)&&Enter(stores:1,infinite:true),"honor infinite fuel only for movement cost");
    Check(!Enter(supply:34)&&!Enter(supply:float.NaN)&&!Enter(supply:float.PositiveInfinity),"margin enforced on bank");
    Check(!Enter(bank:false)&&!Enter(safe:false),"friendly quiet bank is required");
}
Check(Intent(defense:true,ferry:true,unit:"GOG Osterhaus [osterhaus]")==-1,"ferry expedition remains a small wing");
var unitGO=sdk.GetType("UnitGO",true)!;
Check(sdk.GetType("UIManager",true)!.GetMethod("BlowUpRepairBridge",flags)?.ReturnType==typeof(void)
   && sdk.GetType("AI",true)!.GetMethod("RepairOrBlowupBridge",flags,null,new[]{unitGO},null)?.ReturnType==typeof(void)
   && unitGO.GetMethod("GetSupplyRouteTilePenalty",flags,null,new[]{sdk.GetType("Tile",true)!},null)?.ReturnType==typeof(int)
   && sdk.GetType("Tile",true)!.GetMethod("IsValidSupplySource",flags)?.ReturnType==typeof(bool),"all four native Harmony contracts");
var enemyAI=sdk.GetType("AI",true)!;
var run=enemyAI.GetNestedType("RunTimes",BindingFlags.NonPublic)!;
Check(run.IsEnum&&enemyAI.GetMethod("GetPathToGoal",flags,null,new[]{unitGO,run},null)?.ReturnType==typeof(void),
    "private strategic path seam matches exact SDK signature");
Check(unitGO.GetField("AIpathToVP",flags)?.FieldType.GenericTypeArguments.SingleOrDefault()==sdk.GetType("TileGO",true),
    "single terminal step targets a native TileGO list");
Check(enemyAI.GetField("supplyDepotNeeded",flags)?.FieldType==typeof(bool),"restore exact AI depot advisory field after dry probe");
var rail=new EntryRules(File.OpenText(Path.Combine(root,"source","arrivals.txt")));
var bookOfDepots=new DepotBook(File.OpenText(Path.Combine(root,"source","depots.txt")));
var us=DepotBook.Union;
Check(unitGO.GetMethod("CalculateSupplyRoute",flags,null,new[]{typeof(bool)},null)?.ReturnType==typeof(void),
    "live rail snapshot wraps the native synchronous supply query");
Check(sdk.GetType("Tile",true)!.GetMethod("GetSuppliesOutput",flags)?.ReturnType==typeof(float),
    "the live rate multiplies the native stock source output");
var maps=Directory.GetFiles(Path.Combine(root,"A-Nation-Asunder","Maps"),"*.sav");
Check(maps.Length==2,"both native scenarios");
foreach(var f in maps){
    using var raw=File.OpenRead(f);using var data=new DeflateStream(raw,CompressionMode.Decompress);
    var game=new BinaryFormatter().Deserialize(data);
    var map=Get(game,"map");
    sdk.GetType("GameData").GetField("_instance",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,game);
    sdk.GetType("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Static|flags)
        .Invoke(null,Array.Empty<object>());
    var board=(Array)Get(map,"TilesTable");
    object At(int i)=>board.GetValue(i/67,i%67);
    int Id(object x)=>67*V(x,"PosX")+V(x,"PosY");
    IEnumerable<int> Adj(int x)=>((IEnumerable)Get(At(x),"neighbours")).Cast<object>().Where(t=>t!=null).Select(Id);
    const int track=2505,wagon=2571,ferry=2770;
    var tileType=sdk.GetType("Tile",true)!;
    var railProp=tileType.GetProperty("Railroad")!;
    var refresh=sdk.GetType("Utils",true)!.GetMethod("UpdateTileProperties",
        BindingFlags.Public|BindingFlags.Static,null,new[]{tileType,tileType,typeof(bool)},null)!;
    var template=Activator.CreateInstance(tileType);
    var tracked=Enumerable.Range(0,8040).Select(At).Where(t=>B(t,"Railroad")).ToArray();
    Check(tracked.Length==211,"shipped map includes 211 surveyed rail cells");
    // Use the SDK's real native property refresh. Templates have Railroad=false;
    // a typical Meadow template is shared by rail and non-rail hexes.
    object CutTile=At(track), DefaultTile=At(wagon);
    railProp.SetValue(CutTile,false);
    var cellsForRefresh=tracked.Append(DefaultTile).ToArray();
    var state=RailLoadState<object>.Capture(cellsForRefresh,t=>B(t,"Railroad"));
    foreach(var t in cellsForRefresh)refresh.Invoke(null,new[]{t,template,(object)true});
    Check(tracked.All(t=>!B(t,"Railroad")),"reproduced: native refresh discards authored rail");
    Check(state.Restore(t=>B(t,"Railroad"),(t,b)=>railProp.SetValue(t,b))==210,
          "restore only state changed by the template refresh");
    Check(tracked.Count(t=>B(t,"Railroad"))==210&&!B(CutTile,"Railroad")&&!B(DefaultTile,"Railroad"),
          "preserve all intact saved rails without repairing an existing cut or creating track");
    // Reload fixture graph because the stock property refresh also sets
    // unrelated properties; these are not part of the rail fix.
    using var rawAgain=File.OpenRead(f);
    using var dataAgain=new DeflateStream(rawAgain,CompressionMode.Decompress);
    game=new BinaryFormatter().Deserialize(dataAgain);map=Get(game,"map");
    sdk.GetType("GameData").GetField("_instance",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,game);
    sdk.GetType("Utils").GetMethod("GetAllTilesNeighbours",BindingFlags.Static|flags).Invoke(null,Array.Empty<object>());
    board=(Array)Get(map,"TilesTable");

    Check((string)Get(At(track),"CityName")=="Resaca" && B(At(track),"Railroad")&&B(At(track),"Bridge")&&!B(At(track),"IsBridgeDestroyed"),"Resaca rail span and depot");
    Check(B(At(wagon),"Bridge")&&!B(At(wagon),"Railroad")&&!B(At(wagon),"IsBridgeDestroyed")&&V(At(wagon),"MPCost")==2,"separate standing wagon bridge");
    Check(B(At(ferry),"Bridge")&&!B(At(ferry),"Railroad")&&B(At(ferry),"IsBridgeDestroyed"),"ferry starts without deck");
    Check(Adj(2504).Contains(wagon)&&Adj(wagon).Contains(2572)&&Adj(2703).Contains(ferry)&&Adj(ferry).Contains(2837),
          "north and south bank joins");
    Check(Adj(ferry).Contains(2703)&&Adj(ferry).Contains(2837)&&
          new[]{2703,2837}.All(i=>!B(At(i),"Bridge")&&Get(At(i),"Type").ToString()!="River"),
         "ferry worksite has actual adjacent dry staging banks");
    int deck=V(At(ferry),"MPCost");
    Check(!BridgeSupplyRules.MayEnterFromBank(2,deck,deck,deck,false,60,true,true)&&
           BridgeSupplyRules.MayEnterFromBank(2,deck,deck+1,deck,false,60,true,true),
          "serialized ferry terrain cost consumes the final stores unless reserved");
    bool Eligible(int i,bool ferryBuilt,int[] closed)=>!closed.Contains(i)&&
        (i==ferry?ferryBuilt:(Get(At(i),"Type").ToString()!="River"&&!B(At(i),"IsBridgeDestroyed")));
    int March(int a,int b,bool ferryBuilt,params int[] closed)=>RouteProgress.Remaining(8040,b,new[]{a},
        Adj,i=>Eligible(i,ferryBuilt,closed)?Math.Max(1,V(At(i),"MPCost")):-1)[a];
    int open=March(2504,2572,false),railOut=March(2504,2572,false,track),wagonOut=March(2504,2572,false,wagon);
    int both=March(2504,2572,false,track,wagon),withFerry=March(2504,2572,true,track,wagon);
    Check(open<=5&&railOut<=5&&wagonOut<=5,"each bridge can carry its approach independently");
    Check(both>40&&withFerry<both&&withFerry>open,"both out forces detour; built ferry changes route");
    Check(March(2703,2837,true)<=5&&March(2703,2837,false)>5,"actual alternate bank crossing only after engineering");
    bool reachesRail(int unavailable)=>rail.Connected(new[]{275},i=>B(At(i),"Railroad")&&i!=unavailable,(a,b)=>true).Contains(6353);
    Check(reachesRail(wagon)&&reachesRail(ferry)&&!reachesRail(track),"non-rail alternatives do not restore rail supply");
    // Hold the same post-capture ownership state throughout a single
    // simulated day. Change only the infrastructure or one occupied rail cell.
    const int cartersville=4389;
    HashSet<int> Feeder(int closed=-1,int occupied=-1)=>rail.Connected(bookOfDepots.Sources(us),
        i=>B(At(i),"Railroad")&&i!=closed&&i!=occupied,(a,b)=>true);
    var intact=Feeder();
    var days=bookOfDepots.Advance(null,1,_=>us,(i,_)=>intact.Contains(i));
    var stock=days.At(cartersville);
    float Rate(HashSet<int> link,DepotBook.Snapshot present,string owner= "GOG Union")
        =>present.ForCurrentOwner(owner,link.Contains(cartersville));
    var railCut=Feeder(track);
    Check(intact.Contains(cartersville)&&!railCut.Contains(cartersville),"real feeder breaks at Resaca in both scenarios");
    Check(Rate(intact,stock)==1f&&Rate(railCut,stock)==.70f,
        "a same-day rail cut changes a full depot to local output");
    Check(Rate(Feeder(wagon),stock)==1f&&Rate(Feeder(ferry),stock)==1f,
        "road or pontoon status does not change intact rail throughput");
    Check(Rate(Feeder(occupied:track),stock)==.70f,"hostile occupation cuts the modeled rail feeder too");
    Check(Rate(Feeder(),stock)==1f&&stock.Reserve==DepotBook.Capacity&&days.Day==1,
        "same-day repair restores distribution only, without writing stores or changing the date");
    var afterCut=bookOfDepots.Advance(days,2,_=>us,(i,_)=>railCut.Contains(i));
    var nextStock=afterCut.At(cartersville);
    Check(nextStock.Reserve==5&&Rate(intact,nextStock)==.70f,"reopened track cannot refill consumed stores mid-day");
    var refilled=bookOfDepots.Advance(afterCut,3,_=>us,(i,_)=>intact.Contains(i));
    Check(refilled.At(cartersville).Reserve==6&&Rate(intact,refilled.At(cartersville))==1f,
        "next dawn credits actual linked replenishment");
    var empty=new DepotBook.Snapshot('U',0,false);
    Check(Rate(intact,empty)==0f&&Rate(intact,stock,DepotBook.Confederate)==.35f,
        "rail access does not override empty reserves or same-day capture cap");
    int OffsetDistance(int a,int b) {
        int X(int i)=>i/67;
        int Y(int i)=>i%67-(X(i)+(X(i)&1))/2;
        int dx=X(a)-X(b),dy=Y(a)-Y(b);
        return Math.Max(Math.Abs(dx),Math.Max(Math.Abs(dy),Math.Abs(dx+dy)));
    }
    if(B(At(5546),"Bridge")){
        var south=ChattahoocheePlan.Build(Adj,i=>Get(At(i),"Type").ToString()!="River",
            i=>OffsetDistance(i,ChattahoocheePlan.Pace)<=10);
        Check(south!=null&&south.West(5612)&&south.East(5614)&&south.East(6353),"southern native banks separated");
        var river=south!;
        int[] Consider(int from=5612,bool assigned=true,int supply=59,bool cut=true,
            int[] open=null,int threat=-1,bool held=false,int occupied=-1){
            open??=new[]{5613};
            return river.Plans(from,assigned,supply,cut,open.Contains,i=>i!=threat,
                i=>held&&i==5614,i=>OffsetDistance(from,i),i=>i==occupied).ToArray();
        }
        Check(Consider().SequenceEqual(new[]{5613}),"normal diversion uses known Power’s only");
        Check(Consider(open:Array.Empty<int>()).Length==0,"no deck in sight, no detour");
        Check(Consider(cut:false).Length==0,"do not divert from open safe Bolton");
        Check(Consider(assigned:false).Length==0&&Consider(supply:49).Length==0,"guard and depleted infantry stay with stock");
        Check(Consider(open:new[]{5613,5747},threat:5614).SequenceEqual(new[]{5747}),"switch to open Pace’s if Power’s landing threatened");
        Check(Consider(open:new[]{5546,5613,5747},occupied:5614).SequenceEqual(new[]{5747}),
            "Isom’s and Power’s share a landing: an occupied landing reroutes to Pace’s");
        Check(Consider(open:new[]{5613,5747},occupied:5613).SequenceEqual(new[]{5747}),
            "a second division does not queue onto an occupied pontoon");
        Check(Consider(from:5613,occupied:5614).Length==0&&Consider(from:5613,occupied:5613).SequenceEqual(new[]{5614}),
            "an occupant of a deck can leave only to a free landing");
        int reads=0;
        bool ReadOccupied(int _) { reads++; return false; }
        var unobserved=river.Plans(5612,true,65,true,_=>false,_=>false,_=>false,
            i=>OffsetDistance(5612,i),ReadOccupied).ToArray();
        Check(unobserved.Length==0&&reads==0,"no occupancy read on an unobserved crossing");
        Check(Consider(open:new[]{5546,5613,5747}).Length==3&&Consider(open:new[]{5546,5613,5747})[0]==5613,"nearest feasible deck considered first");
        Check(Consider(from:5613).SequenceEqual(new[]{5614})&&Consider(from:5613,open:Array.Empty<int>()).Length==0,
            "on deck advance to proper adjacent landing only while stock bridge usable");
        Check(Consider(from:5614,open:Array.Empty<int>(),held:true).SequenceEqual(new[]{6353}),
            "a secured landing keeps the move toward Atlanta even if cut behind");
        Check(Consider(from:5614,held:false).Length==0&&Consider(from:6353,held:true).Length==0,"no bridgehead hint without local control or beyond objective");
        Check(!river.Corridor(5612,5613,5546)&&!river.Corridor(5612,5613,6014)
            &&!river.Corridor(5614,6353,5613)&&!river.Corridor(5613,5614,5612),"no route through another span or back across the river");
        Check(!ai.IsChattahoocheeWing("GOG Baird [baird]")&&ai.IsChattahoocheeWing("GOG Cox [cox]"),
            "Ohio/Cumberland options don't assign the railroad guard");
        foreach(var (approach,span,landing) in new[]{(5479,5546,5614),(5612,5613,5614),(5746,5747,5748)}){
            Check(B(At(span),"Bridge")&&B(At(span),"IsBridgeDestroyed")&&!B(At(span),"Railroad"),"span begins closed and cannot carry rail");
            int Step(int from,int goal,IEnumerable<int> candidates,bool opened){
                int C(int i)=>river.Corridor(from,goal,i)&&(i==span?opened:Get(At(i),"Type").ToString()!="River")
                    ?Math.Max(1,V(At(i),"MPCost")):-1;
                var legal=candidates.Select(i=>new RailIntent.Step(i,0,V(At(i),"MPCost"),true,false,false)).ToArray();
                return RouteProgress.Pick(from,
                    RouteProgress.Remaining(8040,goal,legal.Select(x=>x.Id).Append(from),Adj,C),legal);
            }
            Check(Step(approach,span,new[]{span},false)==-1&&Step(approach,span,new[]{span},true)==span,
                "native corridor enters only an opened span");
            Check(Step(span,landing,Adj(span),true)==landing,"native exit faces east bank");
            Check(Step(landing,6353,Adj(landing),false)>=0,"onward route works after original span closes");
        }
        // A multi-turn *offline planner exercise*, not the Unity turn loop.
        // Pull candidates from the actual map at a small movement budget.
        // Leave the ferry closed, build it, cut it behind the column and
        // verify continued movement on the correct bank.
        List<int> Replay(int staging,int gate,int landing){
            var track=new List<int>{staging};
            var current=staging;
            bool isOpen=false;
            int Advance(int from,int goal,int budget,bool committed){
                bool Allowed(int i)=>committed?river.East(i):river.Corridor(from,goal,i);
                int C(int i)=>Allowed(i)&&(i==gate?isOpen:Get(At(i),"Type").ToString()!="River")
                    ?Math.Max(1,V(At(i),"MPCost")):-1;
                var steps=new List<RailIntent.Step>();
                for(int i=0;i<8040;i++){
                    if(i==from||C(i)<0||OffsetDistance(from,i)>budget||
                        river.Ferry(from)&&!Adj(from).Contains(i))continue;
                    var cost=RouteProgress.Remaining(8040,i,new[]{from},Adj,C,budget)[from];
                    if(cost<=budget)steps.Add(new RailIntent.Step(i,0,cost,Get(At(i),"Type").ToString()=="Road",false,false));
                }
                return RouteProgress.Pick(from,RouteProgress.Remaining(8040,goal,steps.Select(x=>x.Id).Append(from),Adj,C),steps);
            }
            int[] Plans(bool hold)=>river.Plans(current,true,65,true,i=>isOpen&&i==gate,_=>true,
                 i=>hold&&OffsetDistance(current,i)<=3,i=>OffsetDistance(current,i)).ToArray();
            Check(Plans(false).Length==0,"wait before engineering; no ferry on turn one");
            isOpen=BridgeSupplyRules.Allows(5,60,true,true);
            int deckGoal=Plans(false).Single();
            Check(deckGoal==gate,"opening one ferry activates only that lane");
            current=Advance(current,deckGoal,2,false);track.Add(current);
            Check(current==gate,"enter the built crossing");
            int exitGoal=Plans(false).Single();
            current=Advance(current,exitGoal,2,false);track.Add(current);
            Check(current==landing,"step off on the Atlanta side");
            isOpen=false;
            Check(Plans(true).SequenceEqual(new[]{6353}),"the crossing cut behind does not cancel the east-bank plan");
            bool relinquished=false;
            for(int round=0;round<15&&current!=6353;round++){
                bool fallback=Plans(true).Length==0;
                relinquished |= fallback;
                Check(!fallback||ai.Federal("GOG Wood’s Division [wood]",_=>false,_=>false,
                      i=>OffsetDistance(current,i),65,_=>0)?.Cell==6353,"back to the existing Atlanta objective");
                current=Advance(current,6353,3,fallback);
                Check(current>=0&&river.East(current)&&!track.Contains(current),"legal progress on the east side");
                track.Add(current);
            }
            Check(current==6353&&relinquished,"handoff to the national goal reaches Atlanta");
            return track;
        }
        foreach(var (a0,ferry0,l0) in new[]{(5479,5546,5614),(5612,5613,5614),(5746,5747,5748)})
            Console.WriteLine($"Offline sequence via {ferry0}: "+string.Join(" -> ",Replay(a0,ferry0,l0)));
        Console.WriteLine("PASS: southern crossing approach, exit, retargeting and landing checks on "+Path.GetFileName(f));
    }
    var banks=ResacaBanks.Build(Adj,i=>Get(At(i),"Type").ToString()!="River",i=>OffsetDistance(i,ferry)<=11);
    Check(banks!=null&&banks.North(2703)&&banks.South(2837)&&banks.South(2839),"two disjoint native banks");
    var book=banks!;
    Check(book.Objective(2703,-1,false,true)==-1,"no staging through a closed ferry");
    Check(book.Objective(2703,ferry,true,true)==ferry,"North bank takes open ferry");
    Check(book.Objective(2703,wagon,true,true)==wagon,"North bank takes usable wagon fallback");
    Check(book.Objective(ferry,-1,true,true)==2839&&book.Objective(wagon,-1,true,true)==2839,"commit across deck to southern rail approaches");
    Check(book.Objective(2837,ferry,true,true)==-1,"no policy loop back to ferry from south bank");
    Check(!book.Allows(2703,ferry,track)&&!book.Allows(2703,ferry,wagon)&&!book.Allows(ferry,2839,2703),"no route through another span or back across the river");
    int Stage(int a,int b,int allowance,bool opened){
        int C(int i)=>book.Allows(a,b,i)&&Eligible(i,opened,Array.Empty<int>())?Math.Max(1,V(At(i),"MPCost")):-1;
        // Forward fixture of possible endpoints from the exact native graph.
        var options=RouteProgress.Remaining(8040,b,Enumerable.Range(0,8040).Where(i=>C(i)>0),Adj,C);
        var reachable=new List<RailIntent.Step>();
        for(int i=0;i<8040;i++){
          if(i==a||C(i)<0||OffsetDistance(a,i)>allowance)continue;
          int forward=RouteProgress.Remaining(8040,i,new[]{a},Adj,C,allowance)[a];
          if(forward<=allowance)reachable.Add(new RailIntent.Step(i,0,forward,false,false,false));
        }
        return RouteProgress.Pick(a,options,reachable);
    }
    Check(Stage(2703,ferry,4,false)==-1&&Stage(2703,ferry,4,true)==ferry,"approach spends a turn entering only a built ferry");
    int exit=Stage(ferry,2839,4,true);
    Check(exit>=0&&book.South(exit)&&exit!=2703,"following move clears the deck on its south bank");
    bool Finish(int i=2837,bool assigned=true,int supply=35,bool near=true,bool reported=true,bool safe=true)
        =>book.FinishLanding(i,assigned,supply,near,reported,safe);
    Check(Finish()&&Finish(ResacaBanks.WagonSouthLanding),"both south-bank landings feed the breakout");
    Check(!Finish(2703)&&!Finish(ResacaBanks.Calhoun)&&!Finish(2770),"no premature breakout or repeat at the waypoint");
    Check(!Finish(assigned:false)&&!Finish(supply:34)&&!Finish(near:false)&&!Finish(reported:false)&&!Finish(safe:false),
        "unassigned, depleted, distant, unobserved and threatened formations keep ordinary behavior");
    Check(!book.Allows(2837,2839,2770)&&!book.Allows(2837,2839,2571)&&!book.Allows(2837,2839,2703),
        "bridgehead continuation cannot fall back across any Resaca span");
    Check(Stage(2837,2839,4,false)==2839||book.South(Stage(2837,2839,4,false)),
        "cutting the ferry behind landed troops does not erase the route forward");
    Check(ResacaBanks.Build(Adj,_=>true,i=>OffsetDistance(i,ferry)<=11)==null,"reject leaky altered geography");
    Console.WriteLine($"{Path.GetFileName(f)}: intact {open} MP, rail out {railOut}, wagon out {wagonOut}, both out {both}, both out + ferry {withFerry}.");
}
Console.WriteLine($"PASS: {checks} native crossing, rail and AI checks.");
