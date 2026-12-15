using System;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field {

    /// The three combat rules, patched onto three steps of the stock damage
    /// pipeline.
    ///
    /// Unit.GetPotentialDamage runs a chain of about thirty small
    /// Apply*DamageModifier steps, each of which adjusts Unit.FinalDamage and
    /// records what it did in its own breakdown field, which the battle
    /// preview then prints. Every rule here hangs off one of those steps and
    /// writes into the matching breakdown field, so each effect shows up in
    /// the game's own preview with no interface work at all - and so that
    /// nothing this module does is invisible to the player.
    ///
    /// Three of the steps are re-weighted rather than replaced. Reading the
    /// shipped IL made that possible to do safely: the entrenchment step, for
    /// instance, is
    ///
    ///     reduction = round(baseDamageMinusArmour
    ///                       * Database.entrenchmentDamageModifier
    ///                       * target.EntrenchmentLevel)
    ///     FinalDamage -= reduction;  entrenchmentBreakdown -= reduction
    ///
    /// and it returns early for retaliation and for a few attacker types. All
    /// of that is left exactly as it is. This module records the breakdown
    /// field before the step runs, sees what the step actually did, and scales
    /// that. If the step decided to do nothing, so does this.
    internal sealed class CombatMod {

        const string Id = "ana.hexofsteel.brotherton.field.combat.1";
        const string Owner = "combat";

        static FieldSettings rules;
        static System.Reflection.FieldInfo engineModifier;
        Harmony harmony;

        public static void Declare(SeamAudit audit) {
            Type u = typeof(Unit), c = typeof(BattleContext);
            audit.Method(Owner, u, "ApplyEntrenchmentDamageModifier", typeof(void), c);
            audit.Method(Owner, u, "ApplyTerrainDamageModifier", typeof(void), c);
            audit.Method(Owner, u, "ApplyEncirclementDamageModifier", typeof(void), c);
            audit.Method(Owner, u, "ApplyRepeatedAttacksDamageModifier", typeof(void), c);
            audit.Field(Owner, u, "FinalDamage", typeof(int));
            audit.Field(Owner, u, "entrenchmentBreakdown", typeof(int));
            audit.Field(Owner, u, "terrainBreakdown", typeof(int));
            audit.Field(Owner, u, "encirclementBreakdown", typeof(int));
            audit.Field(Owner, u, "repeatedAttacksBreakdown", typeof(int));
            audit.Field(Owner, u, "othersBreakdown", typeof(int));
            audit.Property(Owner, u, "EntrenchmentLevel", typeof(byte));
            audit.Property(Owner, u, "FacingRotation", typeof(FacingRotations));
            audit.Property(Owner, u, "AttackedAmountThisTurn", typeof(byte));
            audit.Property(Owner, c, "TargetUnit", typeof(Unit));
            audit.Property(Owner, c, "IsRetaliation", typeof(bool));
        }

        public static string Name { get { return Owner; } }

        public bool Start(FieldSettings settings, SeamAudit audit) {
            if (harmony != null) return true;
            if (!audit.Holds(Owner)) { audit.Skipped("combat", "seam missing"); return false; }
            rules = settings;
            // Optional, and only for precision: see ExactReduction below.
            engineModifier = AccessTools.Field(typeof(Database), "entrenchmentDamageModifier");
            if (engineModifier == null || engineModifier.FieldType != typeof(float)
                || !engineModifier.IsStatic) engineModifier = null;
            try {
                harmony = new Harmony(Id);
                Type u = typeof(Unit), c = typeof(BattleContext);

                if (settings.DoWorks) {
                    harmony.Patch(AccessTools.Method(u, "ApplyEntrenchmentDamageModifier", new Type[] { c }),
                        prefix: Hook("BeforeWorks"), postfix: Hook("AfterWorks"));
                    harmony.Patch(AccessTools.Method(u, "ApplyTerrainDamageModifier", new Type[] { c }),
                        prefix: Hook("BeforeGround"), postfix: Hook("AfterGround"));
                }
                if (settings.DoFlank) {
                    harmony.Patch(AccessTools.Method(u, "ApplyEncirclementDamageModifier", new Type[] { c }),
                        postfix: Hook("AfterFlank"));
                }
                if (settings.DoAssault) {
                    harmony.Patch(AccessTools.Method(u, "ApplyRepeatedAttacksDamageModifier", new Type[] { c }),
                        postfix: Hook("AfterAssault"));
                }
                return true;
            } catch (Exception e) {
                Stop();
                audit.Skipped("combat", "failed to patch");
                ModStore.Note("combat rules not armed; stock damage kept. " + e.Message);
                return false;
            }
        }

        static HarmonyMethod Hook(string name) {
            return new HarmonyMethod(typeof(CombatMod), name);
        }

        public void Stop() {
            if (harmony != null) { harmony.UnpatchAll(Id); harmony = null; }
            rules = null;
        }

        // ---- shared appraisal -------------------------------------------------

        /// Everything the three rules need about one exchange, or null when
        /// this is not an exchange Field Command has anything to say about.
        sealed class Shot {
            public Unit Attacker, Defender;
            public int Offset, Band, Terrain, Arm;
            public bool Fortified;
        }

        static Shot Look(Unit attacker, BattleContext context, bool skipRetaliation) {
            if (rules == null || attacker == null || context == null) return null;
            if (skipRetaliation && context.IsRetaliation) return null;
            Unit defender = context.TargetUnit;
            if (defender == null || defender.IsDead) return null;
            if (Board.Active() == null) return null;
            // Scoped per formation: both sides of the exchange must be
            // formations this module knows about.
            if (Board.FormationOf(attacker) == null) return null;
            if (Board.FormationOf(defender) == null) return null;

            Tile ground = Board.TileOf(defender);
            Shot shot = new Shot();
            shot.Attacker = attacker;
            shot.Defender = defender;
            shot.Offset = Board.ArcOffset(attacker, defender);
            shot.Band = Arc.Band(shot.Offset);
            shot.Terrain = Board.Terrain(ground);
            shot.Fortified = Board.Fortified(ground);
            shot.Arm = Board.ArmOf(attacker);
            return shot;
        }

        // ---- works ------------------------------------------------------------

        static void BeforeWorks(Unit __instance, out int __state) {
            __state = __instance == null ? 0 : __instance.entrenchmentBreakdown;
        }

        /// The stock step rounds its reduction to a whole point before storing
        /// it. At this scale - a division carries 5 points of damage against a
        /// 12 point division - that rounding is brutal: 5 x 0.15 x 2 is 1.5 and
        /// 5 x 0.15 x 3 is 2.25, and both round to 2, so the engine already
        /// cannot tell fieldworks from strong works. Scaling the rounded figure
        /// inherits that, and every finer distinction - the grade, the ground,
        /// the attacking arm - collapses with it.
        ///
        /// So where the engine's own constant can be read, the unrounded
        /// product is reconstructed and scaled instead, and rounded once at the
        /// end. The rounded figure is still what decides *whether* to act: if
        /// the stock step declined to reduce anything, neither does this.
        static double ExactReduction(Unit defender, Unit attacker, int applied) {
            if (engineModifier == null || defender == null || attacker == null) return applied;
            try {
                float modifier = (float)engineModifier.GetValue(null);
                if (modifier <= 0f) return applied;
                double exact = attacker.baseDamageMinusArmour * (double)modifier
                               * defender.EntrenchmentLevel;
                // Trust it only if it agrees with what the step actually did to
                // within the rounding it would have performed.
                return Math.Abs(exact - applied) <= 1.0 ? exact : applied;
            } catch { return applied; }
        }

        static void AfterWorks(Unit __instance, BattleContext __0, int __state) {
            try {
                Shot shot = Look(__instance, __0, true);
                if (shot == null) return;
                // What the stock step actually took off, as a positive number.
                int applied = __state - __instance.entrenchmentBreakdown;
                if (applied <= 0) return;
                if (shot.Offset == Arc.Unknown) return;

                double openDamage = __instance.FinalDamage + applied;
                double basis = ExactReduction(shot.Defender, __instance, applied);
                double wanted = Works.Reduction(rules.WorksRules, basis,
                    shot.Defender.EntrenchmentLevel, shot.Offset, shot.Terrain, shot.Arm);
                wanted = Works.CapReduction(rules.WorksRules, wanted, openDamage);
                int delta = applied - Board.Round(wanted);   // positive gives damage back
                Board.Adjust(__instance, delta, ref __instance.entrenchmentBreakdown);
            } catch (Exception e) { Fail(e); }
        }

        // ---- fortified ground -------------------------------------------------

        static void BeforeGround(Unit __instance, out int __state) {
            __state = __instance == null ? 0 : __instance.terrainBreakdown;
        }

        static void AfterGround(Unit __instance, BattleContext __0, int __state) {
            try {
                if (rules == null || rules.WorksRules.ConstructedShare <= 0) return;
                Shot shot = Look(__instance, __0, true);
                if (shot == null || !shot.Fortified || shot.Offset == Arc.Unknown) return;
                int applied = __state - __instance.terrainBreakdown;
                if (applied <= 0) return;
                double wanted = Works.TerrainReduction(rules.WorksRules, applied, true, shot.Offset);
                int delta = applied - Board.Round(wanted);
                Board.Adjust(__instance, delta, ref __instance.terrainBreakdown);
            } catch (Exception e) { Fail(e); }
        }

        // ---- turned flank -----------------------------------------------------

        static void AfterFlank(Unit __instance, BattleContext __0) {
            try {
                Shot shot = Look(__instance, __0, true);
                if (shot == null || shot.Offset == Arc.Unknown) return;
                if (shot.Band == Arc.BandFront) return;
                int damage = __instance.FinalDamage;
                if (damage <= 0) return;

                int converging = Board.ConvergingOffFront(shot.Attacker, shot.Defender);
                double m = Flank.Multiplier(rules.FlankRules, shot.Offset, converging,
                    shot.Arm == Arm.Cavalry, shot.Defender.IsCommander);
                if (m <= 1.0) return;
                int delta = Board.Round(damage * m) - damage;
                Board.Adjust(__instance, delta, ref __instance.othersBreakdown);
            } catch (Exception e) { Fail(e); }
        }

        // ---- assault culmination ----------------------------------------------

        static void AfterAssault(Unit __instance, BattleContext __0) {
            try {
                Shot shot = Look(__instance, __0, true);
                if (shot == null) return;
                if (shot.Band != Arc.BandFront) return;          // a new quarter is not a repeat
                if (shot.Defender.EntrenchmentLevel <= 0 && !shot.Fortified) return;
                if (rules.AssaultRespectsPlayerSetting) {
                    PlayerSettings player = PlayerSettings.Instance;
                    if (player == null || !player.DamageReductionRepeatedAttacks) return;
                }
                // The stock step only touches plane, boat and artillery
                // attackers, so infantry gets no diminishing return at all.
                // Leave the arms the engine already handles alone.
                if (shot.Arm == Arm.Artillery) return;

                int attackNumber = shot.Defender.AttackedAmountThisTurn + 1;
                int level = shot.Defender.EntrenchmentLevel > 0
                    ? shot.Defender.EntrenchmentLevel
                    : 2;                                          // a named works tile counts as fieldworks
                double m = Assault.Multiplier(rules.AssaultRules, attackNumber, level, shot.Band);
                if (m >= 1.0) return;
                int damage = __instance.FinalDamage;
                if (damage <= 0) return;
                int delta = Board.Round(damage * m) - damage;
                Board.Adjust(__instance, delta, ref __instance.repeatedAttacksBreakdown);
            } catch (Exception e) { Fail(e); }
        }

        static int complaints;

        static void Fail(Exception e) {
            if (complaints >= 3) return;
            complaints++;
            ModStore.Note("combat rule skipped for one exchange: " + e.Message);
        }
    }
}
