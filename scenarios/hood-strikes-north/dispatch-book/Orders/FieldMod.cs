using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace HSN.Spring {
 public sealed class FieldMod : GameModification {
  const string Id="hexofiron.hsn.fieldorders.074";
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
  RectTransform panel, reportArea, replacementArea;
  Font font, serif;
  Map lastMap;
  bool open;
  Text title, status, heading, report, replacements;
  sealed class Row {
   public Button button;
   public Text label,hint;
  }
  Row ammo,rail,pike,train;
  string notice;
  float expires,next;
  const float W=DispatchPalette.Width;
  static Color Tone(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
  static Vector2 TopCenter=>new Vector2(.5f,1);
  static Vector2 TopRight=>Vector2.one;
  void Awake(){
   font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   if(font==null)font=Resources.GetBuiltinResource<Font>("Arial.ttf");
   if(font==null)throw new InvalidOperationException("Hood field desk font not found");
   serif=font;
   try{
    var family=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","DejaVu Serif"},21);
    if(family!=null)serif=family;
   }catch(Exception){/* Keep the built-in font. */}
   var o=new GameObject("Hood dispatch book canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
   o.transform.SetParent(transform,false);
   canvas=o.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32;
   var scaler=o.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
   scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=1;

   var header=Box("Open Field Orders",o.transform,TopRight,-17-W*.5f,-71,W,DispatchPalette.HeaderHeight);
   var headInk=Surface(header,DispatchPalette.Frame,true);
   var toggle=header.gameObject.AddComponent<Button>();toggle.targetGraphic=headInk;
   toggle.onClick.AddListener(()=>{open=!open;next=0;});
   Trim(header,W,DispatchPalette.HeaderHeight,DispatchPalette.Gold);
   title=Label("Field Orders title",header,-80,-9,186,25,20,DispatchPalette.Parchment,true);
   status=Label("Field Orders counters",header,106,-13,145,18,13,DispatchPalette.PaleGold,false,TextAnchor.MiddleRight);

   panel=Box("Dispatch book",o.transform,TopRight,-17-W*.5f,-DispatchPalette.BodyTop,W,DispatchPalette.BodyHeight(true));
   Surface(panel,DispatchPalette.Frame);
   var paper=Box("Paper",panel,TopCenter,0,-2,W-4,DispatchPalette.BodyHeight(true)-4);
   Surface(paper,DispatchPalette.Parchment);
   paper.anchorMin=new Vector2(0,0);paper.anchorMax=new Vector2(1,1);
   paper.offsetMin=new Vector2(2,2);paper.offsetMax=new Vector2(-2,-2);
   heading=Label("Dispatch masthead",panel,0,-8,W-40,21,15,DispatchPalette.Rust,true,TextAnchor.MiddleCenter);
   Line(panel,32,W-36);
   ammo=MakeRow("Reserve ammunition",0,()=>Board.Issue());
   rail=MakeRow("First approach",1,()=>Board.Scout(1));
   pike=MakeRow("Second approach",2,()=>Board.Scout(2));
   train=MakeRow("Wagon return",3,()=>Board.Train());
   reportArea=Card("FIELD REPORT",DispatchPalette.ReportHeight,out report);
   replacementArea=Card("REPLACEMENTS",DispatchPalette.ReplacementHeight,out replacements);
   panel.gameObject.SetActive(false);
   canvas.enabled=false;
  }
  RectTransform Box(string n,Transform parent,Vector2 a,float x,float y,float w,float h){
   var g=new GameObject(n,typeof(RectTransform));var t=(RectTransform)g.transform;
   t.SetParent(parent,false);t.anchorMin=t.anchorMax=a;t.pivot=TopCenter;
   t.anchoredPosition=new Vector2(x,y);t.sizeDelta=new Vector2(w,h);return t;
  }
  Image Surface(RectTransform t,int ink,bool target=false){
   var im=t.gameObject.AddComponent<Image>();im.color=Tone(ink);im.raycastTarget=target;return im;
  }
  void Line(RectTransform t,float y,float w){
   Surface(Box("Ruled line",t,TopCenter,0,-y,w,1),DispatchPalette.Gold);
  }
  void Trim(RectTransform t,float w,float h,int shade){
   Surface(Box("Top brass rule",t,TopCenter,0,-2,w-8,1),shade);
   Surface(Box("Bottom brass rule",t,TopCenter,0,2-h,w-8,1),shade);
   foreach(int side in new[]{-1,1})
    Surface(Box("Side brass rule",t,TopCenter,side*(w*.5f-4),-3,1,h-6),shade);
  }
  Text Label(string name,RectTransform root,float x,float y,float w,float h,int size,int ink,bool roman=false,TextAnchor align=TextAnchor.MiddleLeft){
   var r=Box(name,root,TopCenter,x,y,w,h);var t=r.gameObject.AddComponent<Text>();
   t.font=roman?serif:font;t.fontSize=size;t.color=Tone(ink);t.raycastTarget=false;t.alignment=align;
   t.resizeTextForBestFit=true;t.resizeTextMinSize=11;t.resizeTextMaxSize=size;
   t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
   return t;
  }
  Row MakeRow(string n,int row,Func<string> action){
   var r=Box(n,panel,TopCenter,0,-DispatchPalette.FirstRow-row*DispatchPalette.RowPitch,W-32,DispatchPalette.RowHeight);
   var im=Surface(r,DispatchPalette.Ready,true);
   var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;
   var block=ColorBlock.defaultColorBlock;
   block.normalColor=Tone(DispatchPalette.Ready);block.highlightedColor=Tone(DispatchPalette.Hover);
   block.pressedColor=Tone(DispatchPalette.Ledger);block.selectedColor=Tone(DispatchPalette.Hover);
   block.disabledColor=Tone(DispatchPalette.Dormant);block.colorMultiplier=1f;block.fadeDuration=.10f;
   b.colors=block;im.color=Color.white;
   b.onClick.AddListener(()=>{try{notice=action();expires=Time.unscaledTime+4;next=0;}catch(Exception e){notice="Order unavailable.";expires=Time.unscaledTime+4;Debug.LogWarning("[HSN Field Orders] "+e.Message);}});
   Line(r,DispatchPalette.RowHeight-1,W-32);
   return new Row{button=b,label=Label(n+" name",r,-88,-2,160,25,14,DispatchPalette.Ink,true),
    hint=Label(n+" state",r,88,-3,166,23,12,DispatchPalette.Green,false,TextAnchor.MiddleRight)};
  }
  RectTransform Card(string name,int height,out Text body){
   var r=Box(name,panel,TopCenter,0,0,W-32,height);Surface(r,DispatchPalette.Ledger);
   Line(r,0,W-32);
   Label(name+" label",r,0,-3,W-49,19,12,DispatchPalette.Rust,true).text=name;
   body=Label(name+" body",r,0,-21,W-49,height-23,12,DispatchPalette.Ink,false,TextAnchor.UpperLeft);
   return r;
  }
  static void Show(Row row,string text,string reason,string ready="1 CP"){
   row.button.interactable=reason==null;row.label.text=text;row.hint.text=reason??ready;
   row.hint.color=Tone(reason==null?DispatchPalette.Green:DispatchPalette.Muted);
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
    title.text=(open?"− ":"+ ")+"Field Orders";
    if(!Board.Read(out var p)){
     status.text="Ledger unavailable";panel.gameObject.SetActive(false);return;
    }
    Board.CompletePatrol(p);
    if(!Board.Read(out p))return;
    bool trainVisible=spec.HasTrain&&Board.Blue;
    int stamp=trainVisible?Board.WagonRound():0;
    bool freshReport=p.ReportRound==m.turnCount&&p.ReportKind>0;
    status.text=freshReport?"Report in  ·  "+p.CP+" CP":p.CP+" CP  /  "+p.Stock+" reserve ammo";
    if(!open)return;
    heading.text=spec.Name.ToUpperInvariant()+"   /   HEADQUARTERS";
    panel.sizeDelta=new Vector2(W,DispatchPalette.BodyHeight(trainVisible));
    reportArea.anchoredPosition=new Vector2(0,-DispatchPalette.ReportY(trainVisible));
    replacementArea.anchoredPosition=new Vector2(0,-DispatchPalette.ReplacementY(trainVisible));
    var u=Board.Selected;
    try{replacements.text=Board.ReplacementQuote(u);}
    catch(Exception){replacements.text="Replacement quote unavailable · use stock HP resupply";}
    Show(ammo,"Reserve ammunition",Board.AmmoCheck(p,u));
    Show(rail,"Scout "+spec.FirstPatrol.Label,Board.ScoutCheck(p,u,1));
    Show(pike,"Scout "+spec.SecondPatrol.Label,Board.ScoutCheck(p,u,2));
    train.button.gameObject.SetActive(trainVisible);
    if(trainVisible)Show(train,"File wagon arrival",stamp>0?"Filed in round "+stamp:Board.TrainCheck(),"No CP");
    report.text=notice!=null&&Time.unscaledTime<expires?notice:
     p.PendingRound>0||p.ReportRound>0?Board.Report(p):
     spec.Objective.Label+" decides at the close of round "+spec.Deadline+".";
   }catch(Exception e){canvas.enabled=false;enabled=false;Debug.LogWarning("[HSN Field Orders] desk hidden: "+e.Message);}
  }
 }
}
