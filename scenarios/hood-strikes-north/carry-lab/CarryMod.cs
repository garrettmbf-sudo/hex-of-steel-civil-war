using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HSN.CarryLab {
 public sealed class CarryMod : GameModification {
  const string Id="hexofiron.hsn.carry-lab.reilly.v1";
  static Harmony harmony;
  static Return pending;
  public CarryMod(Mod mod):base(mod){}
  public static IEnumerable<MethodInfo> Targets(){
   yield return Need(typeof(UIManager),"LoadNextScenario",typeof(string));
   yield return Need(typeof(MapGO),"LoadPrevCampaignPlayers");
   yield return Need(typeof(Utils),"UpdateUnitStatsOnTurnOne",typeof(Unit),typeof(List<Unit>));
  }
  static MethodInfo Need(Type t,string name,params Type[] args){
   var m=AccessTools.DeclaredMethod(t,name,args);
   if(m?.ReturnType!=typeof(void))throw new MissingMethodException(t.Name,name);
   return m;
  }
  static HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(CarryMod),name);
  public override void OnModInitialization(Mod mod){
   if(harmony!=null)return;
   try{
    var targets=new List<MethodInfo>(Targets());
    harmony=new Harmony(Id);
    harmony.Patch(targets[0],prefix:Hook(nameof(Depart)),postfix:Hook(nameof(DepartureReturned)),finalizer:Hook(nameof(DepartureFailed)));
    harmony.Patch(targets[1],postfix:Hook(nameof(Arrive)));
    harmony.Patch(targets[2],prefix:Hook(nameof(BeforeRefresh)),postfix:Hook(nameof(AfterRefresh)));
    Debug.Log("[HSN Carry Lab] registered three hooks");
   }catch(Exception e){OnModUnloaded();Warn(e.Message);}
  }
  public override void OnModUnloaded(){pending=null;harmony?.UnpatchAll(Id);harmony=null;}
  static void Warn(string s)=>Debug.LogWarning("[HSN Carry Lab] "+s);
  static bool Local(GameData g)=>g?.map!=null&&!g.map.IsOfficial&&!g.isPBEM&&!g.offlinePBEM&&!g.isFromMapEditor&&!MultiplayerManager.IsRealtimeMultiplayer();
  static void Depart(string __0){
   pending=null;
   try {
    var g=GameData.Instance;
    if(!Local(g)||!g.map.IsCampaign||!MapGO.isOver)return;
    pending=Handoff.Capture(g.map,TurnManager.humanPlayer,__0);
   }catch(Exception e){Warn(e.Message);}
  }
  static void DepartureReturned(){
   if(pending!=null&&ReferenceEquals(GameData.Instance?.map,pending.Source))pending=null;
  }
  static Exception DepartureFailed(Exception __exception){
   if(__exception!=null)pending=null;
   return __exception;
  }
  static void Arrive(){
   var data=pending;
   pending=null;
   if(data==null)return;
   try{
    var g=GameData.Instance;
    if(!Local(g)||MainMenu.isLoadedGame||!g.map.IsCampaign||!Handoff.Spring(g.map))return;
    var matches=g.listOfPlayers.FindAll(p=>p!=null&&!p.IsComputer);
    if(matches.Count!=1||!Handoff.Apply(g.map,matches[0],g.ModDataBag,data)){
     Warn("Arrival could not be reconciled; map unchanged.");return;
    }
    if(g.ModDataBag.TryGet(Handoff.Marker,out string result))Debug.Log("[HSN Carry Lab] Reilly transfer: "+result);
   }catch(Exception e){Warn(e.Message);}
  }
  struct StockRefresh {
   internal bool Armed;
   internal int HP;
   internal short Ammo;
  }
  static void BeforeRefresh(Unit __0,out StockRefresh __state){
   __state=default;
   if(!Handoff.Match(__0))return;
   try{
    var g=GameData.Instance;
    if(!Local(g)||!Handoff.Spring(g.map)||g.map.turnCount!=1||
      g.map.TilesTable?[15,27]?.GroundUnit!=__0||__0.IsDead||
      !g.ModDataBag.TryGet(Handoff.Marker,out string saved)||string.IsNullOrEmpty(saved)||saved=="absent")return;
    __state=new StockRefresh{Armed=true,HP=__0.CurrHP,Ammo=__0.CurrAmmo};
   }catch(Exception e){Warn(e.Message);}
  }
  static void AfterRefresh(Unit __0,StockRefresh __state){
   if(!__state.Armed)return;
   __0.CurrHP=Math.Min(__0.MaxHP,__state.HP);
   __0.CurrAmmo=(short)Math.Min(__0.MaxAmmo,__state.Ammo);
  }
 }
}
