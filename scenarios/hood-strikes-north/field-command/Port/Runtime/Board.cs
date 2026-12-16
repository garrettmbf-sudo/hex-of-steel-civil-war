using System;
using System.Collections.Generic;
using UnityEngine;

namespace GatesOfGeorgia.Field;

public static class Board
{
	private sealed class CommandIndex
	{
		public int Frame;

		public Player Owner;

		public Dictionary<string, Tile> Posts;
	}

	public static FieldRules Rules;
    internal static int CommandReach=4;

	public static OrderOfBattle Roster;

	public static string[] FortifiedMarkers = new string[0];

	private static CommandIndex commandIndex;

	public static Map Active()
	{
		GameData instance = GameData.Instance;
		if (instance == null)
		{
			return null;
		}
		if (instance.isPBEM || instance.offlinePBEM || instance.isFromMapEditor)
		{
			return null;
		}
		if (MultiplayerManager.IsRealtimeMultiplayer())
		{
			return null;
		}
		Map map = instance.map;
		if (map == null || map.TilesTable == null || !HoodScope.Supports(map.ScenarioName,map.SizeX,map.SizeY))
		{
			return null;
		}
		if (Roster == null || Rules == null)
		{
			return null;
		}
		return map;
	}

	public static Tile TileOf(Unit unit)
	{
		if (unit == null)
		{
			return null;
		}
		UnitGO unitGO = unit.unitGO;
		if (unitGO == null)
		{
			return null;
		}
		TileGO tileGO = unitGO.tileGO;
		if (tileGO == null)
		{
			return null;
		}
		return tileGO.tile;
	}

	public static Formation FormationOf(Unit unit)
	{
		if (unit == null || Roster == null)
		{
			return null;
		}
		if (unit.IsDead || unit.IsReserve)
		{
			return null;
		}
		Formation formation = Roster.FindByUnitName(unit.Name);
		if (formation == null)
		{
			return null;
		}
		if (!(formation.Side == unit.Country))
		{
			return null;
		}
		return formation;
	}

	public static int Terrain(Tile tile)
	{
		if (tile == null)
		{
			return 8;
		}
		return tile.enumType switch
		{
			TileTypes.PLAIN => 0, 
			TileTypes.ROAD => 1, 
			TileTypes.HILL => 2, 
			TileTypes.FOREST => 3, 
			TileTypes.MARSH => 4, 
			TileTypes.CITY => 5, 
			TileTypes.MOUNTAIN => 6, 
			TileTypes.RIVER => 7, 
			TileTypes.SEA => 7, 
			_ => 8, 
		};
	}

	public static bool Fortified(Tile tile)
	{
		if (tile == null || FortifiedMarkers == null)
		{
			return false;
		}
		string name = tile.Name;
		if (name != null && name.StartsWith("HSN Atlas ", StringComparison.Ordinal) && tile.DamageModificator >= 28) return true;
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		for (int i = 0; i < FortifiedMarkers.Length; i++)
		{
			string text = FortifiedMarkers[i];
			if (text.Length != 0 && name.IndexOf(text, StringComparison.Ordinal) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	public static int ArmOf(Unit unit)
	{
		if (unit == null)
		{
			return 5;
		}
		if (unit.IsCommander)
		{
			return 4;
		}
		if (unit.IsEngineers)
		{
			return 3;
		}
		if (unit.IsCavalry || unit.IsRecon)
		{
			return 2;
		}
		if (unit.FilterType == "FilterArtillery")
		{
			return 1;
		}
		if (unit.FilterType == "FilterInfantry")
		{
			return 0;
		}
		return 5;
	}

	public static int RoleOf(Formation f)
	{
		return (int)(f?.Role ?? FieldRole.Division);
	}

	public static int RotationIndex(FacingRotations rotation)
	{
		return rotation switch
		{
			FacingRotations.NORTH => 0, 
			FacingRotations.NORTH_EAST => 1, 
			FacingRotations.SOUTH_EAST => 2, 
			FacingRotations.SOUTH => 3, 
			FacingRotations.SOUTH_WEST => 4, 
			FacingRotations.NORTH_WEST => 5, 
			FacingRotations.EAST => 6, 
			FacingRotations.WEST => 7, 
			_ => -1, 
		};
	}

	public static int Bearing(Unit unit)
	{
		if (unit == null)
		{
			return -1;
		}
		int num = RotationIndex(unit.FacingRotation);
		if (num == -1)
		{
			return -1;
		}
		int[] array = ModStore.Faces();
		if (array != null && num < array.Length && array[num] >= 0)
		{
			return array[num] * 2;
		}
		return Arc.BearingOf(num);
	}

	public static int ArcOffset(Unit attacker, Unit defender)
	{
		Tile tile = TileOf(attacker);
		Tile tile2 = TileOf(defender);
		if (tile == null || tile2 == null)
		{
			return -1;
		}
		if (tile.PosX == tile2.PosX && tile.PosY == tile2.PosY)
		{
			return -1;
		}
		Map map = ((GameData.Instance == null) ? null : GameData.Instance.map);
		if (map != null && map.CircularMap && Utils.IsCrossingMapSeam(tile2, tile))
		{
			return -1;
		}
		int num = HexGrid.BearingFace(tile2.PosX, tile2.PosY, tile.PosX, tile.PosY);
		if (num < 0)
		{
			return -1;
		}
		return Arc.OffsetFromBearing(Bearing(defender), num);
	}

	public static int ConvergingOffFront(Unit attacker, Unit defender)
	{
		Tile tile = TileOf(defender);
		if (tile == null || tile.neighbours == null)
		{
			return 1;
		}
		if (defender?.OwnerPlayer == null)
		{
			return 1;
		}
		int num = Bearing(defender);
		if (num == -1)
		{
			return 1;
		}
		if (attacker == null || attacker.OwnerPlayer == null)
		{
			return 1;
		}
		Formation formation = FormationOf(attacker);
		if (formation == null || formation.Parent == null)
		{
			return 1;
		}
		int num2 = 1;
		List<Tile> neighbours = tile.neighbours;
		for (int i = 0; i < neighbours.Count; i++)
		{
			Tile tile2 = neighbours[i];
			if (tile2 == null)
			{
				continue;
			}
			Unit groundUnit = tile2.GroundUnit;
			if (groundUnit == null || groundUnit == attacker || groundUnit.IsDead || groundUnit.IsReserve || groundUnit.OwnerPlayer != attacker.OwnerPlayer)
			{
				continue;
			}
			Formation formation2 = FormationOf(groundUnit);
			if (formation2 == null || formation2.Parent != formation.Parent || !TacticalReadiness.CanConverge(formation2.Role == FieldRole.Division, groundUnit.CurrHP, groundUnit.MaxHP, groundUnit.CurrAmmo, groundUnit.IsTrain || groundUnit.IsOnBoat, ModStore.Strain(groundUnit.ID)))
			{
				continue;
			}
			int num3 = HexGrid.AdjacentFace(tile.PosX, tile.PosY, tile2.PosX, tile2.PosY);
			if (num3 >= 0)
			{
				int num4 = Arc.OffsetFromBearing(num, num3);
				if (num4 != -1 && Arc.Band(num4) != 0)
				{
					num2++;
				}
			}
		}
		if (num2 >= 1)
		{
			return num2;
		}
		return 1;
	}

	private static Dictionary<string, Tile> Posts(Player owner)
	{
		if (owner == null)
		{
			return null;
		}
		int frameCount = Time.frameCount;
		_ = commandIndex;
		Dictionary<string, Tile> dictionary = new Dictionary<string, Tile>(StringComparer.Ordinal);
		List<Unit> listOfUnits = owner.ListOfUnits;
		if (listOfUnits != null)
		{
			for (int i = 0; i < listOfUnits.Count; i++)
			{
				Unit unit = listOfUnits[i];
				if (unit == null || unit.IsDead || unit.IsReserve || !unit.IsCommander || unit.IsOnBoat || unit.IsTrain || unit.MaxHP <= 0 || 2L * (long)unit.CurrHP < unit.MaxHP)
				{
					continue;
				}
				Formation formation = FormationOf(unit);
				if (formation != null && formation.IsCommand)
				{
					Tile tile = TileOf(unit);
					if (tile != null)
					{
						dictionary[formation.Key] = tile;
					}
				}
			}
		}
		commandIndex = new CommandIndex
		{
			Frame = frameCount,
			Owner = owner,
			Posts = dictionary
		};
		return dictionary;
	}

	public static void CommandDistances(Unit unit, Formation f, out int toSuperior, out int toArmy)
	{
		toSuperior = -1;
		toArmy = -1;
		if (unit == null || f == null)
		{
			return;
		}
		Tile tile = TileOf(unit);
		if (tile == null)
		{
			return;
		}
		Dictionary<string, Tile> dictionary = Posts(unit.OwnerPlayer);
		if (dictionary == null || dictionary.Count == 0)
		{
			return;
		}
		if (f.Parent != null && dictionary.TryGetValue(f.Parent, out var value) && value != null)
		{
			toSuperior = HexGrid.Distance(tile.PosX, tile.PosY, value.PosX, value.PosY);
		}
		IList<string> list = Roster.Armies(f.Side);
		for (int i = 0; i < list.Count; i++)
		{
			if (dictionary.TryGetValue(list[i], out value) && value != null)
			{
				int num = HexGrid.Distance(tile.PosX, tile.PosY, value.PosX, value.PosY);
				if (toArmy == -1 || num < toArmy)
				{
					toArmy = num;
				}
			}
		}
	}

	internal static int Upper(Unit u, Formation f)
	{
		Dictionary<string, Tile> dictionary = Posts(u.OwnerPlayer);
		if (dictionary == null || f.Parent == null)
		{
			return -1;
		}
		string key = (f.IsCommand ? f.Key : f.Parent);
		Formation formation = Roster.Find(key);
		if (formation == null || formation.Parent == null || !dictionary.TryGetValue(key, out var value) || !dictionary.TryGetValue(formation.Parent, out var value2))
		{
			return -1;
		}
		return HexGrid.Distance(value.PosX, value.PosY, value2.PosX, value2.PosY);
	}

	internal static string Affiliation(Formation f)
	{
		if (f.IsCommand)
		{
			if (!(f.Side == "HSN Union"))
			{
				return "Army of Tennessee";
			}
			return "Army of the Ohio";
		}
		return f.Parent switch { "cox"=>"Cox’s Division", "lee"=>"Lee’s Corps", "hood"=>"Army of Tennessee", "schofield"=>"Army of the Ohio", _=>string.Empty };
	}

	internal static string Chain(Unit u, Formation f)
	{
		if (f.Parent == null)
		{
			return "Army HQ · 4-hex relay";
		}
		string text = (Command.Linked(Upper(u, f)) ? "Corps linked" : "Corps detached");
		if (f.IsCommand)
		{
			return text + " · 4-hex relay";
		}
		CommandDistances(u, f, out var toSuperior, out var toArmy);
		var detail = Command.Describe(toSuperior, toArmy, CommandReach);
		return Roster.Find(f.Parent)?.Role==FieldRole.Army ? detail : detail + " · " + text;
	}

	public static void Forget()
	{
		commandIndex = null;
	}

	public static void Adjust(Unit attacker, int delta, ref int breakdown)
	{
		if (attacker != null && delta != 0)
		{
			int num = attacker.FinalDamage + delta;
			if (num < 0)
			{
				delta -= num;
				num = 0;
			}
			if (delta != 0)
			{
				attacker.FinalDamage = num;
				breakdown += delta;
			}
		}
	}

	public static int Round(double value)
	{
		return (int)Math.Round(value, MidpointRounding.AwayFromZero);
	}
}
