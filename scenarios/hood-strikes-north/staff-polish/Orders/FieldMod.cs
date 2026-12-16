using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace HSN.Spring {
 public sealed class FieldMod : GameModification {
  const string Id="hexofiron.hsn.fieldorders.073";
  static Harmony harmony;
  static GameObject desk;
  public FieldMod(Mod mod):base(mod){}
  public override void OnModInitialization(Mod mod){
   if(harmony!=null)return;
   try{
    var update=AccessTools.DeclaredMethod(typeof(UIManager),"Update",Type.EmptyTypes);
    var deadline=AccessTools.DeclaredMethod(typeof(MapGO),"CheckEndOfScenarioHoldingVPs",Type.EmptyTypes);
    if(update?.ReturnType!=typeof(void)||deadline?.ReturnType!=typeof(GameStates))throw new MissingMethodException("Hood UI or victory interface");
    harmony=new Harmony(Id);
    harmony.Patch(update,postfix:new HarmonyMethod(typeof(FieldMod),nameof(Update)));
    harmony.Patch(deadline,prefix:new HarmonyMethod(typeof(FieldMod),nameof(Deadline)));
    Debug.Log("[HSN Field Orders] field orders registered");
   }catch(Exception e){OnModUnloaded();Debug.LogWarning("[HSN Field Orders] not armed: "+e.Message);}
  }
  public override void OnModUnloaded(){harmony?.UnpatchAll(Id);harmony=null;Close();}
  static void Close(){if(desk!=null)UnityEngine.Object.Destroy(desk);desk=null;}
  static void Update(){
   try{
    if(Board.Map==null){Close();return;}
    if(desk==null){desk=new GameObject("Hood Field Orders");desk.AddComponent<Desk>();}
   }catch(Exception e){Close();harmony?.UnpatchAll(Id);harmony=null;Debug.LogWarning("[HSN Field Orders] disabled: "+e.Message);}
  }
  static bool Deadline(ref GameStates __result){
   try{
    var m=Board.Map;var p=TurnManager.humanPlayer;var profile=Board.Profile(m);
    if(profile==null||p==null||m.turnCount<=m.NumberOfTurnsToWin)return true;
    var o=Board.At(m,profile.Objective);
    int result=ScenarioOrders.Result(m.turnCount,m.NumberOfTurnsToWin,
     o!=null&&o.PrimaryObjective&&o.IsVictoryPoint&&o.CityName==profile.Objective.Label,o?.ownerPlayer?.Country,p.Country);
    if(result==0)return true;
    __result=result>0?GameStates.VICTORY:GameStates.DEFEAT;
    return false;
   }catch(Exception){return true;}
  }
 }
 public static class Board {
  public static ScenarioOrders Profile(Map m)=>m==null?null:ScenarioOrders.For(m.ScenarioName,m.SizeX,m.SizeY);
  public static ScenarioOrders Spec=>Profile(Map);
  public static Tile At(Map m,Site p)=>m?.TilesTable?[p.X,p.Y];
  static string Prefix=>Spec?.Prefix;

  public static Map Map {
   get{
    var g=GameData.Instance;
    if(g==null||g.isPBEM||g.offlinePBEM||g.isFromMapEditor||MultiplayerManager.IsRealtimeMultiplayer())return null;
    var m=g.map;
    if(m?.TilesTable==null||Profile(m)==null||m.TilesTable.GetLength(0)!=m.SizeX||m.TilesTable.GetLength(1)!=m.SizeY)return null;
    return m;
   }
  }
  public static Player Human=>TurnManager.humanPlayer;
  public static bool Blue=>Human?.Country=="HSN Union";
  public static bool CanShow=>Map!=null&&Map.turnCount>=1&&ScenarioOrders.Side(Human?.Country)&&Human==TurnManager.currPlayer&&!MapGO.isOver&&!UIManager.isUIOpen&&(UIManager.instance?.end_Panel==null||!UIManager.instance.end_Panel.activeInHierarchy);
  static string Key=>Prefix+(Blue?"union":"confederacy");
  public static bool Read(out Orders p){
   p=Orders.Open;
   var bag=GameData.Instance?.ModDataBag;
   if(bag==null||Spec==null)return false;
   return !bag.TryGet(Key,out string s)||Orders.TryParse(s,out p);
  }
  static bool Commit(Orders old,Orders next){
   var b=GameData.Instance?.ModDataBag;
   string k=Key;
   if(b==null||!Read(out var live)||live.Encode()!=old.Encode())return false;
   if(b.TrySet(k,next.Encode(),true)&&b.TryGet(k,out string back)&&back==next.Encode())return true;
   b.TrySet(k,old.Encode(),true);return false;
  }
  public static Unit Selected{
   get{
    var u=MapGO.selectedUnitGO?.unit;
    return CanShow&&u!=null&&u.OwnerPlayer==Human&&OnGround(u)?u:null;
   }
  }
  static Tile Tile(Unit u)=>u?.unitGO?.tileGO?.tile;
  static bool OnGround(Unit u)=>u!=null&&u.unitGO!=null&&!u.unitGO.isMoving&&!u.IsDead&&!u.IsReserve&&!u.IsOnBoat&&!u.IsTrain&&u.CurrHP>0&&Tile(u)?.GroundUnit==u;
  public static Tile Sector(int which)=>At(Map,Spec.Sector(which));
  public static string SectorName(int which)=>Spec.Sector(which).Label;
  public static string ReplacementQuote(Unit u){
   var p=Human;
   if(p==null)return "";
   var settings=PlayerSettings.Instance;
   bool finite=settings.Manpower&&settings.FiniteManpower;
   if(u==null)return Replacements.Status(p.ManpowerAvailable,0,0,0,0,p.MoneyAmount,0,0,0,finite);
   int hp=u.CurrHP,max=u.MaxHP,acts=u.ActionPoints;
   float supply=u.SupplyPercentage;
   int amount=0,men=0,price=0;
   if(hp<max&&supply>0&&acts>=2){
    amount=u.GetHealAmount();
    if(amount>0){men=u.GetResupplyManpowerCost(amount);price=u.GetHealCost();}
   }
   return Replacements.Status(p.ManpowerAvailable,hp,max,supply,acts,p.MoneyAmount,amount,men,price,finite);
  }
  public static string ParkName=>Spec.Park(Blue).Label;
  static Tile Park=>At(Map,Spec.Park(Blue));
  static string WagonStamp=>Prefix+"union.train.arrival";
  public static int WagonRound(){
   var bag=GameData.Instance?.ModDataBag;
   return Spec?.HasTrain==true && Blue && bag!=null && bag.TryGet(WagonStamp,out string value) && WagonReturn.TryRound(value,out int turn)?turn:0;
  }
  public static string TrainCheck(){
   if(Spec?.HasTrain!=true||!Blue)return "Union field return only";
   var u=Selected;
   var t=Tile(u);
   return WagonReturn.Reason(WagonRound()>0,u?.Name?.EndsWith(WagonReturn.WagonKey,StringComparison.Ordinal)==true,
    t?.PosX==WagonReturn.ExitX && t.PosY==WagonReturn.ExitY,
    t?.ownerPlayer==Human,NativeOrderTile.Relay(t));
  }
  public static string Train(){
   var no=TrainCheck();if(no!=null)return no;
   var u=Selected;var bag=GameData.Instance?.ModDataBag;
   string stamp=WagonReturn.Encode(Map.turnCount);
   if(bag==null||!WagonReturn.TryRound(stamp,out _)||!bag.TrySet(WagonStamp,stamp,true)||!bag.TryGet(WagonStamp,out string back)||back!=stamp)
     return "Train arrival could not be filed.";
   // A filed arrival certifies a completed move; it cannot be undone.
   u.unitGO.canUndo=false;
   return "Army Wagon Train reported toward Franklin.";
  }
  static int Distance(Tile a,Tile b){
   int q=a.PosX-b.PosX,r=a.PosY-(a.PosX+(a.PosX&1))/2-(b.PosY-(b.PosX+(b.PosX&1))/2);
   return Math.Max(Math.Max(Math.Abs(q),Math.Abs(r)),Math.Abs(q+r));
  }
  static int Fitness(Unit u){
   if(u==null||!u.IsCavalry||u.IsDead||u.IsReserve||u.IsOnBoat||u.IsTrain||u.CurrHP<=0||u.MaxHP<1||u.Morale<35)return 0;
   return Math.Max(1,Math.Min(10,(10*u.CurrHP/u.MaxHP + Math.Min(10,(int)u.Morale/10))/2));
  }
  static bool Legal(Tile t){
   if(t==null||t.IsBridgeDestroyed||t.enumType==TileTypes.RIVER||t.enumType==TileTypes.SEA||t.enumType==TileTypes.MOUNTAIN)return false;
   if(t.ownerPlayer!=null?t.ownerPlayer!=Human:t.OwnerName!=Human.Name)return false;
   var occ=t.GroundUnit;
   return occ==null||occ.IsDead||occ.OwnerPlayer==Human;
  }
  static bool Connected(Unit u){
   var m=Map;var a=Tile(u);var p=Park;
   if(m==null||a==null||p==null||p.CityName!=ParkName||!p.IsReinforcementTile)return false;
   int h=m.SizeY,w=m.SizeX;
   int Cell(Tile t)=>t.PosX*h+t.PosY;
   IEnumerable<int> Near(int i){
    int x=i/h,y=i%h,k=y+((x&1)==0?1:0);
    if(y>0)yield return i-1;if(y+1<h)yield return i+1;
    foreach(int nx in new[]{x-1,x+1})if(nx>=0&&nx<w){
     if(k>0&&k<=h)yield return nx*h+k-1;
     if(k>=0&&k<h)yield return nx*h+k;
    }
   }
   return Orders.Route(Cell(a),Cell(p),28,i=>Legal(m.TilesTable[i/h,i%h]),h*w,Near);
  }
  static bool Fresh(Unit u)=>u!=null&&!u.HasMoved&&!u.HasAttacked&&u.ActionPoints>0;
  public static string AmmoCheck(Orders p,Unit u){
   if(u==null||u.FilterType!="FilterArtillery")return "Select a battery";
   if(p.CP==0)return "No command points";
   if(p.Stock==0)return "Reserve exhausted";
   if(p.Last>=Map.turnCount)return "An order was already issued";
   if(u.CurrAmmo>=u.MaxAmmo)return "Battery ammunition full";
   if(!Fresh(u)||u.HasResuppliedAmmo||u.unitGO?.canUndo==true&&u.NumberOfTilesMovedDuringCurrentTurn>0)return "Battery already acted";
   if(!Connected(u))return "Park lost or route cut";
   return null;
  }
  public static string ScoutCheck(Orders p,Unit u,int s){
   if(u==null||!u.IsCavalry)return "Select fresh cavalry";
   if(p.CP==0)return "No command points";
   if(p.Last>=Map.turnCount)return "An order was already issued";
   if(p.PendingRound>0)return "Patrol already out";
   if(!Spec.CanSendPatrol(Map.turnCount))return "No time for a report";
   if(!Fresh(u)||Fitness(u)<4)return "Cavalry has acted or is too worn";
   if(Distance(Tile(u),Sector(s))>14)return "Approach out of patrol range";
   return null;
  }
  public static string Issue(){
   var u=Selected;
   if(!Read(out var p))return "Orders ledger unavailable.";
   var no=AmmoCheck(p,u);if(no!=null)return no;
   if(!p.Issue(Map.turnCount,u.CurrAmmo,u.MaxAmmo,true,out var next,out int n)||!Commit(p,next))return "Stores could not be committed.";
   u.CurrAmmo=(short)(u.CurrAmmo+n);
   u.HasResuppliedAmmo=true;
   u.unitGO.canUndo=false;
   u.unitGO.UpdateCounter();u.unitGO.UpdateSelectedUnitStats();
   return ParkName+" issued "+n+" ammo.";
  }
  public static string Scout(int s){
   var u=Selected;
   if(!Read(out var p))return "Orders ledger unavailable.";
   var no=ScoutCheck(p,u,s);if(no!=null)return no;
   if(!p.Patrol(Map.turnCount,s,Fitness(u),out var next)||!Commit(p,next))return "Patrol could not be registered.";
   u.CurrMP=0;
   u.ActionPoints=0;
   u.unitGO.canUndo=false;
   u.unitGO.UpdateCounter();u.unitGO.UpdateSelectedUnitStats();
   return "Patrol sent. Report next turn.";
  }
  public static void CompletePatrol(Orders p){
   var m=Map;
   if(!CanShow||p.PendingRound==0||m.turnCount<p.PendingRound)return;
   int contacts=0,screen=0;
   var sector=Sector(p.Sector);
   foreach(var en in GameData.Instance.listOfPlayers){
    if(en==Human||en.Country!=(Blue?"HSN Confederacy":"HSN Union"))continue;
    foreach(var u in en.ListOfUnits){
     var t=Tile(u);
     if(t==null||u.IsDead||u.IsReserve||u.IsOnBoat||u.CurrHP<=0||Distance(t,sector)>4)continue;
     contacts++;screen=Math.Max(screen,Fitness(u));
    }
   }
   if(p.Report(m.turnCount,contacts,screen,out var updated))Commit(p,updated);
  }
  public static string Report(Orders p){
   if(p.PendingRound>0)return SectorName(p.Sector)+": patrol out.";
   if(p.ReportRound==0)return "Patrols spend the cavalry’s turn.";
   string msg=p.ReportKind==1?"Nothing definite seen":p.ReportKind==2?"Signs of a screen; details uncertain":p.ReportKind==3?"Screened; no reliable report":"Enemy activity observed; strength unknown";
   return "R"+p.ReportRound+" "+SectorName(p.Sector)+": "+msg+".";
  }
 }
 public sealed class Desk:MonoBehaviour {
  Canvas canvas;
  RectTransform panel;
  Font font;
  RectTransform header;
  Map lastMap;
  bool open;
  Text status,report,replacements,ammoTitle,railTitle,pikeTitle,trainTitle;
  Button ammo,rail,pike,train;
  string notice=null;
  float expires,next;
  void Awake(){
   font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   if(font==null)font=Resources.GetBuiltinResource<Font>("Arial.ttf");
   if(font==null)throw new InvalidOperationException("Hood field desk font not found");
   var o=new GameObject("Hood field desk canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
   o.transform.SetParent(transform,false);
   canvas=o.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32;
   var scaler=o.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
   scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=1;
   header=Box("Open Field Orders",o.transform,Vector2.one,new Vector2(-181,-74),new Vector2(334,31));
   var headInk=header.gameObject.AddComponent<Image>();headInk.color=new Color(.20f,.175f,.13f,.98f);
   var toggle=header.gameObject.AddComponent<Button>();toggle.targetGraphic=headInk;
   toggle.onClick.AddListener(()=>{open=!open;next=0;});
   status=Label("Field Orders",0,28,14,header);
   panel=Box("Field desk",o.transform,Vector2.one,new Vector2(-181,-214),new Vector2(334,242));
   var image=panel.gameObject.AddComponent<Image>();image.color=new Color(.13f,.115f,.09f,.95f);image.raycastTarget=false;
   ammo=ButtonAt("Ammo",101,()=>Board.Issue(),out ammoTitle);
   rail=ButtonAt("Scout first sector",70,()=>Board.Scout(1),out railTitle);
   pike=ButtonAt("Scout second sector",39,()=>Board.Scout(2),out pikeTitle);
   train=ButtonAt("File the wagon return",8,()=>Board.Train(),out trainTitle);
   report=Label("Report",-26,37,11);
   var rule=Box("Replacement divider",panel,new Vector2(.5f,.5f),new Vector2(0,-51),new Vector2(295,1)).gameObject.AddComponent<Image>();
   rule.color=new Color(.55f,.44f,.27f,.80f);rule.raycastTarget=false;
   replacements=Label("Replacement quote",-81,52,12);
   replacements.color=new Color(.97f,.85f,.64f,1f);
   panel.gameObject.SetActive(false);
   canvas.enabled=false;
  }
  RectTransform Box(string n,Transform parent,Vector2 a,Vector2 position,Vector2 size){
   var g=new GameObject(n,typeof(RectTransform));var r=(RectTransform)g.transform;
   r.SetParent(parent,false);r.anchorMin=r.anchorMax=a;r.anchoredPosition=position;r.sizeDelta=size;return r;
  }
  Text Label(string n,float y,float h,int sz,Transform parent=null){
   var r=Box(n,parent??panel,new Vector2(.5f,.5f),new Vector2(0,y),new Vector2(320,h));
   var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=sz;t.color=new Color(.98f,.91f,.76f,1f);
   t.raycastTarget=false;t.alignment=TextAnchor.MiddleCenter;t.resizeTextForBestFit=true;t.resizeTextMinSize=10;t.resizeTextMaxSize=sz;
   return t;
  }
  Button ButtonAt(string n,float y,Func<string> action,out Text title){
   var r=Box(n,panel,new Vector2(.5f,.5f),new Vector2(0,y),new Vector2(318,28));
   var image=r.gameObject.AddComponent<Image>();image.color=new Color(.40f,.33f,.23f,1f);
   var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
   b.onClick.AddListener(()=>{try{notice=action();expires=Time.unscaledTime+4;next=0;}catch(Exception e){notice="Order could not be processed.";expires=Time.unscaledTime+4;Debug.LogWarning("[HSN Field Orders] "+e.Message);}});
   title=Label(n,0,25,12,r);return b;
  }
  static void Show(Button b,Text text,string name,string failure){
   b.interactable=failure==null;text.text=failure==null?name+" · 1 CP":name+" · "+failure;
  }
  void Update(){
   try{
    var m=Board.Map;
    if(lastMap!=m){lastMap=m;open=false;notice=null;next=0;}
    bool ok=Board.CanShow;
    canvas.enabled=ok;if(!ok||Time.unscaledTime<next)return;
    next=Time.unscaledTime+.22f;
    var spec=Board.Profile(m);
    panel.gameObject.SetActive(open);
    if(!Board.Read(out var p)){
     status.text="FIELD ORDERS · LEDGER UNAVAILABLE";
     panel.gameObject.SetActive(false);
     return;
    }
    Board.CompletePatrol(p);
    if(!Board.Read(out p))return;
    bool trainVisible=spec.HasTrain&&Board.Blue;
    int stamp=trainVisible?Board.WagonRound():0;
    bool freshReport=p.ReportRound==m.turnCount&&p.ReportKind>0;
    status.text=(open?"− ":"+ ")+"FIELD ORDERS  |  "+p.CP+" CP · "+p.Stock+" ammo"+
      (freshReport?" · Report in":stamp>0?" · Train R"+stamp:"");
    if(!open)return;
    var u=Board.Selected;
    try{replacements.text=Board.ReplacementQuote(u);}
    catch(Exception){replacements.text="Replacement quote unavailable · use stock HP resupply";}
    Show(ammo,ammoTitle,"Issue ammunition",Board.AmmoCheck(p,u));
    Show(rail,railTitle,"Scout "+spec.FirstPatrol.Label,Board.ScoutCheck(p,u,1));
    Show(pike,pikeTitle,"Scout "+spec.SecondPatrol.Label,Board.ScoutCheck(p,u,2));
    train.gameObject.SetActive(trainVisible);
    if(trainVisible){
     var reason=Board.TrainCheck();
     train.interactable=reason==null;
     trainTitle.text=stamp>0?"Wagon train reported through · R"+stamp:reason??"File wagon arrival · no CP";
    }
    report.text=notice!=null&&Time.unscaledTime<expires?notice:
     p.PendingRound>0||p.ReportRound>0?Board.Report(p):
     "Deciding hex: "+spec.Objective.Label+" · close of R"+spec.Deadline+".\nScouts report next turn; scouting and ammo share CP.";
   }catch(Exception e){canvas.enabled=false;enabled=false;Debug.LogWarning("[HSN Field Orders] desk hidden: "+e.Message);}
  }
 }
}
