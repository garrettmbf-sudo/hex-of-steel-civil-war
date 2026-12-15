using System;
using System.Collections.Generic;

namespace GatesOfGeorgia.Field {

    /// Order of march.
    ///
    /// The stock AI picks a destination one unit at a time and has no notion
    /// of an army moving as a body, because the goal function it uses is
    /// stateless per unit. The order the units are played in is the one lever
    /// that changes that without touching the goal function: whoever moves
    /// first gets first choice of ground, and everyone after fills in behind.
    ///
    /// So: units already in contact resolve first because they have no choice;
    /// engineers next, because a crossing they open changes everyone else's
    /// options; headquarters next, so that the divisions which follow fight in
    /// hand rather than arriving ahead of their command; then the divisions,
    /// with those already touching a formation of their own command first, so
    /// that a line grows instead of scattering; then the guns; then the
    /// cavalry, which screens ground the body has already taken.
    ///
    /// The comparison is total and deterministic - ties fall through to unit
    /// id - so a replayed turn plays the same way.
    public static class March {

        public struct Entry {
            public int Index;         // position in the engine's own list
            public int Role;          // FieldRole as int
            public bool InContact;
            public bool TouchingOwnCommand;
            public int HpPercent;     // 0-100
            public int Strain;        // 0-100
            public bool Known;        // false when the unit is not one of ours

            public Entry(int index, int role, bool inContact, bool touchingOwnCommand,
                         int hpPercent, int strain, bool known) {
                Index = index; Role = role; InContact = inContact;
                TouchingOwnCommand = touchingOwnCommand;
                HpPercent = hpPercent; Strain = strain; Known = known;
            }
        }

        public const int GroupContact = 0;
        public const int GroupEngineer = 1;
        public const int GroupCommand = 2;
        public const int GroupFormedDivision = 3;
        public const int GroupDivision = 4;
        public const int GroupArtillery = 5;
        public const int GroupCavalry = 6;
        public const int GroupUnknown = 7;

        public static int Group(Entry e) {
            if (!e.Known) return GroupUnknown;
            if (e.InContact) return GroupContact;
            if (e.Role == (int)FieldRole.Engineer) return GroupEngineer;
            if (e.Role == (int)FieldRole.Army || e.Role == (int)FieldRole.Corps) return GroupCommand;
            if (e.Role == (int)FieldRole.Artillery) return GroupArtillery;
            if (e.Role == (int)FieldRole.Cavalry) return GroupCavalry;
            return e.TouchingOwnCommand ? GroupFormedDivision : GroupDivision;
        }

        public static int Compare(Entry a, Entry b) {
            int ga = Group(a), gb = Group(b);
            if (ga != gb) return ga < gb ? -1 : 1;
            // Units that are not ours keep the order the engine gave them.
            if (ga != GroupUnknown) {
                if (a.HpPercent != b.HpPercent) return a.HpPercent > b.HpPercent ? -1 : 1;
                if (a.Strain != b.Strain) return a.Strain < b.Strain ? -1 : 1;
            }
            if (a.Index != b.Index) return a.Index < b.Index ? -1 : 1;
            return 0;
        }

        sealed class EntryComparer : IComparer<Entry> {
            public int Compare(Entry a, Entry b) { return March.Compare(a, b); }
        }

        static readonly EntryComparer Ordering = new EntryComparer();

        /// Returns the indices of `entries` in march order. Total and
        /// deterministic, so a replayed turn plays the same way. When none of
        /// the units are ours the engine's own order is returned untouched.
        public static int[] Order(IList<Entry> entries) {
            if (entries == null) return new int[0];
            int n = entries.Count;
            int[] index = new int[n];
            bool anyKnown = false;
            for (int i = 0; i < n; i++) {
                index[i] = i;
                if (entries[i].Known) anyKnown = true;
            }
            if (!anyKnown) return index;
            Entry[] copy = new Entry[n];
            for (int i = 0; i < n; i++) copy[i] = entries[i];
            Array.Sort(copy, index, Ordering);
            return index;
        }
    }

    /// Whether the AI should walk into a line of works.
    ///
    /// AI.GetAttackRiskRewardRatio returns a figure the stock AI maximises
    /// over its options, rejecting anything below zero. That was read out of
    /// AI.CheckForAttack in the shipped assembly - the call is followed by a
    /// branch away on less-than-zero and a branch away on not-greater-than the
    /// running best - so a larger figure means a more attractive attack and
    /// scaling it down discourages one without ever vetoing it.
    ///
    /// Field Command makes a frontal attack on dug-in troops look as bad as it
    /// was, and an attack on a flank or a rear look as good. It deliberately
    /// never pushes a positive figure below zero: refusing an attack outright
    /// stays the engine's decision, so the AI can still assault when assault
    /// is the only thing left.
    public static class Discipline {

        public sealed class Settings {
            /// Multiplier for a frontal attack, by works grade.
            public double[] FrontalByGrade;
            /// Multiplier for an attack on a flank, and on the rear.
            public double Flank;
            public double Rear;
            /// Lowest positive figure this may produce.
            public double MinimumPositive;
        }

        public static double Ratio(Settings s, double nativeRatio, int arcBand,
                                    int defenderEntrenchmentLevel) {
            if (s == null) return nativeRatio;
            if (nativeRatio < 0) return nativeRatio;           // stock refusal stands
            if (arcBand == Arc.Unknown) return nativeRatio;    // never guess at the arc

            int grade = Works.Grade(defenderEntrenchmentLevel);
            double m = 1.0;
            if (arcBand == Arc.BandFront) {
                if (grade == 0) return nativeRatio;
                if (s.FrontalByGrade != null && s.FrontalByGrade.Length == Works.Grades)
                    m = s.FrontalByGrade[grade];
            } else if (arcBand == Arc.BandFlank) {
                m = s.Flank > 0 ? s.Flank : 1.0;
            } else {
                m = s.Rear > 0 ? s.Rear : 1.0;
            }

            double result = nativeRatio * m;
            double floor = s.MinimumPositive > 0 ? s.MinimumPositive : 0.01;
            if (result < floor) result = floor;
            return result;
        }
    }
}
