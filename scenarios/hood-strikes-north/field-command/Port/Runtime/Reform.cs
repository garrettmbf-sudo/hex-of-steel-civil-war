namespace GatesOfGeorgia.Field;

internal static class Reform
{
	private static string Key(Unit u)
	{
		return "ana.clash.reform." + u.ID;
	}

	private static int Pending(Unit u)
	{
		int.TryParse(ModStore.Read(Key(u)), out var result);
		return result;
	}

	internal static string Hint(Unit u)
	{
		Formation formation = Board.FormationOf(u);
		if (formation == null || formation.Role != FieldRole.Division)
		{
			return "";
		}
		int num = Stragglers.Cap(u.MaxHP);
		if (u.CurrHP >= num)
		{
			return "Stragglers · At or above " + num + " HP limit";
		}
		return "Reform " + ((Pending(u) > 0) ? "1/2" : "0/2") + " · Rest in command with wagons · Limit " + num + " HP";
	}

	internal static void Refresh(Map m, Unit u, bool reserve, int reach)
	{
		Formation formation = Board.Roster.FindByUnitName(u.Name);
		if (formation != null && !(formation.Side != u.Country) && formation.Role == FieldRole.Division && !u.IsDead && !u.IsTrain && !u.IsOnBoat)
		{
			int toSuperior = -1;
			if (!reserve)
			{
				Board.CommandDistances(u, formation, out toSuperior, out var _);
			}
			bool rested = Delivery.Rested(m.turnCount, u.NumberOfTilesMovedDuringCurrentTurn, u.HasMoved, u.HasAttacked, u.IsReserve);
			int num = Pending(u);
			int num2 = Stragglers.Step(u.CurrHP, u.MaxHP, m.turnCount, num, reserve, rested, !reserve && u.hasBeenAttackedThisTurn, reserve || Wagon.Connected(m, u), toSuperior, reach);
			if (num != 0 || num2 > 0)
			{
				ModStore.Write(Key(u), (num2 > 0) ? num2.ToString() : "0");
			}
			if (num2 < 0)
			{
				u.CurrHP++;
			}
			if (num2 != 0 || num != 0)
			{
				ModStore.Note("Round " + m.turnCount + " " + u.Name + ((num2 < 0) ? " stragglers +1 HP" : ((num2 > 0) ? " reform 1/2" : " reform interrupted")) + (reserve ? " at park" : " in field") + " HP " + u.CurrHP + "/" + u.MaxHP);
			}
		}
	}
}
