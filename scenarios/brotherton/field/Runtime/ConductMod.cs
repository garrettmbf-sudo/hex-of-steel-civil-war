using System;
using System.Collections.Generic;
using HarmonyLib;

namespace GatesOfGeorgia.Field {

    /// The two AI rules.
    ///
    /// The stock AI chooses a destination one unit at a time, from a goal
    /// function that holds no state between units, so it cannot concentrate:
    /// an army advances as a scatter of individually sensible decisions. The
    /// existing Gates operations module already steers that goal function for
    /// assigned formations, which is the hard half of the problem. This adds
    /// the half that costs almost nothing: the order the units are played in.
    ///
    /// Whoever moves first gets first choice of ground and everyone after
    /// fills in behind, so ordering alone produces columns and lines instead
    /// of a scatter, without touching pathfinding, legality or fog.
    ///
    /// The second rule stops the AI walking into earthworks, which is the
    /// single most visible way a Civil War opponent gives itself away.
    internal sealed class ConductMod {

        const string Id = "ana.hexofsteel.brotherton.field.conduct.1";
        const string Owner = "conduct";

        static FieldSettings rules;
        static bool doMarch, doDiscipline;
        Harmony harmony;

        public static void Declare(SeamAudit audit) {
            audit.Method(Owner, typeof(AI), "SortUnitsForBestStrategicPlayOrder",
                typeof(List<Unit>), typeof(List<Unit>));
            audit.Method(Owner, typeof(AI), "GetAttackRiskRewardRatio",
                typeof(float), typeof(UnitGO), typeof(UnitGO));
            audit.Field(Owner, typeof(UnitGO), "unit", typeof(Unit));
            audit.Field(Owner, typeof(Tile), "neighbours", null);
        }

        public bool Start(FieldSettings settings, SeamAudit audit) {
            if (harmony != null) return true;
            doMarch = settings.DoMarch;
            doDiscipline = settings.DoDiscipline;
            if (!doMarch && !doDiscipline) { audit.Skipped("conduct", "switched off"); return false; }
            if (!audit.Holds(Owner)) { audit.Skipped("conduct", "seam missing"); return false; }
            rules = settings;
            try {
                harmony = new Harmony(Id);
                if (doMarch) {
                    harmony.Patch(AccessTools.Method(typeof(AI), "SortUnitsForBestStrategicPlayOrder",
                            new Type[] { typeof(List<Unit>) }),
                        postfix: new HarmonyMethod(typeof(ConductMod), "AfterSort"));
                }
                if (doDiscipline) {
                    harmony.Patch(AccessTools.Method(typeof(AI), "GetAttackRiskRewardRatio",
                            new Type[] { typeof(UnitGO), typeof(UnitGO) }),
                        postfix: new HarmonyMethod(typeof(ConductMod), "AfterRatio"));
                }
                return true;
            } catch (Exception e) {
                Stop();
                audit.Skipped("conduct", "failed to patch");
                ModStore.Note("AI conduct not armed; stock AI kept. " + e.Message);
                return false;
            }
        }

        public void Stop() {
            if (harmony != null) { harmony.UnpatchAll(Id); harmony = null; }
            rules = null;
            doMarch = false;
            doDiscipline = false;
        }

        // ---- order of march ---------------------------------------------------

        static void AfterSort(ref List<Unit> __result) {
            try {
                if (rules == null || __result == null || __result.Count < 2) return;
                if (Board.Active() == null) return;

                List<March.Entry> entries = new List<March.Entry>(__result.Count);
                bool anyKnown = false;
                for (int i = 0; i < __result.Count; i++) {
                    Unit unit = __result[i];
                    Formation f = unit == null ? null : Board.FormationOf(unit);
                    if (f == null) {
                        entries.Add(new March.Entry(i, (int)FieldRole.Division, false, false, 0, 0, false));
                        continue;
                    }
                    anyKnown = true;
                    entries.Add(new March.Entry(i, (int)f.Role,
                        InContact(unit), TouchingOwnCommand(unit, f),
                        HpPercent(unit), ModStore.Strain(unit.ID), true));
                }
                if (!anyKnown) return;

                int[] order = March.Order(entries);
                List<Unit> sorted = new List<Unit>(__result.Count);
                for (int i = 0; i < order.Length; i++) sorted.Add(__result[order[i]]);
                __result = sorted;
            } catch (Exception e) { Complain(e); }
        }

        static int HpPercent(Unit unit) {
            if (unit == null || unit.MaxHP <= 0) return 0;
            int percent = (int)((100L * unit.CurrHP) / unit.MaxHP);
            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;
            return percent;
        }

        static bool InContact(Unit unit) {
            Tile here = Board.TileOf(unit);
            if (here == null || here.neighbours == null) return false;
            Player owner = unit.OwnerPlayer;
            if (owner == null) return false;
            List<Tile> ring = here.neighbours;
            for (int i = 0; i < ring.Count; i++) {
                Tile side = ring[i];
                if (side == null || !side.isVisible) continue;
                Unit other = side.GroundUnit;
                if (other == null || other.IsDead) continue;
                Player them = other.OwnerPlayer;
                if (them == null || ReferenceEquals(them, owner)) continue;
                bool hostile;
                try { hostile = owner.IsAtWarWith(them); } catch { hostile = false; }
                if (hostile) return true;
            }
            return false;
        }

        /// Adjacent to another formation of the same immediate command. A
        /// division that already has a neighbour from its own corps extends an
        /// existing line; one that does not would be starting a new one.
        static bool TouchingOwnCommand(Unit unit, Formation f) {
            if (f.Parent == null) return false;
            Tile here = Board.TileOf(unit);
            if (here == null || here.neighbours == null) return false;
            List<Tile> ring = here.neighbours;
            for (int i = 0; i < ring.Count; i++) {
                Tile side = ring[i];
                if (side == null) continue;
                Unit other = side.GroundUnit;
                if (other == null || other.IsDead) continue;
                if (!ReferenceEquals(other.OwnerPlayer, unit.OwnerPlayer)) continue;
                Formation theirs = Board.FormationOf(other);
                if (theirs == null) continue;
                if (theirs.Key == f.Parent) return true;                 // the commander itself
                if (theirs.Parent != null && theirs.Parent == f.Parent) return true;
            }
            return false;
        }

        // ---- assault discipline ----------------------------------------------

        static void AfterRatio(UnitGO __0, UnitGO __1, ref float __result) {
            try {
                if (rules == null || __0 == null || __1 == null) return;
                if (__result < 0f) return;
                if (Board.Active() == null) return;
                Unit attacker = __0.unit, defender = __1.unit;
                if (attacker == null || defender == null) return;
                if (Board.FormationOf(attacker) == null) return;
                if (Board.FormationOf(defender) == null) return;

                if (!ReferenceEquals(attacker.OwnerPlayer,TurnManager.currPlayer) ||
                    attacker.OwnerPlayer == null || !attacker.OwnerPlayer.IsComputer ||
                    __1.tileGO == null || __1.tileGO.isInFogOfWar) return;
                Tile ground = Board.TileOf(defender);
                if (ground == null || !ground.isVisible) return;
                int level = defender.EntrenchmentLevel;
                if (level <= 0 && Board.Fortified(ground)) level = 2;
                if (level <= 0) return;

                int band = Arc.Band(Board.ArcOffset(attacker, defender));
                double adjusted = Discipline.Ratio(rules.DisciplineRules, __result, band, level);
                __result = (float)adjusted;
            } catch (Exception e) { Complain(e); }
        }

        static int complaints;

        static void Complain(Exception e) {
            if (complaints >= 3) return;
            complaints++;
            ModStore.Note("AI conduct skipped once: " + e.Message);
        }
    }
}
