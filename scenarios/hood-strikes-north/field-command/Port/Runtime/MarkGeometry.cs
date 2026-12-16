using System;

namespace GatesOfGeorgia.Field;

public static class MarkGeometry
{
	public static bool Direction(int col, int row, int halfFace, out double dx, out double dy)
	{
		dx = (dy = 0.0);
		if (halfFace < 0 || halfFace >= 12)
		{
			return false;
		}
		int num = halfFace / 2;
		Face(col, row, num, out var dx2, out var dy2);
		dx = dx2;
		dy = dy2;
		if ((halfFace & 1) != 0)
		{
			Face(col, row, (num + 1) % 6, out var dx3, out var dy3);
			dx += dx3;
			dy += dy3;
		}
		double num2 = Math.Sqrt(dx * dx + dy * dy);
		if (num2 < 1E-05)
		{
			return false;
		}
		dx /= num2;
		dy /= num2;
		return true;
	}

	private static void Face(int x, int y, int f, out double dx, out double dy)
	{
		HexGrid.Step(x, y, f, out var outCol, out var outRow);
		dx = (double)(outCol - x) * 4.42;
		dy = ((double)(outRow - y) + (((outCol & 1) == 0) ? 0.5 : 0.0) - (((x & 1) == 0) ? 0.5 : 0.0)) * 5.1;
	}
}
