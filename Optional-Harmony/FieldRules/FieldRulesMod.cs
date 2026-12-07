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
    { "Rossville road", "McFarland’s Gap", "Ringgold road entry", "Lee and Gordon’s Mills",
      "Rossville Wagon Park", "McFarland’s Gap Depot", "Ringgold Road Depot", "Mills Wagon Park" };
    Harmony harmony;
    public FieldRulesMod(Mod mod) : base(mod) {}
    public override void OnModInitialization(Mod mod) {
        if (harmony != null) return;
        var cmd = Find(typeof(Unit), "ApplyCommanderDamageModifier", typeof(void), typeof(BattleContext));
        var exertion = Find(typeof(Unit), "ApplyMoraleDamageModifier", typeof(void), typeof(BattleContext));
        var supply = Find(typeof(Tile), "IsValidSupplySource", typeof(bool));
        var arrivals = Find(typeof(TurnManager), "ProcessSingleEvent", typeof(void), typeof(Event), typeof(EventData));
        if (cmd == null || exertion == null || supply == null || arrivals == null) {
            Log("ANA field rules: incompatible game hooks; stock rules kept."); return;
        }
        harmony = new Harmony(PatchId);
        try {
            harmony.Patch(cmd, prefix: Hook(nameof(CommandPrefix)));
            harmony.Patch(exertion, postfix: Hook(nameof(ExertionPostfix)));
            harmony.Patch(supply, postfix: Hook(nameof(SupplyPostfix)));
            harmony.Patch(arrivals, prefix: Hook(nameof(ArrivalPrefix)));
            Log("ANA field rules: assigned HQ coordination, marching exertion, supply and arrival hooks registered.");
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
    public static bool InScope(string title) => title == ScenarioPrefix+"Union" || title == ScenarioPrefix+"Confederate";
    public static bool LocalScenario(bool pbem, bool editor, bool realtime) =>
        !pbem && !editor && !realtime;
    static bool Active() {
        var data=GameData.Instance;
        return data?.map!=null && InScope(data.map.ScenarioName) &&
            LocalScenario(data.isPBEM,data.isFromMapEditor,MultiplayerManager.IsRealtimeMultiplayer());
    }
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
        string parent=ParentCommand(unit?.Name,false);
        if(at==null || parent==null || corps==null || locate==null)return false;
        return corps.Any(hq=>{
            if(hq==null || !hq.IsCommander || hq.IsDead || !Operational(hq.CurrHP,hq.MaxHP) ||
               hq.Country!=unit.Country || hq.OwnerName!=unit.OwnerName || hq.IsOnBoat || hq.IsTrain ||
               ParentCommand(hq.Name,true)!=parent)return false;
            var position=locate(hq);
            return position!=null && Utils.IsTileInsideRadiusSimplified(at,position,hq.Range);
        });
    }
    static bool Operational(int current, int maximum) => maximum>0 && current>0 && 2L*current>=maximum;
    // Native HQ combat values are 0: staff should not be able to fight as a brigade.
    // Use an explicit coordination pip rather than arming the HQ to feed stock aura.
    public static int CoordinationPip(int damage,int current,int maximum,bool inCommand) =>
        damage>0 && damage<int.MaxValue && inCommand && Operational(current,maximum) ? 1 : 0;
    public static bool CommandPrefix(Unit __instance, BattleContext __0) {
        if(!Active() || !Faction(__instance.Country) || __instance.IsCommander ||
           __instance.FilterType!="FilterInfantry" || ParentCommand(__instance.Name,false)==null ||
           __instance.OwnerPlayer==null || __instance.unitGO?.tileGO?.tile==null || __0==null)return true;
        var own=__instance.unitGO.tileGO.tile;
        int pip=CoordinationPip(__instance.FinalDamage,__instance.CurrHP,__instance.MaxHP,
            !__instance.IsDead && !__instance.IsOnBoat && !__instance.IsTrain &&
            HasAssignedCommander(__instance,own,__instance.OwnerPlayer.ListOfUnits,hq=>hq.unitGO?.tileGO?.tile));
        __instance.FinalDamage+=pip;
        __instance.generalBreakdown+=pip;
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

    // Preserve native retries and serializable events, but do not enter behind
    // enemy control or spend executions while a registered entry tile is closed.
    public static bool ArrivalGate(bool isDue,bool isProcessed,bool tileExists,bool hostile,bool occupied) =>
        !isDue || isProcessed || (tileExists && !hostile && !occupied);

    public static bool ArrivalPrefix(Event __0) {
        var data=GameData.Instance;
        var map=data?.map;
        if (map==null || !InScope(map.ScenarioName) || data.isPBEM || data.isFromMapEditor ||
            MultiplayerManager.IsRealtimeMultiplayer() || __0==null ||
            __0.Name?.StartsWith("Arrival: ",StringComparison.Ordinal)!=true ||
            __0.CheckType!=CheckTypes.TURN_COUNT || __0.EventActions?.Count!=1) return true;
        var action=__0.EventActions[0];
        if (action==null || action.Type!=ActionTypes.SPAWN_UNIT || !Faction(action.UnitCountry)) return true;
        bool due=map.turnCount>=__0.CheckTurnCount && map.turnCount>=__0.DontCheckBeforeTurnCount;
        if (!due || action.Processed) return true;
        if (!data.TryFindPlayerByName(action.TargetPlayerName1,out var owner) || owner==null) return true;
        if (!map.FindTile(action.PosX,action.PosY,out var tile) || tile==null) return false;
        var controller=tile.IsVictoryPoint ? tile.ownerPlayer : tile.terrainOwner;
        bool hostile=controller!=null
          ? !owner.IsAlliedWith(controller) && controller!=owner
          : !string.IsNullOrEmpty(tile.OwnerName) && tile.OwnerName!=owner.Name;
        bool occupied=tile.GroundUnit!=null || tile.tileGO?.groundUnitGO!=null;
        return ArrivalGate(true,false,true,hostile,occupied);
    }
}
