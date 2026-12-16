using System;
using System.Collections.Generic;

namespace GatesOfGeorgia.Field;

public static class Delivery
{
	public static int Gain(int current, int max, int amount)
	{
		return Math.Max(0, Math.Min(amount, max - current));
	}

	public static bool Rested(int round, int moved, bool movedFlag, bool fired, bool reserve)
	{
		if (round > 1 && moved == 0 && !movedFlag && !fired)
		{
			return !reserve;
		}
		return false;
	}

	public static bool Route(int x, int y, int w, int h, Func<int, int, int> cell)
	{
		if (!HexGrid.InBounds(x, y, w, h))
		{
			return false;
		}
		bool[,] array = new bool[w, h];
		array[x, y] = true;
		Queue<int[]> queue = new Queue<int[]>();
		queue.Enqueue(new int[3] { x, y, 0 });
		while (queue.Count > 0)
		{
			int[] array2 = queue.Dequeue();
			switch (cell(array2[0], array2[1]))
			{
			case 2:
				return true;
			case 0:
				continue;
			}
			if (array2[2] >= 12)
			{
				continue;
			}
			for (int i = 0; i < 6; i++)
			{
				HexGrid.Step(array2[0], array2[1], i, out var outCol, out var outRow);
				if (HexGrid.InBounds(outCol, outRow, w, h) && !array[outCol, outRow])
				{
					array[outCol, outRow] = true;
					queue.Enqueue(new int[3]
					{
						outCol,
						outRow,
						array2[2] + 1
					});
				}
			}
		}
		return false;
	}
}
