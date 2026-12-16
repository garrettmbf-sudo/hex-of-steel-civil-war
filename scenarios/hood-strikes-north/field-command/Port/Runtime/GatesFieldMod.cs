using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;

namespace GatesOfGeorgia.Field;

public sealed class HoodFieldCommandMod : GameModification
{
	private const string ReportId = "hsn.columbia.field.report.1";

	private const string RulesResource = "GatesOfGeorgia.Field.Rules";

	private const string RosterResource = "GatesOfGeorgia.Field.OrderOfBattle";

	private const string RulesFile = "hood-field-rules.txt";

	private const string RosterFile = "hood-order-of-battle.txt";

	private CombatMod combat;

	private CohesionMod cohesion;

	private CommandMod command;

	private HaulMod haul;

	private ConductMod conduct;

	private FacingWatch facing;

	private Harmony report;

	private Readout readout;

	private MapMarks marks;
	private HSN.LinePressure.LinePressureMod pressure;

	private static string headline;

	private static bool shown;

	private static readonly List<string> fromDisk = new List<string>();

	public HoodFieldCommandMod(Mod mod)
		: base(mod)
	{
	}

	public override void OnModInitialization(Mod mod)
	{
		if (combat != null)
		{
			return;
		}
		try
		{
			fromDisk.Clear();
			string text = mod?.InstallLocation;
			FieldRules fieldRules;
			using (TextReader source = Open(text, "hood-field-rules.txt", "GatesOfGeorgia.Field.Rules"))
			{
				fieldRules = new FieldRules(source);
			}
			OrderOfBattle orderOfBattle;
			using (TextReader source2 = Open(text, "hood-order-of-battle.txt", "GatesOfGeorgia.Field.OrderOfBattle"))
			{
				orderOfBattle = new OrderOfBattle(source2);
			}
			FieldSettings fieldSettings = new FieldSettings(fieldRules);
			Board.Rules = fieldRules;
			Board.CommandReach=fieldSettings.CommandRules.Reach;
			Board.Roster = orderOfBattle;
			Board.FortifiedMarkers = fieldSettings.FortifiedMarkers;
			if (!ModStore.Bind())
			{
				throw new InvalidOperationException("per-save store unavailable; field command will not arm.");
			}
			SeamAudit seamAudit = new SeamAudit();
			CombatMod.Declare(seamAudit);
			CohesionMod.Declare(seamAudit);
			CommandMod.Declare(seamAudit);
			HaulMod.Declare(seamAudit);
			ConductMod.Declare(seamAudit);
			FacingWatch.Declare(seamAudit);
			facing = new FacingWatch();
			if (facing.Start(seamAudit))
			{
				seamAudit.Armed("facing");
			}
			combat = new CombatMod();
			if (fieldSettings.DoWorks || fieldSettings.DoFlank || fieldSettings.DoAssault)
			{
				if (combat.Start(fieldSettings, seamAudit))
				{
					seamAudit.Armed("combat");
				}
			}
			else
			{
				seamAudit.Skipped("combat", "switched off");
			}
			cohesion = new CohesionMod();
			if (cohesion.Start(fieldSettings, seamAudit))
			{
				seamAudit.Armed("cohesion");
			}
			command = new CommandMod();
			if (command.Start(fieldSettings, seamAudit))
			{
				seamAudit.Armed("command");
			}
			haul = new HaulMod();
			if (haul.Start(fieldSettings, seamAudit))
			{
				seamAudit.Armed("haul");
			}
			conduct = new ConductMod();
			if (conduct.Start(fieldSettings, seamAudit))
			{
				seamAudit.Armed("conduct");
			}
			ModStore.Note(seamAudit.Report() + " order of battle: " + orderOfBattle.Count + " formations. rules: " + fieldRules.Count + " settings." + ((fromDisk.Count == 0) ? "" : (" read from the mod folder rather than the assembly: " + string.Join(", ", fromDisk.ToArray()) + ".")) + (ModStore.Persistent ? "" : " per-save store unavailable, so strain and facing calibration are session-only."));
			readout = new Readout();
			readout.Start(fieldSettings);
			// Reserve withdrawal requires the Hood finite-reserve transaction design.
			if (text == null || !File.Exists(Path.Combine(text, "HideFieldMarks.option")))
			{
				marks = new MapMarks();
				marks.Start(fieldSettings);
			}
			pressure = new HSN.LinePressure.LinePressureMod();
			pressure.Start();
			headline = (fieldSettings.Report ? seamAudit.Headline() : null);
			shown = false;
			if (headline != null)
			{
				WatchForScenarioStart();
			}
			if (seamAudit.ArmedCount == 0)
			{
				ModStore.Note("nothing armed; the campaign plays exactly as it does without this module.");
			}
		}
		catch (Exception ex)
		{
			OnModUnloaded();
			ModStore.Note("not loaded; every stock rule is unchanged. " + ex.Message);
		}
	}

	public override void OnModUnloaded()
	{
        pressure?.Stop(); pressure=null;
		if (marks != null)
		{
			marks.Stop();
			marks = null;
		}
		
		if (readout != null)
		{
			readout.Stop();
			readout = null;
		}
		if (report != null)
		{
			report.UnpatchAll("hsn.columbia.field.report.1");
			report = null;
		}
		if (conduct != null)
		{
			conduct.Stop();
			conduct = null;
		}
		if (haul != null)
		{
			haul.Stop();
			haul = null;
		}
		if (command != null)
		{
			command.Stop();
			command = null;
		}
		if (cohesion != null)
		{
			cohesion.Stop();
			cohesion = null;
		}
		if (combat != null)
		{
			combat.Stop();
			combat = null;
		}
		if (facing != null)
		{
			facing.Stop();
			facing = null;
		}
		Board.Rules = null;
		Board.Roster = null;
		Board.FortifiedMarkers = new string[0];
		Board.Forget();
		ModStore.Forget();
		ModStore.Release();
		headline = null;
		shown = false;
	}

	private static TextReader Open(string folder, string fileName, string resource)
	{
		if (!string.IsNullOrEmpty(folder))
		{
			string path = Path.Combine(folder, fileName);
			bool flag;
			try
			{
				flag = File.Exists(path);
			}
			catch
			{
				flag = false;
			}
			if (flag)
			{
				if (!fromDisk.Contains(fileName))
				{
					fromDisk.Add(fileName);
				}
				return new StreamReader(path);
			}
		}
		return new StreamReader(typeof(HoodFieldCommandMod).Assembly.GetManifestResourceStream(resource) ?? throw new InvalidDataException("missing embedded " + resource));
	}

	private void WatchForScenarioStart()
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(MapGO), "StartScenario");
			if (!(methodInfo == null) && !(methodInfo.ReturnType != typeof(void)))
			{
				report = new Harmony("hsn.columbia.field.report.1");
				report.Patch(methodInfo, null, new HarmonyMethod(typeof(HoodFieldCommandMod), "AfterScenarioStart"));
			}
		}
		catch
		{
			report = null;
		}
	}

	private static void AfterScenarioStart()
	{
		try
		{
			if (!shown && headline != null && Board.Active() != null)
			{
				shown = true;
				if (UIManager.instance != null)
				{
					UIManager.ShowMessage(headline, 6f);
				}
			}
		}
		catch
		{
		}
	}
}
