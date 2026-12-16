using System;

namespace GatesOfGeorgia.Field;

public static class HexGrid
{
	public const int N = 0;

	public const int NE = 1;

	public const int SE = 2;

	public const int S = 3;

	public const int SW = 4;

	public const int NW = 5;

	public const int Faces = 6;

	private static readonly int[] ColStep = new int[6] { 0, 1, 1, 0, -1, -1 };

	private static readonly int[] RowStepEven = new int[6] { -1, 0, 1, 1, 1, 0 };

	private static readonly int[] RowStepOdd = new int[6] { -1, -1, 0, 1, 0, -1 };

	public static int Opposite(int face)
	{
		return (face + 3) % 6;
	}

	public static void Axial(int col, int row, out int q, out int r)
	{
		q = col;
		r = row - (col + (col & 1)) / 2;
	}

	public static int Distance(int colA, int rowA, int colB, int rowB)
	{
		Axial(colA, rowA, out var q, out var r);
		Axial(colB, rowB, out var q2, out var r2);
		int value = q - q2;
		int value2 = r - r2;
		int value3 = -q - r - (-q2 - r2);
		int num = Math.Abs(value);
		if (Math.Abs(value2) > num)
		{
			num = Math.Abs(value2);
		}
		if (Math.Abs(value3) > num)
		{
			num = Math.Abs(value3);
		}
		return num;
	}

	public static void Step(int col, int row, int face, out int outCol, out int outRow)
	{
		if (face < 0 || face >= 6)
		{
			outCol = col;
			outRow = row;
		}
		else
		{
			bool flag = (col & 1) != 0;
			outCol = col + ColStep[face];
			outRow = row + (flag ? RowStepOdd[face] : RowStepEven[face]);
		}
	}

	public static int AdjacentFace(int fromCol, int fromRow, int toCol, int toRow)
	{
		for (int i = 0; i < 6; i++)
		{
			Step(fromCol, fromRow, i, out var outCol, out var outRow);
			if (outCol == toCol && outRow == toRow)
			{
				return i;
			}
		}
		return -1;
	}

	public static int BearingFace(int fromCol, int fromRow, int toCol, int toRow)
	{
		if (fromCol == toCol && fromRow == toRow)
		{
			return -1;
		}
		int num = AdjacentFace(fromCol, fromRow, toCol, toRow);
		if (num >= 0)
		{
			return num;
		}
		Axial(fromCol, fromRow, out var q, out var r);
		Axial(toCol, toRow, out var q2, out var r2);
		int num2 = q2 - q;
		int num3 = r2 - r;
		int num4 = -num2 - num3;
		int result = -1;
		long num5 = long.MinValue;
		for (int i = 0; i < 6; i++)
		{
			Step(fromCol, fromRow, i, out var outCol, out var outRow);
			Axial(outCol, outRow, out var q3, out var r3);
			int num6 = q3 - q;
			int num7 = r3 - r;
			int num8 = -num6 - num7;
			long num9 = (long)num2 * (long)num6 + (long)num3 * (long)num7 + (long)num4 * (long)num8;
			if (num9 > num5)
			{
				num5 = num9;
				result = i;
			}
		}
		return result;
	}

	public static bool InBounds(int col, int row, int sizeX, int sizeY)
	{
		if (col >= 0 && row >= 0 && col < sizeX)
		{
			return row < sizeY;
		}
		return false;
	}
}
