using System;
using System.Collections.Generic;

namespace GatesOfGeorgia.Field;

public sealed class BattleLine
{
	public struct Piece
	{
		public readonly string Parent;

		public readonly int X;

		public readonly int Y;

		public readonly int Facing;

		public Piece(string parent, int x, int y, int facing)
		{
			Parent = parent;
			X = x;
			Y = y;
			Facing = facing;
		}
	}

	public readonly bool[,] Joined;

	public readonly bool[] Refused;

	public readonly int[] Degree;

	public readonly int Groups;

	public readonly int Count;

	public readonly bool Unknown;

	public readonly bool Bunched;

	public string Summary
	{
		get
		{
			if (Count == 0)
			{
				return "No infantry present";
			}
			if (Count == 1)
			{
				return "Single brigade";
			}
			if (Unknown)
			{
				return "Facing incomplete";
			}
			if (Bunched && Groups > 1)
			{
				int groups = Groups;
				return "Bunched · " + groups + " groups";
			}
			if (Groups > 1)
			{
				int groups = Groups;
				return "Fragmented · " + groups + " groups";
			}
			for (int i = 0; i < Count; i++)
			{
				if (Refused[i])
				{
					return "Connected · refused flank";
				}
			}
			return "Connected line";
		}
	}

	private static int Delta(int a, int b)
	{
		int num = Math.Abs(a - b);
		return Math.Min(num, 12 - num);
	}

	public static bool Link(Piece a, Piece b)
	{
		if (string.IsNullOrEmpty(a.Parent) || a.Parent != b.Parent || a.Facing < 0 || a.Facing >= 12 || b.Facing < 0 || b.Facing >= 12)
		{
			return false;
		}
		int num = HexGrid.AdjacentFace(a.X, a.Y, b.X, b.Y);
		if (num < 0 || Delta(a.Facing, b.Facing) > 2)
		{
			return false;
		}
		int num2 = Arc.OffsetFromBearing(a.Facing, num);
		int num3 = Arc.OffsetFromBearing(b.Facing, HexGrid.Opposite(num));
		if (num2 >= 2 && num2 <= 4 && num3 >= 2)
		{
			return num3 <= 4;
		}
		return false;
	}

	private static int Root(int[] roots, int i)
	{
		while (i != roots[i])
		{
			i = roots[i];
		}
		return i;
	}

	public BattleLine(IList<Piece> units)
	{
		Count = units.Count;
		Groups = Count;
		Joined = new bool[Count, Count];
		Refused = new bool[Count];
		Degree = new int[Count];
		int[] array = new int[Count];
		List<int[]> list = new List<int[]>();
		bool[,] array2 = new bool[Count, 2];
		for (int i = 0; i < Count; i++)
		{
			array[i] = i;
			if (units[i].Facing < 0 || units[i].Facing >= 12)
			{
				Unknown = true;
			}
			for (int j = 0; j < i; j++)
			{
				if (Link(units[i], units[j]))
				{
					Piece piece = units[i];
					Piece piece2 = units[j];
					bool flag = piece.X < piece2.X || (piece.X == piece2.X && piece.Y < piece2.Y);
					int num = HexGrid.AdjacentFace(piece.X, piece.Y, piece2.X, piece2.Y);
					int num2 = (((num * 2 - piece.Facing + 12) % 12 < 6) ? 1 : 0);
					int num3 = (((num * 2 + 6 - piece2.Facing + 12) % 12 < 6) ? 1 : 0);
					int num4 = Delta(piece.Facing, piece2.Facing) * 4 + Math.Abs(3 - Arc.OffsetFromBearing(piece.Facing, num)) + Math.Abs(3 - Arc.OffsetFromBearing(piece2.Facing, HexGrid.Opposite(num)));
					list.Add(new int[9]
					{
						num4,
						flag ? piece.X : piece2.X,
						flag ? piece.Y : piece2.Y,
						flag ? piece2.X : piece.X,
						flag ? piece2.Y : piece.Y,
						i,
						j,
						num2,
						num3
					});
				}
			}
		}
		list.Sort(delegate(int[] a, int[] b)
		{
			for (int k = 0; k < 5; k++)
			{
				int num14 = a[k].CompareTo(b[k]);
				if (num14 != 0)
				{
					return num14;
				}
			}
			return 0;
		});
		foreach (int[] item in list)
		{
			int num5 = item[5];
			int num6 = item[6];
			int num7 = Root(array, num5);
			int num8 = Root(array, num6);
			if (num7 != num8)
			{
				if (array2[num5, item[7]] || array2[num6, item[8]])
				{
					Bunched = true;
					continue;
				}
				array2[num5, item[7]] = (array2[num6, item[8]] = true);
				Joined[num5, num6] = (Joined[num6, num5] = true);
				Degree[num5]++;
				Degree[num6]++;
				array[num7] = num8;
				Groups--;
			}
		}
		for (int num9 = 0; num9 < Count; num9++)
		{
			if (Degree[num9] != 1)
			{
				continue;
			}
			for (int num10 = 0; num10 < Count; num10++)
			{
				if (!Joined[num9, num10] || Degree[num10] != 2)
				{
					continue;
				}
				Piece piece3 = units[num9];
				Piece piece4 = units[num10];
				int num11 = HexGrid.AdjacentFace(piece4.X, piece4.Y, piece3.X, piece3.Y);
				if (Arc.OffsetFromBearing(piece4.Facing, num11) != 4 || Arc.OffsetFromBearing(piece3.Facing, num11) != 2)
				{
					continue;
				}
				for (int num12 = 0; num12 < Count; num12++)
				{
					if (num12 != num9 && Joined[num10, num12] && Delta(piece4.Facing, units[num12].Facing) <= 1)
					{
						int num13 = HexGrid.AdjacentFace(piece4.X, piece4.Y, units[num12].X, units[num12].Y);
						if (Delta(num13 * 2, num11 * 2) == 4 && Arc.OffsetFromBearing(piece4.Facing, num13) == 4)
						{
							Refused[num9] = true;
						}
					}
				}
			}
		}
	}

	public static bool Boundary(int x, int y, int cx, int cy, int reach, int face, int w, int h)
	{
		if (HexGrid.Distance(x, y, cx, cy) > reach)
		{
			return false;
		}
		HexGrid.Step(x, y, face, out var outCol, out var outRow);
		if (HexGrid.InBounds(outCol, outRow, w, h))
		{
			return HexGrid.Distance(outCol, outRow, cx, cy) > reach;
		}
		return true;
	}

	public static int Pips(int strain)
	{
		return 4 - Cohesion.Band(strain);
	}
}
