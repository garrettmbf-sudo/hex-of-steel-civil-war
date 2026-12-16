namespace GatesOfGeorgia.Field;

public static class Stragglers
{
	public static int Cap(int maximum)
	{
		return maximum * 4 / 5;
	}

	public static int Step(int hp, int maximum, int round, int pending, bool reserve, bool rested, bool hit, bool supplied, int distance, int reach)
	{
		if (round <= 1 || hp <= 0 || hp >= Cap(maximum) || !supplied || hit)
		{
			return 0;
		}
		if (reserve)
		{
			return -1;
		}
		if (!rested || distance < 0 || distance > reach)
		{
			return 0;
		}
		if (pending != round - 1)
		{
			return round;
		}
		return -1;
	}
}
