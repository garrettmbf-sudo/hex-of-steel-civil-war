namespace GatesOfGeorgia.Field;

public static class Discipline
{
	public sealed class Settings
	{
		public double[] FrontalByGrade;

		public double Flank;

		public double Rear;

		public double MinimumPositive;
	}

	public static double Ratio(Settings s, double nativeRatio, int arcBand, int defenderEntrenchmentLevel)
	{
		if (s == null)
		{
			return nativeRatio;
		}
		if (nativeRatio < 0.0)
		{
			return nativeRatio;
		}
		if (arcBand == -1)
		{
			return nativeRatio;
		}
		int num = Works.Grade(defenderEntrenchmentLevel);
		double num2 = 1.0;
		switch (arcBand)
		{
		case 0:
			if (num == 0)
			{
				return nativeRatio;
			}
			if (s.FrontalByGrade != null && s.FrontalByGrade.Length == 4)
			{
				num2 = s.FrontalByGrade[num];
			}
			break;
		case 1:
			num2 = ((s.Flank > 0.0) ? s.Flank : 1.0);
			break;
		default:
			num2 = ((s.Rear > 0.0) ? s.Rear : 1.0);
			break;
		}
		double num3 = nativeRatio * num2;
		double num4 = ((s.MinimumPositive > 0.0) ? s.MinimumPositive : 0.01);
		if (num3 < num4)
		{
			num3 = num4;
		}
		return num3;
	}
}
