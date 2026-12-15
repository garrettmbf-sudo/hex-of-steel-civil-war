using System;

namespace GatesOfGeorgia.Field {

    /// Why corps mattered.
    ///
    /// A division operating within reach of its own commander fought at full
    /// value. Sent off on its own it still fought, but less well, and the
    /// further it went the worse it got. That is the whole of the rule: there
    /// is no order delay, no activation roll and no courier model, because
    /// none of those can be made legible inside a one-day turn at 2,000 yards.
    ///
    /// Reach is measured to the formation's own superior first and to the army
    /// commander second, at a penalty, which is what the build's counters
    /// actually represent: on the Federal side the army commanders exist as
    /// counters and the corps commanders mostly do not, while on the
    /// Confederate side the corps commanders do.
    public static class Command {

        public const int NoCommander = -1;

        public sealed class Settings {
            /// Hexes within which a formation is fully in hand.
            public int Reach;
            /// Multiplier lost per hex beyond reach.
            public double FallPerHex;
            /// Lower bound on the multiplier while some commander is on the board.
            public double Floor;
            /// Multiplier applied when the formation has to fall back on the
            /// army commander rather than its own superior.
            public double ArmyFallback;
            /// Multiplier when no commander of either kind is on the board.
            public double Headless;
            /// Reach is extended by this many hexes for cavalry, which was
            /// expected to operate detached.
            public int CavalryBonusReach;
            /// Arms that answer to nobody for these purposes.
            public bool ExemptArtillery;
            public bool ExemptEngineer;
        }

        /// `distanceToSuperior` and `distanceToArmy` are hex distances, or
        /// NoCommander when that commander is not on the board.
        public static double Multiplier(Settings s, int role,
                                        int distanceToSuperior, int distanceToArmy) {
            if (s == null) return 1.0;
            if (role == (int)FieldRole.Army || role == (int)FieldRole.Corps) return 1.0;
            if (s.ExemptArtillery && role == (int)FieldRole.Artillery) return 1.0;
            if (s.ExemptEngineer && role == (int)FieldRole.Engineer) return 1.0;

            int reach = s.Reach;
            if (role == (int)FieldRole.Cavalry) reach += s.CavalryBonusReach;
            if (reach < 0) reach = 0;

            bool viaArmy = false;
            int distance = distanceToSuperior;
            if (distance == NoCommander) { distance = distanceToArmy; viaArmy = true; }
            if (distance == NoCommander) {
                double headless = s.Headless > 0 ? s.Headless : 0.8;
                return Clamp(headless, s.Floor);
            }

            double m = 1.0;
            if (distance > reach) m -= s.FallPerHex * (distance - reach);
            if (viaArmy && s.ArmyFallback > 0) m *= s.ArmyFallback;
            return Clamp(m, s.Floor);
        }

        static double Clamp(double m, double floor) {
            double low = floor > 0 ? floor : 0.6;
            if (m > 1.0) m = 1.0;
            if (m < low) m = low;
            return m;
        }

        public static string Describe(int distanceToSuperior, int distanceToArmy, int reach) {
            if (distanceToSuperior != NoCommander && distanceToSuperior <= reach) return "in hand";
            if (distanceToSuperior != NoCommander) return "detached";
            if (distanceToArmy != NoCommander) return "under army command";
            return "out of command";
        }
    }
}
