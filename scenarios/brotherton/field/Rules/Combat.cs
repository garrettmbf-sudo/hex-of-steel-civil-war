using System;

namespace GatesOfGeorgia.Field {

    /// Terrain classes Field Command distinguishes. The mod maps the engine's
    /// TileTypes onto these; the rules themselves stay free of game types.
    public static class FieldTerrain {
        public const int Open = 0, Road = 1, Hill = 2, Forest = 3,
                         Marsh = 4, City = 5, Mountain = 6, Water = 7, Other = 8;
        public const int Classes = 9;
    }

    /// Arms, in the sense that mattered at Resaca and Kennesaw.
    public static class Arm {
        public const int Infantry = 0, Artillery = 1, Cavalry = 2,
                         Engineer = 3, Commander = 4, Other = 5;
        public const int Classes = 6;
    }

    /// Fieldworks: cover that points somewhere.
    ///
    /// The stock engine already decides whether a formation is entrenched and
    /// takes damage off for it. Field Command does not replace that decision
    /// and does not invent an entrenchment of its own. It re-weights the
    /// reduction the engine just applied, according to which face the fire is
    /// arriving on, what the works are dug in, and who is attacking.
    ///
    /// The consequence is the one the campaign turned on: a division in works,
    /// attacked frontally, is very hard to shift, and the same division taken
    /// in flank or rear gets almost nothing from the same earth.
    public static class Works {

        public const int Grades = 4;

        public static int Grade(int entrenchmentLevel) {
            if (entrenchmentLevel <= 0) return 0;
            if (entrenchmentLevel == 1) return 1;
            if (entrenchmentLevel == 2) return 2;
            return 3;
        }

        public static string GradeName(int grade) {
            switch (Grade(grade)) {
                case 0: return "no works";
                case 1: return "rifle pits";
                case 2: return "fieldworks";
                default: return "strong works";
            }
        }

        public sealed class Settings {
            /// Fraction of the engine's entrenchment reduction retained, by arc
            /// offset. Index 0 is dead ahead, 6 is dead astern.
            public double[] CoverByArc;
            /// How much the frontal value of works is scaled up, by grade.
            public double[] FrontalByGrade;
            /// Multiplier by terrain class the works sit in.
            public double[] ByTerrain;
            /// Multiplier by the attacking arm.
            public double[] ByAttacker;
            /// Damage can never fall below this fraction of the damage the
            /// attack would have done with no works at all.
            public double MinimumDamageFraction;
            /// Upper bound on the total multiplier, so a data error cannot
            /// make a position literally untakeable.
            public double MaximumScale;
            /// Share of a fortified tile's terrain cover that counts as
            /// constructed, and therefore points in one direction.
            public double ConstructedShare;
        }

        /// Given the reduction the engine applied (a positive number of points
        /// of damage removed) return the reduction Field Command wants.
        /// Returns the same value unchanged whenever it has nothing to say.
        public static double Reduction(Settings s, double nativeReduction,
                                       int entrenchmentLevel, int arcOffset,
                                       int terrain, int attackerArm) {
            if (s == null || nativeReduction <= 0) return nativeReduction;
            int grade = Grade(entrenchmentLevel);
            if (grade == 0) return nativeReduction;

            double scale = 1.0;
            scale *= Pick(s.FrontalByGrade, grade, Grades);
            scale *= Arc.Across(s.CoverByArc, arcOffset);
            scale *= Pick(s.ByTerrain, terrain, FieldTerrain.Classes);
            scale *= Pick(s.ByAttacker, attackerArm, Arm.Classes);

            double cap = s.MaximumScale > 0 ? s.MaximumScale : 4.0;
            if (scale > cap) scale = cap;
            if (scale < 0) scale = 0;
            return nativeReduction * scale;
        }

        /// The floor the adjusted reduction must respect, expressed as a
        /// reduction. `openDamage` is the damage before any entrenchment.
        public static double CapReduction(Settings s, double reduction, double openDamage) {
            if (s == null || openDamage <= 0) return reduction;
            double floor = openDamage * (s.MinimumDamageFraction > 0 ? s.MinimumDamageFraction : 0.10);
            double maximum = openDamage - floor;
            if (maximum < 0) maximum = 0;
            return reduction > maximum ? maximum : reduction;
        }

        /// The same arc logic applied to terrain cover.
        ///
        /// This matters as much as the entrenchment case, because the build
        /// expresses its prepared positions - Rocky Face, Dug Gap, Little
        /// Kennesaw, the Atlanta exterior line - as named tiles carrying a
        /// large DamageModificator rather than as entrenchment. Without this,
        /// those positions would keep their full value when taken in reverse,
        /// which would undercut the whole design.
        ///
        /// Natural cover - woods, a ridge, broken ground - helps all round and
        /// is left alone. Only the constructed share of a tile the author has
        /// explicitly named as works is made to point somewhere.
        public static double TerrainReduction(Settings s, double nativeReduction,
                                              bool fortified, int arcOffset) {
            if (s == null || nativeReduction <= 0 || !fortified) return nativeReduction;
            double share = s.ConstructedShare;
            if (share <= 0) return nativeReduction;
            if (share > 1) share = 1;
            double constructed = nativeReduction * share;
            double natural = nativeReduction - constructed;
            return natural + constructed * Arc.Across(s.CoverByArc, arcOffset);
        }

        static double Pick(double[] table, int index, int expected) {
            if (table == null || table.Length != expected) return 1.0;
            if (index < 0 || index >= table.Length) return 1.0;
            return table[index];
        }
    }

    /// A turned flank.
    ///
    /// Rides on the engine's own encirclement step, so a formation that the
    /// engine already considers cut off is not counted twice: the multiplier
    /// here is applied to the damage as it stands after the stock rule.
    public static class Flank {

        public sealed class Settings {
            /// Damage multiplier by arc offset.
            public double[] ByArc;
            /// Added to the excess over 1.0 for each converging attacker past
            /// the first that is also off the defender's front.
            public double EnfiladeStep;
            public int EnfiladeMax;
            /// Multipliers applied to the excess over 1.0.
            public double CavalryBonus;
            public double CommanderTargetBonus;
            public double Maximum;
        }

        public static double Multiplier(Settings s, int arcOffset, int convergingOffFront,
                                        bool attackerIsCavalry, bool defenderIsCommander) {
            if (s == null) return 1.0;
            double m = Arc.Across(s.ByArc, arcOffset);
            double excess = m - 1.0;
            if (excess <= 0) return 1.0;

            int extra = convergingOffFront - 1;
            if (extra < 0) extra = 0;
            if (s.EnfiladeMax > 0 && extra > s.EnfiladeMax) extra = s.EnfiladeMax;
            excess += s.EnfiladeStep * extra;

            if (attackerIsCavalry && s.CavalryBonus > 0) excess *= s.CavalryBonus;
            if (defenderIsCommander && s.CommanderTargetBonus > 0) excess *= s.CommanderTargetBonus;

            double result = 1.0 + excess;
            double cap = s.Maximum > 0 ? s.Maximum : 2.0;
            if (result > cap) result = cap;
            if (result < 1.0) result = 1.0;
            return result;
        }
    }

    /// Assault culmination.
    ///
    /// The stock repeated-attacks rule assumes a defender that is worn down by
    /// being hit again and again, which is a reasonable 1944 assumption. In
    /// front of works in 1864 the opposite held: the first rush was the one
    /// with a chance, and every later one that day went in over the ground and
    /// the losses of the earlier ones. This applies only to frontal attacks on
    /// a formation that is actually dug in; in the open the stock rule stands.
    public static class Assault {

        public sealed class Settings {
            /// Multiplier for the Nth attack this turn, index 0 unused.
            public double[] ByAttackNumber;
            /// Scales the reduction by the defender's works grade.
            public double[] ByGrade;
        }

        public static double Multiplier(Settings s, int attackNumberThisTurn,
                                        int defenderEntrenchmentLevel, int arcBand) {
            if (s == null) return 1.0;
            if (arcBand != Arc.BandFront) return 1.0;
            int grade = Works.Grade(defenderEntrenchmentLevel);
            if (grade == 0) return 1.0;
            if (s.ByAttackNumber == null || s.ByAttackNumber.Length < 2) return 1.0;

            int n = attackNumberThisTurn;
            if (n < 1) return 1.0;
            if (n >= s.ByAttackNumber.Length) n = s.ByAttackNumber.Length - 1;
            double m = s.ByAttackNumber[n];
            if (m >= 1.0) return m;

            double gradeScale = 1.0;
            if (s.ByGrade != null && s.ByGrade.Length == Works.Grades) gradeScale = s.ByGrade[grade];
            // gradeScale 1.0 means the full penalty, 0 means none.
            double penalty = (1.0 - m) * gradeScale;
            if (penalty < 0) penalty = 0;
            if (penalty > 0.95) penalty = 0.95;
            return 1.0 - penalty;
        }
    }
}
