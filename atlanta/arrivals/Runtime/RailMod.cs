using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

internal sealed class GatesRailMod {
    const string Id="ana.hexofsteel.atlanta.railsupply.1";
    const string Record="GOG Ledger: Rail Depot Reserves / 1";
    static DepotBook table;
    static EntryRules routes;
    static WeakReference<Map> previousMap;
    static DepotBook.Ledger cached;
    static bool suspended;
    sealed class RailTrace {
        public Map Board;
        public HashSet<int> Union, Confederate;
    }
    [ThreadStatic] static RailTrace currentTrace;
    Harmony harmony;
    static MethodInfo Method(Type t,string n,Type result){
        var m=AccessTools.Method(t,n,Type.EmptyTypes);
        if(m?.ReturnType!=result)throw new MissingMethodException(t.Name,n);
        return m;
    }
    static HarmonyMethod Patch(string n)=>new HarmonyMethod(typeof(GatesRailMod),n);
    static StreamReader Resource(string name)=>new StreamReader(typeof(GatesRailMod).Assembly.GetManifestResourceStream(name));
    public void Start(){
        if(harmony!=null)return;
        try {
            var turn=Method(typeof(TurnManager),"ProcessEvents",typeof(void));
            var output=Method(typeof(Tile),"GetSuppliesOutput",typeof(float));
            using(var r=Resource("GatesOfGeorgia.Arrivals"))routes=new EntryRules(r);
            using(var r=Resource("GatesOfGeorgia.Depots"))table=new DepotBook(r);
            harmony=new Harmony(Id);
            harmony.Patch(turn,prefix:Patch(nameof(Dawn)));
            harmony.Patch(output,postfix:Patch(nameof(Throttle)));
            // Compute at most once per side inside a synchronous native trace.
            // Do not carry the result across actions, players, or save loads.
            try{
                var trace=AccessTools.Method(typeof(UnitGO),"CalculateSupplyRoute",new[]{typeof(bool)});
                if(trace?.ReturnType!=typeof(void))throw new MissingMethodException("Supply trace hook changed");
                harmony.Patch(trace,prefix:Patch(nameof(BeginTrace)),finalizer:Patch(nameof(EndTrace)));
            }catch(Exception e){Debug.Log("Atlanta live rail checks will run without trace reuse: "+e.Message);}
            Debug.Log("Gates of Georgia: rail-fed depots ready.");
        }catch(Exception e){
            Stop();Debug.Log("Gates of Georgia depot rules not loaded; stock supply unchanged. "+e.Message);
        }
    }
    public void Stop(){
        harmony?.UnpatchAll(Id);harmony=null;routes=null;table=null;
        previousMap=null;cached=null;suspended=false;currentTrace=null;
    }
    static Map Active(){
        var d=GameData.Instance;var m=d?.map;
        return routes!=null&&table!=null&&m!=null&&EntryRules.IsRailScenario(m.ScenarioName)
           &&EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,d.isPBEM||d.offlinePBEM,
                 MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor)
           &&PlayerSettings.Instance.ComplexSupplies?m:null;
    }
    static Tile At(Map m,int i)=>m.TilesTable[i/EntryRules.Height,i%EntryRules.Height];
    static string Owner(Tile t)=>t==null?null:
        (t.IsVictoryPoint?t.ownerPlayer?.Country:t.terrainOwner?.Country)??t.terrainOwner?.Country??t.ownerPlayer?.Country;
    static bool Pass(Tile t,string side)=>t!=null&&t.Railroad&&!t.IsBridgeDestroyed&&
        t.Type!="Sea"&&(t.Type!="River"||t.Bridge)&&Owner(t)==side&&
        (t.GroundUnit==null||t.GroundUnit.IsDead||t.GroundUnit.Country==side);
    static void BeginTrace(out RailTrace __state){
        __state=currentTrace;
        var m=Active();
        currentTrace=m==null?null:new RailTrace{Board=m};
    }
    static Exception EndTrace(RailTrace __state,Exception __exception){
        currentTrace=__state;
        return __exception;
    }
    static HashSet<int> FedDepots(Map m,string side)=>
        routes.Connected(table.Sources(side),i=>Pass(At(m,i),side),(a,b)=>true);
    static bool LiveFeed(Map m,int id,string side){
        if(DepotBook.Side(side)=='-')return false;
        var trace=currentTrace;
        if(trace==null||!ReferenceEquals(trace.Board,m))return FedDepots(m,side).Contains(id);
        if(side==DepotBook.Union){
            if(trace.Union==null)trace.Union=FedDepots(m,side);
            return trace.Union.Contains(id);
        }
        if(trace.Confederate==null)trace.Confederate=FedDepots(m,side);
        return trace.Confederate.Contains(id);
    }
    static bool IsDepot(Map m,DepotBook.Depot entry){
        var t=At(m,entry.Id);return t!=null&&t.IsVictoryPoint&&t.IsReinforcementTile&&t.CityName==entry.Name;
    }
    static Event ReadMarker(Map m)=>m.Events?.FirstOrDefault(e=>e?.Name==Record);
    static void Read(Map m) {
        if(previousMap!=null&&previousMap.TryGetTarget(out var old)&&ReferenceEquals(m,old))return;
        previousMap=new WeakReference<Map>(m);cached=null;suspended=false;
        if(table.Depots.Any(d=>!IsDepot(m,d))){suspended=true;return;}
        var entry=ReadMarker(m);
        if(entry==null)return;
        if(entry.EventActions?.Count!=1||entry.EventActions[0]?.Type!=ActionTypes.SHOW_MESSAGE
             ||(cached=table.Decode(entry.EventActions[0].MessageText))==null||cached.Day>Math.Max(1,m.turnCount)){
            suspended=true;cached=null;
        }
    }
    static void Dawn(){
        var m=Active();if(m?.Events==null||m.turnCount<1||m.turnCount>EntryRules.Limit)return;
        Read(m);if(suspended||cached?.Day>=m.turnCount)return;
        try{
            var previous=cached;
            var union=FedDepots(m,DepotBook.Union);
            var csa=FedDepots(m,DepotBook.Confederate);
            var next=table.Advance(previous,m.turnCount,i=>Owner(At(m,i)),(i,side)=>
                side==DepotBook.Union?union.Contains(i):csa.Contains(i));
            var marker=ReadMarker(m);
            if(marker==null) {
                marker=new Event(m.GetNewEventID()){
                    Name=Record,Chance=100,MaxExecutions=1,ExecutionsLeft=1,
                    CheckTurnCount=short.MaxValue,DontCheckBeforeTurnCount=short.MaxValue,
                    CheckDate=new DateTime(9999,1,1),
                };
                marker.SetCheckType(CheckTypes.TURN_COUNT);
                marker.EventActions.Add(new EventAction{Type=ActionTypes.SHOW_MESSAGE});
                m.Events.Add(marker);
            }
            marker.EventActions[0].MessageText=next.Encode();
            cached=next;
            // Reports refer only to the player's own depots and never identify enemies.
            string player=TurnManager.humanPlayer?.Country;
            if(previous!=null&&UIManager.instance!=null&&DepotBook.Side(player)!='-'){
                var changed=table.Depots.Where(e=>Owner(At(m,e.Id))==player&&
                  (previous.At(e.Id).Fed!=next.At(e.Id).Fed||previous.At(e.Id).Factor!=next.At(e.Id).Factor))
                  .OrderBy(e=>e.Name=="Atlanta"?0:e.Name=="Chattanooga"?1:2).Take(4)
                  .Select(e=>$"{e.Name}: {(next.At(e.Id).Fed?"rail open":"rail cut")}, {next.At(e.Id).Reserve}/6 stores").ToArray();
                if(changed.Length!=0)UIManager.ShowMessage("Quartermaster: "+string.Join(" | ",changed),5f);
            }
        }catch(Exception e){
            suspended=true;cached=null;Debug.Log("Gates depot rules suspended for this scenario: "+e.Message);
        }
    }
    static void Throttle(Tile __instance,ref float __result){
        if(__result<=0||__instance==null||!__instance.IsVictoryPoint||!__instance.IsReinforcementTile)return;
        var m=Active();if(m==null)return;
        Read(m);if(cached==null||suspended)return;
        var entry=table.Find(__instance.PosX*EntryRules.Height+__instance.PosY);
        if(entry==null||entry.Name!=__instance.CityName||!ReferenceEquals(At(m,entry.Id),__instance))return;
        // Do not take away stock supply carried by separate mobile supply units.
        var unit=__instance.GroundUnit;
        if(unit!=null&&unit.IsSupplyDepot&&unit.OwnerPlayer?.isAlliedWithGivenPlayer==true)return;
        var stock=cached.At(entry.Id);
        string owner=Owner(__instance);
        // Only a full, already-owned depot can change rate with a live link.
        // Captured stores, empty depots and partially filled depots use the
        // existing rules. This also keeps those cases out of route evaluation.
        bool live=stock.Reserve==DepotBook.Capacity&&stock.Owner==DepotBook.Side(owner)&&LiveFeed(m,entry.Id,owner);
        __result*=stock.ForCurrentOwner(owner,live);
    }
}
