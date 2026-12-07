using System;
using GatesOfGeorgia;
using HarmonyLib;
using UnityEngine;

internal sealed class GatesEngineerPathMod {
    const string Id="ana.hexofsteel.atlanta.engineer-terminal.1";
    Harmony harmony;
    public void Start(){
        try{
            var path=AccessTools.Method(typeof(UnitGO),"GetPathToTile",new[]{typeof(Tile),typeof(bool),typeof(bool)});
            if(path?.ReturnType!=typeof(void))throw new MissingMethodException("Native destination path solver");
            harmony=new Harmony(Id);
            harmony.Patch(path,prefix:new HarmonyMethod(typeof(GatesEngineerPathMod),nameof(Terminal)),
                finalizer:new HarmonyMethod(typeof(GatesEngineerPathMod),nameof(Restore)));
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia: bridge worksite path fix unavailable. "+e.Message);}
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;}
    static void Terminal(UnitGO __instance,Tile __0,out Tile __state){
        __state=null;
        var u=__instance?.unit;
        if(u==null||!u.IsEngineers||u.IsDead||u.IsTrain||u.IsOnBoat||
            __0==null||__0.tileGO==null||__instance.tileGO==null||__instance.tileGO.tile==__0)return;
        var d=GameData.Instance;var m=d?.map;
        if(m==null||!EntryRules.IsRailScenario(m.ScenarioName)||
            !EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,
                d.isPBEM||d.offlinePBEM,MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor))return;
        int id=__0.PosX*EntryRules.Height+__0.PosY;
        if(!EngineeringRules.NeedsTerminalException(u.Name,u.Country,id,__0.Bridge,__0.IsBridgeDestroyed,
            __0.enumType==TileTypes.PLAIN,__instance.listOfpotentialTiles?.Contains(__0.tileGO)==true))return;
        // Stock highlights this as an engineer worksite, then its separate
        // A* solver rejects all broken spans unless the unit can cross rivers.
        // Make only the exact listed DESTINATION visible to this synchronous
        // query, stopping the search there. Do not grant amphibious capability.
        __state=__0;__0.IsBridgeDestroyed=false;
    }
    static Exception Restore(Tile __state,Exception __exception){
        if(__state!=null)__state.IsBridgeDestroyed=true;
        return __exception;
    }
}
