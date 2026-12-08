using System;

namespace GatesOfGeorgia.Field {

    /// Why the campaign followed the Western &amp; Atlantic.
    ///
    /// The stock supply trace already walks outward from a depot and charges a
    /// penalty per tile. It charges that penalty by terrain, but it does not
    /// much care whether the tile carries a railway, a Georgia clay road or
    /// nothing at all, which is the distinction that decided where either army
    /// could go. Field Command re-weights the penalty the engine just
    /// computed: rail is nearly free, road is cheap, open country costs, broken
    /// country costs more, and rain costs again on everything that is not
    /// rail.
    ///
    /// Because this rides on the native trace, the native supply overlay, the
    /// native encirclement calculation and the native route display all become
    /// a logistics picture without a line of interface code.
    public static class Haul {

        public sealed class Settings {
            /// Multiplier on the engine's penalty for a tile carrying rail.
            public double Rail;
            /// Multiplier for a road tile.
            public double Road;
            /// Multiplier by terrain class for everything else.
            public double[] ByTerrain;
            /// Extra multiplier on non-rail tiles in bad weather.
            public double Mud;
            /// Extra multiplier for an unbridged water tile; the trace should
            /// avoid these almost always.
            public double UnbridgedWater;
            /// A bridged crossing is a bottleneck, not a free road.
            public double Bridge;
            /// Hard bounds so a data error cannot make supply unreachable or
            /// free. Applied after everything else.
            public int Minimum;
            public int Maximum;
        }

        /// `nativePenalty` is whatever the engine returned for this tile.
        /// Terrain is a FieldTerrain class. Returns the penalty to use.
        public static int Penalty(Settings s, int nativePenalty, int terrain,
                                  bool hasRoad, bool hasRail,
                                  bool hasBridge, bool bridgeDestroyed,
                                  bool badWeather, bool frozen) {
            if (s == null || nativePenalty >= 99) return nativePenalty; // preserve native barriers

            // The engine sometimes reports zero for a tile it considers free.
            // Keep a floor of one unit of cost so that multipliers have
            // something to act on and distance always means something.
            double value = nativePenalty > 0 ? nativePenalty : 1.0;

            bool water = terrain == FieldTerrain.Water;
            bool rail = hasRail && !bridgeDestroyed;
            double impassable = s.UnbridgedWater > 0 ? s.UnbridgedWater : 12.0;

            // Order matters. The build expresses its crossings as tiles whose
            // Type is "Bridge", which the engine does not recognise and
            // resolves to PLAIN, so a crossing has to be identified by its
            // Bridge flag rather than by terrain class.
            if (bridgeDestroyed) {
                value *= impassable;                     // a broken span is not a route
            } else if (rail) {
                value *= s.Rail;
            } else if (hasBridge) {
                value *= s.Bridge;                       // a bottleneck, not a free road
            } else if (water) {
                value *= impassable;
            } else if (hasRoad || terrain == FieldTerrain.Road) {
                value *= s.Road;
            } else {
                value *= Pick(s.ByTerrain, terrain);
            }

            if (badWeather && !rail && !frozen && s.Mud > 0) value *= s.Mud;

            int result = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            int min = s.Minimum > 0 ? s.Minimum : 1;
            int max = s.Maximum > 0 ? s.Maximum : 60;
            if (result < min) result = min;
            if (result > max) result = max;
            return result;
        }

        static double Pick(double[] table, int index) {
            if (table == null || table.Length != FieldTerrain.Classes) return 1.0;
            if (index < 0 || index >= table.Length) return 1.0;
            return table[index];
        }
    }
}
