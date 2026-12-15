using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field {
    // v0.2 candidate: presentation only. Add to the exact v0.1.1 Field runtime;
    // call Start/Stop alongside MapMarks. Existing command/supply lines remain.
    internal sealed class BattleLineMarks {
        const string Id="ana.hexofsteel.brotherton.battleline.visual.1";
        Harmony harmony;
        static FieldSettings settings;
        static Sprite ink;
        static Texture2D texture;
        static readonly List<SpriteRenderer> pool=new List<SpriteRenderer>();
        static int used;
        static bool failed;
        static readonly Color Front=new Color(.98f,.91f,.72f,.98f);
        static readonly Color Flank=new Color(.97f,.67f,.27f,.88f);
        static readonly Color Rear=new Color(.78f,.28f,.20f,.88f);
        static readonly Color Shadow=new Color(.14f,.12f,.09f,.86f);

        public void Start(FieldSettings s) {
            if(harmony!=null)return;
            try {
                var hook=AccessTools.Method(typeof(UIManager),"Update",Type.EmptyTypes);
                if(hook==null||hook.ReturnType!=typeof(void))throw new MissingMethodException("UIManager.Update");
                settings=s;failed=false;
                harmony=new Harmony(Id);
                harmony.Patch(hook,postfix:new HarmonyMethod(typeof(BattleLineMarks),nameof(AfterUpdate)));
            }catch(Exception e){Stop();ModStore.Note("Battle line display unavailable: "+e.Message);}
        }
        public void Stop() {
            if(harmony!=null){harmony.UnpatchAll(Id);harmony=null;}
            settings=null;Clear();
        }
        static void Clear() {
            foreach(var r in pool)if(r!=null)UnityEngine.Object.Destroy(r.gameObject);
            pool.Clear();used=0;
            if(ink!=null)UnityEngine.Object.Destroy(ink);
            if(texture!=null)UnityEngine.Object.Destroy(texture);
            ink=null;texture=null;
        }
        static void Finish() {
            for(int i=used;i<pool.Count;i++)if(pool[i]!=null)pool[i].enabled=false;
        }
        static bool LocalClash() {
            var map=Board.Active();
            return map!=null && (map.ScenarioName=="ANA - Clash of Corps 1863 - Confederate" ||
                                 map.ScenarioName=="ANA - Clash of Corps 1863 - Union");
        }
        static bool Own(UnitGO go) {
            return go!=null&&go.unit!=null&&!go.unit.IsDead&&!go.unit.IsReserve&&
                !go.unit.IsTrain&&!go.unit.IsOnBoat&&go.tileGO!=null&&go.tileGO.tile!=null&&
                !go.tileGO.isInFogOfWar&&go.unitSprite!=null&&go.unitSprite.enabled&&
                go.unitSprite.color.a>.05f&&TurnManager.humanPlayer!=null&&
                ReferenceEquals(go.unit.OwnerPlayer,TurnManager.humanPlayer);
        }
        static SpriteRenderer Next() {
            if(ink==null) {
                texture=new Texture2D(1,1,TextureFormat.RGBA32,false);
                texture.SetPixel(0,0,Color.white);texture.Apply(false,true);
                ink=Sprite.Create(texture,new Rect(0,0,1,1),new Vector2(.5f,.5f),1f);
            }
            if(used==pool.Count)pool.Add(null);
            if(pool[used]==null) {
                var obj=new GameObject("Clash of Corps field mark");
                pool[used]=obj.AddComponent<SpriteRenderer>();
                pool[used].sprite=ink;
            }
            return pool[used++];
        }
        static void Segment(UnitGO go,Vector3 a,Vector3 b,float width,Color color,int layer) {
            var delta=b-a;
            if(delta.sqrMagnitude<.00001f)return;
            var r=Next();
            r.transform.position=(a+b)*.5f;
            r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            r.transform.localScale=new Vector3(delta.magnitude,width,1);
            r.sortingLayerID=go.unitSprite.sortingLayerID;
            r.sortingOrder=go.unitSprite.sortingOrder+layer;
            r.color=color;r.enabled=true;
        }
        static Vector3 Centre(UnitGO go) {
            var p=go.tileGO.transform.position;p.z=go.unitSprite.transform.position.z;return p;
        }
        static bool Direction(UnitGO go,int bearing,out Vector3 v) {
            double dx,dy;var t=go.tileGO.tile;
            bool ok=MarkGeometry.Direction(t.PosX,t.PosY,bearing,out dx,out dy);
            v=new Vector3((float)dx,(float)dy,0);return ok;
        }
        static void Edge(UnitGO go,int face,int offset,bool emphasized) {
            Vector3 normal;
            if(!Direction(go,face*2,out normal))return;
            Vector3 tangent=new Vector3(-normal.y,normal.x,0);
            Vector3 mid=Centre(go)+normal*2.43f;
            Color color=offset<=1?Front:offset<=3?Flank:Rear;
            if(!emphasized)color.a=.55f;
            // Front continuous; flanks broken; rear short ticks. Color is not
            // the only signal. Keep the marks off the printed unit face.
            int count=offset<=1?1:offset<=3?2:3;
            float half=offset<=1?1.06f:.93f;
            for(int i=0;i<count;i++){
                float span=2*half/count;
                float start=-half+i*span+.07f;
                float end=-half+(i+1)*span-(count==1?.07f:.20f);
                var a=mid+tangent*start;var b=mid+tangent*end;
                Segment(go,a,b,.16f,Shadow,2);
                Segment(go,a,b,offset<=1?.105f:.075f,color,3);
            }
        }
        static Color StrainInk(int band) {
            if(band==0)return new Color(.63f,.78f,.45f,1);
            if(band==1)return new Color(.79f,.77f,.38f,1);
            if(band==2)return new Color(.90f,.59f,.24f,1);
            return new Color(.81f,.31f,.24f,1);
        }
        static void Readiness(UnitGO go,bool emphasized) {
            // Native HP/ammo/morale untouched. Four small pips represent
            // remaining readiness bands, NOT a second fatigue ledger.
            if(!settings.DoCohesion||!ModStore.Available)return;
            int band=Cohesion.Band(ModStore.Strain(go.unit.ID));
            // Compact strip within the lower counter edge. Position using actual
            // sprite bounds; the source sprite stays untouched.
            var b=go.unitSprite.bounds;
            var mid=new Vector3(b.center.x,b.min.y+.13f,b.center.z);
            float step=Mathf.Min(.26f,b.size.x*.07f);
            float alpha=emphasized?1f:.68f;
            for(int i=0;i<4;i++){
                var a=mid+Vector3.right*((i-1.5f)*step-step*.34f);
                var z=mid+Vector3.right*((i-1.5f)*step+step*.34f);
                var color=i<4-band?StrainInk(band):new Color(.22f,.22f,.20f,1);
                color.a=alpha;
                Segment(go,a,z,.17f,Shadow,4);Segment(go,a,z,.11f,color,5);
            }
        }
        static void AfterUpdate() {
            if(failed)return;
            used=0;
            try {
                if(settings==null||!LocalClash()||UIManager.isUIOpen||UIManager.isNATO||
                    TurnManager.humanPlayer==null||!ReferenceEquals(TurnManager.humanPlayer,TurnManager.currPlayer))return;
                var selected=MapGO.selectedUnitGO;
                Formation chosen=Own(selected)?Board.FormationOf(selected.unit):null;
                string focus=chosen==null?null:chosen.IsCommand?chosen.Key:chosen.Parent;
                var owner=TurnManager.humanPlayer;
                foreach(Unit u in owner.ListOfUnits){
                    if(u==null||!Own(u.unitGO))continue;
                    var go=u.unitGO;var f=Board.FormationOf(u);
                    if(f==null||f.IsCommand)continue;
                    bool emphasized=chosen!=null&&(chosen.Role==FieldRole.Army||f.Parent==focus);
                    bool single=ReferenceEquals(go,selected);
                    int bearing=Board.Bearing(u);
                    for(int face=0;face<6;face++){
                        int offset=Arc.OffsetFromBearing(bearing,face);
                        if(offset==Arc.Unknown)continue;
                        // All fronts stay visible. Full threat arc appears only
                        // on the selected brigade, not on every counter.
                        if(single||offset<=1)Edge(go,face,offset,emphasized||single);
                    }
                    Readiness(go,emphasized||single);
                }
            }catch(Exception e){failed=true;Clear();ModStore.Note("Battle line display disabled: "+e.Message);}
            finally{Finish();}
        }
    }
}
