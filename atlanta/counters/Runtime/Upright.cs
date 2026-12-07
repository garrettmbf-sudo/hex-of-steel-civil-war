using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

public sealed class GatesCounters : GameModification {
    const string PatchId="ana.hexofsteel.atlanta.printed-counters.1";
    const string Prefix="GOG - Atlanta 1864 - Campaign Return Preview - ";
    static readonly HashSet<UnitGO> edited=new HashSet<UnitGO>();
    Harmony patch;
    public GatesCounters(Mod mod):base(mod){}
    public static bool LocalMatch(string title,int x,int y,bool pbem,bool realtime,bool editor,bool nato) =>
      x==120&&y==67&&!pbem&&!realtime&&!editor&&!nato&&(title==Prefix+"Union"||title==Prefix+"Confederate");
    public override void OnModInitialization(Mod mod){
        if(patch!=null)return;
        try{
            var hook=AccessTools.Method(typeof(UnitGO),"SetUnitRotation",Type.EmptyTypes);
            if(hook?.ReturnType!=typeof(void))throw new MissingMethodException("Native unit rotation unavailable");
            patch=new Harmony(PatchId);
            patch.Patch(hook,postfix:new HarmonyMethod(typeof(GatesCounters),nameof(AfterRotation)){priority=Priority.Last});
        }catch(Exception e){OnModUnloaded();Debug.Log("Gates of Georgia counters: native rotation kept. "+e.Message);}
    }
    public override void OnModUnloaded(){
        patch?.UnpatchAll(PatchId);patch=null;
        foreach(var u in edited)if(u!=null&&u.unit!=null&&u.unitSprite!=null)u.SetUnitRotation();
        edited.Clear();
    }
    static void AfterRotation(UnitGO __instance){
        var data=GameData.Instance;var map=data?.map;
        if(map==null||__instance?.unitSprite==null||__instance.unit?.IsTrain==true||__instance.unit?.IsOnBoat==true||__instance.unit?.Name?.StartsWith("GOG ",StringComparison.Ordinal)!=true||
           !LocalMatch(map.ScenarioName,map.SizeX,map.SizeY,data.isPBEM||data.offlinePBEM,
                 MultiplayerManager.IsRealtimeMultiplayer(),data.isFromMapEditor,UIManager.isNATO))return;
        // Printed insignia should remain upright. Do not touch stored facing,
        // the game object, hitbox, strength readout, fog or combat logic.
        __instance.unitSprite.transform.rotation=Quaternion.identity;
        if(edited.Count>80)edited.RemoveWhere(u=>u==null);
        edited.Add(__instance);
    }
}
