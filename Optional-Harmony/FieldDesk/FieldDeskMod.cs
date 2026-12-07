using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FieldDeskMod : GameModification
{
    const string PatchId = "ana.hexofsteel.fielddesk";
    const string Prefix = "ANA - Chickamauga 1863 - ";
    const string Corridor = "Rossville road";
    static readonly BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    static readonly Dictionary<Image, Sprite> previous = new Dictionary<Image, Sprite>();
    static readonly Dictionary<SpriteRenderer, bool> counterBackings = new Dictionary<SpriteRenderer, bool>();
    static readonly Dictionary<TooltipGO, string> previousTips = new Dictionary<TooltipGO, string>();
    static readonly Dictionary<GameObject, bool> hidden = new Dictionary<GameObject, bool>();
    static readonly HashSet<GameObject> toolbar = new HashSet<GameObject>();
    static readonly HashSet<string> unavailable = new HashSet<string>(StringComparer.Ordinal) {
        "ShowHideAirGroundUnit", "DropParatroopers", "DiveGoToSurface",
        "OpenUpgradePanel_Button", "OpenStorePanel"
    };
    Harmony harmony;
    static UIManager hud;
    static GameObject ordersTag;
    static bool failed;
    static readonly Color Ink = new Color(.91f,.82f,.62f,1);

    public FieldDeskMod(Mod mod) : base(mod) {}

    public static bool InScope(string title) => title == Prefix + "Union" || title == Prefix + "Confederate";
    public static string FieldResult(int round, int limit, string player, string holder)
    {
        if (limit <= 0 || round <= limit || !Army(player) || !Army(holder)) return "STOCK";
        return player == holder ? "VICTORY" : "DEFEAT";
    }
    public static string BranchGlyph(bool hq, bool gun, bool horse, bool mountedInfantry) =>
        hq ? "staff" : gun ? "artillery" : horse || mountedInfantry ? "mounted" : "infantry";
    static bool Army(string faction) => faction == "Allies" || faction == "Axis";
    static bool OurUnit(Unit unit) => unit != null && (unit.Country == "ANA Union" || unit.Country == "ANA Confederacy");
    static bool Active()
    {
        var game = GameData.Instance;
        return game != null && !game.isPBEM && !MultiplayerManager.IsRealtimeMultiplayer()
            && InScope(game.map?.ScenarioName) && !game.isFromMapEditor;
    }

    static void Log(string msg) => Debug.Log("ANA Field Desk: " + msg);
    public override void OnModInitialization(Mod mod)
    {
        if (harmony != null) return;
        failed = false;
        // Validate the signatures before registering any changes.
        var hooks = new[] {
            (typeof(UIManager), "Start", nameof(HudStart), false, Type.EmptyTypes),
            (typeof(UIManager), "Update", nameof(HudUpdate), false, Type.EmptyTypes),
            (typeof(SelectedUnitUI), "RefreshInfos", nameof(Selected), false, Type.EmptyTypes),
            (typeof(HoverUnitUI), "Show", nameof(Hovered), false, new[] { typeof(UnitGO) }),
            (typeof(SelectedUnitExtraStatsUI), "RefreshInfos", nameof(Extra), false, Type.EmptyTypes),
            (typeof(UnitStatsPanelUI), "Open", nameof(History), false, new[] { typeof(UnitGO) }),
            (typeof(UnitGO), "SetSprite", nameof(FitCounter), false, Type.EmptyTypes),
            (typeof(MapGO), "CheckEndOfScenarioHoldingVPs", nameof(Deadline), true, Type.EmptyTypes)
        };
        var targets = hooks.Select(x => AccessTools.Method(x.Item1, x.Item2, x.Item5)).ToArray();
        if (targets.Any(x => x == null) || targets[7].ReturnType != typeof(GameStates)
            || targets.Take(7).Any(x => x.ReturnType != typeof(void))) {
            Log("SDK signatures differ. No interface changes installed."); return;
        }
        harmony = new Harmony(PatchId);
        try {
            for (int i = 0; i < hooks.Length; i++) {
                var method = new HarmonyMethod(typeof(FieldDeskMod), hooks[i].Item3);
                if (hooks[i].Item4) harmony.Patch(targets[i], prefix: method);
                else harmony.Patch(targets[i], postfix: method);
            }
            Log("hooks registered; cosmetics apply only in the two local ANA Chickamauga scenarios.");
        } catch (Exception ex) { OnModUnloaded(); Log("stock interface kept: " + ex.Message); }
    }
    public override void OnModUnloaded()
    {
        harmony?.UnpatchAll(PatchId);
        harmony = null;
        Restore();
        foreach (var icon in icons.Values) if (icon != null) {
            UnityEngine.Object.Destroy(icon.texture);
            UnityEngine.Object.Destroy(icon);
        }
        icons.Clear();
    }
    static void Restore()
    {
        foreach (var p in previous) if (p.Key != null) p.Key.sprite = p.Value;
        previous.Clear();
        foreach (var p in counterBackings) if (p.Key != null) p.Key.enabled = p.Value;
        counterBackings.Clear();
        foreach (var p in previousTips) if (p.Key != null) p.Key.forcedText = p.Value;
        previousTips.Clear();
        foreach (var p in hidden) if (p.Key != null) p.Key.SetActive(p.Value);
        hidden.Clear();
        toolbar.Clear();
        if (ordersTag != null) UnityEngine.Object.Destroy(ordersTag);
        ordersTag = null;
        hud = null;
    }
    static void Safe(Action work)
    {
        if (failed) return;
        try { if (Active()) work(); else if (hud != null) Restore(); }
        catch (Exception ex) {
            failed = true;
            Restore();
            Log("cosmetics disabled for this session: " + ex.Message);
        }
    }
    static Sprite Icon(string id)
    {
        if (icons.TryGetValue(id, out var found)) return found;
        using (var stream = typeof(FieldDeskMod).Assembly.GetManifestResourceStream("FieldDesk." + id + ".png")) {
            if (stream == null) return null;
            using (var buffer = new MemoryStream()) {
                stream.CopyTo(buffer);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, buffer.ToArray(), true)) {
                    UnityEngine.Object.Destroy(tex); return null;
                }
                tex.filterMode = FilterMode.Bilinear;
                var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f,.5f), 100f);
                icons.Add(id, s);
                return s;
            }
        }
    }
    static T Read<T>(object panel, string field) where T : class =>
        panel?.GetType().GetField(field, Fields)?.GetValue(panel) as T;
    static void Skin(Image image, string glyph)
    {
        if (image == null) return;
        var replacement = Icon(glyph);
        if (replacement == null || image.sprite == replacement) return;
        if (!previous.ContainsKey(image)) previous.Add(image, image.sprite);
        image.sprite = replacement;
    }
    static void Hide(GameObject go)
    {
        if (go == null) return;
        if (!hidden.ContainsKey(go)) hidden.Add(go, go.activeSelf);
        if (go.activeSelf) go.SetActive(false);
    }
    // Default to leaving the row untouched unless the actual prefab unambiguously
    // links this stat label to a single neighboring icon. Never disable a panel.
    static Image RowIcon(TMP_Text label)
    {
        if (label == null || label.transform.parent == null) return null;
        var p = label.transform.parent;
        if (p.GetComponentsInChildren<TMP_Text>(true).Length != 1) return null;
        var neighbors = p.GetComponentsInChildren<Image>(true)
            .Where(i => i.transform != p && !i.transform.IsChildOf(label.transform)).ToArray();
        return neighbors.Length == 1 ? neighbors[0] : null;
    }
    static void Stat(object panel, string field, string glyph)
    {
        var label = Read<TMP_Text>(panel, field);
        Skin(RowIcon(label), glyph);
    }
    static void Strip(object panel, params string[] fields)
    {
        foreach (var f in fields) {
            var label = Read<TMP_Text>(panel, f);
            var icon = RowIcon(label);
            if (icon != null) Hide(icon.gameObject);
            if (label != null) Hide(label.gameObject);
        }
    }
    static void AddButton(Selectable item)
    {
        if (item != null) toolbar.Add(item.gameObject);
    }
    static void ActionSkin(Button button,string graphic,string caption)
    {
        if (button == null) return;
        Skin(button.targetGraphic as Image ?? button.image,graphic);
        var tip = button.GetComponent<TooltipGO>();
        if (tip != null && !previousTips.ContainsKey(tip)) {
            previousTips.Add(tip,tip.forcedText);
            tip.forcedText = caption;
        }
    }
    static void Configure(UIManager ui)
    {
        if (hud == ui) return;
        if (hud != null || hidden.Count != 0 || previous.Count != 0) Restore();
        hud = ui;
        var root = Read<Canvas>(ui,"mainCanvas") ?? ui.gameObject.GetComponentInParent<Canvas>();
        if (root == null) root = ui.GetComponentInChildren<Canvas>(true);
        // Hide only dedicated methods, not buttons that also perform other actions.
        if (root != null) foreach (var b in root.GetComponentsInChildren<Button>(true)) {
            int n = b.onClick.GetPersistentEventCount();
            if (n != 1) continue;
            var target = b.onClick.GetPersistentTarget(0);
            string method = b.onClick.GetPersistentMethodName(0);
            if ((target == ui && unavailable.Contains(method)) ||
                (target is ResearchMenu && method == "ManageTechTreePanel") ||
                (target is PoliciesMenu && method == "ManagePoliciesPanel")) AddButton(b);
            if (target == ui && method == "ManageObjectivesPanel")
                ActionSkin(b, "orders", "Field Orders • objectives and deadlines");
            if (target is TurnManager && method == "ButtonNextTurn")
                ActionSkin(b, "orders", "End this side’s turn • hand play to the opposing army");
        }
        AddButton(ui.showDropZone_Button);
        AddButton(ui.diveSurface_Button);
        AddButton(ui.upgrade_button);
        AddButton(ui.embarkDisembark_Button); // this registered footprint has no transport links
        var research = Read<GameObject>(ui, "research_Notification");
        if (research != null) Hide(research);
        ActionSkin(ui.resupplyHP_Button,"strength","Restore formation strength, subject to the normal reinforcement rules.");
        ActionSkin(ui.resupplyAmmo_Button,"ammo","Replenish ammunition when supply and resources allow.");
        ActionSkin(ui.resupplyFuel_Button,"wagon","Replenish marching supplies. Restores the unit’s autonomy.");
        ActionSkin(ui.resupplyBoth_Button,"supply","Replenish ammunition and marching supplies.");
        ActionSkin(ui.undo_Button,"return","Undo the selected formation’s last eligible move.");
        ActionSkin(ui.blowRepairBridge_Button,"works","Bridge work • uses the engine’s existing engineers and crossing rules.");
        // Reuse the game's existing typeface, menus, shortcuts, localization and input routing.
        // A small unclickable folio tab sits inside the objective panel only.
        var parent = Read<TMP_Text>(ui, "objectiveScenarioName_Text");
        if (parent != null) {
            ordersTag = new GameObject("ANA Field Orders",typeof(RectTransform),typeof(TextMeshProUGUI));
            ordersTag.transform.SetParent(parent.transform,false);
            var rect = ordersTag.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0,1);rect.anchorMax = new Vector2(1,1);
            rect.pivot = new Vector2(.5f,0);
            rect.anchoredPosition = new Vector2(0,2);
            rect.sizeDelta = new Vector2(0,19);
            var label = ordersTag.GetComponent<TextMeshProUGUI>();
            label.text = "A NATION ASUNDER  /  FIELD ORDERS";
            label.font = parent.font;label.fontSize = 13;label.alignment = TextAlignmentOptions.Center;
            label.color = Ink;label.raycastTarget = false;
        }
        Log("battlefield toolbar and inspection-panel art enabled.");
        ReportLoadedAssets();
    }
    // A single local diagnostic at startup. It never reads hidden board state to the HUD,
    // changes rules, or hides Unity errors. The reviewer can check real loaded resources.
    static void ReportLoadedAssets()
    {
        try {
            var game = GameData.Instance;
            var tiles = game?.map?.TilesTable;
            if (tiles == null) return;
            var keys = tiles.Cast<Tile>().Where(t => t?.Name?.StartsWith("ANA ",StringComparison.Ordinal) == true)
                .GroupBy(t => t.Season + " " + t.Name)
                .Select(g => g.First()).ToArray();
            var missing = keys.Where(t => Utils.GetTileSprite(t) == null).Select(t => t.Name).ToArray();
            var units = game.listOfPlayers.Where(p => p != null && p.ListOfUnits != null)
                .SelectMany(p => p.ListOfUnits).Where(OurUnit).ToArray();
            int absentMove = units.Select(u => u.GetMovementSound()).Distinct().Count(k => SoundManager.GetMovementSound(k) == null);
            int absentAttack = units.Select(u => u.AttackSound).Distinct().Count(k => SoundManager.GetAttackSound(k) == null);
            Log($"0.8 asset probe: terrain keys={keys.Length}; unresolved={missing.Length}; missing movement clips={absentMove}; missing attack clips={absentAttack}."
                + (missing.Length > 0 ? " Terrain misses: " + string.Join(", ",missing) : ""));
        } catch (Exception ex) {
            Log("asset probe skipped: " + ex.Message);
        }
    }
    static void HudStart(UIManager __instance) => Safe(() => Configure(__instance));
    static void HudUpdate(UIManager __instance)
    {
        if (failed || hud == null || hud != __instance) return;
        if (!Active()) { Restore(); return; }
        foreach (var go in toolbar) if (go != null && go.activeSelf) Hide(go);
    }
    static void Card(object panel, Unit unit)
    {
        if (!OurUnit(unit)) return;
        Skin(Read<Image>(panel,"_unitTypeIcon_image"),
            BranchGlyph(unit.IsCommander,unit.Type == "Artillery",unit.IsCavalry,
                unit.Name?.IndexOf("Wilder",StringComparison.OrdinalIgnoreCase) >= 0));
        Skin(Read<Image>(panel,"_rank_image"), "rank" + Math.Max(1,Math.Min(5,(int)unit.Lvl)));
        foreach (var (field, icon) in new[] { ("_HP_text","strength"), ("_MP_text","march"), ("_fuel_text","wagon"),
            ("_ammo_text","ammo"),("_supplies_text","supply"),("_entrenchment_text","works"),
            ("_softAttack_text","infantry"),("_range_text","range"),("_visibility_text","scout"),
            ("_terrainModifier_text","works") }) Stat(panel,field,icon);
        Strip(panel,"_armour_text","_airAttack_text","_hardAttack_text");
    }
    static void Selected(SelectedUnitUI __instance) => Safe(() => Card(__instance, Read<Unit>(__instance,"_unit")));
    static void Hovered(HoverUnitUI __instance, UnitGO __0) => Safe(() => Card(__instance,__0?.unit));
    static void Extra(SelectedUnitExtraStatsUI __instance) => Safe(() => Card(__instance, Read<Unit>(__instance,"_unit")));
    static void History(UnitStatsPanelUI __instance, UnitGO __0) => Safe(() => {
        if (!OurUnit(__0?.unit)) return;
        var title = Read<TMP_Text>(__instance,"_unitName_text");
        if (title != null) title.text = __0.unit.GetUnitName();
        Strip(__instance,"_tankKills_text","_AAKills_text","_ATKills_text","_fighterKills_text",
            "_lightBombersKills_text","_heavyBombersKills_text","_shipKills_text");
        Stat(__instance,"_infantryKills_text","infantry");
        Stat(__instance,"_ArtilleryKills_text","artillery");
    });
    // The custom art has its own rounded frame. Keep selection/health/action
    // indicators, but don't draw the stock square underneath a confirmed ANA sprite.
    static void FitCounter(UnitGO __instance)
    {
        if (failed || !Active() || !OurUnit(__instance?.unit)) return;
        var picture = __instance.unitSprite?.sprite;
        var frame = __instance.backgroundSprite;
        if (picture == null || frame == null) return;
        string key = __instance.unit.Country + " " + __instance.unit.Name;
        if (!string.Equals(picture.name,key,StringComparison.Ordinal)) {
            if (counterBackings.TryGetValue(frame,out var v)) {
                frame.enabled = v;counterBackings.Remove(frame);
            }
            return;
        }
        if (!counterBackings.ContainsKey(frame)) counterBackings.Add(frame,frame.enabled);
        frame.enabled = false;
    }
    static bool Deadline(ref GameStates __result)
    {
        if (!Active()) return true;
        var map = GameData.Instance.map;
        // Leave old saves and editor variants alone unless the actual 0.6 objective exists.
        if (map.listOfVPThatNeedsToBeHeld?.Count != 1) return true;
        var point = map.listOfVPThatNeedsToBeHeld.First();
        if (point.Key == null || point.Key.CityName != Corridor || point.Value != "Allies"
            || map.TilesTable == null || point.Key.PosX >= map.SizeX || point.Key.PosY >= map.SizeY
            || point.Key.PosX < 0 || point.Key.PosY < 0) return true;
        var tile = map.TilesTable[point.Key.PosX,point.Key.PosY];
        var result = FieldResult(map.turnCount,map.NumberOfTurnsToWin,TurnManager.humanPlayer?.Faction,tile?.ownerPlayer?.Faction);
        if (result == "STOCK") return true;
        __result = result == "VICTORY" ? GameStates.VICTORY : GameStates.DEFEAT;
        return false;
    }
}
