using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using GatesOfGeorgia;
using HarmonyLib;
using UnityEngine;

internal sealed class GatesObservationMod {
    const string Id="ana.hexofsteel.atlanta.observation.1";
    static Observation grid;
    Harmony harmony;
    public void Start(){
        if(harmony!=null)return;
        try{
            using(var s=typeof(GatesObservationMod).Assembly.GetManifestResourceStream("GatesOfGeorgia.Observation"))
            using(var reader=new StreamReader(s))grid=new Observation(reader);
            var go=typeof(UnitGO);var unit=typeof(Unit);
            var u=AccessTools.Method(unit,"CanAttackUnit",new[]{go,typeof(bool),typeof(bool)});
            var fire=AccessTools.Method(go,"AttackUnit",new[]{go,typeof(bool),typeof(bool),typeof(bool)});
            var support=AccessTools.Method(go,"CR_SupportAttackedUnit",new[]{go});
            var targets=AccessTools.Method(go,"ShowPotentialTargets",Type.EmptyTypes);
            var ai=AccessTools.Method(typeof(AI),"CanDealDamage",new[]{go});
            if(u?.ReturnType!=typeof(bool)||fire?.ReturnType!=typeof(void)||support?.ReturnType!=typeof(IEnumerator)||
               targets?.ReturnType!=typeof(void)||ai?.ReturnType!=typeof(bool))
                throw new MissingMethodException("Stock attack, support, targeting or AI contract changed");
            harmony=new Harmony(Id);
            HarmonyMethod P(string name)=>new HarmonyMethod(typeof(GatesObservationMod),name);
            harmony.Patch(u,postfix:P(nameof(Eligibility)));
            harmony.Patch(fire,prefix:P(nameof(Direct)));
            harmony.Patch(support,prefix:P(nameof(Support)));
            harmony.Patch(targets,transpiler:P(nameof(Targets)));
            harmony.Patch(ai,prefix:P(nameof(StockThreat)));
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia: native artillery kept; observation unavailable. "+e.Message);}
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;grid=null;}
    static bool Battery(Unit u)=>u!=null&&u.Type=="Artillery"&&u.FilterType=="FilterArtillery"&&
        u.Name?.StartsWith("GOG ",StringComparison.Ordinal)==true&&
        (u.Country=="GOG Union"||u.Country=="GOG Confederacy");
    static bool Active(Unit u){
        if(!Battery(u)||grid==null)return false;
        var d=GameData.Instance;var m=d?.map;
        return m!=null&&EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,
            d.isPBEM||d.offlinePBEM,MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor);
    }
    static Tile Ground(UnitGO u)=>u==null||u.tileGO==null?null:u.tileGO.tile;
    static bool Clear(UnitGO u,Tile target,bool spotting){
        var src=Ground(u);
        return src!=null&&target!=null&&
            (!spotting||!GameData.Instance.gameSettings.fogOfWarON||target.isVisible)&&
            grid.CanSee(src.PosX,src.PosY,target.PosX,target.PosY,u.unit.Range);
    }
    static bool Direct(UnitGO __instance,UnitGO __0)=>!Active(__instance?.unit)||Clear(__instance,Ground(__0),true);
    static void Eligibility(Unit __instance,UnitGO __0,bool __1,bool __2,ref bool __result){
        if(__result&&Active(__instance))__result=Clear(__instance.unitGO,Ground(__0),!__1&&!__2);
    }
    static IEnumerator Empty(){yield break;}
    static bool Support(UnitGO __instance,UnitGO __0,ref IEnumerator __result){
        // A unit already attacking a friendly formation is a known contact.
        // Do not gate defensive support on the *attacker's* fog map.
        if(!Active(__instance?.unit)||Clear(__instance,Ground(__0),false))return true;
        __result=Empty();return false;
    }
    static bool StockThreat(UnitGO __0, ref bool __result){
        if(!Active(__0?.unit))return true;
        var src=Ground(__0);
        if(src!=null)foreach(var t in Utils.GetAllTilesInRadiusAround(src, __0.unit.Range)){
            if(Clear(__0,t,true)&&t.GroundUnit is Unit enemy&&!enemy.IsDead&&enemy.OwnerPlayer!=null&&
                __0.unit.OwnerPlayer?.IsAtWarWith(enemy.OwnerPlayer)==true)return true;
        }
        // Stock special-cases artillery even when potential damage is zero.
        // A blocked target must not convince the AI that this battery can fire.
        __result=false;return false;
    }
    static void AddVisibleTarget(List<GameObject> list,GameObject target,UnitGO source){
        if(!Active(source?.unit)||Clear(source,target==null?null:target.GetComponent<TileGO>()?.tile,true))list.Add(target);
    }
    static IEnumerable<CodeInstruction> Targets(IEnumerable<CodeInstruction> input){
        var add=AccessTools.Method(typeof(List<GameObject>),"Add",new[]{typeof(GameObject)});
        var wrapper=AccessTools.Method(typeof(GatesObservationMod),nameof(AddVisibleTarget));
        var output=new List<CodeInstruction>();int hits=0;
        foreach(var ins in input){
            if(!ins.Calls(add)){output.Add(ins);continue;}
            // The original evaluation stack already has list and target.
            // Add the current UnitGO before handing them to the filtered Add.
            ins.opcode=OpCodes.Ldarg_0;ins.operand=null;
            output.Add(ins);output.Add(new CodeInstruction(OpCodes.Call,wrapper));hits++;
        }
        if(hits==0)throw new InvalidDataException("No stock target list additions found");
        return output;
    }
}
