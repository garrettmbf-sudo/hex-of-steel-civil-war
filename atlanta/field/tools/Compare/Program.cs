using System;
using System.IO;
using GatesOfGeorgia.Field;

/// Runs the A/B on paper, using the shipping rules and the shipping tables.
///
/// The question "has frontal assault become the wrong answer" is arithmetic
/// before it is a feeling, and the arithmetic can be settled without playing:
/// every rule in Rules/ is a pure function, so the same code the mod runs can
/// be handed a representative attack and asked what it does to it.
///
/// Fixed facts, all read out of the installed game and the installed mod
/// rather than assumed:
///
///   every GOG division   12 HP, 5 soft damage, 0 armour, 5 MP, 6 ammo
///   Database.entrenchmentDamageModifier   0.15   (static field)
///   Database.maxEntrenchmentLevel         3
///
/// and the stock entrenchment step, decoded from the shipped IL, is
///
///   reduction = round(baseDamageMinusArmour * 0.15 * target.EntrenchmentLevel)
///   FinalDamage -= reduction
///
/// So with 0 armour a division attacking a division brings 5 points of damage
/// to the entrenchment step. What happens next is what this prints.
///
/// Usage: Compare.exe <folder with field-rules.txt> [second folder]
public static class Compare {

    const double Incoming = 5.0;      // a division's soft damage, armour 0
    const int DefenderHP = 12;
    const double EngineModifier = 0.15;

    public static int Main(string[] argv) {
        if (argv.Length == 0) {
            Console.WriteLine("usage: Compare.exe <rules folder> [rules folder]");
            return 2;
        }
        for (int i = 0; i < argv.Length; i++) {
            if (i > 0) Console.WriteLine();
            Run(argv[i]);
        }
        Console.WriteLine();
        Console.WriteLine("Incoming damage is " + Incoming + " points before the entrenchment step,");
        Console.WriteLine("against a " + DefenderHP + " HP division. \"attacks to destroy\" assumes nothing");
        Console.WriteLine("else changes, which it would: it is a ratio, not a forecast.");
        return 0;
    }

    static void Run(string folder) {
        string path = Path.Combine(folder, "field-rules.txt");
        if (!File.Exists(path)) { Console.WriteLine("no field-rules.txt in " + folder); return; }

        FieldSettings s;
        FieldRules raw;
        using (StreamReader r = new StreamReader(path)) raw = new FieldRules(r);
        s = new FieldSettings(raw);

        Console.WriteLine("================================================================");
        Console.WriteLine(Path.GetFileName(Path.GetFullPath(folder).TrimEnd('\\')) + "  -  "
            + path);
        Console.WriteLine("  works " + OnOff(s.DoWorks) + "   flank " + OnOff(s.DoFlank)
            + "   assault " + OnOff(s.DoAssault) + "   cohesion " + OnOff(s.DoCohesion)
            + "   command " + OnOff(s.DoCommand));
        Console.WriteLine("================================================================");
        Console.WriteLine();

        Console.WriteLine("ENTRENCHED DEFENDER, open ground, attacked by a fresh division in command");
        Console.WriteLine();
        Console.WriteLine("  works   direction      stock   this build   attacks to destroy");
        Console.WriteLine("  -----   -----------    -----   ----------   ------------------");
        for (int level = 1; level <= 3; level++) {
            for (int band = 0; band < 3; band++) {
                int offset = band == 0 ? 0 : (band == 1 ? 2 : 6);
                double stock = Stock(level);
                double ours = Ours(s, level, offset, FieldTerrain.Open, Arm.Infantry, false, 1);
                Console.WriteLine(string.Format(
                    "  {0,-13} {1,-11} {2,5:0.00}   {3,10:0.00}   {4,18}",
                    Works.GradeName(level), Direction(offset), stock, ours, Kills(ours)));
            }
            Console.WriteLine();
        }

        Console.WriteLine("THE SAME DEFENDER, taken from behind versus head-on");
        double front = Ours(s, 3, 0, FieldTerrain.Open, Arm.Infantry, false, 1);
        double flank = Ours(s, 3, 2, FieldTerrain.Open, Arm.Infantry, false, 1);
        double rear = Ours(s, 3, 6, FieldTerrain.Open, Arm.Infantry, false, 1);
        Console.WriteLine("  strong works, head-on          " + F(front));
        Console.WriteLine("  strong works, flank            " + F(flank) + Ratio(flank, front));
        Console.WriteLine("  strong works, rear             " + F(rear) + Ratio(rear, front));
        Console.WriteLine("  stock, any direction           " + F(Stock(3)));
        Console.WriteLine();

        Console.WriteLine("CONVERGING FIRE, strong works, flank, extra attackers off the front");
        for (int extra = 1; extra <= 3; extra++)
            Console.WriteLine("  " + extra + " attacker(s) off the front     "
                + F(Ours(s, 3, 2, FieldTerrain.Open, Arm.Infantry, false, extra)));
        Console.WriteLine();

        Console.WriteLine("GROUND THE WORKS SIT IN, strong works, head-on");
        int[] ground = { FieldTerrain.Open, FieldTerrain.Hill, FieldTerrain.Forest, FieldTerrain.Marsh, FieldTerrain.City };
        string[] groundName = { "open", "ridge", "woods", "marsh", "city" };
        for (int i = 0; i < ground.Length; i++)
            Console.WriteLine("  " + groundName[i].PadRight(28)
                + F(Ours(s, 3, 0, ground[i], Arm.Infantry, false, 1)));
        Console.WriteLine();

        Console.WriteLine("WHO IS ATTACKING, strong works, head-on");
        int[] arms = { Arm.Infantry, Arm.Artillery, Arm.Cavalry };
        string[] armName = { "infantry", "artillery", "cavalry" };
        for (int i = 0; i < arms.Length; i++)
            Console.WriteLine("  " + armName[i].PadRight(28)
                + F(Ours(s, 3, 0, FieldTerrain.Open, arms[i], false, 1)));
        Console.WriteLine();

        Console.WriteLine("ASSAULT CULMINATION, fieldworks, head-on, same day");
        for (int n = 1; n <= 4; n++) {
            double m = s.DoAssault ? Assault.Multiplier(s.AssaultRules, n, 2, Arc.BandFront) : 1.0;
            double before = Ours(s, 2, 0, FieldTerrain.Open, Arm.Infantry, false, 1);
            // The engine stores damage as a whole number, so round as the mod does.
            double value = Math.Round(before * m, MidpointRounding.AwayFromZero);
            Console.WriteLine("  attack " + n + " of the day              " + F(value)
                + (m < 1.0 ? "   (x" + m.ToString("0.00") + ")" : ""));
        }
        Console.WriteLine();

        Console.WriteLine("STRAIN, and COMMAND REACH - multipliers on whatever lands");
        if (s.DoCohesion) {
            int[] strains = { 0, 30, 60, 100 };
            for (int i = 0; i < strains.Length; i++)
                Console.WriteLine("  " + (Cohesion.Name(strains[i]) + " (" + strains[i] + ")").PadRight(28)
                    + "x" + Cohesion.Multiplier(s.CohesionRules, strains[i]).ToString("0.00"));
        } else Console.WriteLine("  strain off");
        if (s.DoCommand) {
            int[] hexes = { 0, 4, 8, 15 };
            for (int i = 0; i < hexes.Length; i++)
                Console.WriteLine("  " + (hexes[i] + " hexes from its corps").PadRight(28)
                    + "x" + Command.Multiplier(s.CommandRules, (int)FieldRole.Division,
                        hexes[i], hexes[i]).ToString("0.00"));
            Console.WriteLine("  " + "no commander on the board".PadRight(28)
                + "x" + Command.Multiplier(s.CommandRules, (int)FieldRole.Division,
                    Command.NoCommander, Command.NoCommander).ToString("0.00"));
        } else Console.WriteLine("  command reach off");
        Console.WriteLine();

        Console.WriteLine("NAMED WORKS TILE with no entrenchment dug yet");
        Console.WriteLine("  (Rocky Face, Dug Gap, Little Kennesaw and the rest are authored as");
        Console.WriteLine("   terrain, so this is the other half of the works rule)");
        double[] mods = { 10, 22, 34 };
        string[] modName = { "Cheatham Hill (10)", "New Hope Church (22)", "Little Kennesaw (34)" };
        for (int i = 0; i < mods.Length; i++) {
            double terrainCut = Incoming * mods[i] / 100.0;
            double f = Terrain(s, terrainCut, 0), k = Terrain(s, terrainCut, 2), r = Terrain(s, terrainCut, 6);
            Console.WriteLine("  " + modName[i].PadRight(24)
                + "head-on " + F(Incoming - f) + "   flank " + F(Incoming - k)
                + "   rear " + F(Incoming - r));
        }
    }

    static string OnOff(bool on) { return on ? "ON " : "off"; }

    static string Direction(int offset) {
        if (offset == 0) return "head-on";
        if (offset <= 3) return "flank";
        return "rear";
    }

    static string F(double hp) { return hp.ToString("0.00").PadLeft(5); }

    static string Ratio(double a, double b) {
        if (b <= 0.0001) return "";
        return "   (" + (a / b).ToString("0.0") + "x head-on)";
    }

    static string Kills(double perAttack) {
        if (perAttack <= 0.001) return "never";
        double n = DefenderHP / perAttack;
        return Math.Ceiling(n).ToString("0") + " attacks";
    }

    /// Stock: the engine's entrenchment step and nothing else.
    static double Stock(int level) {
        double reduction = Math.Round(Incoming * EngineModifier * level, MidpointRounding.AwayFromZero);
        double landed = Incoming - reduction;
        return landed < 0 ? 0 : landed;
    }

    /// This build: the engine's step, re-weighted, then the flank rule.
    ///
    /// Mirrors CombatMod exactly, including the unrounded reconstruction of
    /// the engine's own reduction - without which the engine's rounding makes
    /// fieldworks and strong works indistinguishable at this damage scale.
    static double Ours(FieldSettings s, int level, int offset, int terrain, int arm,
                       bool cavalryTarget, int converging) {
        double exact = Incoming * EngineModifier * level;
        double nativeReduction = Math.Round(exact, MidpointRounding.AwayFromZero);
        double landed = Incoming - nativeReduction;

        if (s.DoWorks) {
            double basis = Math.Abs(exact - nativeReduction) <= 1.0 ? exact : nativeReduction;
            double wanted = Works.Reduction(s.WorksRules, basis, level, offset, terrain, arm);
            wanted = Works.CapReduction(s.WorksRules, wanted, Incoming);
            landed = Incoming - Math.Round(wanted, MidpointRounding.AwayFromZero);
        }
        if (landed < 0) landed = 0;

        if (s.DoFlank) {
            double m = Flank.Multiplier(s.FlankRules, offset, converging,
                arm == Arm.Cavalry, cavalryTarget);
            landed = Math.Round(landed * m, MidpointRounding.AwayFromZero);
        }
        return landed;
    }

    /// The fortified-terrain half: how much cover survives at this arc.
    static double Terrain(FieldSettings s, double nativeCut, int offset) {
        if (!s.DoWorks) return nativeCut;
        return Works.TerrainReduction(s.WorksRules, nativeCut, true, offset);
    }
}


