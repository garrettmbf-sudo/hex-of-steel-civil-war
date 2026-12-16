namespace GatesOfGeorgia.Field;

public static class Assault
{
	public sealed class Settings
	{
		public double[] ByAttackNumber;

		public double[] ByGrade;
	}

	public static double Multiplier(Settings s, int attackNumberThisTurn, int defenderEntrenchmentLevel, int arcBand)
	{
		if (s == null)
		{
			return 1.0;
		}
		if (arcBand != 0)
		{
			return 1.0;
		}
		int num = Works.Grade(defenderEntrenchmentLevel);
		if (num == 0)
		{
			return 1.0;
		}
		if (s.ByAttackNumber == null || s.ByAttackNumber.Length < 2)
		{
			return 1.0;
		}
		int num2 = attackNumberThisTurn;
		if (num2 < 1)
		{
			return 1.0;
		}
		if (num2 >= s.ByAttackNumber.Length)
		{
			num2 = s.ByAttackNumber.Length - 1;
		}
		double num3 = s.ByAttackNumber[num2];
		if (num3 >= 1.0)
		{
			return num3;
		}
		double num4 = 1.0;
		if (s.ByGrade != null && s.ByGrade.Length == 4)
		{
			num4 = s.ByGrade[num];
		}
		double num5 = (1.0 - num3) * num4;
		if (num5 < 0.0)
		{
			num5 = 0.0;
		}
		if (num5 > 0.95)
		{
			num5 = 0.95;
		}
		return 1.0 - num5;
	}
}
