using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia;

internal sealed class GatesReturnMod {
    const string Id="ana.hexofsteel.atlanta.campaignreturn.1";
    static EntryRules network;
    static DepotBook depots;
    static int city, south, east, north;
    static bool disabled;
    Harmony harmony;
    public void Start(){
        if(harmony!=null)return;
        try{
            var daily=AccessTools.Method(typeof(TurnManager),"ProcessEvents",Type.EmptyTypes);
            var final=AccessTools.Method(typeof(UIManager),"EndTheGame",new[]{typeof(GameOutcomes)});
            if(daily?.ReturnType!=typeof(void)||final?.ReturnType!=typeof(void))throw new MissingMethodException("Campaign UI seam changed");
            using(var r=ReadResource("GatesOfGeorgia.Arrivals"))network=new EntryRules(r);
            using(var r=ReadResource("GatesOfGeorgia.Depots"))depots=new DepotBook(r);
            city=Depot("Atlanta");south=Depot("Lovejoy’s Station");east=Depot("Stone Mountain Station");north=Depot("Chattanooga");
            disabled=false;
            harmony=new Harmony(Id);
            harmony.Patch(daily,postfix:Patch(nameof(Observe)));
            harmony.Patch(final,prefix:Patch(nameof(Display)),finalizer:Patch(nameof(Restore)));
            Debug.Log("Gates of Georgia campaign return initialized.");
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia campaign return unavailable; result kept native. "+e.Message);}
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;network=null;depots=null;disabled=false;}
    static StreamReader ReadResource(string key)=>new StreamReader(typeof(GatesReturnMod).Assembly.GetManifestResourceStream(key));
    static HarmonyMethod Patch(string n)=>new HarmonyMethod(typeof(GatesReturnMod),n);
    static int Depot(string name)=>depots.Depots.Single(x=>x.Name==name).Id;
    static Map Active(){
        var g=GameData.Instance;var m=g?.map;
        return network!=null&&!disabled&&m!=null&&EntryRules.IsReturnScenario(m.ScenarioName)&&
          EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,g.isPBEM||g.offlinePBEM,
              MultiplayerManager.IsRealtimeMultiplayer(),g.isFromMapEditor)?m:null;
    }
    static Tile At(Map m,int i)=>m.TilesTable[i/EntryRules.Height,i%EntryRules.Height];
    static string Owned(Tile t)=>t==null?null:
        (t.IsVictoryPoint?t.ownerPlayer?.Country:t.terrainOwner?.Country)??t.terrainOwner?.Country??t.ownerPlayer?.Country;
    static bool Pass(Tile t,string actor)=>t!=null&&t.Railroad&&!t.IsBridgeDestroyed&&
        t.Type!="Sea"&&(t.Type!="River"||t.Bridge)&&Owned(t)==actor&&
        (t.GroundUnit==null||t.GroundUnit.IsDead||t.GroundUnit.Country==actor);
    static bool Connected(Map m,int source,string actor)=>
        network.Connected(new[]{source},i=>Pass(At(m,i),actor),(a,b)=>true).Contains(city);
    static CampaignReturn.Field Formation(Player p){
        int on=0,ready=0,reserve=0,hp=0;var ids=new HashSet<int>();
        if(p?.ListOfUnits!=null)foreach(var u in p.ListOfUnits){
            if(u==null||u.IsDead||u.CurrHP<=0||u.Country!=p.Country||u.Name?.StartsWith("GOG ",StringComparison.Ordinal)!=true||
               u.IsCommander||u.IsSupplyDepot||!ids.Add(u.ID))continue;
            if(u.IsReserve){reserve++;continue;}
            if(u.unitGO?.tileGO?.tile==null)continue;
            on++;hp+=Math.Max(0,Convert.ToInt32(u.CurrHP));
            if(u.GetHPPercent(false)>=.55f&&u.SupplyPercentage>=35&&u.CurrAmmo>0&&!u.IsOnBoat&&!u.IsTrain)ready++;
        }
        return new CampaignReturn.Field(on,ready,reserve,hp);
    }
    static CampaignReturn.Report Sample(Map m){
        var t=At(m,city);
        if(t?.IsVictoryPoint!=true||t.CityName!="Atlanta")return null;
        var g=GameData.Instance;var f=g.listOfPlayers.FirstOrDefault(x=>x.Country==DepotBook.Union);
        var c=g.listOfPlayers.FirstOrDefault(x=>x.Country==DepotBook.Confederate);
        if(f==null||c==null)return null;
        return new CampaignReturn.Report(DepotBook.Side(Owned(t)),Connected(m,south,DepotBook.Confederate),
          Connected(m,east,DepotBook.Confederate),Connected(m,north,DepotBook.Union),Formation(f),Formation(c),
          depots.Depots.Count(d=>Owned(At(m,d.Id))==DepotBook.Union),depots.Depots.Count(d=>Owned(At(m,d.Id))==DepotBook.Confederate));
    }
    static Event Find(Map m)=>m.Events?.FirstOrDefault(e=>e?.Name==CampaignReturn.Marker);
    static CampaignReturn.Journal Parse(Event e)=>e?.EventActions?.Count==1&&e.EventActions[0]?.Type==ActionTypes.SHOW_MESSAGE?
        CampaignReturn.Decode(e.EventActions[0].MessageText):null;
    static void Observe(){
        var m=Active();if(m?.Events==null||m.turnCount<1||m.turnCount>EntryRules.Limit||GameData.Instance.gameFinishedButContinue)return;
        try{
            var e=Find(m);
            var state=Parse(e);
            if((e!=null&&state==null)||state?.Day>=m.turnCount)return;
            var observed=Sample(m);if(observed==null)return;
            var next=CampaignReturn.Observe(state,m.turnCount,observed);
            if(e==null){
                e=new Event(m.GetNewEventID()){
                    Name=CampaignReturn.Marker,Chance=100,MaxExecutions=1,ExecutionsLeft=1,
                    CheckTurnCount=short.MaxValue,DontCheckBeforeTurnCount=short.MaxValue,
                    CheckDate=new DateTime(9999,1,1)
                };
                e.SetCheckType(CheckTypes.TURN_COUNT);
                e.EventActions.Add(new EventAction{Type=ActionTypes.SHOW_MESSAGE});
                m.Events.Add(e);
            }
            e.EventActions[0].MessageText=next.Encode();
        }catch(Exception exc){
            disabled=true;Debug.Log("Gates of Georgia campaign return disabled; gameplay unchanged. "+exc.Message);
        }
    }
    sealed class Captions {
        public Map Map;public Player Player;public string Victory,Defeat,PVictory,PDefeat;
    }
    static void Display(GameOutcomes __0,out Captions __state){
        __state=null;var m=Active();
        // The stock panel itself owns victory or defeat, including an early end.
        if(m==null||MapGO.isOver||
            (__0!=GameOutcomes.VICTORY&&__0!=GameOutcomes.DEFEAT))return;
        try{
            var last=Sample(m);if(last==null)return;
            var previous=Parse(Find(m));var report=CampaignReturn.Text(previous,last);
            if(m.turnCount<=m.NumberOfTurnsToWin)
                report="Campaign ended before the deadline. This is the position at the close, not the cause of the result.\n"+report;
            var player=TurnManager.humanPlayer??TurnManager.currPlayer;
            __state=new Captions{Map=m,Victory=m.ScenarioVictoryText,Defeat=m.ScenarioDefeatText,Player=player,
                PVictory=player?.ScenarioVictoryText,PDefeat=player?.ScenarioDefeatText};
            // The stock methods copy these strings into the visible text panel
            // synchronously. They don't take a new win/loss flag from this hook.
            m.ScenarioVictoryText=CampaignReturn.Append(__state.Victory,report);
            m.ScenarioDefeatText=CampaignReturn.Append(__state.Defeat,report);
            if(player!=null&&!string.IsNullOrEmpty(__state.PVictory))player.ScenarioVictoryText=CampaignReturn.Append(__state.PVictory,report);
            if(player!=null&&!string.IsNullOrEmpty(__state.PDefeat))player.ScenarioDefeatText=CampaignReturn.Append(__state.PDefeat,report);
        }catch(Exception e){Restore(__state,null);__state=null;Debug.Log("Gates of Georgia: stock ending shown. "+e.Message);}
    }
    static Exception Restore(Captions __state,Exception __exception){
        if(__state!=null){
            __state.Map.ScenarioVictoryText=__state.Victory;
            __state.Map.ScenarioDefeatText=__state.Defeat;
            if(__state.Player!=null){
                __state.Player.ScenarioVictoryText=__state.PVictory;
                __state.Player.ScenarioDefeatText=__state.PDefeat;
            }
        }
        return __exception;
    }
}

