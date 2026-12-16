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
  static MethodInfo bar;
  static int complaints;
  static bool redraw;
  static readonly List<SpriteRenderer> EnemyInk=new List<SpriteRenderer>();
  static Sprite ink;
  static Texture2D pixel;
  static Map inkMap;
  static readonly Color Brass=new Color(.83f,.59f,.29f,1f);
  static readonly Color Buckled=new Color(.82f,.36f,.23f,1f);
  static readonly Color Shade=new Color(.08f,.07f,.07f,.92f);
  public void Start() {
   if(harmony!=null)return;
   try {
    var marks=typeof(Board).Assembly.GetType("GatesOfGeorgia.Field.MapMarks",true);
    marksSettings=AccessTools.Field(marks,"settings");
    if(marksSettings==null||marksSettings.FieldType!=typeof(FieldSettings))throw new MissingFieldException("Preview 2 marks settings");
    bar=Need(marks,"Bar",typeof(void),typeof(UnitGO),typeof(Vector3),typeof(float),typeof(float),typeof(float),typeof(Color),typeof(int));
    harmony=new Harmony(Owner);
    harmony.Patch(Need(typeof(UnitGO),"Attack",typeof(void),typeof(UnitGO)),prefix:Hook(nameof(BeforeShot)),postfix:Hook(nameof(AfterShot)));
    harmony.Patch(Need(typeof(ModStore),"Strain",typeof(int),typeof(int)),postfix:Hook(nameof(EffectiveStrain)));
    harmony.Patch(bar,prefix:Hook(nameof(BeforeBar)));
    harmony.Patch(Need(marks,"Report",typeof(string),typeof(Unit),typeof(Formation)),postfix:Hook(nameof(AfterReport)));
    harmony.Patch(Need(typeof(UIManager),"Update",typeof(void)),postfix:Hook(nameof(EnemyMarks)));
    Debug.Log("[HSN Line Pressure] Hooks registered for the two Columbia starts.");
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
   try {if(Active()!=null&&!string.IsNullOrEmpty(__result)&&Infantry(__0)!=null&&Buckle(__0))__result+=" · Buckled seam";}
   catch(Exception e){Note(e);}
  }
  static bool BeforeBar(UnitGO __0,Vector3 __1,float __2,float __3,float __4,Color __5,int __6){
   if(redraw||(__6!=10&&__6!=11)||Math.Abs(__3-(__6==10?1.48f:1.33f))>.002f)return true;
   try{
    var m=Active();var u=__0?.unit;if(m==null||!Visible(u)||Infantry(u)==null)return true;
    Vector3 pos=__0.tileGO.transform.position;
    Vector3 wanted=2*__1-pos;
    Unit other=null;
    foreach(var candidate in u.OwnerPlayer.ListOfUnits){
     if(candidate==u||!Visible(candidate)||Infantry(candidate)==null)continue;
     var q=candidate.unitGO.tileGO.transform.position;
     if(Math.Abs(q.x-wanted.x)<.03f&&Math.Abs(q.y-wanted.y)<.03f){other=candidate;break;}
    }
    if(other==null)return true;
    int state=Pressure.Seam(true,ModStore.Strain(u.ID),ModStore.Strain(other.ID));
    if(state==0)return true;
    var along=Quaternion.Euler(0,0,__2)*Vector3.right;
    float step=state==2?.52f:.46f;
    float w=state==2?.34f:.25f;
    var color=__6==10?Shade:(state==2?Buckled:Brass);
    redraw=true;
    try{
     if(state==1)Bar(__0,__1,__2,w,__4,color,__6);
     Bar(__0,__1+along*step,__2,w,__4,color,__6);
     Bar(__0,__1-along*step,__2,w,__4,color,__6);
    }finally{redraw=false;}
    return false;
   }catch(Exception e){Note(e);return true;}
  }
  static void Bar(UnitGO g,Vector3 p,float angle,float w,float h,Color c,int layer)=>bar.Invoke(null,new object[]{g,p,angle,w,h,c,layer});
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
       var step=v.normalized*(grade==2?.52f:.46f);
       var c=grade==2?Buckled:Brass;
       Mark(ref used,a,mid+step,v,c);
       if(grade==1)Mark(ref used,a,mid,v,c);
       Mark(ref used,a,mid-step,v,c);
      }
     }
    }
   }catch(Exception e){used=0;Note(e);}
   finally{for(int i=used;i<EnemyInk.Count;i++)if(EnemyInk[i]!=null)EnemyInk[i].enabled=false;}
  }
  static void Mark(ref int used,Unit a,Vector3 p,Vector3 v,Color c){
   if(ink==null){
    pixel=new Texture2D(1,1,TextureFormat.RGBA32,false);pixel.SetPixel(0,0,Color.white);pixel.Apply();
    ink=Sprite.Create(pixel,new Rect(0,0,1,1),new Vector2(.5f,.5f),1f);
   }
   if(used==EnemyInk.Count)EnemyInk.Add(null);
   if(EnemyInk[used]==null){var obj=new GameObject("ANA observed stressed seam");var spr=obj.AddComponent<SpriteRenderer>();spr.sprite=ink;EnemyInk[used]=spr;}
   var r=EnemyInk[used++];
   r.transform.position=p;r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
   r.transform.localScale=new Vector3(.30f,.19f,1f);
   r.sortingLayerID=a.unitGO.unitSprite.sortingLayerID;r.sortingOrder=a.unitGO.unitSprite.sortingOrder+11;
   r.color=c;r.enabled=true;
  }
  static void ClearInk(){
   foreach(var r in EnemyInk)if(r!=null)UObj.Destroy(r.gameObject);
   EnemyInk.Clear();if(ink!=null)UObj.Destroy(ink);if(pixel!=null)UObj.Destroy(pixel);ink=null;pixel=null;inkMap=null;
  }
 }
}
