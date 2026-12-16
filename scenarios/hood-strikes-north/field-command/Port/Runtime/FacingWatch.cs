using System;
using HarmonyLib;

namespace GatesOfGeorgia.Field;

internal sealed class FacingWatch
{
	private const string Id = "hsn.columbia.field.facing.1";

	private const string Owner = "facing";

	private Harmony harmony;

	public static void Declare(SeamAudit audit)
	{
		audit.Method("facing", typeof(UnitGO), "RotateUnit", typeof(void), typeof(TileGO), typeof(TileGO));
		audit.Field("facing", typeof(UnitGO), "unit", typeof(Unit));
		audit.Field("facing", typeof(TileGO), "tile", typeof(Tile));
		audit.Property("facing", typeof(Unit), "FacingRotation", typeof(FacingRotations));
	}

	public bool Start(SeamAudit audit)
	{
		if (harmony != null)
		{
			return true;
		}
		if (!audit.Holds("facing"))
		{
			audit.Skipped("facing", "seam missing");
			return false;
		}
		try
		{
			harmony = new Harmony("hsn.columbia.field.facing.1");
			harmony.Patch(AccessTools.Method(typeof(UnitGO), "RotateUnit", new Type[2]
			{
				typeof(TileGO),
				typeof(TileGO)
			}), null, new HarmonyMethod(typeof(FacingWatch), "AfterRotate"));
			return true;
		}
		catch (Exception ex)
		{
			Stop();
			audit.Skipped("facing", "failed to patch");
			ModStore.Note("facing calibration unavailable; assumed mapping used. " + ex.Message);
			return false;
		}
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.facing.1");
			harmony = null;
		}
	}

	private static void AfterRotate(UnitGO __instance, TileGO __0, TileGO __1)
	{
		try
		{
			if (__instance == null || __0 == null || __1 == null || Board.Active() == null)
			{
				return;
			}
			Unit unit = __instance.unit;
			if (unit == null)
			{
				return;
			}
			Tile tile = __0.tile;
			Tile tile2 = __1.tile;
			if (tile == null || tile2 == null)
			{
				return;
			}
			int num = HexGrid.AdjacentFace(tile.PosX, tile.PosY, tile2.PosX, tile2.PosY);
			if (num >= 0)
			{
				int num2 = Board.RotationIndex(unit.FacingRotation);
				if (num2 != -1)
				{
					ModStore.SetFace(num2, num);
				}
			}
		}
		catch
		{
		}
	}
}
