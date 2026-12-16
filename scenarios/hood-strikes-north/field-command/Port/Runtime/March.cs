using System;
using System.Collections.Generic;

namespace GatesOfGeorgia.Field;

public static class March
{
	public struct Entry
	{
		public int Index;

		public int Role;

		public bool InContact;

		public bool TouchingOwnCommand;

		public int HpPercent;

		public int Strain;

		public bool Known;

		public Entry(int index, int role, bool inContact, bool touchingOwnCommand, int hpPercent, int strain, bool known)
		{
			Index = index;
			Role = role;
			InContact = inContact;
			TouchingOwnCommand = touchingOwnCommand;
			HpPercent = hpPercent;
			Strain = strain;
			Known = known;
		}
	}

	private sealed class EntryComparer : IComparer<Entry>
	{
		public int Compare(Entry a, Entry b)
		{
			return March.Compare(a, b);
		}
	}

	public const int GroupContact = 0;

	public const int GroupEngineer = 1;

	public const int GroupCommand = 2;

	public const int GroupFormedDivision = 3;

	public const int GroupDivision = 4;

	public const int GroupArtillery = 5;

	public const int GroupCavalry = 6;

	public const int GroupUnknown = 7;

	private static readonly EntryComparer Ordering = new EntryComparer();

	public static int Group(Entry e)
	{
		if (!e.Known)
		{
			return 7;
		}
		if (e.InContact)
		{
			return 0;
		}
		if (e.Role == 5)
		{
			return 1;
		}
		if (e.Role == 0 || e.Role == 1)
		{
			return 2;
		}
		if (e.Role == 4)
		{
			return 5;
		}
		if (e.Role == 3)
		{
			return 6;
		}
		if (!e.TouchingOwnCommand)
		{
			return 4;
		}
		return 3;
	}

	public static int Compare(Entry a, Entry b)
	{
		int num = Group(a);
		int num2 = Group(b);
		if (num != num2)
		{
			if (num >= num2)
			{
				return 1;
			}
			return -1;
		}
		if (num != 7)
		{
			if (a.HpPercent != b.HpPercent)
			{
				if (a.HpPercent <= b.HpPercent)
				{
					return 1;
				}
				return -1;
			}
			if (a.Strain != b.Strain)
			{
				if (a.Strain >= b.Strain)
				{
					return 1;
				}
				return -1;
			}
		}
		if (a.Index != b.Index)
		{
			if (a.Index >= b.Index)
			{
				return 1;
			}
			return -1;
		}
		return 0;
	}

	public static int[] Order(IList<Entry> entries)
	{
		if (entries == null)
		{
			return new int[0];
		}
		int count = entries.Count;
		int[] array = new int[count];
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			array[i] = i;
			if (entries[i].Known)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return array;
		}
		Entry[] array2 = new Entry[count];
		for (int j = 0; j < count; j++)
		{
			array2[j] = entries[j];
		}
		Array.Sort(array2, array, Ordering);
		return array;
	}
}
