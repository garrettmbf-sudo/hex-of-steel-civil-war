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

    public static string RoadAt(int x, int y) => OnBoard(x,y) &&
        RoadNames.TryGetValue(x*Rows+y,out var road) ? road : null;

    public static string LandmarkAt(int x, int y) => OnBoard(x,y) &&
        GroundLandmarks.TryGetValue(x*Rows+y,out var place) ? place : null;

    static bool OnBoard(int x,int y) => x>=0 && x<Cols && y>=0 && y<Rows;

    public static string HoverCaption(string terrain, int x, int y, bool bridge, bool destroyed)
    {
        if (bridge || destroyed) return terrain;
        var place=LandmarkAt(x,y);
        if(place!=null) return place;
        var road=RoadAt(x,y);
        if(road==null) return terrain;
        if(road.Contains(" / ")) return "Road junction";
        return road.Replace(" Bridge Road", " Br. Rd").Replace(" Road", " Rd");
    }

    public static string ProjectedMarch(int steps,int baseCost,int allowance)
        => steps>0 && baseCost>0 && allowance>=0
            ? $"{steps} hex · {baseCost} base MP / {allowance} available" : null;

    // The posted figure is the sum of base entry costs, not a quote of what
    // the engine will deduct. No fog probing, special crossing estimates,
    // independent path search, or prediction of enemy zone of control.
    static void ReadPlottedMarch(UnitGO mover,List<TileGO> path)
    {
        var ui=UIManager.instance;
        if (ui?.tileCoordinates_Text == null || UIManager.isUIOpen ||
            PlayerSettings.Instance?.ShowInfoTile!=true ||
            path[0]==null || path[0].isInFogOfWar) return;
        int sum=0;
        for(int i=1;i<path.Count;i++) {
            var tileGO=path[i];
            if(tileGO==null || tileGO.isInFogOfWar || tileGO.tile==null ||
               tileGO.tile.IsBridgeDestroyed || (tileGO.tile.enumType==TileTypes.RIVER &&
                   !tileGO.tile.Bridge)) return;
            sum+=tileGO.tile.MPCost;
        }
        string readout=ProjectedMarch(path.Count-1,sum,mover.unit.CurrMP);
        if(readout!=null) ui.tileCoordinates_Text.text=readout;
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
        var ground=GroundName(t.Name,t.Type,t.Bridge,t.IsBridgeDestroyed);
        var caption=HoverCaption(ground,t.PosX,t.PosY,t.Bridge,t.IsBridgeDestroyed);
        int height=SurveyHeight(t.PosX,t.PosY);
        ui.tileType_Text.text = caption == ground
            ? DescribeTerrain(t.Name,t.Type,t.Bridge,t.IsBridgeDestroyed,height,t.PosX,t.PosY)
            : caption + (height>0 ? $" · {height} ft" : "");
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
        ReadPlottedMarch(__instance,__0);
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
