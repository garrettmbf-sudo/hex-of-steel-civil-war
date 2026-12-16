namespace GatesOfGeorgia.Field;

public static class Flank
{
	public sealed class Settings
	{
		public double[] ByArc;

		public double EnfiladeStep;

		public int EnfiladeMax;

		public double CavalryBonus;

		public double CommanderTargetBonus;

		public double Maximum;
	}

	public static double Multiplier(Settings s, int arcOffset, int convergingOffFront, bool attackerIsCavalry, bool defenderIsCommander)
	{
		if (s == null)
		{
			return 1.0;
		}
		double num = Arc.Across(s.ByArc, arcOffset) - 1.0;
		if (num <= 0.0)
		{
			return 1.0;
		}
		int num2 = convergingOffFront - 1;
		if (num2 < 0)
		{
			num2 = 0;
		}
		if (s.EnfiladeMax > 0 && num2 > s.EnfiladeMax)
		{
			num2 = s.EnfiladeMax;
		}
		num += s.EnfiladeStep * (double)num2;
		if (attackerIsCavalry && s.CavalryBonus > 0.0)
		{
			num *= s.CavalryBonus;
		}
		if (defenderIsCommander && s.CommanderTargetBonus > 0.0)
		{
			num *= s.CommanderTargetBonus;
		}
		double num3 = 1.0 + num;
		double num4 = ((s.Maximum > 0.0) ? s.Maximum : 2.0);
		if (num3 > num4)
		{
			num3 = num4;
		}
		if (num3 < 1.0)
		{
			num3 = 1.0;
		}
		return num3;
	}
}
