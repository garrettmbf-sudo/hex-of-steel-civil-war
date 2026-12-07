using System;

namespace GatesOfGeorgia {
    internal static class TerrainCover {
        internal static bool Accepts(string tile, int percent) => tile switch {
            "GOG Woodland Road" => percent==12,
            "GOG Open Ridge" => percent==12,
            "GOG Woodland" => percent==20,
            "GOG Wooded Ridge" => percent==24,
            "GOG Dug Gap" => percent==24,
            _ => false
        };
        internal static int Loss(int damage, string tile, int percent) {
            if(damage<=0||!Accepts(tile,percent))return 0;
            // Same policy as stock for a qualifying land attack: cover that
            // applies absorbs at least one point; don't create negative damage.
            return Math.Min(damage,Math.Max(1,(int)Math.Round(damage*(percent/100f),MidpointRounding.ToEven)));
        }
    }
}
