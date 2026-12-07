using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GatesOfGeorgia;
using HarmonyLib;
using UnityEngine;

internal sealed class GatesFieldworkMod {
    const string Id="ana.hexofsteel.atlanta.fieldworks.1";
    static FieldworkRules rules;
    Harmony harmony;
    public void Start(){
        try {
            using(var stream=typeof(GatesFieldworkMod).Assembly.GetManifestResourceStream("GatesOfGeorgia.Fieldworks"))
            using(var input=new StreamReader(stream))rules=new FieldworkRules(input);
            var turn=AccessTools.Method(typeof(TurnManager),"ProcessEvents",Type.EmptyTypes);
            if(turn?.ReturnType!=typeof(void))throw new MissingMethodException("Native turn events");
            harmony=new Harmony(Id);
            harmony.Patch(turn,prefix:new HarmonyMethod(typeof(GatesFieldworkMod),nameof(Dawn)));
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia fieldworks unavailable: "+e.Message);}
    }
    public void Stop(){harmony?.UnpatchAll(Id);harmony=null;rules=null;}
    static Tile At(Map m,int id)=>m.TilesTable[id/EntryRules.Height,id%EntryRules.Height];
    static bool EligibleGround(Tile t,FieldworkRules.Site s)=>t!=null&&
        !t.Railroad&&!t.Bridge&&!t.IsBridgeDestroyed&&!t.IsVictoryPoint&&t.Name==s.Original&&t.DamageModificator==s.BaseCover;
    static FieldworkRules.Worker Worker(Map m,FieldworkRules.Site s){
        var t=At(m,s.Cell);
        if(!EligibleGround(t,s))return default;
        var u=t.GroundUnit;
        if(u==null||u.IsDead||u.CurrHP<=0||u.Type!="Infantry"||u.IsCavalry||u.IsCommander||
           u.IsPartisans||u.IsReserve||u.IsOnBoat||u.IsTrain||u.HasMoved||
           u.EntrenchmentLevel<2||u.SupplyPercentage<40||
           (t.terrainOwner?.Country??t.ownerPlayer?.Country)!=u.Country)return default;
        return new FieldworkRules.Worker(u.ID,DepotBook.Side(u.Country),u.IsEngineers&&EngineeringRules.IsDetail(u.Name,u.Country));
    }
    static void Dawn(){
        var d=GameData.Instance;var m=d?.map;
        if(rules==null||m==null||m.turnCount<1||m.Events==null||!EntryRules.IsRailScenario(m.ScenarioName)||
           !EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,d.isPBEM||d.offlinePBEM,
                        MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor))return;
        var e=m.Events.FirstOrDefault(x=>x?.Name==FieldworkRules.Record);
        if(e==null||e.CheckTurnCount!=EntryRules.Dormant||e.DontCheckBeforeTurnCount!=EntryRules.Dormant||
           e.EventActions?.Count!=1||e.EventActions[0]?.Type!=ActionTypes.SHOW_MESSAGE)return;
        var slot=e.EventActions[0];var prior=rules.Decode(slot.MessageText);
        if(prior==null||prior.Day>=m.turnCount)return;
        var reports=new List<string>();
        try {
            var next=rules.Advance(prior,m.turnCount,s=>Worker(m,s),s=>{
                var t=At(m,s.Cell);
                if(!EligibleGround(t,s))return false;
                t.Name=s.Artwork;t.DamageModificator=(short)s.Cover;
                if(t.GroundUnit?.Country==TurnManager.humanPlayer?.Country)reports.Add(s.Title);
                try{if(t.tileGO!=null)t.tileGO.SetSprite();}
                catch(Exception ex){Debug.Log("Gates of Georgia fieldwork art will refresh on load: "+ex.Message);}
                return true;
            });
            slot.MessageText=next.Encode();
            if(reports.Count>0&&UIManager.instance!=null)
                UIManager.ShowMessage("Engineers: prepared ground at "+string.Join(", ",reports)+".",4f);
        }catch(Exception ex){Debug.Log("Gates of Georgia fieldworks update skipped: "+ex.Message);}
    }
}
