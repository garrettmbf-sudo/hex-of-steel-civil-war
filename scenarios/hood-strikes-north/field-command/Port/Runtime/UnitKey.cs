using System;

namespace GatesOfGeorgia.Field;

public static class UnitKey
{
	public const string Prefix = "GOG ";

	public static string Of(string unitName)
	{
		if (unitName == null)
		{
			return null;
		}
		if (!unitName.StartsWith("GOG ", StringComparison.Ordinal) && !unitName.StartsWith("ANA ", StringComparison.Ordinal) && !unitName.StartsWith("HSN ", StringComparison.Ordinal))
		{
			return null;
		}
		if (!unitName.EndsWith("]", StringComparison.Ordinal))
		{
			return null;
		}
		int num = unitName.LastIndexOf(" [", StringComparison.Ordinal);
		if (num < "GOG ".Length)
		{
			return null;
		}
		int num2 = num + 2;
		int num3 = unitName.Length - num2 - 1;
		if (num3 <= 0)
		{
			return null;
		}
		string text = unitName.Substring(num2, num3);
		if (unitName.StartsWith("ANA ", StringComparison.Ordinal) && text.StartsWith("HQ ", StringComparison.Ordinal))
		{
			text = text.Substring(3);
		}
		if (text.Length == 0)
		{
			return null;
		}
		foreach (char c in text)
		{
			if ((c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '-')
			{
				return null;
			}
		}
		return text;
	}
}
