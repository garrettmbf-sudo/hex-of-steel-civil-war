using System;
using System.Reflection;
using GatesOfGeorgia;
using HarmonyLib;
using UnityEngine;

internal sealed class GatesTerrainMod {
    const string Id="ana.hexofsteel.atlanta.cover.1";
    Harmony harmony;
    public void Start() {
        if(harmony!=null)return;
        try {
            var seam=AccessTools.Method(typeof(Unit),"ApplyTerrainDamageModifier",new[]{typeof(BattleContext)});
            if(seam?.ReturnType!=typeof(void))throw new MissingMethodException("Unit terrain calculation changed");
            harmony=new Harmony(Id);
            harmony.Patch(seam,postfix:new HarmonyMethod(typeof(GatesTerrainMod),nameof(AfterStock)));
        }catch(Exception e){
            Stop();Debug.Log("Gates of Georgia: infantry terrain correction unavailable; stock combat kept. "+e.Message);
        }
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;}
    static bool GOG(Unit u)=>u!=null&&u.Name?.StartsWith("GOG ",StringComparison.Ordinal)==true&&
        (u.Country=="GOG Union"||u.Country=="GOG Confederacy");
    static void AfterStock(Unit __instance,BattleContext __0){
        // The pinned SDK skips the native tile cover calculation when Type
        // is Infantry on both sides. Others already get their stock behavior.
        if(__0==null||__0.IsRetaliation||__0.IsSupportiveFire||
           __instance.Type!="Infantry"||__instance.FilterType!="FilterInfantry"||
           __instance.IsPartisans||__instance.IsCavalry||__instance.IsOnBoat||
           __instance.IsTrain||__instance.IsCommander||!GOG(__instance))return;
        var target=__0.TargetUnit;
        if(!GOG(target)||target.Type!="Infantry"||target.IsOnBoat||target.IsTrain||target.Country==__instance.Country)return;
        var go=target.unitGO;
        var tile=go==null||go.tileGO==null?null:go.tileGO.tile;
        if(tile==null||!TerrainCover.Accepts(tile.Name,tile.DamageModificator))return;
        var d=GameData.Instance;var m=d?.map;
        if(m==null||!EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,
          d.isPBEM||d.offlinePBEM,MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor))return;
        // If a later engine build or another patch has already accounted for
        // defending terrain, do not apply a second deduction.
        if(__instance.terrainBreakdown!=0)return;
        int loss=TerrainCover.Loss(__instance.FinalDamage,tile.Name,tile.DamageModificator);
        __instance.FinalDamage-=loss;
        __instance.terrainBreakdown-=loss;
    }
}
