using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using GatesOfGeorgia.Field;

// Additive native presentation plug-in. References the exact Clash 0.1.1 DLL.
// No changes to combat, facing, orders, save data or native supply/command lines.
public sealed class BattleLineVisualMod : GameModification {
    const string Id="ana.clash.battleline.visual.1";
    const string CohesionId="ana.hexofsteel.clash.field.cohesion.1";
    const string FacingId="ana.hexofsteel.clash.field.facing.1";
    Harmony harmony;
    static bool failed, fronts, readiness, continuity;
    static Sprite ink;
    static Texture2D texture;
    static readonly List<SpriteRenderer> pool=new List<SpriteRenderer>();
    static readonly List<Piece> pieces=new List<Piece>();
    static int used;
    static readonly Color Front=new Color(.98f,.91f,.72f,.98f);
    static readonly Color Flank=new Color(.97f,.67f,.27f,.88f);
    static readonly Color Rear=new Color(.78f,.28f,.20f,.88f);
    static readonly Color Shadow=new Color(.14f,.12f,.09f,.88f);
    sealed class Piece {
        public UnitGO Go; public Formation Formation; public int Bearing; public bool Measured; public bool Focus; public bool Selected;
    }
    public BattleLineVisualMod(Mod mod):base(mod){}
    public override void OnModInitialization(Mod mod) {
        if(harmony!=null)return;
        try {
            string dir=mod==null?null:mod.InstallLocation;
            fronts=!Disabled(dir,"HideBattleLineFronts.option");
            readiness=!Disabled(dir,"HideBattleLineReadiness.option");
            continuity=!Disabled(dir,"HideBattleLineContinuity.option");
            if(Disabled(dir,"HideFieldMarks.option")) fronts=readiness=continuity=false;
            if(!fronts&&!readiness&&!continuity)return;
            var hook=AccessTools.Method(typeof(UIManager),"Update",Type.EmptyTypes);
            if(hook==null||hook.ReturnType!=typeof(void))throw new MissingMethodException("UIManager.Update");
            failed=false;harmony=new Harmony(Id);
            harmony.Patch(hook,postfix:new HarmonyMethod(typeof(BattleLineVisualMod),"AfterUpdate"){priority=Priority.Last});
            Debug.Log("Clash Battle Line: read-only visual candidate armed.");
        } catch(Exception e){OnModUnloaded();Debug.Log("Clash Battle Line not armed: "+e.Message);}
    }
    static bool Disabled(string dir,string name){return !String.IsNullOrEmpty(dir)&&File.Exists(Path.Combine(dir,name));}
    public override void OnModUnloaded(){
        if(harmony!=null){harmony.UnpatchAll(Id);harmony=null;}
        Clear();
    }
    static void Clear(){
        foreach(var r in pool)if(r!=null)UnityEngine.Object.Destroy(r.gameObject);
        pool.Clear();pieces.Clear();used=0;
        if(ink!=null)UnityEngine.Object.Destroy(ink);
        if(texture!=null)UnityEngine.Object.Destroy(texture);
        ink=null;texture=null;
    }
    static void Finish(){for(int i=used;i<pool.Count;i++)if(pool[i]!=null)pool[i].enabled=false;}
    static bool Armed(System.Reflection.MethodBase method,string owner){
        if(method==null)return false;
        var p=Harmony.GetPatchInfo(method);
        if(p==null)return false;
        foreach(string id in p.Owners)if(id==owner)return true;
        return false;
    }
    static bool LocalClash(){
        var map=Board.Active();
        return map!=null&&(map.ScenarioName=="ANA - Clash of Corps 1863 - Confederate"||map.ScenarioName=="ANA - Clash of Corps 1863 - Union");
    }
    static bool Own(UnitGO go){
        return go!=null&&go.unit!=null&&!go.unit.IsDead&&!go.unit.IsReserve&&!go.unit.IsTrain&&!go.unit.IsOnBoat&&
            go.tileGO!=null&&go.tileGO.tile!=null&&!go.tileGO.isInFogOfWar&&go.unitSprite!=null&&go.unitSprite.enabled&&
            go.unitSprite.color.a>.05f&&TurnManager.humanPlayer!=null&&ReferenceEquals(go.unit.OwnerPlayer,TurnManager.humanPlayer);
    }
    static SpriteRenderer Next(){
        if(ink==null){
            texture=new Texture2D(1,1,TextureFormat.RGBA32,false);
            texture.SetPixel(0,0,Color.white);texture.Apply(false,true);
            ink=Sprite.Create(texture,new Rect(0,0,1,1),new Vector2(.5f,.5f),1f);
        }
        if(used==pool.Count)pool.Add(null);
        if(pool[used]==null){var obj=new GameObject("Clash Battle Line mark");pool[used]=obj.AddComponent<SpriteRenderer>();pool[used].sprite=ink;}
        return pool[used++];
    }
    static void Segment(UnitGO go,Vector3 a,Vector3 b,float width,Color color,int layer){
        var delta=b-a;if(delta.sqrMagnitude<.00001f)return;
        var r=Next();r.transform.position=(a+b)*.5f;
        r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        r.transform.localScale=new Vector3(delta.magnitude,width,1);
        r.sortingLayerID=go.unitSprite.sortingLayerID;r.sortingOrder=go.unitSprite.sortingOrder+layer;
        r.color=color;r.enabled=true;
    }
    static Vector3 Centre(UnitGO go){var p=go.tileGO.transform.position;p.z=go.unitSprite.transform.position.z;return p;}
    static bool Direction(UnitGO go,int bearing,out Vector3 v){
        double x,y;var t=go.tileGO.tile;bool ok=MarkGeometry.Direction(t.PosX,t.PosY,bearing,out x,out y);
        v=new Vector3((float)x,(float)y,0);return ok;
    }
    static void Edge(Piece p,int face,int offset){
        Vector3 n;if(!Direction(p.Go,face*2,out n))return;
        var tangent=new Vector3(-n.y,n.x,0);var mid=Centre(p.Go)+n*2.43f;
        Color color=offset<=1?Front:offset<=3?Flank:Rear;
        if(!p.Focus&&!p.Selected)color.a=.56f;
        // Measured front is continuous. An assumed bearing has a broken front.
        int count=offset<=1?(p.Measured?1:2):offset<=3?2:3;
        float half=offset<=1?1.06f:.93f;
        for(int i=0;i<count;i++){
            float span=2*half/count,start=-half+i*span+.07f,end=-half+(i+1)*span-(count==1?.07f:.20f);
            var a=mid+tangent*start;var b=mid+tangent*end;
            Segment(p.Go,a,b,.16f,Shadow,2);Segment(p.Go,a,b,offset<=1?.105f:.075f,color,3);
        }
    }
    static Color StrainInk(int band){
        if(band==0)return new Color(.63f,.78f,.45f,1);
        if(band==1)return new Color(.79f,.77f,.38f,1);
        if(band==2)return new Color(.90f,.59f,.24f,1);
        return new Color(.81f,.31f,.24f,1);
    }
    static void Readiness(Piece p){
        int band=Cohesion.Band(ModStore.Strain(p.Go.unit.ID));
        // Four readiness pips: number lit is inverse of strain band. The
        // numeric strain and label remain in the original friendly hover.
        var b=p.Go.unitSprite.bounds;var mid=new Vector3(b.center.x,b.min.y+.13f,b.center.z);
        float step=Mathf.Min(.29f,b.size.x*.075f);
        for(int i=0;i<4;i++){
            var a=mid+Vector3.right*((i-1.5f)*step-step*.34f);var z=mid+Vector3.right*((i-1.5f)*step+step*.34f);
            var color=i<4-band?StrainInk(band):new Color(.22f,.22f,.20f,1);color.a=p.Focus||p.Selected?1f:.74f;
            Segment(p.Go,a,z,.17f,Shadow,4);Segment(p.Go,a,z,.11f,color,5);
        }
    }
    static bool Lateral(int off){return off>=2&&off<=4;}
    static int Separation(int a,int b){int d=Math.Abs(a-b);return Math.Min(d,12-d);}
    static void Continuity(Piece a,Piece b){
        // A visual alignment hint only: same division, infantry, adjacent,
        // measured compatible bearings, lateral neighbor on both ends.
        if(!a.Focus||!b.Focus||!a.Measured||!b.Measured||a.Formation.Parent==null||a.Formation.Parent!=b.Formation.Parent||
           a.Formation.Role!=FieldRole.Division||b.Formation.Role!=FieldRole.Division||
           a.Go.unit.FilterType!="FilterInfantry"||b.Go.unit.FilterType!="FilterInfantry"||Separation(a.Bearing,b.Bearing)>1)return;
        var x=a.Go.tileGO.tile;var y=b.Go.tileGO.tile;
        int face=HexGrid.AdjacentFace(x.PosX,x.PosY,y.PosX,y.PosY);
        if(face<0||!Lateral(Arc.OffsetFromBearing(a.Bearing,face))||!Lateral(Arc.OffsetFromBearing(b.Bearing,(face+3)%6)))return;
        Vector3 an,bn;if(!Direction(a.Go,a.Bearing,out an)||!Direction(b.Go,b.Bearing,out bn))return;
        var ac=Centre(a.Go)+an*2.20f;var bc=Centre(b.Go)+bn*2.20f;bc.z=ac.z;
        var delta=bc-ac;if(delta.magnitude<2.1f)return;
        // Dotted bridge between fronts, not a new command/supply line.
        var d=delta.normalized;var lo=ac+d*1.08f;var hi=bc-d*1.08f;
        var gap=hi-lo;if(Vector3.Dot(gap,d)<=0)return;
        var m=(lo+hi)*.5f;
        Segment(a.Go,m-d*.19f,m+d*.19f,.12f,Shadow,1);
        Segment(a.Go,m-d*.17f,m+d*.17f,.075f,new Color(.96f,.87f,.62f,.87f),2);
    }
    static void AfterUpdate(){
        if(failed)return;used=0;pieces.Clear();
        try{
            if(!LocalClash()||UIManager.isUIOpen||UIManager.isNATO||TurnManager.humanPlayer==null||!ReferenceEquals(TurnManager.humanPlayer,TurnManager.currPlayer))return;
            bool haveFacing=(fronts||continuity)&&Board.Rules!=null&&(Board.Rules.Flag("module_flank")||Board.Rules.Flag("module_works"))&&
                Armed(AccessTools.Method(typeof(UnitGO),"RotateUnit",new[]{typeof(TileGO),typeof(TileGO)}),FacingId);
            bool haveStrain=readiness&&ModStore.Available&&Armed(AccessTools.Method(typeof(Unit),"NextTurn",Type.EmptyTypes),CohesionId)&&
                Armed(AccessTools.Method(typeof(Unit),"ApplyMoraleDamageModifier",new[]{typeof(BattleContext)}),CohesionId);
            if(!haveFacing&&!haveStrain)return;
            var selection=MapGO.selectedUnitGO;Formation chosen=Own(selection)?Board.FormationOf(selection.unit):null;
            string focus=chosen==null?null:chosen.IsCommand?chosen.Key:chosen.Parent;
            int[] observed=haveFacing&&ModStore.Available?ModStore.Faces():null;
            foreach(Unit u in TurnManager.humanPlayer.ListOfUnits){
                if(u==null||!Own(u.unitGO))continue;var go=u.unitGO;var f=Board.FormationOf(u);
                if(f==null||f.IsCommand)continue;
                var p=new Piece{Go=go,Formation=f,Selected=ReferenceEquals(go,selection),Focus=chosen!=null&&(chosen.Role==FieldRole.Army||f.Parent==focus),Bearing=haveFacing?Board.Bearing(u):Arc.Unknown};
                if(haveFacing){int r=Board.RotationIndex(u.FacingRotation);p.Measured=observed!=null&&r>=0&&r<observed.Length&&observed[r]>=0;}
                if(fronts&&p.Bearing>=0&&p.Bearing<12)for(int face=0;face<6;face++){
                    int off=Arc.OffsetFromBearing(p.Bearing,face);if(off!=Arc.Unknown&&(p.Selected||off<=1))Edge(p,face,off);
                }
                if(haveStrain)Readiness(p);
                if(p.Bearing>=0&&p.Bearing<12)pieces.Add(p);
            }
            if(fronts&&continuity)for(int i=0;i<pieces.Count;i++)for(int j=i+1;j<pieces.Count;j++)Continuity(pieces[i],pieces[j]);
        }catch(Exception e){failed=true;Clear();Debug.Log("Clash Battle Line disabled: "+e.Message);}
        finally{Finish();}
    }
}
