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
            roads=LoadCorridors();failed=false;
            harmony=new Harmony(PatchId);
            harmony.Patch(day,prefix:PatchMethod(nameof(Dawn)));
            harmony.Patch(arrival,prefix:PatchMethod(nameof(Landing),Priority.First));
            harmony.Patch(sources,postfix:PatchMethod(nameof(Source),Priority.Last));
            harmony.Patch(output,postfix:PatchMethod(nameof(Output),Priority.Last));
            harmony.Patch(route,postfix:PatchMethod(nameof(Route),Priority.Last));
            harmony.Patch(finish,prefix:PatchMethod(nameof(Debrief)));
            harmony.Patch(recovery,postfix:PatchMethod(nameof(AfterRecovery),Priority.Last));
            foreach(var a in actions)harmony.Patch(a,prefix:PatchMethod(nameof(PrepareResupply)));
            Log("registered daily ledger, magazine resupply, alternate landings and campaign return; local Campaign only.");
        }catch(Exception e){OnModUnloaded();Log("could not load; stock game kept: "+e.Message);}
    }
    public override void OnModUnloaded(){harmony?.UnpatchAll(PatchId);harmony=null;roads=null;failed=false;}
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
            bool connected=held&&roads.Connected(i=>SafeCorridor(TileAt(m,i)),i=>{
                var rear=TileAt(m,i);
                return rear.IsReinforcementTile&&rear.IsVictoryPoint&&rear.ownerPlayer?.Country==CSA;
            });
            var garrison=held?Garrison(m,city):new List<Unit>();
            bool before=ledger.Connected;bool wasHeld=ledger.Held;int oldCap=ledger.SupplyCap;
            if(!ledger.Advance(m.turnCount,held,connected,garrison.Sum(u=>u.CurrHP)))return;
            if(entry==null)entry=AddLedger(m,ledger);
            entry.EventActions[0].MessageText=ledger.Encode();
            if(TurnManager.humanPlayer?.Country==CSA&&
                (before!=ledger.Connected||oldCap!=ledger.SupplyCap||wasHeld!=held||(held&&m.turnCount%7==0))){
                string msg=!held?"Vicksburg is lost. The city magazine can no longer issue stores.":
                    ledger.Connected?$"Vicksburg: convoy route open. City magazine {ledger.Loads}/{Magazine.Capacity} loads.":
                    $"Vicksburg: isolated. City magazine {ledger.Loads}/{Magazine.Capacity} loads.";
                UIManager.ShowMessage(msg,4.5f);
            }
        }catch(Exception e){failed=true;Log("daily siege disabled for this session: "+e.Message);}
    }
    static readonly (int index,string label)[] LandingSites={
        (3949,"Bruinsburg"),(3881,"Federal Landing Stores"),(3371,"Grand Gulf")
    };
    public static int SelectLanding(int preferred,IEnumerable<int> candidates,Func<int,bool> open) {
        if(preferred>=0&&open(preferred))return preferred;
        foreach(int c in candidates) if(c>=0&&c!=preferred&&open(c))return c;
        return -1;
    }
    static bool LegalLanding(Tile t)=>t!=null&&Owner(t)==USA&&t.Type!="River"&&t.Type!="Sea"&&
        !t.IsBridgeDestroyed&&t.GroundUnit==null&&t.tileGO!=null&&t.tileGO.groundUnitGO==null;
    static int Index(Tile t)=>t.PosX*73+t.PosY;
    static bool Landing(Event __0) {
        var m=Active();
        if(m==null||__0==null||__0.Name?.StartsWith("Arrival: ",StringComparison.Ordinal)!=true||
            __0.CheckType!=CheckTypes.TURN_COUNT||m.turnCount<__0.CheckTurnCount||
            m.turnCount<__0.DontCheckBeforeTurnCount||__0.EventActions?.Count!=1)return true;
        var act=__0.EventActions[0];
        if(act==null||act.Processed||act.Type!=ActionTypes.SPAWN_UNIT||act.UnitCountry!=USA||
            act.PosX<0||act.PosX>=63||act.PosY<0||act.PosY>=73)return true;
        var intended=m.TilesTable[act.PosX,act.PosY];
        if(intended==null)return false;
        var towers=LandingSites.Select(d=>(tile:TileAt(m,d.index),label:d.label))
            .Where(d=>d.tile?.CityName==d.label&&d.tile.IsReinforcementTile).Select(d=>d.tile).ToArray();
        if(towers.Length!=LandingSites.Length||!towers.Any(t=>t==intended||t.neighbours?.Contains(intended)==true))return true;
        // The wave follows its designated wharf first, then another fully held
        // landing. Only one adjacent tile may be used and it too must be friendly.
        var friendly=towers.Where(t=>Owner(t)==USA)
            .OrderBy(t=>Utils.GetHeuristicDistance(intended,t)).ThenBy(t=>Index(t)).ToArray();
        var choices=friendly.SelectMany(t=>new[]{t}.Concat((t.neighbours??new List<Tile>()).OrderBy(Index))).Select(Index).Distinct();
        bool intendedSafe=friendly.Any(t=>t==intended||t.neighbours?.Contains(intended)==true);
        int dest=SelectLanding(intendedSafe?Index(intended):-1,choices,i=>LegalLanding(TileAt(m,i)));
        if(dest<0)return false; // do not consume the native one-shot event
        act.PosX=dest/73;act.PosY=dest%73;
        return true;
    }
    static void Source(Tile __instance,ref bool __result) {
        if(__instance.CityName!="Vicksburg")return;
        var m=Active();if(m==null||!ReferenceEquals(__instance,City(m)))return;
        if(__instance.ownerPlayer?.Country!=CSA || !__instance.ownerPlayer.isAlliedWithGivenPlayer)return;
        var state=Read(m,FindLedger(m));
        if(state!=null&&state.Held&&state.Loads>0)__result=true;
    }
    static void Output(Tile __instance,ref float __result) {
        if(__instance.CityName!="Vicksburg")return;
        var m=Active();
        if(m==null||!ReferenceEquals(__instance,City(m))
            ||__instance.ownerPlayer?.Country!=CSA||!__instance.ownerPlayer.isAlliedWithGivenPlayer)return;
        var state=Read(m,FindLedger(m));
        if(state!=null&&state.Held&&state.Loads>0)__result=state.Connected?.82f:state.SupplyCap/100f;
    }
    static void Limit(Unit unit,Tile where) {
        if(!CombatFormation(unit)||!InDistrict(where))return;
        var m=Active();
        var state=Read(m,FindLedger(m));
        if(state?.Held==true&&!state.Connected)unit.SupplyPercentage=Math.Min(unit.SupplyPercentage,state.SupplyCap);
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
        string extra=$"{DebriefSeparator}\nThe city is in {line} hands. Recorded isolation: {state.IsolatedDays} days, {state.SpentDays} with the garrison out of stores.\nSurviving Confederate strength: {inside} points near Vicksburg and {outside} in the field. These are game strength points, not a headcount.";
        m.ScenarioVictoryText=(m.ScenarioVictoryText?.Split(new[]{DebriefSeparator},StringSplitOptions.None)[0]??"")+extra;
        m.ScenarioDefeatText=(m.ScenarioDefeatText?.Split(new[]{DebriefSeparator},StringSplitOptions.None)[0]??"")+extra;
    }
}
