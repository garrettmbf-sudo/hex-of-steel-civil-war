using System;
using HarmonyLib;

namespace GatesOfGeorgia.Field;

internal sealed class CohesionMod
{
	private const string Id = "hsn.columbia.field.cohesion.1";

	private const string Owner = "cohesion";

	private static FieldSettings rules;

	private Harmony harmony;

	private static int complaints;

	public static void Declare(SeamAudit audit)
	{
		Type typeFromHandle = typeof(Unit);
		Type typeFromHandle2 = typeof(BattleContext);
		audit.Method("cohesion", typeFromHandle, "NextTurn", typeof(void));
		audit.Method("cohesion", typeFromHandle, "ApplyMoraleDamageModifier", typeof(void), typeFromHandle2);
		audit.Field("cohesion", typeFromHandle, "moraleBreakdown", typeof(int));
		audit.Field("cohesion", typeFromHandle, "SupplyPercentage", typeof(float));
		audit.Field("cohesion", typeFromHandle, "hasBeenAttackedThisTurn", typeof(bool));
		audit.Property("cohesion", typeFromHandle, "CurrMP", typeof(byte));
		audit.Property("cohesion", typeFromHandle, "MaxMP", typeof(byte));
		audit.Property("cohesion", typeFromHandle, "HasAttacked", typeof(bool));
		audit.Property("cohesion", typeFromHandle, "ID", typeof(int));
		audit.Method("cohesion", typeof(Map), "GetCurrentTurnWeatherPredictionData", typeof(WeatherPredictionData));
	}

	public bool Start(FieldSettings settings, SeamAudit audit)
	{
		if (harmony != null)
		{
			return true;
		}
		if (!settings.DoCohesion)
		{
			audit.Skipped("cohesion", "switched off");
			return false;
		}
		if (!audit.Holds("cohesion"))
		{
			audit.Skipped("cohesion", "seam missing");
			return false;
		}
		rules = settings;
		try
		{
			harmony = new Harmony("hsn.columbia.field.cohesion.1");
			harmony.Patch(AccessTools.Method(typeof(Unit), "NextTurn"), new HarmonyMethod(typeof(CohesionMod), "BeforeNextTurn"));
			harmony.Patch(AccessTools.Method(typeof(Unit), "ApplyMoraleDamageModifier", new Type[1] { typeof(BattleContext) }), null, new HarmonyMethod(typeof(CohesionMod), "AfterMorale"));
			return true;
		}
		catch (Exception ex)
		{
			Stop();
			audit.Skipped("cohesion", "failed to patch");
			ModStore.Note("cohesion not armed. " + ex.Message);
			return false;
		}
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.cohesion.1");
			harmony = null;
		}
		rules = null;
	}

	private static bool BadWeather(Map board)
	{
		if (board == null)
		{
			return false;
		}
		try
		{
			WeatherPredictionData currentTurnWeatherPredictionData = board.GetCurrentTurnWeatherPredictionData();
			return currentTurnWeatherPredictionData != null && currentTurnWeatherPredictionData.actualWeather == WeatherType.BAD;
		}
		catch
		{
			return false;
		}
	}

	private static void BeforeNextTurn(Unit __instance)
	{
		try
		{
			if (rules == null || __instance == null)
			{
				return;
			}
			Map map = Board.Active();
			if (map == null || Board.FormationOf(__instance) == null || __instance.OwnerPlayer != TurnManager.currPlayer || !ModStore.Available || map.turnCount < 1 || ModStore.AlreadyRefreshed(__instance.ID, map.turnCount) || (map.turnCount == 1 && __instance.CurrMP == __instance.MaxMP && !__instance.HasAttacked && !__instance.hasBeenAttackedThisTurn))
			{
				return;
			}
			int val = __instance.MaxMP - __instance.CurrMP;
			val = ((__instance.NumberOfTilesMovedDuringCurrentTurn != 0 || __instance.HasMoved) ? Math.Max(1, val) : 0);
			int num = Cohesion.FieldTurn(rules.CohesionRules, ModStore.Strain(__instance.ID), val, __instance.MaxMP, __instance.HasAttacked, __instance.hasBeenAttackedThisTurn, (int)__instance.SupplyPercentage, BadWeather(map), __instance.EntrenchmentLevel > 0);
			Formation formation = Board.FormationOf(__instance);
			if (val == 0 && !__instance.HasAttacked && !__instance.hasBeenAttackedThisTurn && !formation.IsCommand)
			{
				Board.CommandDistances(__instance, formation, out var toSuperior, out var _);
				if (toSuperior >= 0 && toSuperior <= 2 && Command.Linked(Board.Upper(__instance, formation)))
				{
					num = Math.Max(0, num - 5);
				}
			}
			if (ModStore.CommitRefresh(__instance.ID, map.turnCount, num))
			{
				// Native resupply and finite Hood reserve remain the only ammo sources.
				Reform.Refresh(map, __instance, reserve: false, rules.CommandRules.Reach);
			}
		}
		catch (Exception e)
		{
			Complain(e);
		}
	}

	private static void AfterMorale(Unit __instance, BattleContext __0)
	{
		try
		{
			if (rules == null || __instance == null || __0 == null || !ModStore.Available || Board.Active() == null || Board.FormationOf(__instance) == null)
			{
				return;
			}
			int finalDamage = __instance.FinalDamage;
			if (finalDamage > 0)
			{
				double num = Cohesion.Multiplier(rules.CohesionRules, ModStore.Strain(__instance.ID));
				if (!(num >= 1.0))
				{
					int delta = Board.Round((double)finalDamage * num) - finalDamage;
					Board.Adjust(__instance, delta, ref __instance.moraleBreakdown);
				}
			}
		}
		catch (Exception e)
		{
			Complain(e);
		}
	}

	private static void Complain(Exception e)
	{
		if (complaints < 3)
		{
			complaints++;
			ModStore.Note("cohesion skipped once: " + e.Message);
		}
	}
}
