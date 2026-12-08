using System;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

// The shipped Atlanta map deliberately disables purchases. Reopen only its
// pontoon catalog, not the standard WWII or Confederate reinforcement shop.
internal sealed class GatesPontoonStoreMod {
    const string PatchId="ana.hexofsteel.atlanta.pontoon-store.1";
    const string Federal="GOG Federal Pontoon Train [us-pontoons]";
    const string Confederate="GOG Confederate Pontoon Train [cs-pontoons]";
    Harmony h;
    [ThreadStatic] static bool filtering;
    public void Start(){
        try {
            var map=AccessTools.PropertyGetter(typeof(Map),"DisablePurchases");
            var populate=AccessTools.Method(typeof(StoreGO),"PopulateAllUnitSlots",Type.EmptyTypes);
            var enter=AccessTools.Method(typeof(StoreGO),"OpenPanelInPurchaseMode",Type.EmptyTypes);
            var available=AccessTools.Method(typeof(Unit),"IsAvailable",new[]{typeof(Player)});
            var purchase=AccessTools.Method(typeof(Player),"PurchaseUnit",new[]{typeof(Unit),typeof(bool)});
            if(map?.ReturnType!=typeof(bool)||populate?.ReturnType!=typeof(void)||enter?.ReturnType!=typeof(void)||
               available?.ReturnType!=typeof(bool)||purchase?.ReturnType!=typeof(void))
                throw new MissingMethodException("Native pontoon procurement hooks changed");
            h=new Harmony(PatchId);
            HarmonyMethod M(string n)=>new HarmonyMethod(typeof(GatesPontoonStoreMod),n);
            h.Patch(populate,prefix:M(nameof(EnterFilter)),finalizer:M(nameof(LeaveFilter)));
            h.Patch(enter,postfix:M(nameof(FocusBuilding)));
            h.Patch(available,prefix:M(nameof(FilterOtherUnits)));
            h.Patch(purchase,prefix:M(nameof(GuardPurchase)));
            // Enable last; if a hook fails, rollback leaves the stock restriction.
            h.Patch(map,postfix:M(nameof(EnablePontoonShop)));
        }catch(Exception e){Stop();Debug.Log("Atlanta pontoon procurement remains closed: "+e.Message);}
    }
    public void Stop(){h?.UnpatchAll(PatchId);h=null;filtering=false;}
    static bool Active(Map m){
        var d=GameData.Instance;
        return d!=null&&m!=null&&ReferenceEquals(d.map,m)&&m.SizeX==120&&m.SizeY==67&&
            (m.ScenarioName=="GOG - Atlanta 1864 - Campaign Return Preview - Union"||
             m.ScenarioName=="GOG - Atlanta 1864 - Campaign Return Preview - Confederate")&&
            !d.isPBEM&&!d.offlinePBEM&&!d.isFromMapEditor&&!MultiplayerManager.IsRealtimeMultiplayer();
    }
    static bool IsOwnPontoon(Unit u,Player p)=>u!=null&&p!=null&&u.Country==p.Country&&
        u.IsPontoonBridge&&u.BuiltByEngineers&&!u.IsEngineers&&
        ((p.Country=="GOG Union"&&u.Name==Federal)||(p.Country=="GOG Confederacy"&&u.Name==Confederate));
    static void EnablePontoonShop(Map __instance,ref bool __result){if(__result&&Active(__instance)&&TurnManager.currPlayer?.IsComputer!=true)__result=false;}
    static void FocusBuilding(StoreGO __instance){if(Active(GameData.Instance?.map))__instance.SelectFilter("FilterBuilding");}
    static void EnterFilter(StoreGO __instance,out bool __state){
        __state=filtering;filtering=!__instance.upgradeMode&&Active(GameData.Instance?.map);
    }
    static Exception LeaveFilter(bool __state,Exception __exception){filtering=__state;return __exception;}
    static bool FilterOtherUnits(Unit __instance,Player __0,ref bool __result){
        if(!filtering||IsOwnPontoon(__instance,__0))return true;__result=false;return false;
    }
    static bool GuardPurchase(Player __instance,Unit __0){
        if(!Active(GameData.Instance?.map))return true;
        if(!IsOwnPontoon(__0,__instance))return false;
        return __0.MaxPurchaseTime>0&&
            (!__instance.PurchasedUnits.TryGetValue(__0.Name,out int count)||count<__0.MaxPurchaseTime);
    }
}
