using System;

namespace GatesOfGeorgia.Field {

    /// Turns the one text table into the typed settings each rule wants.
    ///
    /// Reading happens once, at load. If anything in the table is missing,
    /// malformed or out of range the constructor throws and the whole module
    /// stands down, which leaves every stock rule in place. That is the
    /// intended behaviour: a half-loaded rule set would change the campaign in
    /// a way nobody chose.
    public sealed class FieldSettings {

        public readonly bool DoWorks, DoFlank, DoAssault, DoCohesion,
                             DoCommand, DoHaul, DoMarch, DoDiscipline, Report;

        public readonly Works.Settings WorksRules;
        public readonly Flank.Settings FlankRules;
        public readonly Assault.Settings AssaultRules;
        public readonly bool AssaultRespectsPlayerSetting;
        public readonly Cohesion.Settings CohesionRules;
        public readonly Command.Settings CommandRules;
        public readonly Haul.Settings HaulRules;
        public readonly bool HaulNeedsComplexSupplies;
        public readonly Discipline.Settings DisciplineRules;
        public readonly string[] FortifiedMarkers;

        public FieldSettings(FieldRules r) {
            if (r == null) throw new ArgumentNullException("r");

            DoWorks = r.Flag("module_works");
            DoFlank = r.Flag("module_flank");
            DoAssault = r.Flag("module_assault");
            DoCohesion = r.Flag("module_cohesion");
            DoCommand = r.Flag("module_command");
            DoHaul = r.Flag("module_haul");
            DoMarch = r.Flag("module_march");
            DoDiscipline = r.Flag("module_discipline");
            Report = r.Flag("report_on_arming");

            FortifiedMarkers = r.TextList("works_tile_markers", 1);

            WorksRules = new Works.Settings {
                CoverByArc = r.ArcCurve("works_cover_by_arc", 0.0, 1.0),
                FrontalByGrade = r.Curve("works_frontal_by_grade", Works.Grades, 0.5, 4.0),
                ByTerrain = r.Curve("works_by_terrain", FieldTerrain.Classes, 0.5, 2.0),
                ByAttacker = r.Curve("works_by_attacker", Arm.Classes, 0.5, 2.0),
                MinimumDamageFraction = r.Number("works_min_damage_fraction", 0.02, 0.9),
                MaximumScale = r.Number("works_max_scale", 1.0, 6.0),
                ConstructedShare = r.Number("works_terrain_constructed_share", 0.0, 1.0)
            };

            FlankRules = new Flank.Settings {
                ByArc = r.ArcCurve("flank_damage_by_arc", 1.0, 3.0),
                EnfiladeStep = r.Number("flank_enfilade_step", 0.0, 0.5),
                EnfiladeMax = r.Integer("flank_enfilade_max", 0, 5),
                CavalryBonus = r.Number("flank_cavalry_bonus", 1.0, 3.0),
                CommanderTargetBonus = r.Number("flank_commander_bonus", 1.0, 3.0),
                Maximum = r.Number("flank_maximum", 1.0, 4.0)
            };

            AssaultRules = new Assault.Settings {
                ByAttackNumber = r.Curve("assault_by_attack_number", 6, 0.1, 1.0),
                ByGrade = r.Curve("assault_by_grade", Works.Grades, 0.0, 1.0)
            };
            AssaultRespectsPlayerSetting = r.Flag("assault_respect_player_setting");

            CohesionRules = new Cohesion.Settings {
                MarchFull = r.Integer("cohesion_march_full", 0, 50),
                Attacked = r.Integer("cohesion_attacked", 0, 50),
                WasAttacked = r.Integer("cohesion_was_attacked", 0, 50),
                ShortOfSupply = r.Integer("cohesion_short_of_supply", 0, 50),
                SupplyMark = r.Integer("cohesion_supply_mark", 0, 100),
                BadWeather = r.Integer("cohesion_bad_weather", 0, 50),
                Rest = r.Integer("cohesion_rest", 1, 50),
                RestEntrenched = r.Integer("cohesion_rest_entrenched", 0, 50),
                ByBand = r.Curve("cohesion_by_band", Cohesion.Bands, 0.3, 1.0)
            };

            CommandRules = new Command.Settings {
                Reach = r.Integer("command_reach", 0, 40),
                FallPerHex = r.Number("command_fall_per_hex", 0.0, 0.2),
                Floor = r.Number("command_floor", 0.3, 1.0),
                ArmyFallback = r.Number("command_army_fallback", 0.5, 1.0),
                Headless = r.Number("command_headless", 0.3, 1.0),
                CavalryBonusReach = r.Integer("command_cavalry_bonus_reach", 0, 40),
                ExemptArtillery = r.Flag("command_exempt_artillery"),
                ExemptEngineer = r.Flag("command_exempt_engineer")
            };

            HaulRules = new Haul.Settings {
                Rail = r.Number("haul_rail", 0.05, 2.0),
                Road = r.Number("haul_road", 0.05, 2.0),
                ByTerrain = r.Curve("haul_by_terrain", FieldTerrain.Classes, 0.1, 6.0),
                Mud = r.Number("haul_mud", 1.0, 3.0),
                UnbridgedWater = r.Number("haul_unbridged_water", 1.0, 60.0),
                Bridge = r.Number("haul_bridge", 0.5, 6.0),
                Minimum = r.Integer("haul_minimum", 0, 10),
                Maximum = r.Integer("haul_maximum", 5, 500)
            };
            HaulNeedsComplexSupplies = r.Flag("haul_requires_complex_supplies");

            DisciplineRules = new Discipline.Settings {
                FrontalByGrade = r.Curve("discipline_frontal_by_grade", Works.Grades, 0.05, 2.0),
                Flank = r.Number("discipline_flank", 0.5, 3.0),
                Rear = r.Number("discipline_rear", 0.5, 3.0),
                MinimumPositive = r.Number("discipline_minimum_positive", 0.0001, 1.0)
            };
        }
    }
}
