using System;
using System.Collections.Generic;
using HarmonyLib;

namespace GatesOfGeorgia.Field {

    /// Strain: why an army could not attack every day.
    ///
    /// Accumulated at the end of each formation's own day, in a prefix on
    /// Unit.NextTurn, because that method is where the engine clears the
    /// day's movement and attack flags and they have to be read before they
    /// go. Spent through the morale step of the damage pipeline, which costs a
    /// tired formation part of its attack and part of its return fire.
    ///
    /// Nothing here writes to Unit.Morale or to any hit points. Morale feeds
    /// the engine's retreat and surrender thresholds and a mod that leans on
    /// it can produce a death spiral that looks like a bug; strain is kept
    /// entirely separate and is capped, so the worst it can do is make a
    /// formation a poor instrument until it is rested.
    internal sealed class CohesionMod {

        const string Id = "ana.hexofsteel.brotherton.field.cohesion.1";
        const string Owner = "cohesion";

        static FieldSettings rules;
        Harmony harmony;

        public static void Declare(SeamAudit audit) {
            Type u = typeof(Unit), c = typeof(BattleContext);
            audit.Method(Owner, u, "NextTurn", typeof(void));
            audit.Method(Owner, u, "ApplyMoraleDamageModifier", typeof(void), c);
            audit.Field(Owner, u, "moraleBreakdown", typeof(int));
            audit.Field(Owner, u, "SupplyPercentage", typeof(float));
            audit.Field(Owner, u, "hasBeenAttackedThisTurn", typeof(bool));
            audit.Property(Owner, u, "CurrMP", typeof(byte));
            audit.Property(Owner, u, "MaxMP", typeof(byte));
            audit.Property(Owner, u, "HasAttacked", typeof(bool));
            audit.Property(Owner, u, "ID", typeof(int));
            audit.Method(Owner, typeof(Map), "GetCurrentTurnWeatherPredictionData",
                typeof(WeatherPredictionData));
        }

        public bool Start(FieldSettings settings, SeamAudit audit) {
            if (harmony != null) return true;
            if (!settings.DoCohesion) { audit.Skipped("cohesion", "switched off"); return false; }
            if (!audit.Holds(Owner)) { audit.Skipped("cohesion", "seam missing"); return false; }
            rules = settings;
            try {
                harmony = new Harmony(Id);
                harmony.Patch(AccessTools.Method(typeof(Unit), "NextTurn"),
                    prefix: new HarmonyMethod(typeof(CohesionMod), "BeforeNextTurn"));
                harmony.Patch(AccessTools.Method(typeof(Unit), "ApplyMoraleDamageModifier",
                        new Type[] { typeof(BattleContext) }),
                    postfix: new HarmonyMethod(typeof(CohesionMod), "AfterMorale"));
                return true;
            } catch (Exception e) {
                Stop();
                audit.Skipped("cohesion", "failed to patch");
                ModStore.Note("cohesion not armed. " + e.Message);
                return false;
            }
        }

        public void Stop() {
            if (harmony != null) { harmony.UnpatchAll(Id); harmony = null; }
            rules = null;
        }

        static bool BadWeather(Map board) {
            if (board == null) return false;
            try {
                WeatherPredictionData now = board.GetCurrentTurnWeatherPredictionData();
                return now != null && now.actualWeather == WeatherType.BAD;
            } catch { return false; }
        }

        static void BeforeNextTurn(Unit __instance) {
            try {
                if (rules == null || __instance == null) return;
                Map board = Board.Active();
                if (board == null) return;
                if (Board.FormationOf(__instance) == null) return;
                if (!ReferenceEquals(__instance.OwnerPlayer, TurnManager.currPlayer)) return;
                if (!ModStore.Available || board.turnCount < 1 || ModStore.AlreadyRefreshed(__instance.ID,board.turnCount)) return;
                // Initial setup must not charge a unit which has not acted.
                if (board.turnCount == 1 && __instance.CurrMP == __instance.MaxMP &&
                    !__instance.HasAttacked && !__instance.hasBeenAttackedThisTurn) return;

                int spent = __instance.MaxMP - __instance.CurrMP;
                if (spent < 0) spent = 0;
                int strain = Cohesion.Next(rules.CohesionRules,
                    ModStore.Strain(__instance.ID),
                    spent, __instance.MaxMP,
                    __instance.HasAttacked,
                    __instance.hasBeenAttackedThisTurn,
                    (int)__instance.SupplyPercentage,
                    BadWeather(board),
                    __instance.EntrenchmentLevel > 0);
                ModStore.CommitRefresh(__instance.ID,board.turnCount,strain);
            } catch (Exception e) { Complain(e); }
        }

        static void AfterMorale(Unit __instance, BattleContext __0) {
            try {
                if (rules == null || __instance == null || __0 == null || !ModStore.Available) return;
                if (Board.Active() == null) return;
                if (Board.FormationOf(__instance) == null) return;
                int damage = __instance.FinalDamage;
                if (damage <= 0) return;
                double m = Cohesion.Multiplier(rules.CohesionRules, ModStore.Strain(__instance.ID));
                if (m >= 1.0) return;
                int delta = Board.Round(damage * m) - damage;
                Board.Adjust(__instance, delta, ref __instance.moraleBreakdown);
            } catch (Exception e) { Complain(e); }
        }

        static int complaints;

        static void Complain(Exception e) {
            if (complaints >= 3) return;
            complaints++;
            ModStore.Note("cohesion skipped once: " + e.Message);
        }
    }
}
