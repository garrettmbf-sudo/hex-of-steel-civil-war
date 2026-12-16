using System;
using System.Collections.Generic;
using System.IO;

namespace GatesOfGeorgia.Field;

public sealed class OrderOfBattle
{
	private readonly Dictionary<string, Formation> byKey = new Dictionary<string, Formation>(StringComparer.Ordinal);

	private readonly Dictionary<string, List<string>> armiesOfSide = new Dictionary<string, List<string>>(StringComparer.Ordinal);

	public int Count => byKey.Count;

	public OrderOfBattle(TextReader source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		int num = 0;
		string text;
		while ((text = source.ReadLine()) != null)
		{
			num++;
			int num2 = text.IndexOf('#');
			if (num2 >= 0)
			{
				text = text.Substring(0, num2);
			}
			text = text.Trim();
			if (text.Length == 0)
			{
				continue;
			}
			string[] array = text.Split(new char[1] { '|' });
			if (array.Length != 4)
			{
				throw new InvalidDataException("order-of-battle line " + num + ": expected four fields");
			}
			string text2 = array[0].Trim();
			string text3 = array[1].Trim();
			string text4 = array[2].Trim();
			string text5 = array[3].Trim();
			if (text2.Length == 0 || text3.Length == 0 || text5.Length == 0)
			{
				throw new InvalidDataException("order-of-battle line " + num + ": empty field");
			}
			if (byKey.ContainsKey(text3))
			{
				throw new InvalidDataException("order-of-battle line " + num + ": duplicate key " + text3);
			}
			if (!TryRole(text5, out var role))
			{
				throw new InvalidDataException("order-of-battle line " + num + ": unknown role " + text5);
			}
			if (text4 == "-")
			{
				text4 = null;
			}
			if (role == FieldRole.Army)
			{
				if (text4 != null)
				{
					throw new InvalidDataException("order-of-battle line " + num + ": an army has no parent");
				}
				if (!armiesOfSide.TryGetValue(text2, out var value))
				{
					value = new List<string>();
					armiesOfSide[text2] = value;
				}
				value.Add(text3);
			}
			else if (text4 == null)
			{
				throw new InvalidDataException("order-of-battle line " + num + ": " + text3 + " needs a parent");
			}
			byKey[text3] = new Formation(text3, text2, text4, role);
		}
		if (byKey.Count == 0)
		{
			throw new InvalidDataException("order-of-battle is empty");
		}
		if (armiesOfSide.Count == 0)
		{
			throw new InvalidDataException("order-of-battle has no army commander");
		}
		foreach (KeyValuePair<string, Formation> item in byKey)
		{
			Formation value2 = item.Value;
			if (value2.Parent == null)
			{
				continue;
			}
			if (!byKey.TryGetValue(value2.Parent, out var value3))
			{
				throw new InvalidDataException("order-of-battle: " + value2.Key + " reports to unknown " + value2.Parent);
			}
			if (!value3.IsCommand)
			{
				throw new InvalidDataException("order-of-battle: " + value2.Key + " reports to non-command " + value2.Parent);
			}
			if (value3.Side != value2.Side)
			{
				throw new InvalidDataException("order-of-battle: " + value2.Key + " reports across sides");
			}
			int num3 = 0;
			Formation formation = value2;
			while (formation.Parent != null)
			{
				formation = byKey[formation.Parent];
				if (++num3 > byKey.Count)
				{
					throw new InvalidDataException("order-of-battle: command cycle at " + value2.Key);
				}
			}
			if (formation.Role != FieldRole.Army)
			{
				throw new InvalidDataException("order-of-battle: " + value2.Key + " does not reach an army");
			}
		}
	}

	private static bool TryRole(string text, out FieldRole role)
	{
		switch (text)
		{
		case "army":
			role = FieldRole.Army;
			return true;
		case "corps":
			role = FieldRole.Corps;
			return true;
		case "division":
			role = FieldRole.Division;
			return true;
		case "cavalry":
			role = FieldRole.Cavalry;
			return true;
		case "artillery":
			role = FieldRole.Artillery;
			return true;
		case "engineer":
			role = FieldRole.Engineer;
			return true;
		default:
			role = FieldRole.Division;
			return false;
		}
	}

	public Formation Find(string key)
	{
		if (key == null)
		{
			return null;
		}
		if (!byKey.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	public Formation FindByUnitName(string unitName)
	{
		return Find(UnitKey.Of(unitName));
	}

	public IList<string> Armies(string side)
	{
		if (side != null && armiesOfSide.TryGetValue(side, out var value))
		{
			return value;
		}
		return new List<string>();
	}

	public string ArmyOf(string key)
	{
		Formation formation = Find(key);
		if (formation == null)
		{
			return null;
		}
		int num = 0;
		while (formation.Parent != null && ++num <= byKey.Count)
		{
			Formation formation2 = Find(formation.Parent);
			if (formation2 == null)
			{
				return null;
			}
			formation = formation2;
		}
		if (formation.Role != FieldRole.Army)
		{
			return null;
		}
		return formation.Key;
	}

	public IEnumerable<string> ChainOfCommand(string key)
	{
		Formation formation = Find(key);
		if (formation == null)
		{
			yield break;
		}
		int guard = 0;
		string parent = formation.Parent;
		while (parent != null)
		{
			int num = guard + 1;
			guard = num;
			if (num <= byKey.Count)
			{
				yield return parent;
				Formation formation2 = Find(parent);
				if (formation2 != null)
				{
					parent = formation2.Parent;
					continue;
				}
				break;
			}
			break;
		}
	}
}
