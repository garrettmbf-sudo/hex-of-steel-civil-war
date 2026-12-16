using System;

namespace GatesOfGeorgia.Field;

public static class Haul
{
	public sealed class Settings
	{
		public double Rail;

		public double Road;

		public double[] ByTerrain;

		public double Mud;

		public double UnbridgedWater;

		public double Bridge;

		public int Minimum;

		public int Maximum;
	}

	public static int Penalty(Settings s, int nativePenalty, int terrain, bool hasRoad, bool hasRail, bool hasBridge, bool bridgeDestroyed, bool badWeather, bool frozen)
	{
		if (s == null || nativePenalty >= 99)
		{
			return nativePenalty;
		}
		double num = ((nativePenalty > 0) ? ((double)nativePenalty) : 1.0);
		bool flag = terrain == 7;
		bool flag2 = hasRail && !bridgeDestroyed;
		double num2 = ((s.UnbridgedWater > 0.0) ? s.UnbridgedWater : 12.0);
		num = (bridgeDestroyed ? (num * num2) : (flag2 ? (num * s.Rail) : (hasBridge ? (num * s.Bridge) : (flag ? (num * num2) : ((!hasRoad && terrain != 1) ? (num * Pick(s.ByTerrain, terrain)) : (num * s.Road))))));
		if (badWeather && !flag2 && !frozen && s.Mud > 0.0)
		{
			num *= s.Mud;
		}
		int num3 = (int)Math.Round(num, MidpointRounding.AwayFromZero);
		int num4 = ((s.Minimum <= 0) ? 1 : s.Minimum);
		int num5 = ((s.Maximum > 0) ? s.Maximum : 60);
		if (num3 < num4)
		{
			num3 = num4;
		}
		if (num3 > num5)
		{
			num3 = num5;
		}
		return num3;
	}

	private static double Pick(double[] table, int index)
	{
		if (table == null || table.Length != 9)
		{
			return 1.0;
		}
		if (index < 0 || index >= table.Length)
		{
			return 1.0;
		}
		return table[index];
	}
}
