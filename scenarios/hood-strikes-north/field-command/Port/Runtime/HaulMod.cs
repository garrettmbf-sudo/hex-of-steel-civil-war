using System;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field;

internal sealed class HaulMod
{
	private const string Id = "hsn.columbia.field.haul.1";

	private const string Owner = "haul";

	private static FieldSettings rules;

	private static bool needsComplexSupplies;

	private Harmony harmony;

	private static int weatherFrame = -1;

	private static bool weatherBad;

	private static int complaints;

	public static void Declare(SeamAudit audit)
	{
		audit.Method("haul", typeof(Tile), "GetTileSuppliesPenalty", typeof(int), typeof(Unit));
		audit.Field("haul", typeof(Tile), "enumType", typeof(TileTypes));
		audit.Field("haul", typeof(Tile), "isFrozen", typeof(bool));
		audit.Property("haul", typeof(Tile), "Railroad", typeof(bool));
		audit.Property("haul", typeof(Tile), "Bridge", typeof(bool));
		audit.Property("haul", typeof(Tile), "IsBridgeDestroyed", typeof(bool));
	}

	public bool Start(FieldSettings settings, SeamAudit audit)
	{
		if (harmony != null)
		{
			return true;
		}
		if (!settings.DoHaul)
		{
			audit.Skipped("haul", "switched off");
			return false;
		}
		if (!audit.Holds("haul"))
		{
			audit.Skipped("haul", "seam missing");
			return false;
		}
		rules = settings;
		needsComplexSupplies = settings.HaulNeedsComplexSupplies;
		try
		{
			harmony = new Harmony("hsn.columbia.field.haul.1");
			harmony.Patch(AccessTools.Method(typeof(Tile), "GetTileSuppliesPenalty", new Type[1] { typeof(Unit) }), null, new HarmonyMethod(typeof(HaulMod), "AfterTilePenalty"));
			return true;
		}
		catch (Exception ex)
		{
			Stop();
			audit.Skipped("haul", "failed to patch");
			ModStore.Note("wagon haul not armed; stock supply costs kept. " + ex.Message);
			return false;
		}
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.haul.1");
			harmony = null;
		}
		rules = null;
		weatherFrame = -1;
	}

	private static bool BadWeather(Map board)
	{
		int frameCount = Time.frameCount;
		if (frameCount == weatherFrame)
		{
			return weatherBad;
		}
		weatherFrame = frameCount;
		weatherBad = false;
		if (board != null)
		{
			try
			{
				WeatherPredictionData currentTurnWeatherPredictionData = board.GetCurrentTurnWeatherPredictionData();
				weatherBad = currentTurnWeatherPredictionData != null && currentTurnWeatherPredictionData.actualWeather == WeatherType.BAD;
			}
			catch
			{
				weatherBad = false;
			}
		}
		return weatherBad;
	}

	private static int Reweigh(Tile tile, Unit unit, int native)
	{
		if (rules == null || tile == null || unit == null)
		{
			return native;
		}
		Map map = Board.Active();
		if (map == null)
		{
			return native;
		}
		if (needsComplexSupplies)
		{
			PlayerSettings instance = PlayerSettings.Instance;
			if (instance == null || !instance.ComplexSupplies)
			{
				return native;
			}
		}
		if (Board.FormationOf(unit) == null)
		{
			return native;
		}
		return Haul.Penalty(rules.HaulRules, native, Board.Terrain(tile), tile.enumType == TileTypes.ROAD, tile.Railroad, tile.Bridge, tile.IsBridgeDestroyed, BadWeather(map), tile.isFrozen);
	}

	private static void AfterTilePenalty(Tile __instance, Unit __0, ref int __result)
	{
		try
		{
			__result = Reweigh(__instance, __0, __result);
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
			ModStore.Note("wagon haul skipped once: " + e.Message);
		}
	}
}
