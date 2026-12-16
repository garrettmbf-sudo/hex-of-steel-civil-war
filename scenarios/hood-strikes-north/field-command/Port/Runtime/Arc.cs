using System;

namespace GatesOfGeorgia.Field;

public static class Arc
{
	public const int HalfFaces = 12;

	public const int MaxOffset = 6;

	public const int Unknown = -1;

	public const int FaceNorth = 0;

	public const int FaceNorthEast = 1;

	public const int FaceSouthEast = 2;

	public const int FaceSouth = 3;

	public const int FaceSouthWest = 4;

	public const int FaceNorthWest = 5;

	public const int FaceEast = 6;

	public const int FaceWest = 7;

	private static readonly int[] Bearing = new int[8] { 0, 2, 4, 6, 8, 10, 3, 9 };

	public const int BandFront = 0;

	public const int BandFlank = 1;

	public const int BandRear = 2;

	public static bool IsRotation(int rotation)
	{
		if (rotation >= 0)
		{
			return rotation < Bearing.Length;
		}
		return false;
	}

	public static int BearingOf(int rotation)
	{
		if (!IsRotation(rotation))
		{
			return -1;
		}
		return Bearing[rotation];
	}

	public static int Offset(int defenderRotation, int attackerFace)
	{
		return OffsetFromBearing(BearingOf(defenderRotation), attackerFace);
	}

	public static int OffsetFromBearing(int bearing, int attackerFace)
	{
		if (bearing == -1 || bearing < 0 || bearing >= 12)
		{
			return -1;
		}
		if (attackerFace < 0 || attackerFace >= 6)
		{
			return -1;
		}
		int num = Math.Abs(attackerFace * 2 - bearing) % 12;
		if (num > 6)
		{
			num = 12 - num;
		}
		return num;
	}

	public static int OffsetFromCell(int defenderRotation, int defenderCol, int defenderRow, int attackerCol, int attackerRow)
	{
		int num = HexGrid.BearingFace(defenderCol, defenderRow, attackerCol, attackerRow);
		if (num < 0)
		{
			return -1;
		}
		return Offset(defenderRotation, num);
	}

	public static int Band(int offset)
	{
		if (offset == -1)
		{
			return -1;
		}
		if (offset <= 1)
		{
			return 0;
		}
		if (offset <= 3)
		{
			return 1;
		}
		return 2;
	}

	public static string BandName(int band)
	{
		return band switch
		{
			0 => "frontal", 
			1 => "flank", 
			2 => "rear", 
			_ => "unknown", 
		};
	}

	public static double Across(double[] byOffset, int offset)
	{
		if (byOffset == null || byOffset.Length != 7)
		{
			return 1.0;
		}
		if (offset == -1)
		{
			return byOffset[0];
		}
		if (offset < 0)
		{
			offset = 0;
		}
		if (offset > 6)
		{
			offset = 6;
		}
		return byOffset[offset];
	}
}
