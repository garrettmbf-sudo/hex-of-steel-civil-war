using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia.Field;
using UObj=UnityEngine.Object;

namespace HSN.LinePressure {
 internal sealed class LinePressureMod {
  const string Owner="hsn.columbia.field.pressure";
  static Harmony harmony;
  static FieldInfo marksSettings;
  static int complaints;
  static readonly List<SpriteRenderer> EnemyInk=new List<SpriteRenderer>();
  static Sprite ink;
  static Texture2D pixel;
  static Map inkMap;
  public void Start() {
   if(harmony!=null)return;
   try {
    var marks=typeof(Board).Assembly.GetType("GatesOfGeorgia.Field.MapMarks",true);
    marksSettings=AccessTools.Field(marks,"settings");
    if(marksSettings==null||marksSettings.FieldType!=typeof(FieldSettings))throw new MissingFieldException("Preview 2 marks settings");
    harmony=new Harmony(Owner);
    harmony.Patch(Need(typeof(UnitGO),"Attack",typeof(void),typeof(UnitGO)),prefix:Hook(nameof(BeforeShot)),postfix:Hook(nameof(AfterShot)));
    harmony.Patch(Need(typeof(ModStore),"Strain",typeof(int),typeof(int)),postfix:Hook(nameof(EffectiveStrain)));
    harmony.Patch(Need(marks,"Report",typeof(string),typeof(Unit),typeof(Formation)),postfix:Hook(nameof(AfterReport)));
    harmony.Patch(Need(typeof(UIManager),"Update",typeof(void)),postfix:Hook(nameof(EnemyMarks)));
    Debug.Log("[HSN Line Pressure] Hooks registered for Columbia and Spring Hill.");
   }catch(Exception e){Stop();Debug.LogWarning("[HSN Line Pressure] not registered: "+e.Message);}
  }
  public void Stop(){harmony?.UnpatchAll(Owner);harmony=null;ClearInk();complaints=0;}
  static HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(LinePressureMod),name);
  static MethodInfo Need(Type t,string n,Type result,params Type[] types){
   var m=AccessTools.DeclaredMethod(t,n,types);
   if(m?.ReturnType!=result)throw new MissingMethodException(t.Name,n);return m;
  }
  static Map Active(){
   if(MapGO.isOver||!ModStore.Available||!(marksSettings?.GetValue(null) is FieldSettings s)||!s.DoCohesion)return null;
   return Board.Active();
  }
  static string Key(int id)=>"hsn.columbia.battleline.pressure.1."+id.ToString(CultureInfo.InvariantCulture);
  static int BaseRound(int id){
   string n=id.ToString(CultureInfo.InvariantCulture);
   if(RefreshState.TryDecode(ModStore.Read("hsn.columbia.store.unit."+n),out int round,out _))return round;
   return int.TryParse(ModStore.Read("hsn.columbia.store.refresh."+n),NumberStyles.None,CultureInfo.InvariantCulture,out round)?round:0;
  }
  static Pressure State(int id)=>Pressure.TryDecode(ModStore.Read(Key(id)),out var p)?p:default;
  static void EffectiveStrain(int __0,ref int __result){
   try { if(Active()!=null)__result=Math.Min(100,__result+State(__0).PendingAt(BaseRound(__0))); }
   catch(Exception e){Note(e);}
  }
  static bool OnBoard(Unit u)=>u!=null&&!u.IsDead&&!u.IsReserve&&!u.IsTrain&&!u.IsOnBoat&&u.CurrHP>0&&Board.TileOf(u)!=null;
  static bool Visible(Unit u){
   var g=u?.unitGO;
   return OnBoard(u)&&g!=null&&g.tileGO!=null&&!g.tileGO.isInFogOfWar&&g.unitSprite!=null&&g.unitSprite.enabled&&g.unitSprite.color.a>.05f;
  }
  static Formation Infantry(Unit u){
   if(!OnBoard(u)||Board.ArmOf(u)!=0)return null;
   var f=Board.FormationOf(u);return f!=null&&f.Role==FieldRole.Division&&f.Parent!=null?f:null;
  }
  static BattleLine Graph(Player p,string parent,List<Unit> units,bool visibleOnly=false){
   var data=new List<BattleLine.Piece>();
   foreach(var u in p.ListOfUnits){
    var f=Infantry(u);if(f==null||f.Parent!=parent||(visibleOnly&&!Visible(u)))continue;
    var t=Board.TileOf(u);
    units.Add(u); data.Add(new BattleLine.Piece(HoodScope.LineGroup(f),t.PosX,t.PosY,Board.Bearing(u)));
   }
   return new BattleLine(data);
  }
  static bool Buckle(Unit u){
   if(ModStore.Strain(u.ID)<50)return false;
   var f=Infantry(u);if(f==null)return false;
   var units=new List<Unit>();
   var graph=Graph(u.OwnerPlayer,f.Parent,units);
   int i=units.IndexOf(u);if(i<0)return false;
   for(int j=0;j<units.Count;j++)if(graph.Joined[i,j]&&ModStore.Strain(units[j].ID)>=50)return true;
   return false;
  }
  struct Shot {public Unit Target;public int Hp,Round;public Map Map;public bool Shell,Assault;}
  static void BeforeShot(UnitGO __instance,UnitGO __0,out Shot __state){
   __state=default;
   try{
    var m=Active();if(m==null||m.turnCount<1)return;
    var a=__instance?.unit;var d=__0?.unit;var f=Infantry(d);
    if(f==null||!OnBoard(a)||a.OwnerPlayer==null||d.OwnerPlayer==null||a.OwnerPlayer==d.OwnerPlayer||
       a.OwnerPlayer.IsAlliedWith(d.OwnerPlayer)||TurnManager.currPlayer!=a.OwnerPlayer||Board.FormationOf(a)==null)return;
    int arm=Board.ArmOf(a),arc=arm==0?Board.ArcOffset(a,d):-1;
    bool shell=arm==1, assault=arm==0&&arc>=0&&arc<=1&&Buckle(d);
    if(shell||assault)__state=new Shot{Target=d,Hp=d.CurrHP,Round=m.turnCount,Map=m,Shell=shell,Assault=assault};
   }catch(Exception e){Note(e);}
  }
  static void AfterShot(Shot __state){
   try{
    var s=__state;var d=s.Target;
    if(d==null||d.CurrHP<=0||d.IsDead||s.Map!=Active()||s.Round!=s.Map.turnCount||s.Hp<=d.CurrHP)return;
    var old=State(d.ID);var next=old.Apply(s.Round,BaseRound(d.ID),s.Hp-d.CurrHP,s.Shell,s.Assault);
    if(next.Equals(old))return;
    var bag=GameData.Instance.ModDataBag;
    if(!bag.TrySet(Key(d.ID),next.Encode(),true))return;
    ModStore.Note("[Line Pressure] "+d.Name+" strain "+ModStore.Strain(d.ID)+"/100 · "+(s.Shell?"artillery":"buckled frontal hit"));
   }catch(Exception e){Note(e);}
  }
  static void Note(Exception e){if(complaints++<4)Debug.LogWarning("[HSN Line Pressure] skipped: "+e.GetType().Name+" "+e.Message);}
  static void AfterReport(Unit __0,Formation __1,ref string __result){
   try {if(Active()!=null&&!string.IsNullOrEmpty(__result)&&Infantry(__0)!=null&&Buckle(__0))__result+="\nBuckled seam · flank support strained";}
   catch(Exception e){Note(e);}
  }
  // The drawing caller already has both visible, joined endpoints.
  // Never use sprite widths or grid offsets to look those endpoints up a second time.
  internal static int SeamGrade(Unit a,Unit b){
   try{
    if(harmony==null||Active()==null||!Visible(a)||!Visible(b)||Infantry(a)==null||Infantry(b)==null)return 0;
    return Pressure.Seam(true,ModStore.Strain(a.ID),ModStore.Strain(b.ID));
   }catch(Exception e){Note(e);return 0;}
  }
  static void EnemyMarks(){
   int used=0;
   try{
    var m=Active();
    if(m!=inkMap){ClearInk();inkMap=m;}
    var me=TurnManager.humanPlayer;
    if(m==null||me==null||TurnManager.currPlayer!=me||UIManager.isUIOpen||UIManager.isNATO)return;
    foreach(var enemy in GameData.Instance.listOfPlayers){
     if(enemy==null||enemy==me||enemy.IsAlliedWith(me))continue;
     var parents=new HashSet<string>();
     foreach(var u in enemy.ListOfUnits){var f=Infantry(u);if(f!=null&&Visible(u))parents.Add(f.Parent);}
     foreach(var parent in parents){
      var units=new List<Unit>();
      var g=Graph(enemy,parent,units,visibleOnly:true);
      for(int i=0;i<units.Count;i++)for(int j=0;j<i;j++){
       if(!g.Joined[i,j])continue;
       var a=units[i];var b=units[j];
       if(!Visible(a)||!Visible(b))continue;
       int grade=Pressure.Seam(true,ModStore.Strain(a.ID),ModStore.Strain(b.ID));
       if(!Pressure.ShowEnemy(grade,Visible(a),Visible(b)))continue;
       var t=a.unitGO.tileGO.transform.position;
       var q=b.unitGO.tileGO.transform.position;
       var v=q-t;v.z=0;
       var mid=(q+t)*.5f;mid.z=a.unitGO.unitSprite.transform.position.z;
       var along=v.normalized;
       var across=new Vector3(-along.y,along.x,0);
       var color=MapMarks.SeamColor(SeamEngraving.Pigment(grade,false));
       foreach(var stroke in SeamEngraving.Shape(grade)){
        var pos=mid+along*stroke.Along+across*stroke.Across;
        float angle=Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg+stroke.Tilt;
        Mark(ref used,a,pos,angle,stroke.Width+SeamEngraving.Outline,stroke.Height+SeamEngraving.Outline,MapMarks.SeamColor(SeamEngraving.Ink),10);
        Mark(ref used,a,pos,angle,stroke.Width,stroke.Height,color,11);
       }
      }
     }
    }
   }catch(Exception e){used=0;Note(e);}
   finally{for(int i=used;i<EnemyInk.Count;i++)if(EnemyInk[i]!=null)EnemyInk[i].enabled=false;}
  }
  static void Mark(ref int used,Unit a,Vector3 p,float angle,float w,float h,Color c,int order){
   if(ink==null){
    pixel=new Texture2D(1,1,TextureFormat.RGBA32,false);pixel.SetPixel(0,0,Color.white);pixel.Apply();
    ink=Sprite.Create(pixel,new Rect(0,0,1,1),new Vector2(.5f,.5f),1f);
   }
   if(used==EnemyInk.Count)EnemyInk.Add(null);
   if(EnemyInk[used]==null){var obj=new GameObject("ANA observed stressed seam");var spr=obj.AddComponent<SpriteRenderer>();spr.sprite=ink;EnemyInk[used]=spr;}
   var r=EnemyInk[used++];
   r.transform.position=p;r.transform.rotation=Quaternion.Euler(0,0,angle);
   r.transform.localScale=new Vector3(w,h,1f);
   r.sortingLayerID=a.unitGO.unitSprite.sortingLayerID;r.sortingOrder=a.unitGO.unitSprite.sortingOrder+order;
   r.color=c;r.enabled=true;
  }
  static void ClearInk(){
   foreach(var r in EnemyInk)if(r!=null)UObj.Destroy(r.gameObject);
   EnemyInk.Clear();if(ink!=null)UObj.Destroy(ink);if(pixel!=null)UObj.Destroy(pixel);ink=null;pixel=null;inkMap=null;
  }
 }
}
