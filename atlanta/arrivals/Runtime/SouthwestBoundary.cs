using System;
using System.Reflection;
using GatesOfGeorgia;
using HarmonyLib;
using UnityEngine;

internal sealed class GatesSouthwestBoundary {
    const string Id="ana.hexofsteel.atlanta.southwest-boundary.1";
    internal const string Marker="Outside Campaign Area";
    Harmony harmony;
    static Map active;
    internal static bool Cut(int x,int y)=>x>=90&&x<120&&y>=0&&y<Math.Min(27,5+2*(x-90));
    internal static bool LinkAllowed(bool a,bool b)=>!a&&!b;
    static bool Void(Tile t)=>t!=null&&t.Name==Marker&&Cut(t.PosX,t.PosY);
    static bool Block(Tile t)=>active!=null&&ReferenceEquals(active,GameData.Instance?.map)&&Void(t);
    static HarmonyMethod Method(string name)=>new HarmonyMethod(typeof(GatesSouthwestBoundary),name);
    static MethodInfo Find(Type t,string name,Type result,params Type[] args){
        var m=AccessTools.Method(t,name,args);
        if(m?.ReturnType!=result)throw new MissingMethodException(t.Name,name);
        return m;
    }
    internal void Start(){
        try{
            var graph=Find(typeof(Utils),"GetAllTilesNeighbours",typeof(void));
            var over=Find(typeof(TileGO),"OnMouseOver",typeof(void));
            var enter=Find(typeof(TileGO),"OnMouseEnter",typeof(void));
            var spawn=Find(typeof(TileGO),"SpawnUnit",typeof(bool),typeof(Unit),typeof(bool),typeof(bool),typeof(bool));
            var move=Find(typeof(UnitGO),"MoveUnitToTile",typeof(void),typeof(TileGO));
            harmony=new Harmony(Id);
            harmony.Patch(graph,postfix:Method(nameof(Register)));
            harmony.Patch(over,prefix:Method(nameof(AllowTile)));
            harmony.Patch(enter,prefix:Method(nameof(AllowTile)));
            harmony.Patch(spawn,prefix:Method(nameof(AllowTile)));
            harmony.Patch(move,prefix:Method(nameof(AllowMove)));
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia southwest boundary unavailable: "+e.Message);}
    }
    internal void Stop(){harmony?.UnpatchAll(Id);harmony=null;active=null;}
    static void Register(){
        active=null;
        var d=GameData.Instance;var m=d?.map;
        if(m==null||!EntryRules.IsReturnScenario(m.ScenarioName)||
           !EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,d.isPBEM||d.offlinePBEM,
              MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor) || m.CircularMap)return;
        var board=m.TilesTable;
        if(board[90,0]?.Name!=Marker)return; // old save or full-size install
        int count=0;
        for(int x=0;x<m.SizeX;x++)for(int y=0;y<m.SizeY;y++){
            var t=board[x,y];bool cut=Cut(x,y);
            if(t==null||t.neighbours==null||(t.Name==Marker)!=cut||
                (cut&&(!string.IsNullOrEmpty(t.CityName)||t.GroundUnit!=null||t.AirUnit!=null||t.IsVictoryPoint||
                       t.Railroad||t.Bridge||t.IsReinforcementTile||t.MPCost!=255||t.Capturable))){
                Debug.Log("Gates of Georgia: southwest boundary markers are inconsistent; retained the native graph.");
                return;
            }
            if(cut)count++;
        }
        for(int x=0;x<m.SizeX;x++)for(int y=0;y<m.SizeY;y++){
            var tile=board[x,y];
            bool off=Void(tile);
            tile.neighbours.RemoveAll(other=>!LinkAllowed(off,Void(other)));
            tile.amountOfNeighbours=(byte)tile.neighbours.Count;
        }
        active=m;
        Debug.Log("Gates of Georgia: "+count+" southwest hexes excluded; registered map scale preserved.");
    }
    static bool AllowTile(TileGO __instance)=>!Block(__instance?.tile);
    static bool AllowMove(TileGO __0)=>!Block(__0?.tile);
}
