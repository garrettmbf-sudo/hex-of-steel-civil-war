using System;

namespace GatesOfGeorgia.Field {

    /// Why an army could not attack every day.
    ///
    /// A formation accumulates strain from marching, from attacking, from
    /// being attacked, and from going short of supply, and sheds it by
    /// standing still in supply. Strain costs a formation its offensive edge
    /// and the weight of its return fire. It never damages a unit, never
    /// touches the engine's own Morale, and cannot by itself destroy anything,
    /// so it cannot interact with the retreat and surrender thresholds.
    ///
    /// The result is an operational rhythm rather than a casualty model: a
    /// corps that has forced a crossing and fought for two days is worth
    /// visibly less on the third, and a corps rested behind the line is worth
    /// its full value when it is finally committed.
    public static class Cohesion {

        public const int Max = 100;
        public const int Bands = 4;

        public sealed class Settings {
            public int MarchFull;        // strain for spending the whole move allowance
            public int Attacked;         // strain for making an attack
            public int WasAttacked;      // strain for receiving one
            public int ShortOfSupply;    // strain for ending the day under the supply mark
            public int SupplyMark;       // the percentage that counts as short
            public int BadWeather;       // strain for a day of rain
            public int Rest;             // shed by standing still in supply
            public int RestEntrenched;   // extra shed when dug in as well
            public int BandStep;         // strain per band, for reporting
            /// Damage multiplier by band: fresh, worked, worn, spent.
            public double[] ByBand;
        }

        /// Strain at the end of a day. All inputs come from the engine's own
        /// per-turn unit state; nothing is inferred.
        public static int Next(Settings s, int strain,
                               int movePointsSpent, int movePointsTotal,
                               bool attacked, bool wasAttacked,
                               int supplyPercent, bool badWeather, bool entrenched) {
            if (s == null) return strain;
            if (strain < 0) strain = 0;
            if (strain > Max) strain = Max;

            int gain = 0;
            if (movePointsTotal > 0 && movePointsSpent > 0) {
                if (movePointsSpent > movePointsTotal) movePointsSpent = movePointsTotal;
                gain += (s.MarchFull * movePointsSpent + movePointsTotal / 2) / movePointsTotal;
            }
            if (attacked) gain += s.Attacked;
            if (wasAttacked) gain += s.WasAttacked;
            if (supplyPercent < s.SupplyMark) gain += s.ShortOfSupply;
            if (badWeather) gain += s.BadWeather;

            bool quiet = movePointsSpent == 0 && !attacked && !wasAttacked
                         && supplyPercent >= s.SupplyMark;
            if (gain == 0 && quiet) {
                int shed = s.Rest + (entrenched ? s.RestEntrenched : 0);
                strain -= shed;
            } else {
                strain += gain;
            }

            if (strain < 0) strain = 0;
            if (strain > Max) strain = Max;
            return strain;
        }

        /// Reporting band: 0 fresh, 1 worked, 2 worn, 3 spent.
        public static int Band(int strain) {
            if (strain <= 0) return 0;
            int band = strain / 25;
            if (band > Bands - 1) band = Bands - 1;
            return band;
        }

        public static string Name(int strain) {
            switch (Band(strain)) {
                case 0: return "fresh";
                case 1: return "worked";
                case 2: return "worn";
                default: return "spent";
            }
        }

        /// Multiplier applied to the damage this formation deals, attacking or
        /// retaliating. Always at most 1.0, never 0.
        public static double Multiplier(Settings s, int strain) {
            if (s == null || s.ByBand == null || s.ByBand.Length != Bands) return 1.0;
            double m = s.ByBand[Band(strain)];
            if (m > 1.0) m = 1.0;
            if (m < 0.1) m = 0.1;
            return m;
        }
    }
}
