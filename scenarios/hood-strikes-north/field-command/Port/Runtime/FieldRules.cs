using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GatesOfGeorgia.Field;

public sealed class FieldRules
{
	private readonly Dictionary<string, string> raw = new Dictionary<string, string>(StringComparer.Ordinal);

	public int Count => raw.Count;

	public FieldRules(TextReader source)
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
			if (text.Length != 0)
			{
				int num3 = text.IndexOf('=');
				if (num3 <= 0 || num3 == text.Length - 1)
				{
					throw new InvalidDataException("field-rules line " + num + ": expected key = value");
				}
				string text2 = text.Substring(0, num3).Trim();
				string text3 = text.Substring(num3 + 1).Trim();
				if (text2.Length == 0 || text3.Length == 0)
				{
					throw new InvalidDataException("field-rules line " + num + ": empty key or value");
				}
				if (raw.ContainsKey(text2))
				{
					throw new InvalidDataException("field-rules line " + num + ": duplicate key " + text2);
				}
				raw[text2] = text3;
			}
		}
		if (raw.Count == 0)
		{
			throw new InvalidDataException("field-rules is empty");
		}
	}

	private string Need(string key)
	{
		if (!raw.TryGetValue(key, out var value))
		{
			throw new InvalidDataException("field-rules missing key " + key);
		}
		return value;
	}

	public bool Has(string key)
	{
		return raw.ContainsKey(key);
	}

	public string Text(string key)
	{
		return Need(key);
	}

	public string[] TextList(string key, int minimum)
	{
		string[] array = Need(key).Split(new char[1] { ',' });
		List<string> list = new List<string>();
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length != 0)
			{
				list.Add(text);
			}
		}
		if (list.Count < minimum)
		{
			throw new InvalidDataException("field-rules key " + key + " needs at least " + minimum + " entries");
		}
		return list.ToArray();
	}

	public double Number(string key, double min, double max)
	{
		if (!double.TryParse(Need(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			throw new InvalidDataException("field-rules key " + key + " is not a number");
		}
		if (result < min || result > max)
		{
			throw new InvalidDataException("field-rules key " + key + " out of range [" + min + ", " + max + "]");
		}
		return result;
	}

	public int Integer(string key, int min, int max)
	{
		if (!int.TryParse(Need(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			throw new InvalidDataException("field-rules key " + key + " is not an integer");
		}
		if (result < min || result > max)
		{
			throw new InvalidDataException("field-rules key " + key + " out of range [" + min + ", " + max + "]");
		}
		return result;
	}

	public bool Flag(string key)
	{
		string text = Need(key);
		if (string.Equals(text, "on", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) || text == "1")
		{
			return true;
		}
		if (string.Equals(text, "off", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) || text == "0")
		{
			return false;
		}
		throw new InvalidDataException("field-rules key " + key + " is not on/off");
	}

	public double[] Curve(string key, int length, double min, double max)
	{
		string[] array = Need(key).Split(new char[1] { ',' });
		if (array.Length != length)
		{
			throw new InvalidDataException("field-rules key " + key + " needs " + length + " values");
		}
		double[] array2 = new double[length];
		for (int i = 0; i < length; i++)
		{
			if (!double.TryParse(array[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				throw new InvalidDataException("field-rules key " + key + " value " + (i + 1) + " is not a number");
			}
			if (result < min || result > max)
			{
				throw new InvalidDataException("field-rules key " + key + " value " + (i + 1) + " out of range [" + min + ", " + max + "]");
			}
			array2[i] = result;
		}
		return array2;
	}

	public double[] ArcCurve(string key, double min, double max)
	{
		return Curve(key, 7, min, max);
	}
}
