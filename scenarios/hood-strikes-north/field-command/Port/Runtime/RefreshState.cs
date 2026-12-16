using System;
using System.Globalization;

namespace GatesOfGeorgia.Field;

public static class RefreshState
{
	public static string Encode(int round, int strain)
	{
		if (round < 1 || strain < 0 || strain > 100)
		{
			throw new ArgumentOutOfRangeException();
		}
		return "1;" + round.ToString(CultureInfo.InvariantCulture) + ";" + strain.ToString(CultureInfo.InvariantCulture);
	}

	public static bool TryDecode(string raw, out int round, out int strain)
	{
		round = 0;
		strain = 0;
		if (string.IsNullOrEmpty(raw))
		{
			return false;
		}
		string[] array = raw.Split(new char[1] { ';' });
		if (array.Length != 3 || array[0] != "1" || !int.TryParse(array[1], NumberStyles.None, CultureInfo.InvariantCulture, out var result) || !int.TryParse(array[2], NumberStyles.None, CultureInfo.InvariantCulture, out var result2) || result < 1 || result2 < 0 || result2 > 100)
		{
			return false;
		}
		round = result;
		strain = result2;
		return true;
	}
}
