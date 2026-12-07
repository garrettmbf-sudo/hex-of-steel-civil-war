using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

public sealed class GatesArrivalMod : GameModification {
    const string PatchId="ana.hexofsteel.atlanta.entries.v1";
    static EntryRules rules;
    Harmony harmony;
    GatesRailMod depotRules;
    GatesOperationsMod operations;
    GatesReturnMod campaignReturn;
    public GatesArrivalMod(Mod mod):base(mod){}
    static MethodInfo Hook(string name,params Type[] args) {
        var m=AccessTools.Method(typeof(TurnManager),name,args);
        if(m?.ReturnType!=typeof(void))throw new MissingMethodException("TurnManager",name);
        return m;
    }
    static HarmonyMethod Patch(string n)=>new HarmonyMethod(typeof(GatesArrivalMod),n);
    public override void OnModInitialization(Mod mod) {
        if(harmony!=null)return;
        try {
            var one=Hook("ProcessSingleEvent",typeof(Event),typeof(EventData));
            using(var s=typeof(GatesArrivalMod).Assembly.GetManifestResourceStream("GatesOfGeorgia.Arrivals"))
            using(var r=new StreamReader(s))rules=new EntryRules(r);
            harmony=new Harmony(PatchId);
            harmony.Patch(one,prefix:Patch(nameof(BeforeSpawn)),finalizer:Patch(nameof(RestoreSpawn)));
            Debug.Log("Gates of Georgia: dated reinforcement gates initialized.");
            depotRules=new GatesRailMod();depotRules.Start();
            operations=new GatesOperationsMod();operations.Start();
            campaignReturn=new GatesReturnMod();campaignReturn.Start();
        } catch(Exception e) {
            OnModUnloaded(); Debug.Log("Gates of Georgia arrivals unavailable; staged formations stay off-board. "+e.Message);
        }
    }
    public override void OnModUnloaded() {campaignReturn?.Stop();campaignReturn=null;operations?.Stop();operations=null;depotRules?.Stop();depotRules=null;harmony?.UnpatchAll(PatchId);harmony=null;rules=null;}
    static Map MapNow(){
        var d=GameData.Instance;var m=d?.map;
        return m!=null&&rules!=null&&EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,
             d.isPBEM||d.offlinePBEM,MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor)?m:null;
    }
    static bool Read(Event e,Map m,out EventAction a,out EntryRules.Order o) {
        a=null;o=null;
        if(e==null||e.CheckType!=CheckTypes.TURN_COUNT||e.EventActions?.Count!=1||
           e.Name?.StartsWith(EntryRules.EventPrefix,StringComparison.Ordinal)!=true)return false;
        a=e.EventActions[0];
        return a!=null&&a.Type==ActionTypes.SPAWN_UNIT&&e.MasterPlayer==a.UnitCountry&&
            a.PosX>=0&&a.PosX<EntryRules.Width&&a.PosY>=0&&a.PosY<EntryRules.Height&&
            rules.Recognizes(a.UnitName,a.UnitCountry,e.CheckTurnCount,a.PosX*EntryRules.Height+a.PosY,out o)&&
            rules.IsDue(o,m.turnCount,e.ExecutionsLeft,a.Processed);
    }
    static Tile At(Map m,int i)=>m.TilesTable[i/EntryRules.Height,i%EntryRules.Height];
    static string Owner(Tile t)=>(t.IsVictoryPoint?t.ownerPlayer?.Country:t.terrainOwner?.Country)
        ??t.terrainOwner?.Country??t.ownerPlayer?.Country;
    static bool Pass(Tile t,string side) => t!=null&&Owner(t)==side&&t.Type!="Sea"&&
        (t.Type!="River"||t.Bridge)&&!t.IsBridgeDestroyed&&
        (t.GroundUnit==null||t.GroundUnit.IsDead||t.GroundUnit.Country==side);
    static bool Empty(Tile t)=>t!=null&&t.Type!="River"&&t.Type!="Sea"&&!t.Bridge&&!t.IsBridgeDestroyed&&
        t.GroundUnit==null&&t.tileGO!=null&&t.tileGO.groundUnitGO==null;
    static bool Link(Tile a,Tile b)=>a!=null&&b!=null&&a.Railroad&&b.Railroad&&
        !a.IsBridgeDestroyed&&!b.IsBridgeDestroyed;
    sealed class Changed {
        public Event Event;public EventAction Action;public int X,Y;public short Dormant;
    }
    static bool BeforeSpawn(Event __0,out Changed __state){
        __state=null;var m=MapNow();
        if(m==null||__0?.Name?.StartsWith(EntryRules.EventPrefix,StringComparison.Ordinal)!=true)return true;
        // Do not let a dormant or unrecognized Atlanta entry spend its execution.
        if(__0.DontCheckBeforeTurnCount!=EntryRules.Dormant||!Read(__0,m,out var a,out var o))return false;
        int p=rules.Pick(o,i=>Pass(At(m,i),o.Side),i=>Empty(At(m,i)),(i,j)=>Link(At(m,i),At(m,j)));
        if(p<0)return false;
        __state=new Changed{Event=__0,Action=a,X=a.PosX,Y=a.PosY,Dormant=__0.DontCheckBeforeTurnCount};
        __0.DontCheckBeforeTurnCount=0;
        a.PosX=p/EntryRules.Height;a.PosY=p%EntryRules.Height;
        return true;
    }
    static Exception RestoreSpawn(Changed __state,Exception __exception){
        if(__state!=null){__state.Action.PosX=__state.X;__state.Action.PosY=__state.Y;__state.Event.DontCheckBeforeTurnCount=__state.Dormant;}
        return __exception;
    }
}



