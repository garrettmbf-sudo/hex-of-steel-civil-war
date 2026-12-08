using System;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

internal sealed class GatesRailLoadMod {
    const string Id="ana.hexofsteel.atlanta.rail-refresh.1";
    Harmony harmony;
    public void Start(){
        if(harmony!=null)return;
        try{
            var refresh=AccessTools.Method(typeof(Utils),"UpdateTilesData",new[]{typeof(bool)});
            if(refresh?.ReturnType!=typeof(void))throw new MissingMethodException("Native tile refresh changed");
            harmony=new Harmony(Id);
            var type=typeof(GatesRailLoadMod);
            harmony.Patch(refresh,prefix:new HarmonyMethod(type,nameof(BeforeRefresh)){priority=Priority.First},
                finalizer:new HarmonyMethod(type,nameof(AfterRefresh)){priority=Priority.Last});
        }catch(Exception e){
            Stop();Debug.Log("Gates of Georgia: rail refresh protection unavailable: "+e.Message);
        }
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;}
    static void BeforeRefresh(bool __0,out RailLoadState<Tile> __state){
        __state=null;
        var d=GameData.Instance;var m=d?.map;
        if(!__0||m?.TilesTable==null||!EntryRules.IsRailScenario(m.ScenarioName)||
           !EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,d.isPBEM||d.offlinePBEM,
               MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor))return;
        var table=m.TilesTable;
        if(table.GetLength(0)!=m.SizeX||table.GetLength(1)!=m.SizeY)return;
        __state=RailLoadState<Tile>.Capture(System.Linq.Enumerable.Cast<Tile>(table),t=>t.Railroad);
    }
    static Exception AfterRefresh(RailLoadState<Tile> __state,Exception __exception){
        int changed=__state?.Restore(t=>t.Railroad,(t,b)=>t.Railroad=b)??0;
        if(changed!=0)Debug.Log("Gates of Georgia: preserved saved rail state on "+changed+" refreshed hexes.");
        return __exception;
    }
}
