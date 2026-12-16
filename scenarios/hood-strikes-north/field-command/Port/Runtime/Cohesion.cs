using System;

namespace GatesOfGeorgia.Field;

public static class Cohesion
{
	public sealed class Settings
	{
		public int MarchFull;

		public int Attacked;

		public int WasAttacked;

		public int ShortOfSupply;

		public int SupplyMark;

		public int BadWeather;

		public int Rest;

		public int RestEntrenched;

		public int BandStep;

		public double[] ByBand;
	}

	public const int Max = 100;

	public const int Bands = 4;

	public static int FieldTurn(Settings s, int strain, int spent, int total, bool fired, bool hit, int supply, bool weather, bool dug)
	{
		if (spent == 0 && !fired)
		{
			return Math.Max(0, strain - (hit ? 8 : (s.Rest + (dug ? s.RestEntrenched : 0))));
		}
		return Next(s, strain, spent, total, fired, hit, supply, weather, dug);
	}

	public static int Next(Settings s, int strain, int movePointsSpent, int movePointsTotal, bool attacked, bool wasAttacked, int supplyPercent, bool badWeather, bool entrenched)
	{
		if (s == null)
		{
			return strain;
		}
		if (strain < 0)
		{
			strain = 0;
		}
		if (strain > 100)
		{
			strain = 100;
		}
		int num = 0;
		if (movePointsTotal > 0 && movePointsSpent > 0)
		{
			if (movePointsSpent > movePointsTotal)
			{
				movePointsSpent = movePointsTotal;
			}
			num += (s.MarchFull * movePointsSpent + movePointsTotal / 2) / movePointsTotal;
		}
		if (attacked)
		{
			num += s.Attacked;
		}
		if (wasAttacked)
		{
			num += s.WasAttacked;
		}
		if (supplyPercent < s.SupplyMark)
		{
			num += s.ShortOfSupply;
		}
		if (badWeather)
		{
			num += s.BadWeather;
		}
		bool flag = movePointsSpent == 0 && !attacked && !wasAttacked && supplyPercent >= s.SupplyMark;
		if (num == 0 && flag)
		{
			int num2 = s.Rest + (entrenched ? s.RestEntrenched : 0);
			strain -= num2;
		}
		else
		{
			strain += num;
		}
		if (strain < 0)
		{
			strain = 0;
		}
		if (strain > 100)
		{
			strain = 100;
		}
		return strain;
	}

	public static int Band(int strain)
	{
		if (strain <= 0)
		{
			return 0;
		}
		int num = strain / 25;
		if (num > 3)
		{
			num = 3;
		}
		return num;
	}

	public static string Name(int strain)
	{
		return Band(strain) switch
		{
			0 => "fresh", 
			1 => "worked", 
			2 => "worn", 
			_ => "spent", 
		};
	}

	public static double Multiplier(Settings s, int strain)
	{
		if (s == null || s.ByBand == null || s.ByBand.Length != 4)
		{
			return 1.0;
		}
		double num = s.ByBand[Band(strain)];
		if (num > 1.0)
		{
			num = 1.0;
		}
		if (num < 0.1)
		{
			num = 0.1;
		}
		return num;
	}
}
