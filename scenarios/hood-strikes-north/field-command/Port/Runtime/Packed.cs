using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GatesOfGeorgia.Field;

public static class Packed
{
	public const int Version = 1;

	public const int MaxEntries = 512;

	public const int Rotations = 8;

	public static string EncodeMap(IEnumerable<KeyValuePair<int, int>> values, int min, int max)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(1.ToString(CultureInfo.InvariantCulture));
		stringBuilder.Append(';');
		if (values != null)
		{
			bool flag = true;
			int num = 0;
			foreach (KeyValuePair<int, int> value in values)
			{
				int num2 = value.Value;
				if (num2 < min)
				{
					num2 = min;
				}
				if (num2 > max)
				{
					num2 = max;
				}
				if (num2 != min)
				{
					if (num >= 512)
					{
						break;
					}
					if (!flag)
					{
						stringBuilder.Append(',');
					}
					stringBuilder.Append(value.Key.ToString(CultureInfo.InvariantCulture));
					stringBuilder.Append(':');
					stringBuilder.Append(num2.ToString(CultureInfo.InvariantCulture));
					flag = false;
					num++;
				}
			}
		}
		return stringBuilder.ToString();
	}

	public static bool TryDecodeMap(string text, int min, int max, out Dictionary<int, int> values)
	{
		values = new Dictionary<int, int>();
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		int num = text.IndexOf(';');
		if (num <= 0)
		{
			return false;
		}
		if (!int.TryParse(text.Substring(0, num), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		if (result != 1)
		{
			return false;
		}
		string text2 = text.Substring(num + 1);
		if (text2.Length == 0)
		{
			return true;
		}
		string[] array = text2.Split(new char[1] { ',' });
		if (array.Length > 512)
		{
			return false;
		}
		foreach (string text3 in array)
		{
			int num2 = text3.IndexOf(':');
			if (num2 <= 0 || num2 == text3.Length - 1)
			{
				values.Clear();
				return false;
			}
			if (!int.TryParse(text3.Substring(0, num2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) || !int.TryParse(text3.Substring(num2 + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3))
			{
				values.Clear();
				return false;
			}
			if (result3 < min || result3 > max)
			{
				values.Clear();
				return false;
			}
			if (values.ContainsKey(result2))
			{
				values.Clear();
				return false;
			}
			values[result2] = result3;
		}
		return true;
	}

	public static string EncodeFaces(int[] faces)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(1.ToString(CultureInfo.InvariantCulture));
		stringBuilder.Append(';');
		for (int i = 0; i < 8; i++)
		{
			int num = ((faces != null && i < faces.Length) ? faces[i] : (-1));
			stringBuilder.Append((num >= 0 && num < 6) ? ((char)(48 + num)) : '-');
		}
		return stringBuilder.ToString();
	}

	public static bool TryDecodeFaces(string text, out int[] faces)
	{
		faces = new int[8];
		for (int i = 0; i < 8; i++)
		{
			faces[i] = -1;
		}
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		int num = text.IndexOf(';');
		if (num <= 0)
		{
			return false;
		}
		if (!int.TryParse(text.Substring(0, num), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		if (result != 1)
		{
			return false;
		}
		string text2 = text.Substring(num + 1);
		if (text2.Length != 8)
		{
			return false;
		}
		for (int j = 0; j < 8; j++)
		{
			char c = text2[j];
			switch (c)
			{
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
				faces[j] = c - 48;
				continue;
			case '-':
				continue;
			}
			for (int k = 0; k < 8; k++)
			{
				faces[k] = -1;
			}
			return false;
		}
		return true;
	}
}
