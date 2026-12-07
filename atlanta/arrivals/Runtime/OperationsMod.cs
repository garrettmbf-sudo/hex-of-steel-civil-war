using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

internal sealed class GatesOperationsMod {
    const string Id="ana.hexofsteel.atlanta.operations.1";
    static RailIntent policy;
    static bool suspended;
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
            suspended=false;
            harmony=new Harmony(Id);
            harmony.Patch(original,postfix:new HarmonyMethod(typeof(GatesOperationsMod),nameof(Suggest)){
                priority=Priority.Last
            });
            Debug.Log("Gates of Georgia: bounded operations objectives initialized.");
        }catch(Exception e){
            Stop();Debug.Log("Gates of Georgia: native AI kept; operations goals unavailable. "+e.Message);
        }
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;policy=null;suspended=false;}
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
    static void Suggest(UnitGO __0,ref TileGO __result,bool ____goingForRepair,
        bool ____ignoreOrder,TileGO ____VPGOfromNeighbourGoal) {
        var native=__result;
        var army=TurnManager.currPlayer;
        var u=__0?.unit;var origin=__0?.tileGO?.tile;
        // Only assigned AI infantry. Never resurrect a null or stay-put native
        // order, interfere with a planned swap, or touch another unit class.
        if(native==null||origin==null||native==__0.tileGO||u==null||
           army==null||!army.IsComputer||u.OwnerPlayer!=army||
           u.IsDead||u.IsReserve||u.IsTrain||u.IsOnBoat||u.IsCommander||
           u.IsEngineers||u.IsRecon||u.FilterType!="FilterInfantry")return;
        var m=Active();if(m==null||!policy.Assigned(u.Name,army.Country))return;
        try {
            bool tactical=EnemyNear(origin,2);
            var old=native.tile;
            bool immediate=old!=null&&old.IsVictoryPoint&&old.isVisible&&
                old.ownerPlayer?.isAtWarWithCurrentPlayer==true&&Utils.GetHeuristicDistance(origin,old)<=2;
            if(!RailIntent.MayChange(true,____goingForRepair,____ignoreOrder||
                 ____VPGOfromNeighbourGoal!=null||u.shouldPerformDirectSwap||u.HasAttacked,
                 tactical,immediate,__0.listOfpotentialTiles?.Count>0,
                 Convert.ToInt32(u.GetHPPercent(false)*100),u.CurrAmmo,(int)u.CurrMP,(int)u.SupplyPercentage))return;
            var aim=policy.Decide(u.Name,army.Country,i=>Owner(At(m,i))==army.Country,
                i=>EnemyNear(At(m,i),3),i=>Utils.GetHeuristicDistance(origin,At(m,i)));
            if(aim==null)return;
            var objective=At(m,aim.Cell);
            int now=Utils.GetHeuristicDistance(origin,objective);
            if(now<=0)return;
            var moves=new Dictionary<int,TileGO>();var steps=new List<RailIntent.Step>();
            foreach(var tileGO in __0.listOfpotentialTiles){
                var t=tileGO?.tile;
                if(!Passable(t)||ReferenceEquals(t,origin)||t.unreachable)continue;
                // Do not peek at occupants of non-visible hexes. Stock still
                // owns the reachable list, the final path and interruption.
                if(t.isVisible&&t.GroundUnit!=null)continue;
                int i=IdOf(t);
                if(moves.ContainsKey(i))continue;
                int remaining=Utils.GetHeuristicDistance(t,objective);
                if(remaining>=now)continue;
                moves.Add(i,tileGO);
                steps.Add(new RailIntent.Step(i,remaining,t.MPCost,t.Railroad||t.Type=="Road",
                    t.isVisible&&t.IsVictoryPoint&&t.ownerPlayer?.isAtWarWithCurrentPlayer==true,EnemyNear(t,1)));
            }
            int chosen=RailIntent.PickStep(now,steps);
            if(chosen>=0&&moves.TryGetValue(chosen,out var step))__result=step;
        }catch(Exception e){
            suspended=true;__result=native;
            Debug.Log("Gates of Georgia operations goals disabled; native AI retained. "+e.Message);
        }
    }
}


