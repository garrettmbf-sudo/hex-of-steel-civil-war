using System;
using System.Collections.Generic;
using HarmonyLib;

namespace GatesOfGeorgia.Field;

internal sealed class ConductMod
{
	private const string Id = "hsn.columbia.field.conduct.1";

	private const string Owner = "conduct";

	private static FieldSettings rules;

	private static bool doMarch;

	private static bool doDiscipline;

	private Harmony harmony;

	private static int complaints;

	public static void Declare(SeamAudit audit)
	{
		audit.Method("conduct", typeof(AI), "SortUnitsForBestStrategicPlayOrder", typeof(List<Unit>), typeof(List<Unit>));
		audit.Method("conduct", typeof(AI), "GetAttackRiskRewardRatio", typeof(float), typeof(UnitGO), typeof(UnitGO));
		audit.Field("conduct", typeof(UnitGO), "unit", typeof(Unit));
		audit.Field("conduct", typeof(Tile), "neighbours", null);
	}

	public bool Start(FieldSettings settings, SeamAudit audit)
	{
		if (harmony != null)
		{
			return true;
		}
		doMarch = settings.DoMarch;
		doDiscipline = settings.DoDiscipline;
		if (!doMarch && !doDiscipline)
		{
			audit.Skipped("conduct", "switched off");
			return false;
		}
		if (!audit.Holds("conduct"))
		{
			audit.Skipped("conduct", "seam missing");
			return false;
		}
		rules = settings;
		try
		{
			harmony = new Harmony("hsn.columbia.field.conduct.1");
			if (doMarch)
			{
				harmony.Patch(AccessTools.Method(typeof(AI), "SortUnitsForBestStrategicPlayOrder", new Type[1] { typeof(List<Unit>) }), null, new HarmonyMethod(typeof(ConductMod), "AfterSort"));
			}
			if (doDiscipline)
			{
				harmony.Patch(AccessTools.Method(typeof(AI), "GetAttackRiskRewardRatio", new Type[2]
				{
					typeof(UnitGO),
					typeof(UnitGO)
				}), null, new HarmonyMethod(typeof(ConductMod), "AfterRatio"));
			}
			return true;
		}
		catch (Exception ex)
		{
			Stop();
			audit.Skipped("conduct", "failed to patch");
			ModStore.Note("AI conduct not armed; stock AI kept. " + ex.Message);
			return false;
		}
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.conduct.1");
			harmony = null;
		}
		rules = null;
		doMarch = false;
		doDiscipline = false;
	}

	private static void AfterSort(ref List<Unit> __result)
	{
		try
		{
			if (rules == null || __result == null || __result.Count < 2 || Board.Active() == null)
			{
				return;
			}
			List<March.Entry> list = new List<March.Entry>(__result.Count);
			bool flag = false;
			for (int i = 0; i < __result.Count; i++)
			{
				Unit unit = __result[i];
				Formation formation = ((unit == null) ? null : Board.FormationOf(unit));
				if (formation == null)
				{
					list.Add(new March.Entry(i, 2, inContact: false, touchingOwnCommand: false, 0, 0, known: false));
					continue;
				}
				flag = true;
				list.Add(new March.Entry(i, (int)formation.Role, InContact(unit), TouchingOwnCommand(unit, formation), HpPercent(unit), ModStore.Strain(unit.ID), known: true));
			}
			if (flag)
			{
				int[] array = March.Order(list);
				List<Unit> list2 = new List<Unit>(__result.Count);
				for (int j = 0; j < array.Length; j++)
				{
					list2.Add(__result[array[j]]);
				}
				__result = list2;
			}
		}
		catch (Exception e)
		{
			Complain(e);
		}
	}

	private static int HpPercent(Unit unit)
	{
		if (unit == null || unit.MaxHP <= 0)
		{
			return 0;
		}
		int num = (int)(100L * (long)unit.CurrHP / unit.MaxHP);
		if (num < 0)
		{
			num = 0;
		}
		if (num > 100)
		{
			num = 100;
		}
		return num;
	}

	private static bool InContact(Unit unit)
	{
		Tile tile = Board.TileOf(unit);
		if (tile == null || tile.neighbours == null)
		{
			return false;
		}
		Player ownerPlayer = unit.OwnerPlayer;
		if (ownerPlayer == null)
		{
			return false;
		}
		List<Tile> neighbours = tile.neighbours;
		for (int i = 0; i < neighbours.Count; i++)
		{
			Tile tile2 = neighbours[i];
			if (tile2 == null || !tile2.isVisible)
			{
				continue;
			}
			Unit groundUnit = tile2.GroundUnit;
			if (groundUnit == null || groundUnit.IsDead)
			{
				continue;
			}
			Player ownerPlayer2 = groundUnit.OwnerPlayer;
			if (ownerPlayer2 != null && ownerPlayer2 != ownerPlayer)
			{
				bool flag;
				try
				{
					flag = ownerPlayer.IsAtWarWith(ownerPlayer2);
				}
				catch
				{
					flag = false;
				}
				if (flag)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool TouchingOwnCommand(Unit unit, Formation f)
	{
		if (f.Parent == null)
		{
			return false;
		}
		Tile tile = Board.TileOf(unit);
		if (tile == null || tile.neighbours == null)
		{
			return false;
		}
		List<Tile> neighbours = tile.neighbours;
		for (int i = 0; i < neighbours.Count; i++)
		{
			Tile tile2 = neighbours[i];
			if (tile2 == null)
			{
				continue;
			}
			Unit groundUnit = tile2.GroundUnit;
			if (groundUnit == null || groundUnit.IsDead || groundUnit.OwnerPlayer != unit.OwnerPlayer)
			{
				continue;
			}
			Formation formation = Board.FormationOf(groundUnit);
			if (formation != null)
			{
				if (formation.Key == f.Parent)
				{
					return true;
				}
				if (formation.Parent != null && formation.Parent == f.Parent)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void AfterRatio(UnitGO __0, UnitGO __1, ref float __result)
	{
		try
		{
			if (rules == null || __0 == null || __1 == null || __result < 0f || Board.Active() == null)
			{
				return;
			}
			Unit unit = __0.unit;
			Unit unit2 = __1.unit;
			if (unit == null || unit2 == null || Board.FormationOf(unit) == null || Board.FormationOf(unit2) == null || unit.OwnerPlayer != TurnManager.currPlayer || unit.OwnerPlayer == null || !unit.OwnerPlayer.IsComputer || __1.tileGO == null || __1.tileGO.isInFogOfWar)
			{
				return;
			}
			Tile tile = Board.TileOf(unit2);
			if (tile != null && tile.isVisible)
			{
				int num = unit2.EntrenchmentLevel;
				if (num <= 0 && Board.Fortified(tile))
				{
					num = 2;
				}
				if (num > 0)
				{
					int arcBand = Arc.Band(Board.ArcOffset(unit, unit2));
					double num2 = Discipline.Ratio(rules.DisciplineRules, __result, arcBand, num);
					__result = (float)num2;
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
			ModStore.Note("AI conduct skipped once: " + e.Message);
		}
	}
}
