using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field;

internal sealed class MapMarks
{
	private static readonly List<SpriteRenderer> inkPool = new List<SpriteRenderer>();

	private static int used;

	private static Unit focus;

	private static string lastReport;

	private static float nextDraw;

	private static readonly Color Dark = new Color(0.08f, 0.09f, 0.11f, 0.9f);

	private static readonly Color Gold = new Color(1f, 0.83f, 0.34f);

	private static readonly Color Red = new Color(1f, 0.29f, 0.19f);

	private static readonly Color Ivory = new Color(1f, 0.97f, 0.8f);

	private const string Id = "hsn.columbia.field.marks.1";

	private Harmony harmony;

	private static FieldSettings settings;

	private static Sprite arrow;

	private static Sprite dash;

	private static Texture2D arrowTexture;

	private static Texture2D dashTexture;

	private static SpriteRenderer front;

	private static readonly List<SpriteRenderer> links = new List<SpriteRenderer>();

	private static bool failed;

	private static Unit lastLink;

	private static Color Division(string key)
	{
		return key switch
		{
			"schofield" => new Color(0.53f, 0.95f, 0.73f), 
			"cox" => new Color(0.52f, 0.84f, 1f), 
			"hood" => new Color(1f, 0.62f, 0.72f), 
			"lee" => new Color(1f, 0.79f, 0.34f), 
			_ => Ivory, 
		};
	}

	private static void ClearInk()
	{
		for (int i = 0; i < used; i++)
		{
			if (inkPool[i] != null)
			{
				inkPool[i].enabled = false;
			}
		}
		used = 0;
		focus = null;
		lastReport = null;
	}

	private static void ReleaseInk()
	{
		ClearInk();
		foreach (SpriteRenderer item in inkPool)
		{
			if (item != null)
			{
				UnityEngine.Object.Destroy(item.gameObject);
			}
		}
		inkPool.Clear();
	}

	private static void Bar(UnitGO go, Vector3 p, float angle, float w, float h, Color color, int layer = 6)
	{
		if (dash == null)
		{
			dash = MakeDash();
		}
		if (used == inkPool.Count)
		{
			inkPool.Add(null);
		}
		if (inkPool[used] == null)
		{
			inkPool[used] = Renderer("Battle Line", dash);
		}
		SpriteRenderer spriteRenderer = inkPool[used++];
		p.z = go.unitSprite.transform.position.z;
		spriteRenderer.transform.position = p;
		spriteRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
		spriteRenderer.transform.localScale = new Vector3(w, h, 1f);
		spriteRenderer.sortingLayerID = go.unitSprite.sortingLayerID;
		spriteRenderer.sortingOrder = go.unitSprite.sortingOrder + layer;
		spriteRenderer.color = color;
		spriteRenderer.enabled = true;
	}

	private static Vector3 Direction(Tile t, int face)
	{
		Map map = GameData.Instance.map;
		for (int i = 0; i < 2; i++)
		{
			HexGrid.Step(t.PosX, t.PosY, (i == 0) ? face : HexGrid.Opposite(face), out var outCol, out var outRow);
			if (!HexGrid.InBounds(outCol, outRow, map.SizeX, map.SizeY))
			{
				continue;
			}
			Tile tile = map.TilesTable[outCol, outRow];
			if (tile != null && !(tile.tileGO == null))
			{
				Vector3 vector = tile.tileGO.transform.position - t.tileGO.transform.position;
				vector.z = 0f;
				if (vector.sqrMagnitude > 0.01f)
				{
					return vector.normalized * ((i == 0) ? 1f : (-1f));
				}
			}
		}
		MarkGeometry.Direction(t.PosX, t.PosY, face * 2, out var dx, out var dy);
		return new Vector3((float)dx, (float)dy, 0f);
	}

	private static Vector3 FrontVector(Tile t, int bearing)
	{
		Vector3 vector = Direction(t, bearing / 2);
		if (bearing % 2 != 0)
		{
			return (vector + Direction(t, (bearing / 2 + 1) % 6)).normalized;
		}
		return vector;
	}

	private static float Angle(Vector3 v)
	{
		return Mathf.Atan2(v.y, v.x) * 57.29578f;
	}

	private static bool Operational(Unit u)
	{
		if (u.IsCommander && u.MaxHP > 0 && 2L * (long)u.CurrHP >= u.MaxHP && !u.IsOnBoat)
		{
			return !u.IsTrain;
		}
		return false;
	}

	private static void Boundary(UnitGO go, Map map, int radius, Color ink)
	{
		Tile tile = go.tileGO.tile;
		for (int i = Math.Max(0, tile.PosX - radius); i <= Math.Min(map.SizeX - 1, tile.PosX + radius); i++)
		{
			for (int j = Math.Max(0, tile.PosY - radius); j <= Math.Min(map.SizeY - 1, tile.PosY + radius); j++)
			{
				Tile tile2 = map.TilesTable[i, j];
				if (tile2 == null || tile2.tileGO == null)
				{
					continue;
				}
				for (int k = 0; k < 6; k++)
				{
					if (BattleLine.Boundary(i, j, tile.PosX, tile.PosY, radius, k, map.SizeX, map.SizeY))
					{
						Vector3 vector = Direction(tile2, k);
						Vector3 p = tile2.tileGO.transform.position + vector * 2.5f;
						Bar(go, p, Angle(vector) + 90f, 2.55f, 0.17f, Dark, 1);
						Bar(go, p, Angle(vector) + 90f, 2.47f, 0.09f, ink, 2);
					}
				}
			}
		}
	}

	private static void Sectors(UnitGO go, int bearing)
	{
		if (bearing >= 0)
		{
			Tile tile = go.tileGO.tile;
			for (int i = 0; i < 6; i++)
			{
				int num = Arc.OffsetFromBearing(bearing, i);
				Vector3 vector = Direction(tile, i);
				Vector3 p = go.tileGO.transform.position + vector * 2.3f;
				float num2 = ((num <= 1) ? 1.94f : ((num <= 3) ? 0.76f : 1.2f));
				Bar(go, p, Angle(vector) + 90f, num2 + 0.14f, 0.27f, Dark);
				Bar(go, p, Angle(vector) + 90f, num2, 0.15f, (num <= 1) ? Gold : ((num <= 3) ? Ivory : Red), 7);
			}
		}
	}

	private static void Badge(UnitGO go, Color color, bool linked, bool hq)
	{
		int num = (hq ? (-1) : Board.Bearing(go.unit));
		bool flag = num < 0 || FrontVector(go.tileGO.tile, num).y > -0.8f;
		Vector3 vector = go.tileGO.transform.position + new Vector3(0f, flag ? (-1.91f) : 1.91f, 0f);
		Bar(go, vector, 0f, 2.29f, 0.5f, Dark, 8);
		Bar(go, vector + Vector3.left * 0.93f, 45f, 0.29f, 0.29f, linked ? color : Red, 9);
		if (hq || !ModStore.Available || !settings.DoCohesion)
		{
			Bar(go, vector + Vector3.right * 0.2f, 0f, 1.56f, 0.17f, color, 9);
			return;
		}
		int num2 = BattleLine.Pips(ModStore.Strain(go.unit.ID));
		for (int i = 0; i < 4; i++)
		{
			Bar(go, vector + Vector3.right * (-0.45f + (float)i * 0.43f), 0f, 0.32f, 0.25f, (i < num2) ? color : new Color(0.31f, 0.32f, 0.34f), 9);
		}
	}

	private static bool Member(Unit u, string div, out Formation f)
	{
		f = null;
		if (u == null || u.IsTrain || u.IsOnBoat || !OwnVisible(u.unitGO))
		{
			return false;
		}
		f = Board.FormationOf(u);
		if (f != null)
		{
			return f.Parent == div;
		}
		return false;
	}

	private static BattleLine Scan(Player side, string key, List<UnitGO> infantry)
	{
		List<BattleLine.Piece> list = new List<BattleLine.Piece>();
		foreach (Unit listOfUnit in side.ListOfUnits)
		{
			if (Member(listOfUnit, key, out var f) && f.Role == FieldRole.Division)
			{
				Tile tile = Board.TileOf(listOfUnit);
				if (tile != null)
				{
					infantry.Add(listOfUnit.unitGO);
					list.Add(new BattleLine.Piece(HoodScope.LineGroup(f), tile.PosX, tile.PosY, Board.Bearing(listOfUnit)));
				}
			}
		}
		return new BattleLine(list);
	}

	internal static string Report(Unit u, Formation f)
	{
		if (settings == null || u == null || f == null || !OwnVisible(u.unitGO) || TurnManager.currPlayer != u.OwnerPlayer)
		{
			return "";
		}
		if (f.Parent == null)
		{
			int num = 0;
			int num2 = 0;
			foreach (Unit listOfUnit in u.OwnerPlayer.ListOfUnits)
			{
				if (Member(listOfUnit, f.Key, out var f2) && f2.IsCommand)
				{
					num2++;
					if (Command.Linked(Board.Upper(listOfUnit, f2)))
					{
						num++;
					}
				}
			}
			return "Subordinate HQs linked " + num + "/" + num2;
		}
		List<UnitGO> list = new List<UnitGO>();
		BattleLine battleLine = Scan(u.OwnerPlayer, f.IsCommand ? f.Key : f.Parent, list);
		int num3 = list.IndexOf(u.unitGO);
		if (num3 >= 0)
		{
			if (battleLine.Refused[num3])
			{
				return "Refused flank";
			}
			if (battleLine.Degree[num3] == 0)
			{
				if (battleLine.Unknown)
				{
					return "Facing incomplete";
				}
				if (battleLine.Count == 1)
				{
					return "Single brigade";
				}
				if (!battleLine.Bunched)
				{
					return "Isolated";
				}
				return "Bunched · No clear wing";
			}
			return "Line neighbors " + battleLine.Degree[num3] + " · " + battleLine.Summary;
		}
		int num4 = 0;
		foreach (UnitGO item in list)
		{
			Board.CommandDistances(item.unit, Board.FormationOf(item.unit), out var toSuperior, out var _);
			if (toSuperior >= 0 && toSuperior <= settings.CommandRules.Reach)
			{
				num4++;
			}
		}
		string[] obj = new string[5]
		{
			battleLine.Summary,
			" · In hand ",
			num4.ToString(),
			"/",
			null
		};
		int count = battleLine.Count;
		obj[4] = count.ToString();
		return string.Concat(obj);
	}

    internal static Color SeamColor(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

	private static void Draw(UnitGO go, Formation f, Map map)
	{
		if (focus == go.unit && Time.unscaledTime < nextDraw)
		{
			return;
		}
		if (focus != go.unit)
		{
			lastReport = null;
		}
		focus = go.unit;
		nextDraw = Time.unscaledTime + 0.12f;
		int num = used;
		used = 0;
		bool flag = f.Parent == null;
		string text = (f.IsCommand ? f.Key : f.Parent);
		Color color = Division(text);
		int num2 = (flag ? 4 : settings.CommandRules.Reach);
		if (f.IsCommand && Operational(go.unit) && settings.DoCommand)
		{
			Boundary(go, map, num2, color);
		}
		foreach (Unit listOfUnit in go.unit.OwnerPlayer.ListOfUnits)
		{
			if (Member(listOfUnit, text, out var f2) && listOfUnit.unitGO.tileGO.tile != null)
			{
				Board.CommandDistances(listOfUnit, f2, out var toSuperior, out var _);
				bool linked = toSuperior >= 0 && toSuperior <= num2;
				if (flag)
				{
					linked = Command.Linked(Board.Upper(listOfUnit, f2));
				}
				Badge(listOfUnit.unitGO, flag ? Division(f2.Key) : color, linked, f2.IsCommand);
				if (!f2.IsCommand)
				{
					Sectors(listOfUnit.unitGO, Board.Bearing(listOfUnit));
				}
			}
		}
		if (!flag)
		{
			List<UnitGO> list = new List<UnitGO>();
			BattleLine battleLine = Scan(go.unit.OwnerPlayer, text, list);
			for (int i = 0; i < battleLine.Count; i++)
			{
				UnitGO unitGO = list[i];
				Vector3 position = unitGO.tileGO.transform.position;
				if (battleLine.Refused[i])
				{
					int j;
					for (j = 0; j < battleLine.Count && !battleLine.Joined[i, j]; j++)
					{
					}
					if (j < battleLine.Count)
					{
						Vector3 vector = position - list[j].tileGO.transform.position;
						vector.z = 0f;
						Vector3 p = position + vector.normalized * 2.24f;
						Bar(unitGO, p, 45f, 0.54f, 0.54f, Dark, 10);
						Bar(unitGO, p, 45f, 0.38f, 0.38f, Gold, 11);
					}
				}
				for (int k = 0; k < i; k++)
				{
					if (battleLine.Joined[i, k])
					{
						Vector3 vector2 = list[k].tileGO.transform.position - position;
						vector2.z = 0f;
						Vector3 p2 = position + vector2 * 0.5f;
                        var step = vector2.normalized;
                        var normal = new Vector3(-step.y,step.x,0f);
                        int grade = HSN.LinePressure.LinePressureMod.SeamGrade(unitGO.unit,list[k].unit);
                        Color ink = SeamColor(SeamEngraving.Pigment(grade,unitGO.unit.OwnerPlayer.Country=="HSN Union"));
                        foreach(var stroke in SeamEngraving.Shape(grade))
                        {
                            var pos = p2 + step * stroke.Along + normal * stroke.Across;
                            var angle = Angle(vector2) + stroke.Tilt;
                            Bar(unitGO,pos,angle,stroke.Width+SeamEngraving.Outline,stroke.Height+SeamEngraving.Outline,SeamColor(SeamEngraving.Ink),10);
                            Bar(unitGO,pos,angle,stroke.Width,stroke.Height,ink,11);
                        }
					}
				}
			}
		}
		for (int l = used; l < num; l++)
		{
			if (inkPool[l] != null)
			{
				inkPool[l].enabled = false;
			}
		}
		string text2 = Report(go.unit, f);
		if (text2 != lastReport)
		{
			ModStore.Note("Battle Line P2 · round " + map.turnCount + " · " + f.Key + " · " + text2);
			lastReport = text2;
		}
	}

	public void Start(FieldSettings s)
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(UIManager), "Update", Type.EmptyTypes);
			if (methodInfo == null || methodInfo.ReturnType != typeof(void))
			{
				ModStore.Note("Selection marks unavailable; native selection kept.");
				return;
			}
			settings = s;
			failed = false;
			harmony = new Harmony("hsn.columbia.field.marks.1");
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(MapMarks), "AfterUpdate"));
			ModStore.Note("Battle Line P2 · selection overlay registered");
		}
		catch (Exception ex)
		{
			Stop();
			ModStore.Note("Selection marks not armed: " + ex.Message);
		}
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.marks.1");
			harmony = null;
		}
		settings = null;
		lastLink = null;
		DestroyAll();
	}

	private static void Hide()
	{
		if (front != null)
		{
			front.enabled = false;
		}
		foreach (SpriteRenderer link in links)
		{
			if (link != null)
			{
				link.enabled = false;
			}
		}
	}

	private static void DestroyAll()
	{
		ReleaseInk();
		if (front != null)
		{
			UnityEngine.Object.Destroy(front.gameObject);
		}
		front = null;
		foreach (SpriteRenderer link in links)
		{
			if (link != null)
			{
				UnityEngine.Object.Destroy(link.gameObject);
			}
		}
		links.Clear();
		if (arrow != null)
		{
			UnityEngine.Object.Destroy(arrow);
		}
		if (dash != null)
		{
			UnityEngine.Object.Destroy(dash);
		}
		if (arrowTexture != null)
		{
			UnityEngine.Object.Destroy(arrowTexture);
		}
		if (dashTexture != null)
		{
			UnityEngine.Object.Destroy(dashTexture);
		}
		arrow = (dash = null);
		arrowTexture = (dashTexture = null);
	}

	private static Sprite MakeArrow()
	{
		arrowTexture = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = Math.Abs((float)j - 31.5f) / 31.5f;
				byte a = (byte)((Math.Abs((float)i / 63f - (0.82f - 0.62f * num)) < 0.08f && num < 0.91f) ? byte.MaxValue : 0);
				array[i * 64 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
			}
		}
		arrowTexture.SetPixels32(array);
		arrowTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		arrowTexture.filterMode = FilterMode.Bilinear;
		return Sprite.Create(arrowTexture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 40f);
	}

	private static Sprite MakeDash()
	{
		dashTexture = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
		dashTexture.SetPixel(0, 0, Color.white);
		dashTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return Sprite.Create(dashTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
	}

	private static SpriteRenderer Renderer(string name, Sprite sprite)
	{
		SpriteRenderer spriteRenderer = new GameObject(name).AddComponent<SpriteRenderer>();
		spriteRenderer.sprite = sprite;
		spriteRenderer.enabled = false;
		return spriteRenderer;
	}

	private static bool OwnVisible(UnitGO go)
	{
		if (go != null && go.unit != null && !go.unit.IsDead && !go.unit.IsReserve && go.tileGO != null && !go.tileGO.isInFogOfWar && go.unitSprite != null && go.unitSprite.enabled && go.unitSprite.color.a > 0.05f && TurnManager.humanPlayer != null)
		{
			return go.unit.OwnerPlayer == TurnManager.humanPlayer;
		}
		return false;
	}

	private static void AfterUpdate()
	{
		if (failed)
		{
			return;
		}
		try
		{
			Hide();
			if (settings == null || Board.Active() == null || UIManager.isUIOpen || UIManager.isNATO || TurnManager.humanPlayer == null || TurnManager.humanPlayer != TurnManager.currPlayer)
			{
				ClearInk();
				return;
			}
			UnitGO selectedUnitGO = MapGO.selectedUnitGO;
			if (!OwnVisible(selectedUnitGO) || selectedUnitGO.tileGO.tile == null)
			{
				ClearInk();
				return;
			}
			Formation formation = Board.FormationOf(selectedUnitGO.unit);
			if (formation == null)
			{
				ClearInk();
				return;
			}
			Draw(selectedUnitGO, formation, Board.Active());
			if (formation.Parent == null)
			{
				return;
			}
			Tile tile = selectedUnitGO.tileGO.tile;
			if (tile == null)
			{
				return;
			}
			int num = Board.Bearing(selectedUnitGO.unit);
			Vector3 position = selectedUnitGO.tileGO.transform.position;
			position.z = selectedUnitGO.unitSprite.transform.position.z;
			if (!formation.IsCommand && num >= 0 && num < 12)
			{
				if (arrow == null)
				{
					arrow = MakeArrow();
				}
				if (front == null)
				{
					front = Renderer("Columbia selected front", arrow);
				}
				Vector3 vector = FrontVector(tile, num);
				front.transform.localScale = new Vector3(0.84f, 0.55f, 1f);
				front.transform.position = position + vector * 2.08f;
				front.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector.y, vector.x) * 57.29578f - 90f);
				front.sortingLayerID = selectedUnitGO.unitSprite.sortingLayerID;
				front.sortingOrder = selectedUnitGO.unitSprite.sortingOrder + 12;
				front.color = new Color(0.99f, 0.82f, 0.4f, 0.95f);
				front.enabled = true;
			}
			if (!settings.DoCommand || formation.Parent == null)
			{
				return;
			}
			UnitGO unitGO = null;
			foreach (Unit listOfUnit in selectedUnitGO.unit.OwnerPlayer.ListOfUnits)
			{
				Formation formation2 = Board.FormationOf(listOfUnit);
				if (formation2 != null && formation2.Key == formation.Parent && OwnVisible(listOfUnit.unitGO) && listOfUnit.IsCommander && listOfUnit.MaxHP > 0 && 2L * (long)listOfUnit.CurrHP >= listOfUnit.MaxHP && !listOfUnit.IsTrain && !listOfUnit.IsOnBoat)
				{
					unitGO = listOfUnit.unitGO;
					break;
				}
			}
			if (unitGO == null)
			{
				return;
			}
			Tile tile2 = unitGO.tileGO.tile;
			if (tile2 == null)
			{
				return;
			}
			Vector3 position2 = unitGO.tileGO.transform.position;
			position2.z = position.z;
			Vector3 vector2 = position2 - position;
			float magnitude = vector2.magnitude;
			if (magnitude <= 0.5f)
			{
				return;
			}
			Vector3 vector3 = vector2 / magnitude;
			int num2 = HexGrid.Distance(tile.PosX, tile.PosY, tile2.PosX, tile2.PosY);
			int num3 = (formation.IsCommand ? 4 : settings.CommandRules.Reach);
			if (lastLink != selectedUnitGO.unit)
			{
				lastLink = selectedUnitGO.unit;
				ModStore.Note("HQ link " + formation.Key + " -> " + formation.Parent + " distance " + num2 + " reach " + num3);
			}
			Color color = (formation.IsCommand ? formation.Key : formation.Parent) switch
			{
				"hood" => new Color(0.95f, 0.58f, 0.71f), 
				"cox" => new Color(0.45f, 0.78f, 1f), 
				"schofield" => new Color(0.35f, 0.88f, 0.69f), 
				_ => new Color(1f, 0.77f, 0.33f), 
			};
			if (num2 > num3)
			{
				color = new Color(1f, 0.17f, 0.13f);
			}
			if (dash == null)
			{
				dash = MakeDash();
			}
			float num4 = Math.Min(2.08f, magnitude * 0.43f);
			float num5 = magnitude - 2f * num4;
			int num6 = Math.Min(32, Math.Max(1, (int)(num5 / 0.75f)));
			for (int i = 0; i < num6; i++)
			{
				while (links.Count <= i)
				{
					links.Add(Renderer("Columbia command link", dash));
				}
				if (links[i] == null)
				{
					links[i] = Renderer("Columbia command link", dash);
				}
				SpriteRenderer spriteRenderer = links[i];
				spriteRenderer.transform.position = position + vector3 * (num4 + ((float)i + 0.5f) * num5 / (float)num6);
				bool flag = false;
				foreach (Unit listOfUnit2 in selectedUnitGO.unit.OwnerPlayer.ListOfUnits)
				{
					if (listOfUnit2 != null && !(listOfUnit2.unitGO == selectedUnitGO) && !(listOfUnit2.unitGO == unitGO) && OwnVisible(listOfUnit2.unitGO))
					{
						Vector3 vector4 = listOfUnit2.unitGO.tileGO.transform.position - spriteRenderer.transform.position;
						if (Mathf.Abs(vector4.x) < 1.85f && Mathf.Abs(vector4.y) < 1.8f)
						{
							flag = true;
							break;
						}
					}
				}
				if (flag)
				{
					spriteRenderer.enabled = false;
					continue;
				}
				spriteRenderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector3.y, vector3.x) * 57.29578f);
				spriteRenderer.transform.localScale = new Vector3(Math.Min(0.65f, num5 / (float)num6 * 0.8f), 0.19f, 1f);
				spriteRenderer.sortingLayerID = selectedUnitGO.unitSprite.sortingLayerID;
				spriteRenderer.sortingOrder = Math.Max(selectedUnitGO.unitSprite.sortingOrder, unitGO.unitSprite.sortingOrder) + 4;
				spriteRenderer.color = color;
				spriteRenderer.enabled = true;
			}
		}
		catch (Exception ex)
		{
			failed = true;
			DestroyAll();
			ModStore.Note("Selection marks disabled: " + ex.Message);
		}
	}
}
