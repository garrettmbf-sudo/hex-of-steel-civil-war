namespace GatesOfGeorgia.Field;

public static class TacticalReadiness
{
	public static bool CanConverge(bool infantry, int hp, int maxHp, int ammunition, bool transport, int strain)
	{
		if (infantry && !transport && maxHp > 0 && hp > 0 && hp <= maxHp && 2L * (long)hp >= maxHp && ammunition > 0 && strain >= 0)
		{
			return strain < 75;
		}
		return false;
	}
}
