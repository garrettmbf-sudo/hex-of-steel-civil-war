namespace GatesOfGeorgia.Field;

public static class Works
{
	public sealed class Settings
	{
		public double[] CoverByArc;

		public double[] FrontalByGrade;

		public double[] ByTerrain;

		public double[] ByAttacker;

		public double MinimumDamageFraction;

		public double MaximumScale;

		public double ConstructedShare;
	}

	public const int Grades = 4;

	public static int Grade(int entrenchmentLevel)
	{
		if (entrenchmentLevel <= 0)
		{
			return 0;
		}
		return entrenchmentLevel switch
		{
			1 => 1, 
			2 => 2, 
			_ => 3, 
		};
	}

	public static string GradeName(int grade)
	{
		return Grade(grade) switch
		{
			0 => "no works", 
			1 => "rifle pits", 
			2 => "fieldworks", 
			_ => "strong works", 
		};
	}

	public static double Reduction(Settings s, double nativeReduction, int entrenchmentLevel, int arcOffset, int terrain, int attackerArm)
	{
		if (s == null || nativeReduction <= 0.0)
		{
			return nativeReduction;
		}
		int num = Grade(entrenchmentLevel);
		if (num == 0)
		{
			return nativeReduction;
		}
		double num2 = 1.0;
		num2 *= Pick(s.FrontalByGrade, num, 4);
		num2 *= Arc.Across(s.CoverByArc, arcOffset);
		num2 *= Pick(s.ByTerrain, terrain, 9);
		num2 *= Pick(s.ByAttacker, attackerArm, 6);
		double num3 = ((s.MaximumScale > 0.0) ? s.MaximumScale : 4.0);
		if (num2 > num3)
		{
			num2 = num3;
		}
		if (num2 < 0.0)
		{
			num2 = 0.0;
		}
		return nativeReduction * num2;
	}

	public static double CapReduction(Settings s, double reduction, double openDamage)
	{
		if (s == null || openDamage <= 0.0)
		{
			return reduction;
		}
		double num = openDamage * ((s.MinimumDamageFraction > 0.0) ? s.MinimumDamageFraction : 0.1);
		double num2 = openDamage - num;
		if (num2 < 0.0)
		{
			num2 = 0.0;
		}
		if (!(reduction > num2))
		{
			return reduction;
		}
		return num2;
	}

	public static double TerrainReduction(Settings s, double nativeReduction, bool fortified, int arcOffset)
	{
		if (s == null || nativeReduction <= 0.0 || !fortified)
		{
			return nativeReduction;
		}
		double num = s.ConstructedShare;
		if (num <= 0.0)
		{
			return nativeReduction;
		}
		if (num > 1.0)
		{
			num = 1.0;
		}
		double num2 = nativeReduction * num;
		return nativeReduction - num2 + num2 * Arc.Across(s.CoverByArc, arcOffset);
	}

	private static double Pick(double[] table, int index, int expected)
	{
		if (table == null || table.Length != expected)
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
