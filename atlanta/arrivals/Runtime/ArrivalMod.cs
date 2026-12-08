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
    static readonly HashSet<string> warned=new HashSet<string>(StringComparer.Ordinal);
    Harmony harmony;
    GatesRailMod depotRules;
    GatesRailLoadMod railLoad;
    GatesOperationsMod operations;
    GatesReturnMod campaignReturn;
    GatesTerrainMod terrain;
    GatesWorksArt worksArt;
    GatesObservationMod observation;
    GatesReplacementMod replacements;
    GatesFieldworkMod fieldworks;
    GatesEngineerPathMod engineerPath;
    GatesBridgeSupplyMod bridgeSupply;
    GatesOfGeorgia.NorthUp.GatesNorthUpView northUp;
    GatesPontoonStoreMod pontoonShop;
    GatesSouthwestBoundary boundary;
    public GatesArrivalMod(Mod mod):base(mod){}
    static MethodInfo Hook(string name,params Type[] args) {
        var m=AccessTools.Method(typeof(TurnManager),name,args);
        if(m?.ReturnType!=typeof(void))throw new MissingMethodException("TurnManager",name);
        return m;
    }
    static HarmonyMethod Patch(string n)=>new HarmonyMethod(typeof(GatesArrivalMod),n);
    public override void OnModInitialization(Mod mod) {
        if(harmony!=null)return;
        warned.Clear();
        try {
            var one=Hook("ProcessSingleEvent",typeof(Event),typeof(EventData));
            using(var s=typeof(GatesArrivalMod).Assembly.GetManifestResourceStream("GatesOfGeorgia.Arrivals"))
            using(var r=new StreamReader(s))rules=new EntryRules(r);
            harmony=new Harmony(PatchId);
            harmony.Patch(one,prefix:Patch(nameof(BeforeSpawn)),finalizer:Patch(nameof(RestoreSpawn)));
            Debug.Log("Gates of Georgia: receipt-checked reinforcement gates initialized.");
            railLoad=new GatesRailLoadMod();railLoad.Start();
            depotRules=new GatesRailMod();depotRules.Start();
            operations=new GatesOperationsMod();operations.Start();
            campaignReturn=new GatesReturnMod();campaignReturn.Start();
            terrain=new GatesTerrainMod();terrain.Start();
            worksArt=new GatesWorksArt();worksArt.Start(mod.InstallLocation);
            observation=new GatesObservationMod();observation.Start();
            replacements=new GatesReplacementMod();replacements.Start();
            fieldworks=new GatesFieldworkMod();fieldworks.Start();
            engineerPath=new GatesEngineerPathMod();engineerPath.Start();
            bridgeSupply=new GatesBridgeSupplyMod();bridgeSupply.Start();
            northUp=new GatesOfGeorgia.NorthUp.GatesNorthUpView();northUp.Start();
            pontoonShop=new GatesPontoonStoreMod();pontoonShop.Start();
            boundary=new GatesSouthwestBoundary();boundary.Start();
        } catch(Exception e) {
            OnModUnloaded(); Debug.Log("Gates of Georgia arrivals unavailable; staged formations stay off-board. "+e.Message);
        }
    }
    public override void OnModUnloaded() {boundary?.Stop();boundary=null;pontoonShop?.Stop();pontoonShop=null;northUp?.Stop();northUp=null;bridgeSupply?.Stop();bridgeSupply=null;engineerPath?.Stop();engineerPath=null;fieldworks?.Stop();fieldworks=null;replacements?.Stop();replacements=null;observation?.Stop();observation=null;worksArt?.Stop();worksArt=null;terrain?.Stop();terrain=null;campaignReturn?.Stop();campaignReturn=null;operations?.Stop();operations=null;depotRules?.Stop();depotRules=null;railLoad?.Stop();railLoad=null;harmony?.UnpatchAll(PatchId);harmony=null;rules=null;}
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
        public Event Event;
        public EventAction Action;
        public Player Owner;
        public int X,Y;
        public short Dormant;
    }
    // Names in this private table are exact unique scenario keys. A dead or
    // off-map entry already in the roster is still a receipt, not a new unit.
    static bool Issued(Player p,string key,string country)=>
        p?.ListOfUnits?.Any(u=>u!=null&&u.Name==key&&u.Country==country)==true;
    static void SetReceipt(Event e,EventAction a,ArrivalReceipt.Outcome state){
        e.ExecutionsLeft=ArrivalReceipt.Executions(state);
        if(ArrivalReceipt.Processed(state)){
            if(!a.Processed)a.Process();
        }else if(a.Processed)a.ResetProcess();
    }
    static bool BeforeSpawn(Event __0,out Changed __state){
        __state=null;var m=MapNow();
        if(m==null||__0?.Name?.StartsWith(EntryRules.EventPrefix,StringComparison.Ordinal)!=true)return true;
        if(__0.DontCheckBeforeTurnCount!=EntryRules.Dormant||!Read(__0,m,out var a,out var o))return false;
        if(!GameData.Instance.TryFindPlayerByCountry(o.Side,out var player)||player.Name!=a.TargetPlayerName1)return false;
        if(Issued(player,a.UnitName,a.UnitCountry)){
            SetReceipt(__0,a,ArrivalReceipt.Outcome.Complete);
            return false;
        }
        int p=rules.Pick(o,i=>Pass(At(m,i),o.Side),i=>Empty(At(m,i)),(i,j)=>Link(At(m,i),At(m,j)));
        if(p<0)return false;
        __state=new Changed{Event=__0,Action=a,Owner=player,X=a.PosX,Y=a.PosY,Dormant=__0.DontCheckBeforeTurnCount};
        __0.ExecutionsLeft=1; // recover old zero-but-unprocessed records, once valid
        __0.DontCheckBeforeTurnCount=0;
        a.PosX=p/EntryRules.Height;a.PosY=p%EntryRules.Height;
        return true;
    }
    static Exception RestoreSpawn(Changed __state,Exception __exception){
        var s=__state;
        if(s==null)return __exception;
        try{
            s.Action.PosX=s.X;s.Action.PosY=s.Y;s.Event.DontCheckBeforeTurnCount=s.Dormant;
            var receipt=ArrivalReceipt.Reconcile(Issued(s.Owner,s.Action.UnitName,s.Action.UnitCountry));
            SetReceipt(s.Event,s.Action,receipt);
            if(receipt==ArrivalReceipt.Outcome.Retry&&warned.Add(s.Action.UnitName))
                Debug.Log("Gates of Georgia: no roster entry made for "+s.Action.UnitName+"; reinforcement remains pending.");
        }catch(Exception e){
            // Preserve stock exception handling. Never disguise a failed
            // native operation or substitute a custom spawned unit.
            Debug.Log("Gates of Georgia: could not restore reinforcement metadata: "+e.Message);
        }
        return __exception;
    }
}
