using System;
using System.Collections.Generic;
using System.IO;
using GatesOfGeorgia.Field;

/// Offline checks for everything in Rules/.
///
/// None of this touches the game. The rules are deliberately plain arithmetic
/// over plain numbers so that they can be argued with here, at speed, instead
/// of only inside a running campaign - and so that the shipped data tables are
/// parsed and range-checked by the same code the mod uses.
///
/// Run with the folder holding field-rules.txt and order-of-battle.txt as the
/// first argument.
public static class FieldChecks {

    static int failures;
    static int checks;

    static void Ok(bool condition, string what) {
        checks++;
        if (condition) return;
        failures++;
        Console.WriteLine("FAIL  " + what);
    }

    static void Same(double a, double b, double tolerance, string what) {
        Ok(Math.Abs(a - b) <= tolerance, what + "  (" + a + " vs " + b + ")");
    }

    public static int Main(string[] argv) {
        string folder = argv.Length > 0 ? argv[0] : ".";

        Geometry();
        Arcs();
        WorksRules();
        FlankRules();
        AssaultRules();
        CohesionRules();
        CommandRules();
        HaulRules();
        MarchRules();
        DisciplineRules();
        PackedCodecs();
        Tables(folder);

        Console.WriteLine();
        Console.WriteLine(failures == 0
            ? ("all " + checks + " checks passed")
            : (failures + " of " + checks + " checks FAILED"));
        return failures == 0 ? 0 : 1;
    }

    // ---- board geometry ------------------------------------------------------

    /// Sampled from Utils.ConvertToAxial in the shipped Assembly-CSharp 8.5.2:
    /// col, row, q, r.
    static readonly int[,] EngineAxial = {
        {0,0,0,0},  {0,1,0,1},  {0,2,0,2},  {0,3,0,3},
        {1,0,1,-1}, {1,1,1,0},  {1,2,1,1},  {1,3,1,2},
        {2,0,2,-1}, {2,1,2,0},  {2,2,2,1},  {2,3,2,2},
        {3,0,3,-2}, {3,1,3,-1}, {3,2,3,0},  {3,3,3,1},
        {4,0,4,-2}, {4,1,4,-1}, {4,2,4,0},  {4,3,4,1},
        {5,0,5,-3}, {5,1,5,-2}, {5,2,5,-1}, {5,3,5,0}
    };

    static void Geometry() {
        for (int i = 0; i < EngineAxial.GetLength(0); i++) {
            int col = EngineAxial[i, 0], row = EngineAxial[i, 1];
            int q, r;
            HexGrid.Axial(col, row, out q, out r);
            Ok(q == EngineAxial[i, 2] && r == EngineAxial[i, 3],
                "axial matches the engine at " + col + "," + row);
        }

        // Neighbour rings, as read back from Utils.GetAxialDistance for an
        // even and an odd column centre.
        int[,] evenRing = { {0,-1}, {1,0}, {1,1}, {0,1}, {-1,1}, {-1,0} };
        int[,] oddRing = { {0,-1}, {1,-1}, {1,0}, {0,1}, {-1,0}, {-1,-1} };
        for (int f = 0; f < HexGrid.Faces; f++) {
            int c, r;
            HexGrid.Step(10, 10, f, out c, out r);
            Ok(c == 10 + evenRing[f, 0] && r == 10 + evenRing[f, 1], "even column face " + f);
            HexGrid.Step(11, 10, f, out c, out r);
            Ok(c == 11 + oddRing[f, 0] && r == 10 + oddRing[f, 1], "odd column face " + f);
        }

        // Every step is adjacent, every face is recoverable, and the opposite
        // face steps back. Checked over the whole Atlanta lattice.
        int sizeX = 120, sizeY = 67;
        int stepped = 0;
        for (int col = 0; col < sizeX; col++) {
            for (int row = 0; row < sizeY; row++) {
                for (int f = 0; f < HexGrid.Faces; f++) {
                    int c, r;
                    HexGrid.Step(col, row, f, out c, out r);
                    if (!HexGrid.InBounds(c, r, sizeX, sizeY)) continue;
                    stepped++;
                    if (HexGrid.Distance(col, row, c, r) != 1) {
                        Ok(false, "step " + f + " from " + col + "," + row + " is not adjacent");
                        return;
                    }
                    if (HexGrid.AdjacentFace(col, row, c, r) != f) {
                        Ok(false, "face not recoverable at " + col + "," + row + " face " + f);
                        return;
                    }
                    int back, backRow;
                    HexGrid.Step(c, r, HexGrid.Opposite(f), out back, out backRow);
                    if (back != col || backRow != row) {
                        Ok(false, "opposite face does not return at " + col + "," + row);
                        return;
                    }
                }
            }
        }
        Ok(stepped > 45000, "walked the whole lattice (" + stepped + " steps)");

        Ok(HexGrid.Distance(0, 0, 0, 0) == 0, "distance to self is zero");
        Ok(HexGrid.Distance(10, 10, 14, 10) == HexGrid.Distance(14, 10, 10, 10),
            "distance is symmetric");
        Ok(HexGrid.BearingFace(10, 10, 10, 10) == -1, "no bearing to self");
        Ok(HexGrid.BearingFace(10, 10, 10, 4) == HexGrid.N, "distant north reads as north");
        Ok(HexGrid.BearingFace(10, 10, 10, 16) == HexGrid.S, "distant south reads as south");

        // A distant bearing must always be one of the two faces bracketing the
        // true direction, which is enough: it must never point backwards.
        for (int f = 0; f < HexGrid.Faces; f++) {
            int c = 10, r = 10;
            for (int k = 0; k < 5; k++) {
                int nc, nr;
                HexGrid.Step(c, r, f, out nc, out nr);
                c = nc; r = nr;
            }
            int read = HexGrid.BearingFace(10, 10, c, r);
            Ok(read == f, "a straight run of five on face " + f + " still reads as face " + f);
        }
    }

    // ---- arcs ---------------------------------------------------------------

    static void Arcs() {
        Ok(Arc.Offset(Arc.FaceNorth, HexGrid.N) == 0, "attacked from dead ahead");
        Ok(Arc.Offset(Arc.FaceNorth, HexGrid.S) == Arc.MaxOffset, "attacked from dead astern");
        Ok(Arc.Offset(Arc.FaceNorth, HexGrid.NE) == 2, "attacked from the front corner");
        Ok(Arc.Offset(Arc.FaceNorth, HexGrid.NW) == 2, "the other front corner is the same");
        Ok(Arc.Offset(Arc.FaceNorth, HexGrid.SE) == 4, "attacked from the rear quarter");

        Ok(Arc.Band(0) == Arc.BandFront, "offset 0 is frontal");
        Ok(Arc.Band(1) == Arc.BandFront, "offset 1 is frontal");
        Ok(Arc.Band(2) == Arc.BandFlank, "offset 2 is a flank");
        Ok(Arc.Band(3) == Arc.BandFlank, "offset 3 is a flank");
        Ok(Arc.Band(4) == Arc.BandRear, "offset 4 is the rear");
        Ok(Arc.Band(6) == Arc.BandRear, "offset 6 is the rear");
        Ok(Arc.Band(Arc.Unknown) == Arc.Unknown, "an unknown arc stays unknown");

        // The two rotations that do not line up with a face sit between two,
        // so both of those faces are equally frontal.
        Ok(Arc.Offset(Arc.FaceEast, HexGrid.NE) == 1, "east is half a face off north-east");
        Ok(Arc.Offset(Arc.FaceEast, HexGrid.SE) == 1, "east is half a face off south-east");
        Ok(Arc.Band(Arc.Offset(Arc.FaceEast, HexGrid.NE)) == Arc.BandFront,
            "facing east, north-east is frontal");
        Ok(Arc.Offset(Arc.FaceWest, HexGrid.NE) == 5, "facing west, north-east is nearly astern");

        // Offsets are bounded and symmetric for every combination.
        for (int rot = 0; rot < 8; rot++) {
            for (int f = 0; f < HexGrid.Faces; f++) {
                int d = Arc.Offset(rot, f);
                Ok(d >= 0 && d <= Arc.MaxOffset, "offset in range for rotation " + rot + " face " + f);
            }
            Ok(Arc.Offset(rot, -1) == Arc.Unknown, "a bad face gives no offset");
        }
        Ok(Arc.Offset(99, HexGrid.N) == Arc.Unknown, "a bad rotation gives no offset");

        double[] curve = { 1, 2, 3, 4, 5, 6, 7 };
        Same(Arc.Across(curve, 0), 1, 0, "curve reads index 0");
        Same(Arc.Across(curve, 6), 7, 0, "curve reads index 6");
        Same(Arc.Across(curve, 99), 7, 0, "curve clamps high");
        Same(Arc.Across(curve, Arc.Unknown), 1, 0, "an unknown arc reads as frontal");
        Same(Arc.Across(null, 3), 1.0, 0, "a missing curve is neutral");
        Same(Arc.Across(new double[] { 1, 2 }, 3), 1.0, 0, "a wrong-length curve is neutral");
    }

    // ---- works --------------------------------------------------------------

    static Works.Settings WorksSample() {
        return new Works.Settings {
            CoverByArc = new double[] { 1.00, 1.00, 0.55, 0.40, 0.15, 0.05, 0.00 },
            FrontalByGrade = new double[] { 1.00, 1.45, 1.75, 2.00 },
            ByTerrain = new double[] { 1.00, 0.90, 1.25, 1.15, 0.85, 1.30, 1.35, 1.00, 1.00 },
            ByAttacker = new double[] { 1.00, 1.30, 1.25, 1.00, 1.00, 1.00 },
            MinimumDamageFraction = 0.20,
            MaximumScale = 2.60,
            ConstructedShare = 0.70
        };
    }

    static void WorksRules() {
        Works.Settings s = WorksSample();

        Ok(Works.Grade(0) == 0 && Works.Grade(1) == 1 && Works.Grade(2) == 2
            && Works.Grade(3) == 3 && Works.Grade(9) == 3, "works grades");
        Ok(Works.GradeName(0) == "no works", "grade 0 is named");

        Same(Works.Reduction(s, 0, 2, 0, FieldTerrain.Open, Arm.Infantry), 0, 0,
            "nothing to re-weight when the engine took nothing off");
        Same(Works.Reduction(s, 10, 0, 0, FieldTerrain.Open, Arm.Infantry), 10, 0,
            "no works means no change");
        Same(Works.Reduction(null, 10, 2, 0, FieldTerrain.Open, Arm.Infantry), 10, 0,
            "no settings means no change");

        double frontal = Works.Reduction(s, 10, 2, 0, FieldTerrain.Open, Arm.Infantry);
        double flank = Works.Reduction(s, 10, 2, 2, FieldTerrain.Open, Arm.Infantry);
        double rear = Works.Reduction(s, 10, 2, 6, FieldTerrain.Open, Arm.Infantry);
        Ok(frontal > flank && flank > rear, "cover falls off round the arc");
        Same(frontal, 17.5, 0.0001, "frontal fieldworks are worth 1.75 of the stock reduction");
        Same(rear, 0, 0.0001, "works taken dead astern are worth nothing");

        // Monotonic the whole way round.
        double previous = double.MaxValue;
        for (int offset = 0; offset <= Arc.MaxOffset; offset++) {
            double value = Works.Reduction(s, 10, 3, offset, FieldTerrain.Open, Arm.Infantry);
            Ok(value <= previous + 1e-9, "cover does not rise at offset " + offset);
            previous = value;
        }

        Ok(Works.Reduction(s, 10, 2, 0, FieldTerrain.Hill, Arm.Infantry)
            > Works.Reduction(s, 10, 2, 0, FieldTerrain.Marsh, Arm.Infantry),
            "works on a ridge beat works in a marsh");
        Ok(Works.Reduction(s, 10, 2, 0, FieldTerrain.Open, Arm.Artillery)
            > Works.Reduction(s, 10, 2, 0, FieldTerrain.Open, Arm.Infantry),
            "guns get less out of attacking works than infantry");

        // The scale cap holds even against a silly table.
        Works.Settings wild = WorksSample();
        wild.FrontalByGrade = new double[] { 1, 4, 4, 4 };
        wild.ByTerrain = new double[] { 2, 2, 2, 2, 2, 2, 2, 2, 2 };
        wild.ByAttacker = new double[] { 2, 2, 2, 2, 2, 2 };
        Same(Works.Reduction(wild, 10, 2, 0, FieldTerrain.Open, Arm.Infantry), 26, 0.0001,
            "the maximum scale is enforced");

        // An attack always does something.
        Same(Works.CapReduction(s, 95, 100), 80, 0.0001, "a floor of damage always survives");
        Same(Works.CapReduction(s, 10, 100), 10, 0.0001, "a modest reduction is left alone");
        Same(Works.CapReduction(s, 10, 0), 10, 0.0001, "no damage means nothing to cap");

        // Fortified terrain.
        Same(Works.TerrainReduction(s, 10, false, 6), 10, 0.0001,
            "ordinary ground is not re-weighted");
        Same(Works.TerrainReduction(s, 10, true, 0), 10, 0.0001,
            "a fortified tile keeps its full value frontally");
        Same(Works.TerrainReduction(s, 10, true, 6), 3, 0.0001,
            "only the natural share of a fortified tile survives from astern");
        Ok(Works.TerrainReduction(s, 10, true, 2) < 10
            && Works.TerrainReduction(s, 10, true, 2) > 3,
            "a flank attack on a fortified tile sits between the two");
    }

    // ---- flank --------------------------------------------------------------

    static Flank.Settings FlankSample() {
        return new Flank.Settings {
            ByArc = new double[] { 1.00, 1.00, 1.20, 1.32, 1.45, 1.55, 1.60 },
            EnfiladeStep = 0.10,
            EnfiladeMax = 2,
            CavalryBonus = 1.30,
            CommanderTargetBonus = 1.40,
            Maximum = 2.00
        };
    }

    static void FlankRules() {
        Flank.Settings s = FlankSample();
        Same(Flank.Multiplier(s, 0, 1, false, false), 1.0, 0, "no advantage from the front");
        Same(Flank.Multiplier(s, 1, 1, false, false), 1.0, 0, "none from the front corner either");
        Same(Flank.Multiplier(s, 2, 1, false, false), 1.20, 0.0001, "a flank is worth something");
        Same(Flank.Multiplier(s, 6, 1, false, false), 1.60, 0.0001, "dead astern is worth most");
        Same(Flank.Multiplier(null, 6, 1, false, false), 1.0, 0, "no settings, no advantage");

        Ok(Flank.Multiplier(s, 2, 2, false, false) > Flank.Multiplier(s, 2, 1, false, false),
            "converging fire adds");
        Same(Flank.Multiplier(s, 2, 9, false, false), Flank.Multiplier(s, 2, 3, false, false), 0,
            "the enfilade count is capped");
        Ok(Flank.Multiplier(s, 2, 1, true, false) > Flank.Multiplier(s, 2, 1, false, false),
            "cavalry presses a flank harder");
        Ok(Flank.Multiplier(s, 2, 1, false, true) > Flank.Multiplier(s, 2, 1, false, false),
            "a headquarters taken in flank suffers more");
        Ok(Flank.Multiplier(s, 6, 3, true, true) <= 2.0 + 1e-9, "the cap holds");

        for (int offset = 0; offset <= Arc.MaxOffset; offset++)
            Ok(Flank.Multiplier(s, offset, 1, false, false) >= 1.0,
                "the flank rule never reduces damage at offset " + offset);
    }

    // ---- assault ------------------------------------------------------------

    static Assault.Settings AssaultSample() {
        return new Assault.Settings {
            ByAttackNumber = new double[] { 1.00, 1.00, 0.68, 0.48, 0.34, 0.25 },
            ByGrade = new double[] { 0.00, 0.70, 1.00, 1.00 }
        };
    }

    static void AssaultRules() {
        Assault.Settings s = AssaultSample();
        Same(Assault.Multiplier(s, 1, 2, Arc.BandFront), 1.00, 0.0001, "the first attack is full weight");
        Same(Assault.Multiplier(s, 2, 2, Arc.BandFront), 0.68, 0.0001, "the second is not");
        Ok(Assault.Multiplier(s, 3, 2, Arc.BandFront) < Assault.Multiplier(s, 2, 2, Arc.BandFront),
            "each further assault is worse");
        Same(Assault.Multiplier(s, 9, 2, Arc.BandFront),
             Assault.Multiplier(s, 5, 2, Arc.BandFront), 0, "the table clamps");

        Same(Assault.Multiplier(s, 3, 0, Arc.BandFront), 1.00, 0.0001,
            "no works, no culmination - the stock rule stands");
        Same(Assault.Multiplier(s, 3, 2, Arc.BandFlank), 1.00, 0.0001,
            "an attack from a new quarter is not a repeat");
        Same(Assault.Multiplier(s, 3, 2, Arc.BandRear), 1.00, 0.0001,
            "nor is one from the rear");
        Ok(Assault.Multiplier(s, 2, 1, Arc.BandFront) > Assault.Multiplier(s, 2, 2, Arc.BandFront),
            "rifle pits punish a second attack less than fieldworks do");
        Same(Assault.Multiplier(null, 3, 2, Arc.BandFront), 1.0, 0, "no settings, no change");
        Same(Assault.Multiplier(s, 0, 2, Arc.BandFront), 1.0, 0, "a zeroth attack is nonsense");
    }

    // ---- cohesion -----------------------------------------------------------

    static Cohesion.Settings CohesionSample() {
        return new Cohesion.Settings {
            MarchFull = 10, Attacked = 12, WasAttacked = 7,
            ShortOfSupply = 10, SupplyMark = 50, BadWeather = 4,
            Rest = 14, RestEntrenched = 6,
            ByBand = new double[] { 1.00, 0.93, 0.84, 0.74 }
        };
    }

    static void CohesionRules() {
        Cohesion.Settings s = CohesionSample();

        Ok(Cohesion.Next(s, 0, 6, 6, true, false, 100, false, false) == 22,
            "a full march and an attack cost 22");
        Ok(Cohesion.Next(s, 0, 3, 6, false, false, 100, false, false) == 5,
            "half a march costs half");
        Ok(Cohesion.Next(s, 0, 0, 6, false, false, 40, false, false) == 10,
            "going short of supply costs");
        Ok(Cohesion.Next(s, 40, 0, 6, false, false, 100, false, false) == 26,
            "a quiet day in supply sheds strain");
        Ok(Cohesion.Next(s, 40, 0, 6, false, false, 100, false, true) == 20,
            "a quiet day dug in sheds more");
        Ok(Cohesion.Next(s, 5, 0, 6, false, false, 100, false, false) == 0,
            "strain cannot go below zero");
        Ok(Cohesion.Next(s, 95, 6, 6, true, true, 10, true, false) == Cohesion.Max,
            "strain cannot go above its maximum");
        Ok(Cohesion.Next(s, 0, 0, 0, false, false, 100, false, false) == 0,
            "a unit with no move allowance is handled");
        Ok(Cohesion.Next(s, 30, 0, 6, false, true, 100, false, false) == 37,
            "being attacked while standing still still costs");
        Ok(Cohesion.Next(null, 30, 6, 6, true, true, 0, true, false) == 30,
            "no settings, no change");

        Ok(Cohesion.Band(0) == 0 && Cohesion.Band(24) == 0 && Cohesion.Band(25) == 1
            && Cohesion.Band(99) == 3 && Cohesion.Band(100) == 3, "strain bands");
        Ok(Cohesion.Name(0) == "fresh" && Cohesion.Name(100) == "spent", "strain names");

        Same(Cohesion.Multiplier(s, 0), 1.00, 0.0001, "a fresh formation is at full weight");
        Same(Cohesion.Multiplier(s, 100), 0.74, 0.0001, "a spent one is not");
        for (int strain = 0; strain <= Cohesion.Max; strain++) {
            double m = Cohesion.Multiplier(s, strain);
            Ok(m <= 1.0 && m >= 0.1, "the strain multiplier stays in bounds at " + strain);
        }
        Same(Cohesion.Multiplier(null, 50), 1.0, 0, "no settings, no effect");

        // Strain must never be able to run away: repeated hard days then rest
        // has to come back to zero.
        int value = 0;
        for (int day = 0; day < 20; day++)
            value = Cohesion.Next(s, value, 6, 6, true, true, 20, true, false);
        Ok(value == Cohesion.Max, "twenty hard days reach the ceiling");
        for (int day = 0; day < 20; day++)
            value = Cohesion.Next(s, value, 0, 6, false, false, 100, false, true);
        Ok(value == 0, "twenty quiet days come all the way back");
    }

    // ---- command ------------------------------------------------------------

    static Command.Settings CommandSample() {
        return new Command.Settings {
            Reach = 4, FallPerHex = 0.035, Floor = 0.70,
            ArmyFallback = 0.93, Headless = 0.78,
            CavalryBonusReach = 6,
            ExemptArtillery = false, ExemptEngineer = true
        };
    }

    static void CommandRules() {
        Command.Settings s = CommandSample();
        int div = (int)FieldRole.Division;

        Same(Command.Multiplier(s, div, 0, 0), 1.0, 0.0001, "a division on its commander is in hand");
        Same(Command.Multiplier(s, div, 4, 4), 1.0, 0.0001, "and still in hand at the edge of reach");
        Same(Command.Multiplier(s, div, 6, 6), 1.0 - 0.07, 0.0001, "two hexes beyond reach costs");
        Ok(Command.Multiplier(s, div, 40, 40) >= 0.70 - 1e-9, "the floor holds");
        Same(Command.Multiplier(s, div, Command.NoCommander, 2), 0.93, 0.0001,
            "falling back on the army commander costs a little");
        Same(Command.Multiplier(s, div, Command.NoCommander, Command.NoCommander), 0.78, 0.0001,
            "no commander at all costs more");

        Same(Command.Multiplier(s, (int)FieldRole.Army, 40, 40), 1.0, 0, "an army answers to nobody");
        Same(Command.Multiplier(s, (int)FieldRole.Corps, 40, 40), 1.0, 0, "nor does a corps");
        Same(Command.Multiplier(s, (int)FieldRole.Engineer, 40, 40), 1.0, 0, "engineers are exempt");
        Ok(Command.Multiplier(s, (int)FieldRole.Artillery, 40, 40) < 1.0, "guns are not exempt");
        Ok(Command.Multiplier(s, (int)FieldRole.Cavalry, 9, 9) == 1.0,
            "cavalry keeps its longer reach");
        Ok(Command.Multiplier(s, (int)FieldRole.Cavalry, 14, 14) < 1.0,
            "but not without limit");
        Same(Command.Multiplier(null, div, 40, 40), 1.0, 0, "no settings, no effect");

        // Never rises above one, never falls below the floor, monotonic.
        double previous = 1.0;
        for (int d = 0; d < 40; d++) {
            double m = Command.Multiplier(s, div, d, d);
            Ok(m <= 1.0 + 1e-9 && m >= 0.70 - 1e-9, "command multiplier in bounds at " + d);
            Ok(m <= previous + 1e-9, "command multiplier does not rise at " + d);
            previous = m;
        }
    }

    // ---- haul ---------------------------------------------------------------

    static Haul.Settings HaulSample() {
        return new Haul.Settings {
            Rail = 0.35, Road = 0.70,
            ByTerrain = new double[] { 1.25, 0.70, 1.70, 1.55, 2.10, 1.00, 2.60, 1.00, 1.30 },
            Mud = 1.35, UnbridgedWater = 14.0, Bridge = 1.20,
            Minimum = 1, Maximum = 60
        };
    }

    static void HaulRules() {
        Haul.Settings s = HaulSample();

        int rail = Haul.Penalty(s, 10, FieldTerrain.Open, false, true, false, false, false, false);
        int road = Haul.Penalty(s, 10, FieldTerrain.Road, true, false, false, false, false, false);
        int open = Haul.Penalty(s, 10, FieldTerrain.Open, false, false, false, false, false, false);
        int hill = Haul.Penalty(s, 10, FieldTerrain.Hill, false, false, false, false, false, false);
        int mountain = Haul.Penalty(s, 10, FieldTerrain.Mountain, false, false, false, false, false, false);
        Ok(rail < road && road < open && open < hill && hill < mountain,
            "rail beats road beats open beats hill beats mountain");

        int dry = Haul.Penalty(s, 10, FieldTerrain.Open, false, false, false, false, false, false);
        int wet = Haul.Penalty(s, 10, FieldTerrain.Open, false, false, false, false, true, false);
        Ok(wet > dry, "rain costs on open ground");
        Ok(Haul.Penalty(s, 10, FieldTerrain.Open, false, true, false, false, true, false) == rail,
            "rain does not touch the railway");
        Ok(Haul.Penalty(s, 10, FieldTerrain.Open, false, false, false, false, true, true) == dry,
            "frozen ground is not mud");

        int bridged = Haul.Penalty(s, 10, FieldTerrain.Open, false, false, true, false, false, false);
        int broken = Haul.Penalty(s, 10, FieldTerrain.Open, false, false, true, true, false, false);
        int water = Haul.Penalty(s, 10, FieldTerrain.Water, false, false, false, false, false, false);
        Ok(broken > bridged, "a broken span is no route");
        Ok(water > bridged, "neither is an unbridged river");
        Ok(broken >= water, "a destroyed crossing is treated like open water");

        Ok(Haul.Penalty(s, 0, FieldTerrain.Open, false, false, false, false, false, false) >= 1,
            "a free tile still has a floor of cost");
        Ok(Haul.Penalty(s, 98, FieldTerrain.Mountain, false, false, false, false, true, false) <= 60,
            "the ceiling holds");
        Ok(Haul.Penalty(s, 100, FieldTerrain.Open, true, true, true, false, true, false) == 100,
            "an impassable native route must stay impassable");
        Ok(Haul.Penalty(null, 7, FieldTerrain.Mountain, false, false, false, false, false, false) == 7,
            "no settings, no change");

        for (int native = 0; native < 40; native++) {
            for (int terrain = 0; terrain < FieldTerrain.Classes; terrain++) {
                int p = Haul.Penalty(s, native, terrain, false, false, false, false, true, false);
                Ok(p >= 1 && p <= 60, "haul penalty in bounds for " + native + "/" + terrain);
            }
        }
    }

    // ---- order of march -----------------------------------------------------

    static void MarchRules() {
        List<March.Entry> list = new List<March.Entry>();
        // index, role, inContact, touchingOwnCommand, hp, strain, known
        list.Add(new March.Entry(0, (int)FieldRole.Cavalry, false, false, 100, 0, true));
        list.Add(new March.Entry(1, (int)FieldRole.Division, false, false, 100, 0, true));
        list.Add(new March.Entry(2, (int)FieldRole.Corps, false, false, 100, 0, true));
        list.Add(new March.Entry(3, (int)FieldRole.Engineer, false, false, 100, 0, true));
        list.Add(new March.Entry(4, (int)FieldRole.Division, true, false, 100, 0, true));
        list.Add(new March.Entry(5, (int)FieldRole.Division, false, true, 100, 0, true));
        list.Add(new March.Entry(6, (int)FieldRole.Artillery, false, false, 100, 0, true));

        int[] order = March.Order(list);
        int[] expected = { 4, 3, 2, 5, 1, 6, 0 };
        bool match = order.Length == expected.Length;
        for (int i = 0; match && i < order.Length; i++) match = order[i] == expected[i];
        Ok(match, "contact, engineers, headquarters, formed divisions, the rest, guns, cavalry");

        // Fresher and less strained formations lead within a group.
        List<March.Entry> wear = new List<March.Entry>();
        wear.Add(new March.Entry(0, (int)FieldRole.Division, false, false, 50, 0, true));
        wear.Add(new March.Entry(1, (int)FieldRole.Division, false, false, 100, 40, true));
        wear.Add(new March.Entry(2, (int)FieldRole.Division, false, false, 100, 10, true));
        int[] wearOrder = March.Order(wear);
        Ok(wearOrder[0] == 2 && wearOrder[1] == 1 && wearOrder[2] == 0,
            "the strongest and freshest division leads");

        // A list of nobody we know is handed back untouched.
        List<March.Entry> strangers = new List<March.Entry>();
        for (int i = 0; i < 5; i++)
            strangers.Add(new March.Entry(i, (int)FieldRole.Division, false, false, 10 * i, i, false));
        int[] same = March.Order(strangers);
        bool unchanged = true;
        for (int i = 0; i < same.Length; i++) if (same[i] != i) unchanged = false;
        Ok(unchanged, "a list with none of our formations keeps the engine's order");

        // Unknowns never jump ahead of known formations, and keep their own order.
        List<March.Entry> mixed = new List<March.Entry>();
        mixed.Add(new March.Entry(0, (int)FieldRole.Division, false, false, 10, 0, false));
        mixed.Add(new March.Entry(1, (int)FieldRole.Cavalry, false, false, 10, 0, true));
        mixed.Add(new March.Entry(2, (int)FieldRole.Division, false, false, 90, 0, false));
        int[] mixedOrder = March.Order(mixed);
        Ok(mixedOrder[0] == 1 && mixedOrder[1] == 0 && mixedOrder[2] == 2,
            "unknown units go last, in the order they came");

        Ok(March.Order(null).Length == 0, "a null list is handled");

        // The comparison must be a total order: antisymmetric and transitive
        // over a representative spread.
        List<March.Entry> spread = new List<March.Entry>();
        int n = 0;
        for (int role = 0; role < 6; role++)
            for (int contact = 0; contact < 2; contact++)
                for (int touching = 0; touching < 2; touching++)
                    for (int hp = 0; hp <= 100; hp += 50)
                        spread.Add(new March.Entry(n++, role, contact == 1, touching == 1, hp, hp / 2, true));
        for (int i = 0; i < spread.Count; i++) {
            for (int j = 0; j < spread.Count; j++) {
                int ab = March.Compare(spread[i], spread[j]);
                int ba = March.Compare(spread[j], spread[i]);
                if (ab != -ba) { Ok(false, "comparison is not antisymmetric at " + i + "," + j); i = spread.Count; break; }
            }
        }
        Ok(true, "comparison is antisymmetric across " + spread.Count + " shapes");
    }

    // ---- discipline ---------------------------------------------------------

    static void DisciplineRules() {
        Discipline.Settings s = new Discipline.Settings {
            FrontalByGrade = new double[] { 1.00, 0.72, 0.50, 0.38 },
            Flank = 1.25, Rear = 1.40, MinimumPositive = 0.01
        };

        Same(Discipline.Ratio(s, -0.5, Arc.BandFront, 3), -0.5, 0,
            "a refusal by the engine is left alone");
        Same(Discipline.Ratio(s, 1.0, Arc.Unknown, 3), 1.0, 0,
            "an unknown arc changes nothing");
        Same(Discipline.Ratio(s, 1.0, Arc.BandFront, 0), 1.0, 0,
            "an attack on troops in the open is left alone");
        Same(Discipline.Ratio(s, 1.0, Arc.BandFront, 2), 0.50, 0.0001,
            "a frontal attack on fieldworks looks much worse");
        Ok(Discipline.Ratio(s, 1.0, Arc.BandFront, 3) < Discipline.Ratio(s, 1.0, Arc.BandFront, 1),
            "the stronger the works the worse it looks");
        Ok(Discipline.Ratio(s, 1.0, Arc.BandFlank, 2) > 1.0, "a flank attack looks better");
        Ok(Discipline.Ratio(s, 1.0, Arc.BandRear, 2) > Discipline.Ratio(s, 1.0, Arc.BandFlank, 2),
            "the rear looks better still");
        Ok(Discipline.Ratio(s, 0.0001, Arc.BandFront, 3) >= 0.01 - 1e-12,
            "a positive figure is never pushed to zero or below");
        Same(Discipline.Ratio(null, 1.0, Arc.BandFront, 3), 1.0, 0, "no settings, no change");

        for (int grade = 0; grade < Works.Grades; grade++) {
            for (int band = 0; band <= 2; band++) {
                double value = Discipline.Ratio(s, 0.6, band, grade);
                Ok(value > 0, "a wanted attack is never vetoed, grade " + grade + " band " + band);
            }
        }
    }

    // ---- codecs -------------------------------------------------------------

    static void PackedCodecs() {
        Dictionary<int, int> source = new Dictionary<int, int>();
        source[7] = 0;            // a default, which should not be written
        source[1234] = 55;
        source[-9] = 100;
        string text = Packed.EncodeMap(source, 0, Cohesion.Max);
        Dictionary<int, int> back;
        Ok(Packed.TryDecodeMap(text, 0, Cohesion.Max, out back), "a strain map round-trips");
        Ok(back.Count == 2, "defaults are not stored");
        Ok(back[1234] == 55 && back[-9] == 100, "values survive the round trip");

        Ok(Packed.TryDecodeMap(Packed.EncodeMap(new Dictionary<int, int>(), 0, 100), 0, 100, out back)
            && back.Count == 0, "an empty map round-trips");

        Ok(!Packed.TryDecodeMap(null, 0, 100, out back), "null is rejected");
        Ok(!Packed.TryDecodeMap("", 0, 100, out back), "empty is rejected");
        Ok(!Packed.TryDecodeMap("2;1:5", 0, 100, out back), "a future version is rejected");
        Ok(!Packed.TryDecodeMap("1;1:5,1:6", 0, 100, out back), "a duplicate key is rejected");
        Ok(!Packed.TryDecodeMap("1;1:500", 0, 100, out back), "an out of range value is rejected");
        Ok(!Packed.TryDecodeMap("1;bad", 0, 100, out back), "rubbish is rejected");
        Ok(!Packed.TryDecodeMap("1;1:", 0, 100, out back), "a missing value is rejected");
        Ok(!Packed.TryDecodeMap("nope", 0, 100, out back), "a missing version is rejected");
        Ok(back.Count == 0, "a rejected map comes back empty rather than half-read");

        // Values are clamped on the way in, not silently dropped.
        Dictionary<int, int> big = new Dictionary<int, int>();
        big[1] = 9999;
        Ok(Packed.TryDecodeMap(Packed.EncodeMap(big, 0, 100), 0, 100, out back)
            && back[1] == 100, "an over-large value is clamped when written");

        int[] faces = new int[Packed.Rotations];
        for (int i = 0; i < faces.Length; i++) faces[i] = -1;
        faces[0] = 0; faces[3] = 3; faces[6] = 1;
        string encoded = Packed.EncodeFaces(faces);
        int[] decoded;
        Ok(Packed.TryDecodeFaces(encoded, out decoded), "a facing table round-trips");
        Ok(decoded[0] == 0 && decoded[3] == 3 && decoded[6] == 1 && decoded[1] == -1,
            "observed and unobserved rotations both survive");
        Ok(!Packed.TryDecodeFaces("1;01234567", out decoded),
            "a face outside the six is rejected");
        Ok(!Packed.TryDecodeFaces("1;012", out decoded), "a short table is rejected");
        Ok(!Packed.TryDecodeFaces("9;--------", out decoded), "a future version is rejected");
        Ok(Packed.TryDecodeFaces(Packed.EncodeFaces(null), out decoded),
            "an empty table round-trips");
    }

    // ---- the shipped data tables --------------------------------------------

    static void Tables(string folder) {
        string rulesPath = Path.Combine(folder, "field-rules.txt");
        string rosterPath = Path.Combine(folder, "order-of-battle.txt");
        if (!File.Exists(rulesPath) || !File.Exists(rosterPath)) {
            Ok(false, "the data tables were not found in " + folder);
            return;
        }

        FieldRules rules = null;
        try {
            using (StreamReader reader = new StreamReader(rulesPath))
                rules = new FieldRules(reader);
        } catch (Exception e) {
            Ok(false, "field-rules.txt does not parse: " + e.Message);
        }
        if (rules != null) {
            Ok(rules.Count > 30, "field-rules.txt has " + rules.Count + " settings");
            // Built by exactly the code the mod runs at load, so the shipped
            // table is checked against the real ranges rather than a copy.
            try {
                FieldSettings settings = new FieldSettings(rules);
                Ok(settings.WorksRules.CoverByArc.Length == Arc.MaxOffset + 1,
                    "every shipped setting is present and in range");
                Ok(settings.FortifiedMarkers.Length >= 1, "at least one works marker is defined");
                Ok(settings.WorksRules.CoverByArc[0] >= settings.WorksRules.CoverByArc[Arc.MaxOffset],
                    "the shipped cover curve does not rise towards the rear");
                for (int i = 1; i <= Arc.MaxOffset; i++)
                    Ok(settings.WorksRules.CoverByArc[i] <= settings.WorksRules.CoverByArc[i - 1],
                        "shipped cover curve is monotonic at " + i);
                for (int i = 1; i <= Arc.MaxOffset; i++)
                    Ok(settings.FlankRules.ByArc[i] >= settings.FlankRules.ByArc[i - 1],
                        "shipped flank curve is monotonic at " + i);
                for (int i = 2; i < settings.AssaultRules.ByAttackNumber.Length; i++)
                    Ok(settings.AssaultRules.ByAttackNumber[i]
                        <= settings.AssaultRules.ByAttackNumber[i - 1],
                        "shipped assault curve is monotonic at " + i);
                for (int i = 1; i < Cohesion.Bands; i++)
                    Ok(settings.CohesionRules.ByBand[i] <= settings.CohesionRules.ByBand[i - 1],
                        "shipped strain curve is monotonic at " + i);
                Ok(settings.HaulRules.Rail < settings.HaulRules.Road,
                    "the shipped tables make rail cheaper than road");
            } catch (Exception e) {
                Ok(false, "shipped settings rejected: " + e.Message);
            }
        }

        OrderOfBattle roster = null;
        try {
            using (StreamReader reader = new StreamReader(rosterPath))
                roster = new OrderOfBattle(reader);
        } catch (Exception e) {
            Ok(false, "order-of-battle.txt does not parse: " + e.Message);
        }
        if (roster != null) {
            Ok(roster.Count == 10, "ten Brotherton formations");
            Ok(TacticalReadiness.CanConverge(true,6,12,1,false,74),"formed infantry supplies another firing angle");
            Ok(!TacticalReadiness.CanConverge(false,12,12,8,false,0),"headquarters and guns never add an infantry angle");
            Ok(!TacticalReadiness.CanConverge(true,5,12,8,false,0),"shattered brigade adds no angle");
            Ok(!TacticalReadiness.CanConverge(true,12,12,0,false,0),"empty cartridge boxes");
            Ok(!TacticalReadiness.CanConverge(true,12,12,8,true,0),"transported formation");
            Ok(!TacticalReadiness.CanConverge(true,12,12,8,false,75),"spent formation");
            Ok(!TacticalReadiness.CanConverge(true,12,0,8,false,0),"invalid strength");
            Ok(!TacticalReadiness.CanConverge(true,13,12,8,false,0),"invalid excess strength");
            for(int x=0;x<16;x++)for(int bearing=0;bearing<12;bearing++){
                double dx,dy,ox,oy;
                Ok(MarkGeometry.Direction(x,8,bearing,out dx,out dy),"mark direction exists");
                Ok(Math.Abs(dx*dx+dy*dy-1)<1e-9,"unit-length mark direction");
                Ok(MarkGeometry.Direction(x,8,(bearing+6)%12,out ox,out oy)
                    && Math.Abs(dx+ox)<1e-9 && Math.Abs(dy+oy)<1e-9,"opposite front");
            }
            for(int round=1;round<=13;round++) {
                for(int strain=0;strain<=100;strain++) {
                    int actualRound,actualStrain;
                    Ok(RefreshState.TryDecode(RefreshState.Encode(round,strain),out actualRound,out actualStrain)
                       && actualRound==round && actualStrain==strain,"atomic refresh round and strain round-trip");
                }
            }
            foreach(string invalid in new string[]{null,"","2;1;0","1;0;10","1;3;101","1;3;-1","1;3;20;1","1; 3;20"}) {
                int r,s;Ok(!RefreshState.TryDecode(invalid,out r,out s),"malformed refresh rejected");
            }
            Ok(roster.Armies("ANA Union").Count == 1, "one Federal root HQ");
            Ok(roster.Armies("ANA Confederacy").Count == 1, "one Confederate root HQ");
            foreach (string root in new[]{"palmer","stewart"}) {
                Ok(roster.FindByUnitName("ANA Headquarters [HQ "+root+"]").Key == root, "HQ key");
                for(int i=1;i<=3;i++) {
                    string key=root+"-"+i;
                    Ok(roster.ArmyOf(key)==root, "brigade belongs to its division");
                    Ok(roster.FindByUnitName("ANA Brigade ["+key+"]").Key==key, "brigade key");
                }
                Ok(roster.ArmyOf(root+"-battery")==root,"battery parent");
            }
            Ok(roster.FindByUnitName("ANA Unrelated [baird-1]")==null,"unrelated unit excluded");
        }

        // The counter names the build actually ships must yield their keys.
        Ok(UnitKey.Of("GOG Bateâ€™s Division [bate]") == "bate", "a division name yields its key");
        Ok(UnitKey.Of("GOG George H. Thomas [thomas]") == "thomas", "a commander name yields its key");
        Ok(UnitKey.Of("GOG 4th Division, XVII Corps [seventeenth-four]") == "seventeenth-four",
            "a hyphenated key survives");
        Ok(UnitKey.Of("GOG 1st Michigan Engineers Detachment [michigan-engineers]")
            == "michigan-engineers", "an engineer detachment yields its key");
        Ok(UnitKey.Of("Panzer IV") == null, "another mod's unit has no key");
        Ok(UnitKey.Of("GOG Something") == null, "a GOG unit with no bracket has no key");
        Ok(UnitKey.Of("GOG Something [Bad Key]") == null, "a key with spaces is refused");
        Ok(UnitKey.Of("GOG Something []") == null, "an empty bracket is refused");
        Ok(UnitKey.Of(null) == null, "a null name is handled");

        // Malformed tables must be refused rather than half-read.
        Refuses("a = 1\na = 2", "a duplicate key");
        Refuses("a", "a line with no value");
        Refuses("= 2", "a line with no key");
        Refuses("# only a comment", "a table with no settings");
        RefusesRoster("GOG Union|a|b|division", "a parent that does not exist");
        RefusesRoster("GOG Union|a|-|division", "a division with no parent");
        RefusesRoster("GOG Union|a|-|army\nGOG Union|a|a|division", "a duplicate key");
        RefusesRoster("GOG Union|a|-|army\nGOG Union|b|a|division\nGOG Union|c|b|division",
            "a division reporting to a division");
        RefusesRoster("GOG Union|a|-|army\nGOG Confederacy|b|a|division", "a parent across sides");
        RefusesRoster("GOG Union|a|-|army\nGOG Union|b|a|wizard", "an unknown role");
        RefusesRoster("GOG Union|a|-|army\nGOG Union|b|a", "a line with three fields");
    }

    static void Refuses(string text, string what) {
        bool threw = false;
        try { using (StringReader reader = new StringReader(text)) new FieldRules(reader); }
        catch { threw = true; }
        Ok(threw, "field-rules refuses " + what);
    }

    static void RefusesRoster(string text, string what) {
        bool threw = false;
        try { using (StringReader reader = new StringReader(text)) new OrderOfBattle(reader); }
        catch { threw = true; }
        Ok(threw, "order-of-battle refuses " + what);
    }
}

