using System;
using HarmonyLib;

namespace GatesOfGeorgia.Field {

    /// Command reach: why corps mattered.
    ///
    /// Hangs off the stock commander step, which already adjusts damage for a
    /// nearby headquarters and records it in generalBreakdown. The stock rule
    /// gives a bonus for having a commander about; this adds the other half of
    /// the same idea, which is that a division sent beyond its commander's
    /// reach is a worse instrument than the same division in hand.
    ///
    /// There is no order delay, no activation roll and no courier. At one day
    /// a turn and 2,000 yards a hex none of those can be made legible, and all
    /// of them would take decisions away from the player rather than give them
    /// a reason to keep a corps together.
    internal sealed class CommandMod {

        const string Id = "ana.hexofsteel.brotherton.field.command.1";
        const string Owner = "command";

        static FieldSettings rules;
        Harmony harmony;

        public static void Declare(SeamAudit audit) {
            Type u = typeof(Unit);
            audit.Method(Owner, u, "ApplyCommanderDamageModifier", typeof(void), typeof(BattleContext));
            audit.Field(Owner, u, "generalBreakdown", typeof(int));
            audit.Field(Owner, u, "OwnerPlayer", typeof(Player));
            audit.Property(Owner, u, "IsCommander", typeof(bool));
            audit.Property(Owner, typeof(Player), "ListOfUnits", typeof(System.Collections.Generic.List<Unit>));
        }

        public bool Start(FieldSettings settings, SeamAudit audit) {
            if (harmony != null) return true;
            if (!settings.DoCommand) { audit.Skipped("command", "switched off"); return false; }
            if (!audit.Holds(Owner)) { audit.Skipped("command", "seam missing"); return false; }
            rules = settings;
            try {
                harmony = new Harmony(Id);
                harmony.Patch(AccessTools.Method(typeof(Unit), "ApplyCommanderDamageModifier",
                        new Type[] { typeof(BattleContext) }),
                    postfix: new HarmonyMethod(typeof(CommandMod), "AfterCommander"));
                return true;
            } catch (Exception e) {
                Stop();
                audit.Skipped("command", "failed to patch");
                ModStore.Note("command reach not armed. " + e.Message);
                return false;
            }
        }

        public void Stop() {
            if (harmony != null) { harmony.UnpatchAll(Id); harmony = null; }
            rules = null;
        }

        static void AfterCommander(Unit __instance, BattleContext __0) {
            try {
                if (rules == null || __instance == null || __0 == null) return;
                if (Board.Active() == null) return;
                Formation f = Board.FormationOf(__instance);
                if (f == null || f.IsCommand) return;
                int damage = __instance.FinalDamage;
                if (damage <= 0) return;

                int toSuperior, toArmy;
                Board.CommandDistances(__instance, f, out toSuperior, out toArmy);
                double m = Command.Multiplier(rules.CommandRules, (int)f.Role, toSuperior, toArmy);
                if (m >= 1.0) return;
                int delta = Board.Round(damage * m) - damage;
                Board.Adjust(__instance, delta, ref __instance.generalBreakdown);
            } catch (Exception e) { Complain(e); }
        }

        static int complaints;

        static void Complain(Exception e) {
            if (complaints >= 3) return;
            complaints++;
            ModStore.Note("command reach skipped once: " + e.Message);
        }
    }
}
