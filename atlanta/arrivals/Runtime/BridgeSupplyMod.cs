using System;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

internal sealed class GatesBridgeSupplyMod {
    const string Id="ana.hexofsteel.atlanta.bridge-supply.1";
    Harmony harmony;
    [ThreadStatic] static UnitGO probingUnit;
    [ThreadStatic] static Tile probingSite;

    public void Start(){
        try{
            var ui=AccessTools.Method(typeof(UIManager),"BlowUpRepairBridge",Type.EmptyTypes);
            var ai=AccessTools.Method(typeof(AI),"RepairOrBlowupBridge",new[]{typeof(UnitGO)});
            var cost=AccessTools.Method(typeof(UnitGO),"GetSupplyRouteTilePenalty",new[]{typeof(Tile)});
            var source=AccessTools.Method(typeof(Tile),"IsValidSupplySource",Type.EmptyTypes);
            if(ui?.ReturnType!=typeof(void)||ai?.ReturnType!=typeof(void)||
               cost?.ReturnType!=typeof(int)||source?.ReturnType!=typeof(bool))
                throw new MissingMethodException("Native bridge or supply hook changed");
            harmony=new Harmony(Id);
            harmony.Patch(ui,prefix:Hook(nameof(PlayerBridge)));
            harmony.Patch(ai,prefix:Hook(nameof(AiBridge)));
            harmony.Patch(cost,prefix:Hook(nameof(WorksiteStart)));
            harmony.Patch(source,postfix:Hook(nameof(NotOwnSource)));
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia bridge supply checks unavailable: "+e.Message);}
    }
    static HarmonyMethod Hook(string n)=>new HarmonyMethod(typeof(GatesBridgeSupplyMod),n);
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;probingSite=null;probingUnit=null;}
    static bool Active(){
        var d=GameData.Instance;var m=d?.map;
        return m!=null&&EntryRules.IsRailScenario(m.ScenarioName)&&
            EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,d.isPBEM||d.offlinePBEM,
               MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor)&&
            m.TilesTable[38,25]?.Name?.StartsWith("GOG Resaca Wagon Bridge",StringComparison.Ordinal)==true;
    }
    static bool PlayerBridge()=>Permit(MapGO.selectedUnitGO,true);
    static bool AiBridge(UnitGO __0)=>Permit(__0,false);
    static bool Permit(UnitGO go,bool tell){
        var u=go?.unit;var t=go?.tileGO?.tile;
        if(u==null||t==null||!t.Bridge||!t.IsBridgeDestroyed||!u.IsEngineers||!Active())return true;
        if(Array.IndexOf(EngineeringRules.Crossings,t.PosX*EntryRules.Height+t.PosY)<0)return true;
        if(u.ActionPoints<=0||u.IsDead||u.OwnerPlayer==null)return true; // native rejection
        if(EngineeringRules.IsDetail(u.Name,u.Country)&&HasSupply(go,t))return true;
        if(tell&&UIManager.instance!=null)
            UIManager.ShowMessage("Bridge work needs a named engineer, stores on hand and a supply route at 35% or better.",3.5f);
        return false;
    }
    static bool HasSupply(UnitGO go,Tile worksite){
        var u=go.unit;
        if(u.CurrAutonomy<=0||probingSite!=null)return false;
        float prior=u.SupplyPercentage;var saved=go.supplyLine;
        probingUnit=go; probingSite=worksite;
        try{
            go.supplyLine=null;
            go.CalculateSupplyRoute(false);
            var path=go.supplyLine;
            bool bank=path!=null&&path.Count>1&&ReferenceEquals(path[0]?.tile,worksite)&&
                path[1]?.tile is Tile approach&&!approach.IsBridgeDestroyed;
            return BridgeSupplyRules.Allows(u.CurrAutonomy,u.SupplyPercentage,bank,PlayerSettings.Instance.ComplexSupplies);
        }catch(Exception e){Debug.Log("Atlanta engineer supply trace failed: "+e.Message);return false;}
        finally{probingUnit=null;probingSite=null;u.SupplyPercentage=prior;go.supplyLine=saved;}
    }
    // Only seed the engineer's otherwise-closed worksite in this one
    // synchronous trace. Other units and all intervening bridges stay closed.
    static bool WorksiteStart(UnitGO __instance,Tile __0,ref int __result){
        if(probingSite==null||!ReferenceEquals(__instance,probingUnit)||!ReferenceEquals(__0,probingSite)||
           __0.enumType!=TileTypes.PLAIN)return true;
        __result=Math.Max(1,(int)__0.MPCost);
        return false;
    }
    static void NotOwnSource(Tile __instance,ref bool __result){
        if(probingSite!=null&&ReferenceEquals(__instance,probingSite))__result=false;
    }
}
