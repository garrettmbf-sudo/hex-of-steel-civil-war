using System;
using System.Globalization;
using System.Linq;
using GatesOfGeorgia;
using HarmonyLib;
using UnityEngine;

internal sealed class GatesReplacementMod {
    const string Id="ana.hexofsteel.atlanta.replacements.1";
    Harmony harmony;
    static Map current;
    static EventAction marker;

    public void Start(){
        if(harmony!=null)return;
        try {
            var player=typeof(Player);var unit=typeof(Unit);
            var grant=AccessTools.Method(player,"AddManpower",new[]{typeof(int),typeof(bool),typeof(bool)});
            var growth=AccessTools.Method(player,"GetManpowerGrowth",Type.EmptyTypes);
            var dawn=AccessTools.Method(typeof(TurnManager),"ProcessEvents",Type.EmptyTypes);
            var amount=AccessTools.Method(unit,"GetHealAmount",Type.EmptyTypes);
            var heal=AccessTools.Method(unit,"Heal",Type.EmptyTypes);
            if(grant?.ReturnType!=typeof(void)||growth?.ReturnType!=typeof(int)||dawn?.ReturnType!=typeof(void)||
               amount?.ReturnType!=typeof(int)||heal?.ReturnType!=typeof(void))
                throw new MissingMethodException("Stock manpower/healing contract changed");
            harmony=new Harmony(Id);
            HarmonyMethod P(string n)=>new HarmonyMethod(typeof(GatesReplacementMod),n);
            harmony.Patch(grant,prefix:P(nameof(StockGrant)));
            harmony.Patch(growth,postfix:P(nameof(NoDailyGrowth)));
            harmony.Patch(dawn,prefix:P(nameof(WeeklyReceipt)));
            harmony.Patch(amount,postfix:P(nameof(LimitHeal)));
            harmony.Patch(heal,prefix:P(nameof(HasReplacements)));
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia: native manpower retained; finite receipts unavailable. "+e.Message);}
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;current=null;marker=null;}
    static Map Active(out int processed) {
        processed=0;
        var d=GameData.Instance;var m=d?.map;
        if(m==null||m.DisableManpower||!EntryRules.IsRailScenario(m.ScenarioName)||
           !EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,d.isPBEM||d.offlinePBEM,
                                      MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor)||
           PlayerSettings.Instance==null||!PlayerSettings.Instance.Manpower||!PlayerSettings.Instance.FiniteManpower)return null;
        if(m!=current||marker==null){
            current=m;
            var e=m.Events?.FirstOrDefault(x=>x?.Name==ReplacementRules.Record);
            marker=e!=null&&e.CheckTurnCount==EntryRules.Dormant&&e.DontCheckBeforeTurnCount==EntryRules.Dormant&&
                e.EventActions?.Count==1&&e.EventActions[0]?.Type==ActionTypes.SHOW_MESSAGE?e.EventActions[0]:null;
        }
        return marker!=null&&ReplacementRules.Decode(marker.MessageText,out processed)?m:null;
    }
    static bool Applies(Player p)=>ReplacementRules.Opening(p?.Country)>0&&Active(out _)!=null;
    static void NoDailyGrowth(Player __instance,ref int __result){if(Applies(__instance))__result=0;}
    static bool StockGrant(Player __instance,int __0)=>__0<=0||!Applies(__instance);
    static bool DepotLive(Map m,int id,Player p){
        var t=m.TilesTable[id/EntryRules.Height,id%EntryRules.Height];
        return t!=null&&t.IsVictoryPoint&&t.IsReinforcementTile&&t.Railroad&&!t.IsBridgeDestroyed&&
           t.OwnerName==p.Name&&(t.GroundUnit==null||t.GroundUnit.IsDead||t.GroundUnit.Country==p.Country);
    }
    static void WeeklyReceipt(){
        var m=Active(out int last);int day=m?.turnCount??0;
        if(m==null||day>EntryRules.Limit||ReplacementRules.Week(day)<=last||
           !GameData.Instance.TryFindPlayerByCountry(DepotBook.Union,out var us)||
           !GameData.Instance.TryFindPlayerByCountry(DepotBook.Confederate,out var cs))return;
        int u=ReplacementRules.Grant(day,last,us.Country,DepotLive(m,275,us));
        int c=ReplacementRules.Grant(day,last,cs.Country,DepotLive(m,6096,cs)||DepotLive(m,7831,cs));
        if(u>0)us.SetAvailableManpower(us.ManpowerAvailable+u);
        if(c>0)cs.SetAvailableManpower(cs.ManpowerAvailable+c);
        // Neither repeat callbacks nor loading the same turn grants this slot
        // again. A missed delivery does not pile up into later weeks.
        marker.MessageText=ReplacementRules.Week(day).ToString(CultureInfo.InvariantCulture);
        if((u>0||c>0)&&UIManager.instance!=null)UIManager.instance.RefreshManpower();
    }
    static void LimitHeal(Unit __instance,ref int __result){
        var p=__instance.OwnerPlayer;
        if(__result<=0||!Applies(p))return;
        __result=ReplacementRules.Affordable(__result,p.ManpowerAvailable,__instance.GetResupplyManpowerCost);
    }
    static bool Critical(Unit unit)=>ReplacementTriage.Critical(
        !unit.IsCommander&&(unit.Type=="Infantry"||unit.Type=="Artillery"),unit.CurrHP,unit.MaxHP);

    static int FirstResupplyCredits(Unit unit){
        // Match the AI's native sequence. Don't reserve for a later unit which
        // couldn't both address shortages and afford the refit this turn.
        int cost=0;
        if(!unit.HasResuppliedAmmo&&unit.CurrAmmo<=unit.MaxAmmo/2&&unit.CurrAmmo<unit.MaxAmmo)
            cost+=unit.GetResupplyAmmoCost();
        if(!unit.HasResuppliedFuel&&unit.MaxMP>0&&unit.CurrAutonomy<=unit.MaxAutonomy/4
            &&unit.CurrAutonomy<unit.MaxAutonomy)cost+=unit.GetResupplyFuelCost();
        return cost;
    }
    static System.Collections.Generic.IEnumerable<ReplacementTriage.Claim> CriticalClaims(Player owner,Unit requested){
        if(owner.ListOfUnits==null)yield break;
        foreach(var unit in owner.ListOfUnits){
            if(unit==null||unit==requested||unit.OwnerPlayer!=owner||unit.IsDead||unit.IsReserve||
               unit.IsTrain||unit.IsOnBoat||unit.ActionPoints<2||unit.SupplyPercentage<=0||
               unit.unitGO==null||unit.unitGO.tileGO==null||!Critical(unit))continue;
            int hp=unit.GetHealAmount();
            if(hp<=0)continue;
            yield return new ReplacementTriage.Claim(true,unit.GetResupplyManpowerCost(hp),
                unit.GetHealCost()+FirstResupplyCredits(unit));
        }
    }
    static bool HasReplacements(Unit __instance){
        var owner=__instance.OwnerPlayer;
        if(!Applies(owner))return true;
        int points=__instance.GetHealAmount();
        if(points<=0)return false;
        // Triage is only a choice the computer makes for its own army.
        // Unit.Heal still executes the same native payment and supply checks.
        if(!owner.IsComputer||owner!=TurnManager.currPlayer||Critical(__instance)||
            __instance.ActionPoints<2||__instance.SupplyPercentage<=0)return true;
        var requested=new ReplacementTriage.Claim(false,__instance.GetResupplyManpowerCost(points),
            __instance.GetHealCost());
        return !ReplacementTriage.Defer(requested,owner.ManpowerAvailable,owner.MoneyAmount,
            CriticalClaims(owner,__instance));
    }
}
