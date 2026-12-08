using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

internal sealed class GatesOperationsMod {
    const string Id="ana.hexofsteel.atlanta.operations.1";
    static RailIntent policy;
    static EntryRules railway;
    static bool suspended,bridgeStaging;
    static Map bankBoard;
    static ResacaBanks banks;
    static Map southernBoard;
    static ChattahoocheePlan southern;
    Harmony harmony;
    public void Start(){
        if(harmony!=null)return;
        try {
            var t=typeof(AI);
            var original=AccessTools.Method(t,"GetTurnMovementGoal",new[]{typeof(UnitGO)});
            if(original?.ReturnType!=typeof(TileGO) ||
               AccessTools.Field(t,"_goingForRepair")?.FieldType!=typeof(bool)||
               AccessTools.Field(t,"_ignoreOrder")?.FieldType!=typeof(bool)||
               AccessTools.Field(t,"_VPGOfromNeighbourGoal")?.FieldType!=typeof(TileGO))
                throw new MissingMethodException("Stock AI goal seam changed");
            using(var s=typeof(GatesOperationsMod).Assembly.GetManifestResourceStream("GatesOfGeorgia.Waypoints"))
            using(var r=new StreamReader(s))policy=new RailIntent(r);
            using(var s=typeof(GatesOperationsMod).Assembly.GetManifestResourceStream("GatesOfGeorgia.Arrivals"))
            using(var r=new StreamReader(s))railway=new EntryRules(r);
            suspended=false;
            harmony=new Harmony(Id);
            harmony.Patch(original,postfix:new HarmonyMethod(typeof(GatesOperationsMod),nameof(Suggest)){
                priority=Priority.Last
            });
            try{
                var run=AccessTools.Inner(t,"RunTimes");
                var path=run==null?null:AccessTools.Method(t,"GetPathToGoal",new[]{typeof(UnitGO),run});
                if(path?.ReturnType!=typeof(void))throw new MissingMethodException("Stock AI worksite path seam changed");
                harmony.Patch(path,prefix:new HarmonyMethod(typeof(GatesOperationsMod),nameof(EngineerFinalPath)));
                bridgeStaging=true;
            }catch(Exception e){Debug.Log("Atlanta bridge staging unavailable; other operations unchanged: "+e.Message);}
            Debug.Log("Gates of Georgia: bounded operations objectives initialized.");
        }catch(Exception e){
            Stop();Debug.Log("Gates of Georgia: native AI kept; operations goals unavailable. "+e.Message);
        }
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;policy=null;railway=null;suspended=false;bridgeStaging=false;bankBoard=null;banks=null;southernBoard=null;southern=null;}
    static Map Active(){
        var d=GameData.Instance;var m=d?.map;
        return !suspended&&policy!=null&&m!=null&&m.turnCount<=EntryRules.Limit&&
           EntryRules.IsAiScenario(m.ScenarioName)&&
           EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,d.isPBEM||d.offlinePBEM,
                        MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor)?m:null;
    }
    static Tile At(Map m,int i)=>m.TilesTable[i/EntryRules.Height,i%EntryRules.Height];
    static int IdOf(Tile t)=>t.PosX*EntryRules.Height+t.PosY;
    static string Owner(Tile t)=>t==null?null:
        (t.IsVictoryPoint?t.ownerPlayer?.Country:t.terrainOwner?.Country)??t.terrainOwner?.Country??t.ownerPlayer?.Country;
    static bool EnemyNear(Tile p,int radius) {
        if(p==null)return false;
        foreach(var t in Utils.GetAllTilesInRadiusAround(p,radius))
            if(t!=null&&RailIntent.VisibleEnemy(t.isVisible,()=>{
                var u=t.GroundUnit;return u!=null&&!u.IsDead&&
                    u.OwnerPlayer?.isAtWarWithCurrentPlayer==true;
            }))return true;
        return false;
    }
    static bool Passable(Tile t)=>t!=null&&t.enumType!=TileTypes.RIVER&&
        t.enumType!=TileTypes.SEA&&!t.IsBridgeDestroyed;
    static IEnumerable<int> NeighborIds(Tile t){
        if(t?.neighbours==null)yield break;
        foreach(var n in t.neighbours)if(n!=null)yield return IdOf(n);
    }
    static ResacaBanks Banks(Map m) {
        if(!ReferenceEquals(m,bankBoard)){
            bankBoard=m;
            var ferry=At(m,ResacaBanks.Ferry);
            banks=ResacaBanks.Build(i=>NeighborIds(At(m,i)),i=>{
                var t=At(m,i);
                return t!=null&&t.Type!="River"&&t.Type!="Sea";
            },i=>Utils.GetHeuristicDistance(At(m,i),ferry)<=11);
        }
        return banks;
    }
    static int RoutePick(Map m,int from,int goal,List<RailIntent.Step> candidates,Player army,
        Func<int,bool> corridor=null){
        var required=candidates.Where(s=>!s.Threatened&&(corridor==null||corridor(s.Id))).Select(s=>s.Id).Append(from);
        int Cost(int cell){
            if(corridor!=null&&!corridor(cell))return -1;
            var t=At(m,cell);
            if(!Passable(t))return -1;
            if(t.enumType==TileTypes.MOUNTAIN||t.enumType==TileTypes.MARSH)return -1;
            // A known enemy inside an objective does not erase the objective;
            // the stock AI must still resolve contact. Other visible enemies
            // interrupt this forecast. Never consult hidden occupiers.
            if(cell!=goal&&RailIntent.VisibleEnemy(t.isVisible,()=>t.GroundUnit is Unit u&&
               !u.IsDead&&u.OwnerPlayer!=null&&army.IsAtWarWith(u.OwnerPlayer)))return -1;
            return Math.Max(1,(int)t.MPCost);
        }
        var costs=RouteProgress.Remaining(EntryRules.Width*EntryRules.Height,goal,required,
            i=>NeighborIds(At(m,i)),Cost);
        return RouteProgress.Pick(from,costs,candidates);
    }
    static ChattahoocheePlan Southern(Map m){
        if(!ReferenceEquals(southernBoard,m)){
            southernBoard=m;southern=null;
            if(At(m,ChattahoocheePlan.Isom)?.Name?.StartsWith("GOG Isom’s Ferry Pontoon",StringComparison.Ordinal)!=true||
               At(m,ChattahoocheePlan.Power)?.Name?.StartsWith("GOG Power’s Ferry Pontoon",StringComparison.Ordinal)!=true||
               At(m,ChattahoocheePlan.Pace)?.Name?.StartsWith("GOG Pace’s Ferry Pontoon",StringComparison.Ordinal)!=true)
                return null;
            var pace=At(m,ChattahoocheePlan.Pace);
            southern=ChattahoocheePlan.Build(i=>NeighborIds(At(m,i)),i=>{
                var t=At(m,i);
                return t!=null&&t.Type!="River"&&t.Type!="Sea";
            },i=>Utils.GetHeuristicDistance(At(m,i),pace)<=10);
        }
        return southern;
    }
    static TileGO SouthernStep(Map m,UnitGO go,Player army,Tile origin,int stores){
        if(!policy.IsChattahoocheeWing(go.unit.Name)||
           Owner(At(m,ChattahoocheePlan.Atlanta))==army.Country||
           Utils.GetHeuristicDistance(origin,At(m,ChattahoocheePlan.Pace))>10)return null;
        var book=Southern(m);if(book==null)return null;
        int from=IdOf(origin);
        var bolton=At(m,ChattahoocheePlan.Bolton);
        bool cut=bolton?.isVisible==true&&(bolton.IsBridgeDestroyed||EnemyNear(bolton,1));
        bool Open(int f){
            var t=At(m,f);
            return t?.isVisible==true&&t.Bridge&&!t.IsBridgeDestroyed&&!EnemyNear(t,1);
        }
        bool Safe(int i){
            var t=At(m,i);
            return t?.isVisible==true&&!EnemyNear(t,1);
        }
        bool Bridgehead(int i){
            var t=At(m,i);
            return t?.isVisible==true&&Owner(t)==army.Country&&
                   Utils.GetHeuristicDistance(t,origin)<=3;
        }
        int Distance(int i)=>Utils.GetHeuristicDistance(origin,At(m,i));
        bool Occupied(int i){
            var t=At(m,i);
            return t?.isVisible==true&&t.GroundUnit!=null;
        }
        foreach(int goal in book.Plans(from,true,stores,cut,Open,Safe,Bridgehead,Distance,Occupied)){
            var moves=new Dictionary<int,TileGO>();var steps=new List<RailIntent.Step>();
            foreach(var item in go.listOfpotentialTiles){
                var t=item?.tile;if(!Passable(t)||ReferenceEquals(t,origin)||t.unreachable||
                    t.isVisible&&t.GroundUnit!=null)continue;
                int i=IdOf(t);
                if(!book.Corridor(from,goal,i)||moves.ContainsKey(i))continue;
                if(book.Ferry(from)&&!NeighborIds(origin).Contains(i))continue;
                moves.Add(i,item);
                steps.Add(new RailIntent.Step(i,0,t.MPCost,t.Type=="Road"||t.Railroad,false,EnemyNear(t,1)));
            }
            int next=RoutePick(m,from,goal,steps,army,i=>book.Corridor(from,goal,i));
            if(next>=0&&moves.TryGetValue(next,out var step))return step;
        }
        return null;
    }
    static bool ApprovedSite(Tile t)=>t?.Bridge==true&&Array.IndexOf(EngineeringRules.Crossings,IdOf(t))>=0;
    static bool ApprovedBrokenSite(Tile t)=>ApprovedSite(t)&&t.IsBridgeDestroyed;
    static TileGO ClearWorks(Map m,UnitGO go,Player army,Tile origin){
        if(!ApprovedSite(origin)||origin.IsBridgeDestroyed||!origin.isVisible||go.unit.ActionPoints<1||
           go.unit.CurrMP<=0||EnemyNear(origin,2)||go.listOfpotentialTiles==null)return null;
        var bank=army.Country==DepotBook.Union&&(IdOf(origin)==ResacaBanks.Ferry||
            IdOf(origin)==ResacaBanks.Wagon||IdOf(origin)==ResacaBanks.Rail)?Banks(m):null;
        int best=EngineeringRules.ClearDeck(NeighborIds(origin).Select(i=>{
            var t=At(m,i);
            int cost=Math.Max(1,(int)t.MPCost);
            bool reachable=t.tileGO!=null&&!t.unreachable&&cost<=go.unit.CurrMP&&
                go.listOfpotentialTiles.Contains(t.tileGO);
            return new EngineeringRules.Bank(i,cost,true,reachable,ClearBank(t,army),
                t.isVisible&&t.GroundUnit==null&&!EnemyNear(t,1),bank?.North(i)==true);
        }));
        return best<0?null:At(m,best).tileGO;
    }
    static bool ClearBank(Tile t,Player army)=>Passable(t)&&!t.Bridge&&t.isVisible&&Owner(t)==army.Country;
    static bool ReadyForDeck(UnitGO go,Player army,Tile bank,Tile site){
        var u=go.unit;
        return ApprovedBrokenSite(site)&&site.enumType==TileTypes.PLAIN&&site.isVisible&&
            site.tileGO!=null&&!site.unreachable&&site.GroundUnit==null&&
            NeighborIds(bank).Contains(IdOf(site))&&go.listOfpotentialTiles?.Contains(site.tileGO)==true&&
            BridgeSupplyRules.MayEnterFromBank(u.ActionPoints,u.CurrMP,u.CurrAutonomy,site.MPCost,
                PlayerSettings.Instance.IsInfiniteAmmoAndFuel,u.SupplyPercentage,ClearBank(bank,army),
                !EnemyNear(bank,2)&&!EnemyNear(site,1));
    }
    static bool EngineerFinalPath(UnitGO __0,bool ____goingForRepair,bool ____ignoreOrder,TileGO ____VPGOfromNeighbourGoal){
        var u=__0?.unit;var bank=__0?.tileGO?.tile;var site=__0?.goal?.tile;var army=TurnManager.currPlayer;
        if(____goingForRepair||____ignoreOrder||____VPGOfromNeighbourGoal!=null||
           u==null||bank==null||!ApprovedBrokenSite(site)||army?.IsComputer!=true||u.OwnerPlayer!=army||
           u.IsDead||u.HasAttacked||u.shouldPerformDirectSwap||u.IsReserve||u.IsTrain||u.IsOnBoat||!u.IsEngineers||
           !EngineeringRules.IsDetail(u.Name,army.Country)||__0.AIpathToVP==null||Active()==null||
           !GatesBridgeSupplyMod.Active())return true;
        // AI's strategic pathfinder refuses a closed span even as its final
        // destination. Supply only the confirmed adjacent native step. Stock
        // selection, movement, contact, spending and bridge repair still run.
        __0.AIpathToVP.Clear();
        if(ReadyForDeck(__0,army,bank,site))__0.AIpathToVP.Add(site.tileGO);
        return false;
    }
    static TileGO RepairStep(Map m,UnitGO go,Player army,Tile origin){
        var u=go.unit;
        if(origin.IsBridgeDestroyed||u.ActionPoints<1||u.CurrMP<=0||u.CurrHP*2<u.MaxHP||
           EnemyNear(origin,2)||go.listOfpotentialTiles==null)return null;
        bool Friendly(Tile spot)=>ClearBank(spot,army);
        var jobs=new List<EngineeringRules.Job>();
        foreach(int id in EngineeringRules.Crossings){
            var t=At(m,id);
            if(t==null||!t.Bridge||!t.isVisible)continue;
            bool approach=Friendly(t)||NeighborIds(t).Any(i=>Friendly(At(m,i)));
            jobs.Add(new EngineeringRules.Job(id,Utils.GetHeuristicDistance(origin,t),t.Railroad,true,
                t.IsBridgeDestroyed,approach,t.GroundUnit!=null&&!t.GroundUnit.IsDead,EnemyNear(t,1)));
        }
        foreach(var job in EngineeringRules.NearbyWorks(jobs)){
            var site=At(m,job.Cell);
            var banks=NeighborIds(site).Where(i=>Friendly(At(m,i))&&!EnemyNear(At(m,i),1)).ToArray();
            if(banks.Contains(IdOf(origin))){
                // Already on the approach: let stock resupply work here. Do not
                // get stuck on a broken deck with no action or stores to open it.
                if(ReadyForDeck(go,army,origin,site))return site.tileGO;
                if(u.SupplyPercentage>=BridgeSupplyRules.Minimum)return go.tileGO;
                // A cut line cannot resupply this bank. Retain stock fallback
                // rather than pin the detail to an isolated approach.
                continue;
            }
            if(u.CurrAutonomy<=0||u.SupplyPercentage<BridgeSupplyRules.Minimum)continue;
            var moves=new Dictionary<int,TileGO>();var steps=new List<RailIntent.Step>();
            foreach(var item in go.listOfpotentialTiles){
                var t=item?.tile;if(t==null||t==origin||t.unreachable||!Friendly(t)||t.GroundUnit!=null)continue;
                int id=IdOf(t);
                if(moves.ContainsKey(id))continue;
                moves.Add(id,item);
                steps.Add(new RailIntent.Step(id,0,t.MPCost,t.Type=="Road"||t.Railroad,false,EnemyNear(t,1)));
            }
            foreach(int bank in banks.Where(i=>At(m,i).GroundUnit==null)
                .OrderBy(i=>Utils.GetHeuristicDistance(origin,At(m,i))).ThenBy(i=>i)){
                int step=RoutePick(m,IdOf(origin),bank,steps,army);
                if(step>=0&&moves.TryGetValue(step,out var target))return target;
            }
        }
        return null;
    }
    static void Suggest(UnitGO __0,ref TileGO __result,bool ____goingForRepair,
        bool ____ignoreOrder,TileGO ____VPGOfromNeighbourGoal) {
        var native=__result;
        var army=TurnManager.currPlayer;
        var u=__0?.unit;var origin=__0?.tileGO?.tile;
        // Preserve stock repairs and combat. A named engineer may select a
        // nearby real worksite from stock reachable destinations; no state change.
        if(u!=null&&origin!=null&&u.IsEngineers&&army!=null&&army.IsComputer&&
           u.OwnerPlayer==army&&!u.IsDead&&!u.IsReserve&&!u.IsOnBoat&&!u.IsTrain&&
           EngineeringRules.IsDetail(u.Name,army.Country)){
            var workMap=Active();
            if(workMap!=null&&bridgeStaging&&GatesBridgeSupplyMod.Active()&&!____goingForRepair&&!____ignoreOrder&&____VPGOfromNeighbourGoal==null&&
               !u.shouldPerformDirectSwap&&!u.HasAttacked){
                try{
                    var work=ClearWorks(workMap,__0,army,origin)??RepairStep(workMap,__0,army,origin);
                    if(work!=null)__result=work;
                    else if(ApprovedBrokenSite(native?.tile))__result=__0.tileGO;
                }catch(Exception e){Debug.Log("Atlanta engineer retained stock goal: "+e.Message);}
            }
            return;
        }
        // Only assigned line infantry use the wider operational planner.
        if(origin==null||u==null||
           army==null||!army.IsComputer||u.OwnerPlayer!=army||
           u.IsDead||u.IsReserve||u.IsTrain||u.IsOnBoat||u.IsCommander||
           u.IsEngineers||u.IsRecon||u.FilterType!="FilterInfantry")return;
        var m=Active();if(m==null||!policy.Assigned(u.Name,army.Country))return;
        try {
            bool quietStock=native==null||native==__0.tileGO;
            // An otherwise idle division can use a confirmed local crossing,
            // never the wider theater override.
            if(quietStock&&(army.Country!=DepotBook.Union||!GatesBridgeSupplyMod.Active()))return;
            bool tactical=EnemyNear(origin,2);
            var old=native?.tile;
            bool immediate=old!=null&&old.IsVictoryPoint&&old.isVisible&&
                old.ownerPlayer?.isAtWarWithCurrentPlayer==true&&Utils.GetHeuristicDistance(origin,old)<=2;
            if(!RailIntent.MayChange(true,____goingForRepair,____ignoreOrder||
                 ____VPGOfromNeighbourGoal!=null||u.shouldPerformDirectSwap||u.HasAttacked,
                 tactical,immediate,__0.listOfpotentialTiles?.Count>0,
                 Convert.ToInt32(u.GetHPPercent(false)*100),u.CurrAmmo,(int)u.CurrMP,(int)u.SupplyPercentage))return;
            bool Own(int i)=>Owner(At(m,i))==army.Country;
            bool Threat(int i)=>EnemyNear(At(m,i),3);
            int Distance(int i)=>Utils.GetHeuristicDistance(origin,At(m,i));
            RailIntent.Target aim;
            Func<int,bool> ferryCorridor=null;
            int from=IdOf(origin);
            if(army.Country==DepotBook.Union){
                int supply=(int)u.SupplyPercentage;
                if(u.CurrAutonomy>0){
                    var riverStep=SouthernStep(m,__0,army,origin,supply);
                    if(riverStep!=null){__result=riverStep;return;}
                }
                var root=new[]{policy.Get("chattanooga").Cell};
                bool Live(Tile t)=>t!=null&&t.Railroad&&!t.IsBridgeDestroyed&&Passable(t);
                bool KnownPass(int i){
                    var t=At(m,i);
                    return Own(i)&&Live(t)&&
                        !RailIntent.VisibleEnemy(t.isVisible,()=>t.GroundUnit!=null&&!t.GroundUnit.IsDead&&t.GroundUnit.Country!=army.Country);
                }
                var rail=PlayerSettings.Instance.ComplexSupplies&&supply<70?
                    railway.Connected(root,KnownPass,(a,b)=>true):null;
                int Gain(int id){
                    if(rail==null||rail.Count==0)return 0;
                    var t=At(m,id);
                    if(t==null||!t.isVisible)return 0;
                    return AtlantaApproach.TrackGain(railway,root,rail,id,true,Own(id),Live(t),KnownPass);
                }
                aim=policy.Federal(u.Name,Own,Threat,Distance,supply,Gain);
                // The board marker gates this option on the updated native scenario.
                var railSpan=At(m,RailIntent.ResacaRail);
                var wagonSpan=At(m,RailIntent.ResacaWagon);
                var ferry=At(m,RailIntent.LaysFerry);
                if(!Own(policy.Get("atlanta").Cell) &&
                   wagonSpan?.Name?.StartsWith("GOG Resaca Wagon Bridge",StringComparison.Ordinal)==true) {
                    bool KnownOpen(Tile t)=>t?.isVisible==true&&t.Bridge&&!t.IsBridgeDestroyed;
                    bool railClosed=railSpan?.isVisible==true&&railSpan.IsBridgeDestroyed;
                    var banks=Banks(m);
                    var ferryLanding=At(m,ResacaBanks.SouthLanding);
                    var wagonLanding=At(m,ResacaBanks.WagonSouthLanding);
                    bool SafeLanding(Tile t)=>t?.isVisible==true&&!EnemyNear(t,1);
                    int detour=aim?.Id=="snake"?-1:policy.OostanaulaCrossing(u.Name,Distance(RailIntent.ResacaRail),
                        Distance(RailIntent.LaysFerry),supply,EnemyNear(railSpan,2),railClosed,
                        KnownOpen(wagonSpan)&&SafeLanding(wagonLanding),KnownOpen(ferry),
                        !EnemyNear(ferry,1)&&SafeLanding(ferryLanding));
                    int target=banks?.Objective(from,detour,KnownOpen(ferry),KnownOpen(wagonSpan))??-1;
                    bool NearLanding(Tile t)=>t?.isVisible==true&&
                        (ReferenceEquals(origin,t)||Owner(t)==army.Country&&Utils.GetHeuristicDistance(origin,t)<=2);
                    // After the last step off the deck a division is still in
                    // the bridgehead, not back on the national objective.
                    if(target<0&&banks?.FinishLanding(from,policy.IsFerryWing(u.Name),supply,
                        Distance(ResacaBanks.Calhoun)<=4,
                        NearLanding(ferryLanding)||NearLanding(wagonLanding),!Threat(ResacaBanks.Calhoun))==true)
                        target=ResacaBanks.Calhoun;
                    if(target>=0){
                        ferryCorridor=i=>banks.Allows(from,target,i);
                        aim=new RailIntent.Target(target==ResacaBanks.Calhoun?"calhoun-breakout":
                            target==RailIntent.LaysFerry?"lays-ferry":"resaca-wagon",target);
                    }
                }
            }else aim=policy.Decide(u.Name,army.Country,Own,Threat,Distance);
            if(aim==null||quietStock&&ferryCorridor==null)return;
            var objective=At(m,aim.Cell);
            int now=Utils.GetHeuristicDistance(origin,objective);
            if(now<=0)return;
            bool routeAware=army.Country==DepotBook.Union;
            var moves=new Dictionary<int,TileGO>();var steps=new List<RailIntent.Step>();
            foreach(var tileGO in __0.listOfpotentialTiles){
                var t=tileGO?.tile;
                if(!Passable(t)||ReferenceEquals(t,origin)||t.unreachable)continue;
                // Do not peek at occupants of non-visible hexes. Stock still
                // owns the reachable list, the final path and interruption.
                if(t.isVisible&&t.GroundUnit!=null)continue;
                int i=IdOf(t);
                if(ferryCorridor!=null&&aim.Cell==ResacaBanks.Calhoun&&
                    (from==ResacaBanks.Ferry||from==ResacaBanks.Wagon)&&!NeighborIds(origin).Contains(i))continue;
                if(moves.ContainsKey(i))continue;
                int remaining=Utils.GetHeuristicDistance(t,objective);
                if(!routeAware&&remaining>=now)continue;
                moves.Add(i,tileGO);
                steps.Add(new RailIntent.Step(i,remaining,t.MPCost,t.Railroad||t.Type=="Road",
                    t.isVisible&&t.IsVictoryPoint&&t.ownerPlayer?.isAtWarWithCurrentPlayer==true,EnemyNear(t,1)));
            }
            if(steps.Count==0||!steps.Any(s=>!s.Threatened))return;
            int chosen=routeAware?RoutePick(m,from,aim.Cell,steps,army,corridor:ferryCorridor):RailIntent.PickStep(now,steps);
            // An unworkable flank is optional, not a reason to stall. Only a
            // sustained formation retries the onward route; otherwise keep stock
            // repair/recovery rather than asking a depleted column to press on.
            if(chosen<0&&ferryCorridor==null&&routeAware&&aim.Id!="atlanta"&&
               aim.Id!="chattanooga"&&aim.Id!="ringgold"&&
               !Own(policy.Get("atlanta").Cell)&&u.SupplyPercentage>=70&&
               !policy.IsRailGuard(u.Name))
                chosen=RoutePick(m,from,policy.Get("atlanta").Cell,steps,army);
            if(chosen>=0&&moves.TryGetValue(chosen,out var step))__result=step;
        }catch(Exception e){
            suspended=true;__result=native;
            Debug.Log("Gates of Georgia operations goals disabled; native AI retained. "+e.Message);
        }
    }
}
