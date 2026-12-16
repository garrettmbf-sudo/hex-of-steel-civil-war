using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field;

public static class ModStore
{
	private const string Prefix = "hsn.columbia.store.";

	public const string KeyStrain = "hsn.columbia.store.strain";

	public const string KeyFaces = "hsn.columbia.store.faces";

	private static FieldInfo bagField;

	private static readonly Dictionary<string, string> memory = new Dictionary<string, string>(StringComparer.Ordinal);

	private static int[] faces;

	private static Map facesBoard;

	public static bool Persistent { get; private set; }

	public static bool Available
	{
		get
		{
			if (Persistent)
			{
				return Bag() != null;
			}
			return false;
		}
	}

	public static bool Bind()
	{
		bagField = AccessTools.Field(typeof(GameData), "_modDataBag");
		Persistent = bagField != null && bagField.FieldType == typeof(ModPropertyBag);
		return Persistent;
	}

	public static void Release()
	{
		bagField = null;
		Persistent = false;
		memory.Clear();
	}

	private static ModPropertyBag Bag()
	{
		if (bagField == null)
		{
			return null;
		}
		GameData instance = GameData.Instance;
		if (instance == null)
		{
			return null;
		}
		try
		{
			return instance.ModDataBag;
		}
		catch
		{
			return null;
		}
	}

	public static string Read(string key)
	{
		ModPropertyBag modPropertyBag = Bag();
		if (modPropertyBag != null)
		{
			try
			{
				if (modPropertyBag.TryGet<string>(key, out var o_value))
				{
					return o_value;
				}
			}
			catch
			{
			}
			return null;
		}
		return null;
	}

	public static void Write(string key, string value)
	{
		ModPropertyBag modPropertyBag = Bag();
		if (modPropertyBag != null)
		{
			try
			{
				if (modPropertyBag.TrySet(key, value, preferKnownOverUnknown: true))
				{
					return;
				}
			}
			catch
			{
			}
		}
		Note("Persistent write unavailable; state not written: " + key);
	}

	private static string UnitKey(int unitId)
	{
		return "hsn.columbia.store.unit." + unitId;
	}

	public static int Strain(int unitId)
	{
		if (RefreshState.TryDecode(Read(UnitKey(unitId)), out var _, out var strain))
		{
			return strain;
		}
		if (Packed.TryDecodeMap(Read("hsn.columbia.store.strain"), 0, 100, out var values) && values.TryGetValue(unitId, out strain))
		{
			return strain;
		}
		return 0;
	}

	public static bool AlreadyRefreshed(int unitId, int round)
	{
		if (RefreshState.TryDecode(Read(UnitKey(unitId)), out var round2, out var _))
		{
			return round2 >= round;
		}
		return Read("hsn.columbia.store.refresh." + unitId) == round.ToString(CultureInfo.InvariantCulture);
	}

	public static bool CommitRefresh(int unitId, int round, int strain)
	{
		ModPropertyBag modPropertyBag = Bag();
		if (modPropertyBag == null || AlreadyRefreshed(unitId, round))
		{
			return false;
		}
		string p_value = RefreshState.Encode(round, strain);
		try
		{
			if (modPropertyBag.TrySet(UnitKey(unitId), p_value, preferKnownOverUnknown: true))
			{
				return true;
			}
		}
		catch
		{
		}
		Note("Persistent refresh rejected; no strain or refresh stamp committed for " + unitId);
		return false;
	}

	private static void LoadFaces()
	{
		Map map = CurrentMap();
		if (faces == null || map != facesBoard)
		{
			facesBoard = map;
			Packed.TryDecodeFaces(Read("hsn.columbia.store.faces"), out var array);
			faces = array;
		}
	}

	public static int[] Faces()
	{
		LoadFaces();
		return faces;
	}

	public static void SetFace(int rotation, int face)
	{
		LoadFaces();
		if (rotation >= 0 && rotation < 8 && face >= 0 && face < 6 && faces[rotation] != face)
		{
			faces[rotation] = face;
			Write("hsn.columbia.store.faces", Packed.EncodeFaces(faces));
		}
	}

	private static Map CurrentMap()
	{
		return GameData.Instance?.map;
	}

	public static void Forget()
	{
		faces = null;
		facesBoard = null;
	}

	public static void Note(string text)
	{
		Debug.Log("Gates of Georgia Field Command: " + text);
	}
}
