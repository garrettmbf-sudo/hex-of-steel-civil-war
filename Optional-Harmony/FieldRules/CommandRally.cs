using System;
using HarmonyLib;
using TMPro;

public sealed partial class FieldRulesMod
{
    void InstallRally(Harmony h)
    {
        var turn = Find(typeof(Unit), "NextTurn", typeof(void));
        if (turn==null) {
            Log("ANA field rules: native turn refresh not found; command rally disabled.");
            return;
        }
        h.Patch(turn, prefix:Hook(nameof(BeforeRally)), postfix:Hook(nameof(AfterRally)));

        var hover=Find(typeof(HoverUnitUI),"Show",typeof(void),typeof(UnitGO));
        var title=AccessTools.Field(typeof(HoverUnitUI),"_unitName_text");
        if(hover!=null && title?.FieldType==typeof(TextMeshProUGUI))
            h.Patch(hover,postfix:Hook(nameof(CommandCaption)));
    }

    public static bool QuietTurn(bool moved,bool fired,bool attacked,int orders,int hexes,int carriedSupply)
        => !moved && !fired && !attacked && orders==0 && hexes==0 && carriedSupply>0;

    // Called after ordinary recovery, to respect the stock health-based cap.
    // The administrative recovery ceiling is not a cap on starting or combat morale.
    public static int RallyGain(int morale,int hp,int maxHP)
    {
        if(morale<0 || hp<=0 || maxHP<=0) return 0;
        int healthCeiling = (int)Math.Min(100L, 100L*hp/maxHP);
        return Math.Min(8,Math.Max(0,Math.Min(65,healthCeiling)-morale));
    }

    static bool AssignedBrigade(Unit u) =>
        u!=null && Faction(u.Country) && u.FilterType=="FilterInfantry" &&
        u.MaxMP>0 && !u.IsCommander && !u.IsReserve && !u.IsDead &&
        u.CurrHP>0 && !u.IsOnBoat && !u.IsTrain && u.OwnerPlayer!=null &&
        u.unitGO?.tileGO?.tile!=null && ParentCommand(u.Name,false)!=null;

    static bool InCommand(Unit u) =>
        HasAssignedCommander(u,u.unitGO.tileGO.tile,u.OwnerPlayer.ListOfUnits,hq=>hq.unitGO?.tileGO?.tile);

    static void BeforeRally(Unit __instance,out bool __state)
    {
        var u=__instance;
        // Read before the base game clears movement and attack counters.
        __state=Active() && PlayerSettings.Instance?.IsMorale==true &&
            AssignedBrigade(u) && ReferenceEquals(u.OwnerPlayer,TurnManager.currPlayer) &&
            RallyGain(u.Morale,u.CurrHP,u.MaxHP)>0 &&
            QuietTurn(u.HasMoved,u.HasAttacked,u.hasBeenAttackedThisTurn,
                u.NumberOfTimesTheUnitMoved,u.NumberOfTilesMovedDuringCurrentTurn,u.CurrAutonomy) &&
            InCommand(u);
    }

    static void AfterRally(Unit __instance,bool __state)
    {
        if(!__state || __instance.IsDead) return;
        int extra=RallyGain(__instance.Morale,__instance.CurrHP,__instance.MaxHP);
        if(extra>0) __instance.AddMorale(extra);
    }

    static void CommandCaption(UnitGO __0,TextMeshProUGUI ____unitName_text)
    {
        if(____unitName_text==null || !Active() || __0?.tileGO?.isInFogOfWar!=false ||
           !AssignedBrigade(__0.unit) ||
           TurnManager.humanPlayer?.IsAlliedWith(__0.unit.OwnerPlayer)!=true) return;
        ____unitName_text.text+=InCommand(__0.unit)?" · In command":" · Out of command";
    }
}
