using System;
using System.Reflection;
using HarmonyLib;
using TMPro;

namespace GatesOfGeorgia.Field;

internal sealed class Readout
{
	private const string Id = "hsn.columbia.field.readout.1";

	private Harmony harmony;

	private static FieldSettings settings;

	public void Start(FieldSettings s)
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(HoverUnitUI), "Show", new Type[1] { typeof(UnitGO) });
			FieldInfo fieldInfo = AccessTools.Field(typeof(HoverUnitUI), "_unitName_text");
			if (methodInfo == null || methodInfo.ReturnType != typeof(void) || fieldInfo == null || !typeof(TMP_Text).IsAssignableFrom(fieldInfo.FieldType))
			{
				ModStore.Note("Field readout unavailable; native tooltip kept.");
				return;
			}
			settings = s;
			harmony = new Harmony("hsn.columbia.field.readout.1");
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(Readout), "AfterHover")
			{
				priority = 0
			});
		}
		catch (Exception ex)
		{
			Stop();
			ModStore.Note("Field readout not armed: " + ex.Message);
		}
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.readout.1");
			harmony = null;
		}
		settings = null;
	}

	private static void AfterHover(HoverUnitUI __instance, UnitGO __0)
	{
		try
		{
			if (settings == null || Board.Active() == null || __0 == null || __0.tileGO == null || __0.tileGO.isInFogOfWar)
			{
				return;
			}
			Unit unit = __0.unit;
			Formation formation = Board.FormationOf(unit);
			if (formation == null || unit.OwnerPlayer == null || TurnManager.humanPlayer == null || TurnManager.humanPlayer != unit.OwnerPlayer)
			{
				return;
			}
			TMP_Text tMP_Text = AccessTools.Field(typeof(HoverUnitUI), "_unitName_text").GetValue(__instance) as TMP_Text;
			if (!(tMP_Text == null))
			{
				int num = Board.Bearing(unit);
				string[] array = new string[12]
				{
					"N", "NNE", "NE", "E", "SE", "SSE", "S", "SSW", "SW", "W",
					"NW", "NNW"
				};
				string text = ((num >= 0 && num < array.Length) ? array[num] : "?");
				int strain = ModStore.Strain(unit.ID);
				string text2 = "Front " + text + " · " + ((settings.DoCohesion && ModStore.Available) ? ("Strain " + strain + "/100 (" + Cohesion.Name(strain) + ")") : "Strain unavailable");
				if (settings.DoCommand)
				{
					Board.CommandDistances(unit, formation, out var _, out var _);
					text2 = text2 + " · " + Board.Chain(unit, formation);
				}
				string text3 = MapMarks.Report(unit, formation);
				if (text3.Length > 0)
				{
					text2 = text2 + "\n" + text3;
				}
				if (unit.CurrAutonomy < unit.MaxAutonomy || unit.CurrAmmo < unit.MaxAmmo)
				{
					text2 += (Wagon.Connected(Board.Active(), unit) ? "\nWagon route open · no automatic issue" : "\nWagon route blocked");
				}
				if (formation.Role == FieldRole.Division && unit.CurrHP < Stragglers.Cap(unit.MaxHP))
				{
					text2 = text2 + "\n" + Reform.Hint(unit);
				}
				int num2 = tMP_Text.text.IndexOf("\nFront ", StringComparison.Ordinal);
				if (num2 >= 0)
				{
					tMP_Text.text = tMP_Text.text.Substring(0, num2);
				}
				tMP_Text.text = tMP_Text.text + "\n" + text2;
			}
		}
		catch
		{
		}
	}
}
