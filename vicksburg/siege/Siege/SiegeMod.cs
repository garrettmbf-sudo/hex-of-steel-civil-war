using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using ANA.VicksSiege;

public sealed class VicksburgSiegeMod : GameModification {
    const string PatchId="ana.hexofsteel.vicksburg.magazine";
    const string LedgerName="ANA Ledger: Vicksburg Magazine / 1";
    const string Prefix="ANA - Vicksburg 1863 - Campaign - ";
    const string CSA="ANA Confederacy", USA="ANA Union";
    const string DebriefSeparator="\n\nHEADQUARTERS RETURN";
    static Corridors roads;
    static ArrivalBook arrivals;
    static WeakReference<Map> lastReturn,lastSiegeReport;
    static int lastSource=-1;
    static int lastDay=-1,lastWaiting=-1;
    static bool failed;
    Harmony harmony;
    public VicksburgSiegeMod(Mod mod):base(mod) {}
    public static bool Scope(string title,int w,int h) => w==63&&h==73&&
        (title==Prefix+"Union"||title==Prefix+"Confederate");
    static Map Active() {
        if(failed||roads==null)return null;
        var data=GameData.Instance;
        var m=data?.map;
        return m!=null&&Scope(m.ScenarioName,m.SizeX,m.SizeY)&&!data.isPBEM&&!data.offlinePBEM&&
            !data.isFromMapEditor&&!MultiplayerManager.IsRealtimeMultiplayer()?m:null;
    }
    public static Corridors LoadCorridors() {
        using(var input=typeof(VicksburgSiegeMod).Assembly.GetManifestResourceStream("Ana.VicksSiege.Corridors"))
        using(var reader=new StreamReader(input))return new Corridors(reader);
    }
    public static ArrivalBook LoadArrivals() {
        using(var input=typeof(VicksburgSiegeMod).Assembly.GetManifestResourceStream("Ana.VicksSiege.Arrivals"))
        using(var reader=new StreamReader(input))return new ArrivalBook(reader);
    }
    static MethodInfo Hook(Type t,string name,Type result,params Type[] args) {
        var method=AccessTools.Method(t,name,args);
        if(method?.ReturnType!=result)throw new MissingMethodException(t.Name,name);
        return method;
    }
    HarmonyMethod PatchMethod(string method,int priority=Priority.Normal) =>
        new HarmonyMethod(typeof(VicksburgSiegeMod),method) { priority=priority };
    public override void OnModInitialization(Mod mod) {
        if(harmony!=null)return;
        try{
            var day=Hook(typeof(TurnManager),"ProcessEvents",typeof(void));
            var arrival=Hook(typeof(TurnManager),"ProcessSingleEvent",typeof(void),typeof(Event),typeof(EventData));
            var sources=Hook(typeof(Tile),"IsValidSupplySource",typeof(bool));
            var output=Hook(typeof(Tile),"GetSuppliesOutput",typeof(float));
            var route=Hook(typeof(UnitGO),"CalculateSupplyRoute",typeof(void),typeof(bool));
            var finish=Hook(typeof(MapGO),"CheckIfEndOfScenario",typeof(void));
            var recovery=Hook(typeof(Unit),"NextTurn",typeof(void));
            var actions=new[]{"ResupplyAmmo","ResupplyFuel","Heal"}.Select(n=>Hook(typeof(Unit),n,typeof(void))).ToArray();
            roads=LoadCorridors();arrivals=LoadArrivals();failed=false;
            harmony=new Harmony(PatchId);
            harmony.Patch(day,prefix:PatchMethod(nameof(Dawn)),postfix:PatchMethod(nameof(ArrivalReturn)));
            harmony.Patch(arrival,prefix:PatchMethod(nameof(Arrival),Priority.First),finalizer:PatchMethod(nameof(RestoreArrival),Priority.Last));
            harmony.Patch(sources,postfix:PatchMethod(nameof(Source),Priority.Last));
            harmony.Patch(output,postfix:PatchMethod(nameof(Output),Priority.Last));
            harmony.Patch(route,postfix:PatchMethod(nameof(Route),Priority.Last));
            harmony.Patch(finish,prefix:PatchMethod(nameof(Debrief)));
            harmony.Patch(recovery,postfix:PatchMethod(nameof(AfterRecovery),Priority.Last));
            foreach(var a in actions)harmony.Patch(a,prefix:PatchMethod(nameof(PrepareResupply)));
            Log("registered daily ledger, staged siege relief, two-sided reinforcement routing and campaign return; local Campaign only.");
        }catch(Exception e){OnModUnloaded();Log("could not load; stock game kept: "+e.Message);}
    }
    public override void OnModUnloaded(){harmony?.UnpatchAll(PatchId);harmony=null;roads=null;arrivals=null;lastReturn=null;lastSiegeReport=null;lastSource=-1;lastDay=-1;lastWaiting=-1;failed=false;}
    static void Log(string message)=>Debug.Log("ANA Vicksburg Siege: "+message);
    static Tile TileAt(Map map,int i)=>map.TilesTable[i/73,i%73];
    static Tile City(Map map) {
        var t=TileAt(map,roads.City);
        return t?.CityName=="Vicksburg"&&t.IsVictoryPoint?t:null;
    }
    static string Owner(Tile t) {
        return (t.IsVictoryPoint?t.ownerPlayer?.Country:t.terrainOwner?.Country)
            ?? t.terrainOwner?.Country ?? t.ownerPlayer?.Country;
    }
    static bool SafeCorridor(Tile t) => t!=null&&!t.IsBridgeDestroyed&&t.Type!="Sea"&&
        (t.Type!="River"||t.Bridge)&&Owner(t)==CSA&&
        (t.GroundUnit==null||t.GroundUnit.IsDead||t.GroundUnit.Country!=USA);
    static bool CombatFormation(Unit u)=>u!=null&&u.Country==CSA&&!u.IsReserve&&!u.IsDead&&u.CurrHP>0&&
        !u.IsCommander&&!u.IsOnBoat&&!u.IsTrain&&(u.FilterType=="FilterInfantry"||u.FilterType=="FilterArtillery");
    static bool InDistrict(Tile t) {
        var map=Active();var center=map==null?null:City(map);
        return center!=null&&Owner(center)==CSA&&t!=null&&Owner(t)==CSA&&
            Utils.IsTileInsideRadiusSimplified(center,t,3);
    }
    static Event FindLedger(Map m)=>m.Events?.FirstOrDefault(e=>e?.Name==LedgerName);
    static Magazine Read(Map m,Event holder) {
        if(holder==null)return Magazine.Opening(Math.Max(0,m.turnCount-1));
        var actions=holder.EventActions;
        if(actions?.Count==1&&Magazine.Decode(actions[0].MessageText,out var state))return state;
        // Do not reissue opening stocks into a save carrying unreadable state.
        return null;
    }
    static Event AddLedger(Map m,Magazine state) {
        var entry=new Event(m.GetNewEventID()) {
            Name=LedgerName,Chance=100,MaxExecutions=1,ExecutionsLeft=1,
            CheckTurnCount=short.MaxValue,CheckDate=new DateTime(9999,1,1),
        };
        entry.SetCheckType(CheckTypes.TURN_COUNT);
        entry.EventActions.Add(new EventAction {Type=ActionTypes.SHOW_MESSAGE,MessageText=state.Encode()});
        m.Events.Add(entry); // the stock check date is unreachable during the 70-round campaign
        return entry;
    }
    static ICollection<Unit> Garrison(Map m,Tile center) {
        var list=new HashSet<Unit>();
        int x0=Math.Max(0,center.PosX-4),x1=Math.Min(62,center.PosX+4);
        int y0=Math.Max(0,center.PosY-4),y1=Math.Min(72,center.PosY+4);
        for(int x=x0;x<=x1;x++)for(int y=y0;y<=y1;y++){
            var t=m.TilesTable[x,y];var u=t?.GroundUnit;
            if(CombatFormation(u)&&Owner(t)==CSA&&Utils.IsTileInsideRadiusSimplified(center,t,3))list.Add(u);
        }
        return list;
    }
    static void Dawn() {
        var m=Active();
        if(m==null||m.turnCount>m.NumberOfTurnsToWin||m.turnCount<1||m.Events==null)return;
        try {
            var city=City(m);
            if(city==null||city.ownerPlayer==null)return;
            var entry=FindLedger(m);var ledger=Read(m,entry);
            if(ledger==null||m.turnCount<=ledger.Day)return;
            bool held=Owner(city)==CSA;
            int source=held?roads.FindSource(i=>SafeCorridor(TileAt(m,i)),i=>{
                var rear=TileAt(m,i);
                return rear.IsReinforcementTile&&rear.IsVictoryPoint&&rear.ownerPlayer?.Country==CSA;
            }):-1;
            var garrison=held?Garrison(m,city):new List<Unit>();
            bool before=ledger.Connected;bool wasHeld=ledger.Held;int oldCap=ledger.SupplyCap;
            int strength=garrison.Sum(u=>u.CurrHP);
            if(!ledger.Advance(m.turnCount,held,source>=0,strength))return;
            if(entry==null)entry=AddLedger(m,ledger);
            entry.EventActions[0].MessageText=ledger.Encode();
            if(TurnManager.humanPlayer?.Country==CSA) {
                bool resumed=lastSiegeReport==null||!lastSiegeReport.TryGetTarget(out var previous)||previous!=m;
                bool changedSource=source!=lastSource;
                lastSiegeReport=new WeakReference<Map>(m);lastSource=source;
                if(before!=ledger.Connected||oldCap!=ledger.SupplyCap||wasHeld!=held||
                   (held&&(resumed||changedSource||m.turnCount%7==0))) {
                    var depot=source>=0?TileAt(m,source)?.CityName:null;
                    UIManager.ShowMessage(SiegeDispatch.Describe(ledger,strength,depot),7f);
                }
            }
        }catch(Exception e){failed=true;Log("daily siege disabled for this session: "+e.Message);}
    }
    static bool ReadArrival(Event e,Map m,out EventAction act){
        act=null;
        if (e==null||e.ExecutionsLeft<=0||e.CheckType!=CheckTypes.TURN_COUNT||
            e.Name?.StartsWith("Arrival: ",StringComparison.Ordinal)!=true||
            m.turnCount<e.CheckTurnCount||m.turnCount<e.DontCheckBeforeTurnCount||
            e.EventActions?.Count!=1)return false;
        var a=e.EventActions[0];
        if (a==null||a.Processed||a.Type!=ActionTypes.SPAWN_UNIT||
            a.PosX<0||a.PosX>=63||a.PosY<0||a.PosY>=73||
            !arrivals.Recognizes(a.UnitName,a.UnitCountry,e.CheckTurnCount,a.PosX*73+a.PosY))return false;
        act=a;return true;
    }
    static bool Dry(Tile t)=>t!=null&&t.Type!="Sea"&&t.Type!="River"&&!t.Bridge&&!t.IsBridgeDestroyed;
    static bool CanStage(Tile t,string side)=>Dry(t)&&Owner(t)==side&&
        (t.GroundUnit==null||t.GroundUnit.IsDead||t.GroundUnit.Country==side);
    static bool Muster(Tile t,int id,string side){
        if(!CanStage(t,side))return false;
        if(id==ArrivalBook.CrystalSprings)
            return t.Name=="ANA Vicks Forest 1 R13"; // registered southern road entry, no city flag
        return t.CityName==ArrivalBook.Label(id)&&t.IsReinforcementTile;
    }
    sealed class PendingArrival {
        public EventAction Action;
        public int X,Y,Destination,Anchor;
    }
    static bool Arrival(Event __0,out PendingArrival __state){
        __state=null;
        var m=Active();
        if(m==null||arrivals==null||!ReadArrival(__0,m,out var a))return true;
        var plan=arrivals.Plan(a.UnitName,i=>Muster(TileAt(m,i),i,a.UnitCountry),i=>{
            var t=TileAt(m,i);
            return CanStage(t,a.UnitCountry)&&t.GroundUnit==null&&t.tileGO!=null&&t.tileGO.groundUnitGO==null;
        },roads.Neighbors);
        if(plan.tile<0)return false; // Stock would spend the only execution before checking the spawn slot.
        __state=new PendingArrival {Action=a,X=a.PosX,Y=a.PosY,Destination=plan.tile,Anchor=plan.anchor};
        a.PosX=plan.tile/73;a.PosY=plan.tile%73;
        return true;
    }
    static Exception RestoreArrival(PendingArrival __state,Exception __exception){
        if(__state==null)return __exception;
        var a=__state.Action;
        a.PosX=__state.X;a.PosY=__state.Y; // Retain the plan's original entry in saves and on retry.
        if(__exception!=null||!a.Processed||TurnManager.humanPlayer?.Country!=a.UnitCountry)return __exception;
        var m=Active();
        if(m==null)return __exception;
        var t=TileAt(m,__state.Destination);
        // The stock event also marks an unregistered unit processed. Report only an actual spawn.
        if(t?.GroundUnit?.Name!=a.UnitName)return __exception;
        string name=a.UnitName.Split(new[]{" ["},StringSplitOptions.None)[0].Substring(4);
        string where=ArrivalBook.Label(__state.Anchor);
        UIManager.ShowMessage($"{name} has arrived at {where}{(__state.Destination!=__state.Anchor?" (approach road)":"")}.",4.5f);
        return __exception;
    }
    static void ArrivalReturn(){
        var m=Active();var side=TurnManager.humanPlayer?.Country;
        if(m==null||arrivals==null||m.Events==null||(side!=USA&&side!=CSA))return;
        if(lastReturn==null||!lastReturn.TryGetTarget(out var old)||old!=m){
            lastReturn=new WeakReference<Map>(m);lastDay=-1;lastWaiting=-1;
        }
        if(lastDay==m.turnCount)return;
        lastDay=m.turnCount;
        int count=m.Events.Count(e=>ReadArrival(e,m,out var a)&&a.UnitCountry==side);
        if(count>0&&(count!=lastWaiting||m.turnCount%3==0)){
            string place=side==USA?"landing roads":"rear assembly roads";
            UIManager.ShowMessage($"{count} scheduled {(count==1?"formation is":"formations are")} waiting off-board. Clear or retake the {place}.",5f);
        }
        lastWaiting=count;
    }
    static void Source(Tile __instance,ref bool __result) {
        if(__instance.CityName!="Vicksburg")return;
        var m=Active();if(m==null||!ReferenceEquals(__instance,City(m)))return;
        if(__instance.ownerPlayer?.Country!=CSA || !__instance.ownerPlayer.isAlliedWithGivenPlayer)return;
        var state=Read(m,FindLedger(m));
        if(state?.Held==true)__result=state.CanIssue;
    }
    static void Output(Tile __instance,ref float __result) {
        if(__instance.CityName!="Vicksburg")return;
        var m=Active();
        if(m==null||!ReferenceEquals(__instance,City(m))
            ||__instance.ownerPlayer?.Country!=CSA||!__instance.ownerPlayer.isAlliedWithGivenPlayer)return;
        var state=Read(m,FindLedger(m));
        if(state?.Held==true)__result=state.SourceOutput;
    }
    static void Limit(Unit unit,Tile where) {
        if(!CombatFormation(unit)||!InDistrict(where))return;
        var m=Active();
        var state=Read(m,FindLedger(m));
        if(state?.Held==true&&state.SupplyCap<100)unit.SupplyPercentage=Math.Min(unit.SupplyPercentage,state.SupplyCap);
    }
    static void AfterRecovery(Unit __instance) {
        if(!CombatFormation(__instance)||!InDistrict(__instance.unitGO?.tileGO?.tile))return;
        var m=Active();var state=Read(m,FindLedger(m));
        if(state?.Held==true&&state.MoraleCost>0)__instance.AddMorale(-state.MoraleCost);
    }
    static void Route(UnitGO __instance)=>Limit(__instance?.unit,__instance?.tileGO?.tile);
    static void PrepareResupply(Unit __instance)=>Limit(__instance,__instance?.unitGO?.tileGO?.tile);
    static void Debrief(){
        var m=Active();if(m==null||m.turnCount<=m.NumberOfTurnsToWin||GameData.Instance.gameFinishedButContinue)return;
        var state=Read(m,FindLedger(m));var city=City(m);
        if(state==null||city?.ownerPlayer==null)return;
        int outside=0,inside=0;
        for(int i=0;i<63;i++)for(int j=0;j<73;j++){
            var t=m.TilesTable[i,j];var u=t?.GroundUnit;
            if(!CombatFormation(u))continue;
            if(Utils.IsTileInsideRadiusSimplified(city,t,3))inside+=u.CurrHP;else outside+=u.CurrHP;
        }
        string line=Owner(city)==CSA?"Confederate":"Federal";
        string extra=$"{DebriefSeparator}\nThe city is in {line} hands. Recorded isolation: {state.IsolatedDays} days, {state.SpentDays} with the garrison out of stores. Relief deliveries added {state.Deliveries} loads to the city magazine.\nSurviving Confederate strength: {inside} points near Vicksburg and {outside} in the field. These are game strength points, not a headcount.";
        m.ScenarioVictoryText=(m.ScenarioVictoryText?.Split(new[]{DebriefSeparator},StringSplitOptions.None)[0]??"")+extra;
        m.ScenarioDefeatText=(m.ScenarioDefeatText?.Split(new[]{DebriefSeparator},StringSplitOptions.None)[0]??"")+extra;
    }
}
