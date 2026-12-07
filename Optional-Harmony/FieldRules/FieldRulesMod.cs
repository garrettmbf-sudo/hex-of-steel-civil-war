using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

public sealed class FieldRulesMod : GameModification
{
    const string PatchId = "ana.hexofsteel.chickamauga.fieldrules";
    const string ScenarioPrefix = "ANA - Chickamauga 1863 - ";
    static readonly HashSet<string> Depots = new HashSet<string>(StringComparer.Ordinal)
    { "Rossville road", "McFarland’s Gap", "Ringgold road entry", "Lee and Gordon’s Mills" };
    Harmony harmony;
    public FieldRulesMod(Mod mod) : base(mod) {}
    public override void OnModInitialization(Mod mod) {
        if (harmony != null) return;
        var cmd = Find(typeof(Unit), "ApplyCommanderDamageModifier", typeof(void), typeof(BattleContext));
        var exertion = Find(typeof(Unit), "ApplyMoraleDamageModifier", typeof(void), typeof(BattleContext));
        var supply = Find(typeof(Tile), "IsValidSupplySource", typeof(bool));
        if (cmd == null || exertion == null || supply == null) {
            Log("ANA field rules: incompatible game hooks; stock rules kept."); return;
        }
        harmony = new Harmony(PatchId);
        try {
            harmony.Patch(cmd, prefix: Hook(nameof(CommandPrefix)));
            harmony.Patch(exertion, postfix: Hook(nameof(ExertionPostfix)));
            harmony.Patch(supply, postfix: Hook(nameof(SupplyPostfix)));
            Log("ANA field rules: command, marching exertion and supply-location hooks registered.");
        } catch (Exception e) {
            OnModUnloaded(); Log("ANA field rules: stock rules kept: " + e.Message);
        }
    }
    static MethodInfo Find(Type type, string name, Type result, params Type[] args) {
        var m = type.GetMethod(name, BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic, null,args,null);
        return m?.ReturnType == result ? m : null;
    }
    static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(FieldRulesMod),name);
    public override void OnModUnloaded() {
        if(harmony == null)return;
        harmony.UnpatchAll(PatchId);
        harmony = null;
    }
    public static bool InScope(string title) => title != null && title.StartsWith(ScenarioPrefix,StringComparison.Ordinal);
    static bool Active() => InScope(GameData.Instance?.map?.ScenarioName);
    static bool Faction(string s) => s == "ANA Union" || s == "ANA Confederacy";
    public static string ParentCommand(string unitName, bool headquarters) {
        if (unitName == null || !unitName.StartsWith("ANA ",StringComparison.Ordinal) || !unitName.EndsWith("]",StringComparison.Ordinal))return null;
        var i=unitName.LastIndexOf(" [",StringComparison.Ordinal);
        if(i<0)return null;
        var key=unitName.Substring(i+2,unitName.Length-i-3);
        if(headquarters)return key.StartsWith("HQ ",StringComparison.Ordinal)?key.Substring(3):null;
        var dash=key.IndexOf('-');
        return dash>0?key.Substring(0,dash):null;
    }
    public static bool HasAssignedCommander(Unit unit, Tile at, IEnumerable<Unit> corps, Func<Unit,Tile> locate) {
        string parent=ParentCommand(unit.Name,false);
        if(at==null || parent==null || corps==null)return false;
        return corps.Any(hq=>{
            if(hq==null || !hq.IsCommander || hq.IsDead || hq.CurrHP<=0 || hq.Country!=unit.Country ||
               hq.OwnerName!=unit.OwnerName || ParentCommand(hq.Name,true)!=parent)return false;
            var position=locate(hq);
            return position!=null && Utils.IsTileInsideRadiusSimplified(at,position,hq.Range);
        });
    }
    public static bool CommandPrefix(Unit __instance) {
        if(!Active() || !Faction(__instance.Country) || __instance.IsCommander || __instance.FilterType!="FilterInfantry" ||
           ParentCommand(__instance.Name,false)==null || __instance.OwnerPlayer==null || __instance.unitGO?.tileGO?.tile==null)return true;
        if(HasAssignedCommander(__instance,__instance.unitGO.tileGO.tile,__instance.OwnerPlayer.ListOfUnits,hq=>hq.unitGO?.tileGO?.tile))return true;
        __instance.generalBreakdown=0;
        return false;
    }
    // Only this turn's march is charged. No new persistence or random roll.
    public static int ExertionPenalty(int movedHexes, int damage) {
        if(movedHexes<2 || damage<2)return 0;
        return Math.Min(damage-1, Math.Max(1, damage * Math.Min(18, (movedHexes-1)*6) / 100));
    }
    public static void ExertionPostfix(Unit __instance, BattleContext __0) {
        if(!Active() || !Faction(__instance.Country) || __instance.IsCommander || __0==null ||
           __0.IsRetaliation || __0.IsSupportiveFire || __0.AttackerUnit!=__instance || __instance.FilterType!="FilterInfantry")return;
        int p=ExertionPenalty(__instance.NumberOfTilesMovedDuringCurrentTurn,__instance.FinalDamage);
        __instance.FinalDamage-=p;
        __instance.moraleBreakdown-=p;
    }
    public static bool SupplyAllowed(bool stock, bool objective, string place, bool mobileDepot) {
        return stock && (!objective || mobileDepot || (place!=null && Depots.Contains(place)));
    }
    public static void SupplyPostfix(Tile __instance, ref bool __result) {
        if(!Active() || !__result)return;
        __result=SupplyAllowed(true,__instance.IsVictoryPoint,__instance.CityName,__instance.GroundUnit?.IsSupplyDepot==true);
    }
}
