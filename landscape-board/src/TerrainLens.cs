using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

public sealed partial class LandscapeMod
{
    // Static names and measured heights are presentation. Live cover, movement
    // cost and crossing state still come from the native Tile.
    public static string DescribeTerrain(string key, string type, bool bridge, bool destroyed, int elevation, int x, int y)
    {
        var crossing = bridge || destroyed ? NamedCrossing(x, y) : null;
        if (crossing != null && destroyed) return crossing + " · bridge out";
        var ground = crossing ?? GroundName(key, type, bridge, destroyed);
        return elevation > 0 ? $"{ground} · {elevation} ft" : ground;
    }

    public static string NamedCrossing(int x, int y)
    {
        if (x==32 && y==13) return "Mills crossing";
        if (x==25 && y==23) return "Alexander’s Bridge";
        if ((x==13 || x==14) && y==25) return "Reed’s Bridge";
        return null;
    }

    static void InstallTerrainLens(Harmony h)
    {
        Install(h, typeof(TileGO), "OnMouseEnter", typeof(void), nameof(TerrainOnHover));
        Install(h, typeof(UnitGO), "ShowMovementPath", typeof(void), nameof(StyleMarchTrace),
            typeof(List<TileGO>));
    }

    static void TerrainOnHover(TileGO __instance)
    {
        if (!LocalBoard() || __instance == null || __instance.isInFogOfWar ||
            UIManager.isUIOpen || PlayerSettings.Instance?.ShowInfoTile != true ||
            TurnManager.currPlayer == null || TurnManager.currPlayer.IsComputer ||
            Utils.IsPointerOverUIObject()) return;

        var t = __instance.tile;
        var ui = UIManager.instance;
        if (ui == null || t?.Name?.StartsWith("ANA ", StringComparison.Ordinal) != true ||
            ui.tileType_Text == null || ui.tileMPCost_Text == null) return;

        // Keep native coordinates and cover. Replace the cost for a broken
        // span with a dash rather than advertise the intact crossing price.
        // Ordinary creek movement is still evaluated by the selection/path engine.
        ui.tileType_Text.text = DescribeTerrain(t.Name, t.Type, t.Bridge, t.IsBridgeDestroyed,
            SurveyHeight(t.PosX, t.PosY), t.PosX, t.PosY);
        if (t.IsBridgeDestroyed && !t.isFrozen) ui.tileMPCost_Text.text = "—";
    }

    public static float MarchWidth(float nativeWidth, bool marker)
        => Math.Min(nativeWidth, marker ? .38f : .14f);

    static void StyleMarchTrace(UnitGO __instance, List<TileGO> __0)
    {
        if (!LocalBoard() || __instance == null || __instance != MapGO.selectedUnitGO ||
            __instance.unit?.OwnerPlayer == null || TurnManager.currPlayer == null ||
            TurnManager.currPlayer.IsComputer ||
            !TurnManager.currPlayer.CanControlUnitsOf(__instance.unit.OwnerPlayer) ||
            __0 == null || __0.Count < 2 || __0[0] != __instance.tileGO ||
            __instance.listOfpotentialTiles?.Contains(__0[__0.Count-1]) != true) return;

        // Restyle the native preview in place. No extra pathfinding, no input
        // handlers and no change to line vertices, movement allowance or ZOC.
        var root = UIManager.instance?.unitMovePath;
        if (root == null) return;
        var lines = root.GetComponentsInChildren<LineRenderer>();
        if (lines.Length != 2 || lines[0].positionCount != __0.Count ||
            lines[1].positionCount != 2) return;
        var ink = new Color(.94f,.82f,.59f,.85f);
        for (int i=0;i<lines.Length;i++)
        {
            var line=lines[i];
            // Preserve width curves and the native endpoint cap texture.
            line.widthMultiplier=MarchWidth(line.widthMultiplier,i==1);
            line.startColor=ink;
            line.endColor=ink;
        }
    }
}
