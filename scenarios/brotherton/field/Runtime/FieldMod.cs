using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field {

    /// The Gates of Georgia - Field Command.
    ///
    /// Eight rules that make the Atlanta campaign behave like the campaign it
    /// was, built on the engine's own arithmetic rather than beside it:
    ///
    ///   works        fieldworks that point somewhere, so a line held
    ///                frontally is very hard to shift and the same line taken
    ///                in reverse is not
    ///   flank        a turned flank, and converging fire from more than one
    ///                quarter, as the thing that actually breaks a position
    ///   assault      the second and third attack of the day on the same
    ///                works going in over the ground and the losses of the
    ///                first
    ///   cohesion     strain, so that an army cannot attack every day
    ///   command      a division beyond its commander's reach as a worse
    ///                instrument than the same division in hand
    ///   haul         supply weighted by rail, road and broken country, which
    ///                is what tied both armies to the Western &amp; Atlantic
    ///   march        an AI that advances as a body instead of a scatter
    ///   discipline   an AI that will not walk into earthworks
    ///
    /// Each is a postfix on one step of the stock pipeline, writing into the
    /// breakdown field that step already reports, so every effect appears in
    /// the game's own battle preview and none of it is hidden. Each stands
    /// down on its own if its seam is missing, and the audit says so in the
    /// client rather than only in Player.log.
    ///
    /// Single player only, and scoped per formation: a unit takes part only if
    /// its permanent scenario key is in the order of battle. Everything else
    /// on the board keeps the stock rules exactly.
    public sealed class GatesFieldMod : GameModification {

        const string ReportId = "ana.hexofsteel.brotherton.field.report.1";
        const string RulesResource = "GatesOfGeorgia.Field.Rules";
        const string RosterResource = "GatesOfGeorgia.Field.OrderOfBattle";
        const string RulesFile = "field-rules.txt";
        const string RosterFile = "order-of-battle.txt";

        CombatMod combat;
        CohesionMod cohesion;
        CommandMod command;
        HaulMod haul;
        ConductMod conduct;
        FacingWatch facing;
        Harmony report;
        Readout readout;
        MapMarks marks;

        static string headline;
        static bool shown;

        public GatesFieldMod(Mod mod) : base(mod) { }

        public override void OnModInitialization(Mod mod) {
            if (combat != null) return;
            try {
                fromDisk.Clear();
                string from = mod == null ? null : mod.InstallLocation;
                FieldRules rules;
                OrderOfBattle roster;
                using (TextReader reader = Open(from, RulesFile, RulesResource))
                    rules = new FieldRules(reader);
                using (TextReader reader = Open(from, RosterFile, RosterResource))
                    roster = new OrderOfBattle(reader);
                FieldSettings settings = new FieldSettings(rules);

                Board.Rules = rules;
                Board.Roster = roster;
                Board.FortifiedMarkers = settings.FortifiedMarkers;

                if (!ModStore.Bind()) throw new InvalidOperationException("per-save store unavailable; field command will not arm.");

                SeamAudit audit = new SeamAudit();
                CombatMod.Declare(audit);
                CohesionMod.Declare(audit);
                CommandMod.Declare(audit);
                HaulMod.Declare(audit);
                ConductMod.Declare(audit);
                FacingWatch.Declare(audit);

                facing = new FacingWatch();
                if (facing.Start(audit)) audit.Armed("facing");

                combat = new CombatMod();
                if (settings.DoWorks || settings.DoFlank || settings.DoAssault) {
                    if (combat.Start(settings, audit)) audit.Armed("combat");
                } else audit.Skipped("combat", "switched off");

                cohesion = new CohesionMod();
                if (cohesion.Start(settings, audit)) audit.Armed("cohesion");

                command = new CommandMod();
                if (command.Start(settings, audit)) audit.Armed("command");

                haul = new HaulMod();
                if (haul.Start(settings, audit)) audit.Armed("haul");

                conduct = new ConductMod();
                if (conduct.Start(settings, audit)) audit.Armed("conduct");

                ModStore.Note(audit.Report() + " order of battle: " + roster.Count
                    + " formations. rules: " + rules.Count + " settings."
                    + (fromDisk.Count == 0 ? ""
                        : " read from the mod folder rather than the assembly: "
                          + string.Join(", ", fromDisk.ToArray()) + ".")
                    + (ModStore.Persistent ? "" : " per-save store unavailable, so"
                        + " strain and facing calibration are session-only."));

                readout = new Readout();
                readout.Start(settings);
                if (from==null || !File.Exists(Path.Combine(from,"HideFieldMarks.option"))) {
                    marks = new MapMarks(); marks.Start(settings);
                }
                headline = settings.Report ? audit.Headline() : null;
                shown = false;
                if (headline != null) WatchForScenarioStart();

                if (audit.ArmedCount == 0)
                    ModStore.Note("nothing armed; the campaign plays exactly as it does "
                        + "without this module.");
            } catch (Exception e) {
                OnModUnloaded();
                ModStore.Note("not loaded; every stock rule is unchanged. " + e.Message);
            }
        }

        public override void OnModUnloaded() {
            if (marks != null) { marks.Stop(); marks = null; }
            if (readout != null) { readout.Stop(); readout = null; }
            if (report != null) { report.UnpatchAll(ReportId); report = null; }
            if (conduct != null) { conduct.Stop(); conduct = null; }
            if (haul != null) { haul.Stop(); haul = null; }
            if (command != null) { command.Stop(); command = null; }
            if (cohesion != null) { cohesion.Stop(); cohesion = null; }
            if (combat != null) { combat.Stop(); combat = null; }
            if (facing != null) { facing.Stop(); facing = null; }
            Board.Rules = null;
            Board.Roster = null;
            Board.FortifiedMarkers = new string[0];
            Board.Forget();
            ModStore.Forget();
            ModStore.Release();
            headline = null;
            shown = false;
        }

        /// Prefer a table sitting next to the mod, fall back to the copy built
        /// into the assembly.
        ///
        /// The embedded copy is what makes the module self-contained; the file
        /// on disk is what makes it tunable by somebody who installed a zip
        /// and has no compiler. A file that is present but malformed is *not*
        /// quietly ignored in favour of the embedded one - that would mean an
        /// edit silently did nothing - so it throws, the module stands down,
        /// and the audit says which file was at fault.
        /// Names of the tables that came off disk rather than out of the
        /// assembly. Recorded rather than logged: Open does no Unity work, so
        /// it can be exercised by the pre-flight outside the player, and the
        /// notice reads better next to the audit than before it.
        static readonly List<string> fromDisk = new List<string>();

        static TextReader Open(string folder, string fileName, string resource) {
            if (!string.IsNullOrEmpty(folder)) {
                string path = Path.Combine(folder, fileName);
                bool there;
                try { there = File.Exists(path); } catch { there = false; }
                if (there) {
                    if (!fromDisk.Contains(fileName)) fromDisk.Add(fileName);
                    return new StreamReader(path);
                }
            }
            Stream stream = typeof(GatesFieldMod).Assembly.GetManifestResourceStream(resource);
            if (stream == null) throw new InvalidDataException("missing embedded " + resource);
            return new StreamReader(stream);
        }

        /// The audit is interesting to a player at the moment a scenario
        /// starts, not while they are in the main menu, so the one line is held
        /// back until then. If this seam is missing the line still goes to
        /// Player.log and nothing else changes.
        void WatchForScenarioStart() {
            try {
                var hook = AccessTools.Method(typeof(MapGO), "StartScenario");
                if (hook == null || hook.ReturnType != typeof(void)) return;
                report = new Harmony(ReportId);
                report.Patch(hook, postfix: new HarmonyMethod(typeof(GatesFieldMod), "AfterScenarioStart"));
            } catch {
                report = null;
            }
        }

        static void AfterScenarioStart() {
            try {
                if (shown || headline == null) return;
                if (Board.Active() == null) return;
                shown = true;
                if (UIManager.instance != null) UIManager.ShowMessage(headline, 6f);
            } catch { }
        }
    }
}

