using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using TMPro;
using ANA.FieldFire;

public sealed class FieldFireMod : GameModification
{
    const string Id="ana.hexofsteel.chickamauga.battery-sight";
    const string Prefix="ANA - Chickamauga 1863 - ";
    static SightBoard survey;
    Harmony harmony;
    static readonly Dictionary<UnitGO,long> SupportInProgress = new Dictionary<UnitGO,long>();
    static long nextSupport;

    public FieldFireMod(Mod mod) : base(mod) {}

    public static bool ScenarioAllowed(string title,int x,int y) =>
        x==SightBoard.Columns && y==SightBoard.Rows &&
        (title==Prefix+"Union" || title==Prefix+"Confederate");

    public static SightBoard LoadSurvey(){
        using(var stream=typeof(FieldFireMod).Assembly.GetManifestResourceStream("Ana.FieldFire.Survey"))
        using(var reader=new StreamReader(stream))return new SightBoard(reader);
    }

    public static bool Blocks(string screen) => screen!="stock" && screen!="clear";

    public static string BatteryOrder(int distance,int range,bool moveOrFire,
        int pathsMoved,int hexesMoved,bool onTransport,int ammunition) {
        if(onTransport) return "guns are in transport";
        if(ammunition==0) return "no ammunition";
        if(distance<=0 || distance>range) return "target is outside battery range";
        if(moveOrFire && (pathsMoved>0 || hexesMoved>0)) return "guns are not deployed after moving";
        return "clear";
    }

    public static string Readiness(bool moveOrFire,bool committed,int pathsMoved,int hexesMoved) {
        if(!moveOrFire) return "ready";
        if(pathsMoved>0 || hexesMoved>0) return "moving";
        return committed ? "spent" : "ready";
    }

    public static bool CanReserveVolley(string readiness,bool pending,bool liveTarget)
        => readiness=="ready" && !pending && liveTarget;

    public override void OnModInitialization(Mod mod){
        if(harmony!=null)return;
        try{
            var a=AccessTools.Method(typeof(Unit),"CanAttackUnit",new[]{typeof(UnitGO),typeof(bool),typeof(bool)});
            var b=AccessTools.Method(typeof(UnitGO),"ShowPotentialTargets",Type.EmptyTypes);
            var c=AccessTools.Method(typeof(UnitGO),"AttackUnit",new[]{typeof(UnitGO),typeof(bool),typeof(bool),typeof(bool)});
            var d=AccessTools.Method(typeof(UnitGO),"CR_SupportAttackedUnit",new[]{typeof(UnitGO)});
            var reset=AccessTools.Method(typeof(Unit),"NextTurn",Type.EmptyTypes);
            if(reset?.ReturnType!=typeof(void) || a?.ReturnType!=typeof(bool) || b?.ReturnType!=typeof(void)
                || c?.ReturnType!=typeof(void) || d?.ReturnType!=typeof(IEnumerator)) {
                Log("no compatible combat hooks; base game kept.");
                return;
            }
            var hover=AccessTools.Method(typeof(HoverUnitUI),"Show",new[]{typeof(UnitGO)});
            var name=AccessTools.Field(typeof(HoverUnitUI),"_unitName_text");
            survey=LoadSurvey();
            harmony=new Harmony(Id);
            harmony.Patch(a,postfix:Hook(nameof(CanFire)));
            harmony.Patch(b,postfix:Hook(nameof(TargetList)));
            harmony.Patch(c,prefix:Hook(nameof(BeforeShot)));
            harmony.Patch(d,prefix:Hook(nameof(BeforeSupport)),postfix:Hook(nameof(AfterSupport)));
            harmony.Patch(reset,postfix:Hook(nameof(ClearVolleyAtTurnStart)));
            if(hover?.ReturnType==typeof(void) && name?.FieldType==typeof(TextMeshProUGUI))
                harmony.Patch(hover,postfix:Hook(nameof(ShowReadiness)));
            Log($"registered battery readiness and turn-reset hooks for {survey.Count} Chickamauga survey hexes.");
        }catch(Exception e){
            OnModUnloaded();
            Log("couldn't start, using native combat: "+e.Message);
        }
    }

    static HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(FieldFireMod),name);
    static void Log(string m)=>Debug.Log("ANA Field Fire: "+m);
    public override void OnModUnloaded(){
        harmony?.UnpatchAll(Id);
        harmony=null;
        survey=null;
        SupportInProgress.Clear();
    }
    static bool Scope(Unit unit) {
        if(survey==null || unit==null || unit.FilterType!="FilterArtillery" ||
            (unit.Country!="ANA Union"&&unit.Country!="ANA Confederacy"))return false;
        var data=GameData.Instance;
        var map=data?.map;
        return map!=null && !data.isPBEM && !data.offlinePBEM && !data.isFromMapEditor &&
            !MultiplayerManager.IsRealtimeMultiplayer() && ScenarioAllowed(map.ScenarioName,map.SizeX,map.SizeY);
    }
    static string ScreenFrom(UnitGO gun,Tile target){
        var start=gun?.tileGO?.tile;
        if(start==null || target==null || !Scope(gun.unit))return "stock";
        var u=gun.unit;
        // Native support eligibility measures from the defended hex, not this gun.
        // Recheck from the battery and use saved movement counters (including swaps).
        var order=BatteryOrder(Utils.GetHeuristicDistance(start,target),u.Range,u.MoveOrAttack,
            u.NumberOfTimesTheUnitMoved,u.NumberOfTilesMovedDuringCurrentTurn,u.IsOnBoat||u.IsTrain,u.CurrAmmo);
        if(Blocks(order)) return order;
        if(State(u)=="spent") return "battery already committed this round";
        return survey.FireScreen(start.PosX,start.PosY,target.PosX,target.PosY);
    }
    static string State(Unit u)=>Readiness(u.MoveOrAttack,u.HasMoved||u.HasAttacked,
        u.NumberOfTimesTheUnitMoved,u.NumberOfTilesMovedDuringCurrentTurn);

    static void ShowReadiness(UnitGO __0,TextMeshProUGUI ____unitName_text) {
        var u=__0?.unit;
        if(!Scope(u) || !u.MoveOrAttack || ____unitName_text==null ||
           __0.tileGO?.isInFogOfWar!=false || u.OwnerPlayer==null ||
           TurnManager.humanPlayer?.IsAlliedWith(u.OwnerPlayer)!=true) return;
        var state=State(u);
        string caption=u.CurrAmmo<=0 ? "Out of ammo" :
            state=="moving" ? "Relocating" : state=="spent" ? "Volley spent" : "In battery";
        if(SupportInProgress.ContainsKey(__0)) caption="Firing in support";
        ____unitName_text.text+=" · "+caption;
    }

    static void CanFire(Unit __instance,UnitGO __0,ref bool __result) {
        // Preserve every native restriction, including range, ammunition and stock fog.
        if(__result && Blocks(ScreenFrom(__instance?.unitGO,__0?.tileGO?.tile)))__result=false;
    }
    static void TargetList(UnitGO __instance){
        var unit=__instance?.unit;
        if(!Scope(unit)||unit.HasAttacked||unit.ActionPoints<=0||unit.CurrAmmo==0||unit.IsTrain||unit.IsDropable||
            MapGO.listOfTargetedUnit==null||MapGO.listOfTargetedUnit.Count==0)return;
        var rejected=new List<Vector3>();
        MapGO.listOfTargetedUnit.RemoveAll(g=>{
            var tile=g?.GetComponent<TileGO>()?.tile;
            if(tile==null||!Blocks(ScreenFrom(__instance,tile)))return false;
            rejected.Add(g.transform.position);
            return true;
        });
        // Remove precisely the visual targets we took out of the selection. No hidden
        // targets are added or revealed, and native valid-target graphics stay put.
        var targetParent=MapGO.instance?.targetsParent;
        if(rejected.Count==0||targetParent==null)return;
        foreach(var marker in targetParent.GetComponentsInChildren<TargetGO>(true)){
            var pos=marker.transform.position;
            foreach(var v in rejected){
                if(Math.Abs(pos.x-v.x)>.04f||Math.Abs(pos.y-v.y)>.04f)continue;
                marker.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(marker.gameObject);
                break;
            }
        }
    }
    static bool BeforeShot(UnitGO __instance,UnitGO __0){
        var reason=ScreenFrom(__instance,__0?.tileGO?.tile);
        if(!Blocks(reason) && SupportInProgress.ContainsKey(__instance)) reason="support volley in progress";
        if(!Blocks(reason))return true;
        if(__instance.targetedUnitGO==__0)__instance.targetedUnitGO=null;
        if(__instance.unit.OwnerPlayer?.IsComputer==false)
            UIManager.ShowMessage(reason=="ridge"||reason=="woods"||reason=="ridge and woods"
                ? "Battery's view is blocked by "+reason+"." : "Battery cannot fire: "+reason+".",2f);
        return false; // before sound, AP, ammo, attack animation or damage
    }
    static bool BeforeSupport(UnitGO __instance,UnitGO __0,ref IEnumerator __result,out long __state) {
        __state=0;
        var u=__instance?.unit;
        if(!Scope(u)) return true;
        bool targetAlive=__0?.tileGO?.tile!=null && __0.unit!=null && !__0.unit.IsDead && __0.unit.CurrHP>0;
        if(__instance.tileGO?.tile==null || __instance.isMoving || u.IsDead || u.CurrHP<=0) {
            __result=Nothing();
            return false;
        }
        if(!targetAlive || Blocks(ScreenFrom(__instance,__0.tileGO?.tile)) ||
           !CanReserveVolley(State(u),SupportInProgress.ContainsKey(__instance),targetAlive)) {
            __result=Nothing();
            return false;
        }
        // Reserve before the native coroutine first waits. Several hostile
        // actions can otherwise queue the same battery before it has fired.
        __state=++nextSupport;
        SupportInProgress.Add(__instance,__state);
        return true;
    }

    static void AfterSupport(UnitGO __instance,UnitGO __0,long __state,ref IEnumerator __result) {
        if(__state!=0) __result=GuardVolley(__instance,__0,__state,__result);
    }
    static void ClearVolleyAtTurnStart(Unit __instance) {
        if(Scope(__instance) && __instance.unitGO!=null) SupportInProgress.Remove(__instance.unitGO);
    }
    static bool OwnsVolley(UnitGO gun,long token) =>
        SupportInProgress.TryGetValue(gun,out var current) && current==token;

    static IEnumerator GuardVolley(UnitGO gun,UnitGO target,long token,IEnumerator native) {
        try {
            while (native!=null && gun!=null && target!=null && OwnsVolley(gun,token) &&
                   gun.unit!=null && target.unit!=null && !gun.unit.IsDead && !target.unit.IsDead &&
                   !gun.isMoving && gun.tileGO?.tile!=null && target.tileGO?.tile!=null &&
                   gun.unit.CurrHP>0 && target.unit.CurrHP>0 && Scope(gun.unit) &&
                   !Blocks(ScreenFrom(gun,target.tileGO?.tile)) && native.MoveNext())
                yield return native.Current;
            // Native Attack sets HasMoved for MoveOrAttack artillery.
            // Support clears HasAttacked, not HasMoved, so the commitment
            // remains authoritative across subsequent attacks and saves.
        } finally {
            try { (native as IDisposable)?.Dispose(); }
            finally { if(OwnsVolley(gun,token)) SupportInProgress.Remove(gun); }
        }
    }

    static IEnumerator Nothing(){yield break;}
}
