namespace GatesOfGeorgia.Field;

public static class Command
{
	public sealed class Settings
	{
		public int Reach;

		public double FallPerHex;

		public double Floor;

		public double ArmyFallback;

		public double Headless;

		public int CavalryBonusReach;

		public bool ExemptArtillery;

		public bool ExemptEngineer;
	}

	public const int NoCommander = -1;

	public static double Multiplier(Settings s, int role, int distanceToSuperior, int distanceToArmy)
	{
		if (s == null)
		{
			return 1.0;
		}
		if (role == 0 || role == 1)
		{
			return 1.0;
		}
		if (s.ExemptArtillery && role == 4)
		{
			return 1.0;
		}
		if (s.ExemptEngineer && role == 5)
		{
			return 1.0;
		}
		int num = s.Reach;
		if (role == 3)
		{
			num += s.CavalryBonusReach;
		}
		if (num < 0)
		{
			num = 0;
		}
		bool flag = false;
		int num2 = distanceToSuperior;
		if (num2 == -1)
		{
			num2 = distanceToArmy;
			flag = true;
		}
		if (num2 == -1)
		{
			return Clamp((s.Headless > 0.0) ? s.Headless : 0.8, s.Floor);
		}
		double num3 = 1.0;
		if (num2 > num)
		{
			num3 -= s.FallPerHex * (double)(num2 - num);
		}
		if (flag && s.ArmyFallback > 0.0)
		{
			num3 *= s.ArmyFallback;
		}
		return Clamp(num3, s.Floor);
	}

	public static bool Linked(int distance)
	{
		if (distance >= 0)
		{
			return distance <= 4;
		}
		return false;
	}

	public static double CorpsModifier(int distance)
	{
		if (!Linked(distance))
		{
			return 0.85;
		}
		return 1.0;
	}

	private static double Clamp(double m, double floor)
	{
		double num = ((floor > 0.0) ? floor : 0.6);
		if (m > 1.0)
		{
			m = 1.0;
		}
		if (m < num)
		{
			m = num;
		}
		return m;
	}

	public static string Describe(int distanceToSuperior, int distanceToArmy, int reach)
	{
		if (distanceToSuperior != -1 && distanceToSuperior <= reach)
		{
			return "in hand";
		}
		if (distanceToSuperior != -1)
		{
			return "detached";
		}
		if (distanceToArmy != -1)
		{
			return "under army command";
		}
		return "out of command";
	}
}
