using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field {
    // A selected friendly piece alone receives the gold facing chevron
    // and a thin command relationship. These objects have no colliders.
    internal sealed class MapMarks {
        const string Id="ana.hexofsteel.brotherton.field.marks.1";
        Harmony harmony;
        static FieldSettings settings;
        static Sprite arrow, dash;
        static Texture2D arrowTexture,dashTexture;
        static SpriteRenderer front;
        static readonly List<SpriteRenderer> links=new List<SpriteRenderer>();
        static bool failed;
        public void Start(FieldSettings s) {
            try {
                var hook=AccessTools.Method(typeof(UIManager),"Update",Type.EmptyTypes);
                if(hook==null||hook.ReturnType!=typeof(void)) {
                    ModStore.Note("Selection marks unavailable; native selection kept.");return;
                }
                settings=s;failed=false;
                harmony=new Harmony(Id);
                harmony.Patch(hook,postfix:new HarmonyMethod(typeof(MapMarks),nameof(AfterUpdate)));
            } catch(Exception e){Stop();ModStore.Note("Selection marks not armed: "+e.Message);}
        }
        public void Stop(){
            if(harmony!=null){harmony.UnpatchAll(Id);harmony=null;}
            settings=null;DestroyAll();
        }
        static void Hide() {
            if(front!=null)front.enabled=false;
            foreach(var r in links)if(r!=null)r.enabled=false;
        }
        static void DestroyAll() {
            if(front!=null)UnityEngine.Object.Destroy(front.gameObject);
            front=null;
            foreach(var r in links)if(r!=null)UnityEngine.Object.Destroy(r.gameObject);
            links.Clear();
            if(arrow!=null)UnityEngine.Object.Destroy(arrow);
            if(dash!=null)UnityEngine.Object.Destroy(dash);
            if(arrowTexture!=null)UnityEngine.Object.Destroy(arrowTexture);
            if(dashTexture!=null)UnityEngine.Object.Destroy(dashTexture);
            arrow=dash=null;arrowTexture=dashTexture=null;
        }
        static Sprite MakeArrow() {
            const int n=64;
            arrowTexture=new Texture2D(n,n,TextureFormat.RGBA32,false);
            var p=new Color32[n*n];
            // Open chevron, not a second counter or unit silhouette.
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float nx=Math.Abs(x-31.5f)/31.5f,ny=y/63f;
                float ink=Math.Abs(ny-(.82f-.62f*nx));
                byte alpha=ink<.08f&&nx<.91f?(byte)255:(byte)0;
                p[y*n+x]=new Color32(255,255,255,alpha);
            }
            arrowTexture.SetPixels32(p);arrowTexture.Apply(false,true);
            arrowTexture.filterMode=FilterMode.Bilinear;
            return Sprite.Create(arrowTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),40f);
        }
        static Sprite MakeDash(){
            dashTexture=new Texture2D(1,1,TextureFormat.RGBA32,false);
            dashTexture.SetPixel(0,0,Color.white);dashTexture.Apply(false,true);
            return Sprite.Create(dashTexture,new Rect(0,0,1,1),new Vector2(.5f,.5f),1f);
        }
        static SpriteRenderer Renderer(string name,Sprite sprite) {
            var obj=new GameObject(name);var r=obj.AddComponent<SpriteRenderer>();
            r.sprite=sprite;r.enabled=false;return r;
        }
        static bool OwnVisible(UnitGO go) {
            return go!=null&&go.unit!=null&&!go.unit.IsDead&&!go.unit.IsReserve&&
                go.tileGO!=null&&!go.tileGO.isInFogOfWar&&go.unitSprite!=null&&
                go.unitSprite.enabled&&go.unitSprite.color.a>.05f&&
                TurnManager.humanPlayer!=null&&ReferenceEquals(go.unit.OwnerPlayer,TurnManager.humanPlayer);
        }
        static void AfterUpdate(){
            if(failed)return;
            try {
                Hide();
                if(settings==null||Board.Active()==null||UIManager.isUIOpen||UIManager.isNATO||
                    TurnManager.humanPlayer==null||!ReferenceEquals(TurnManager.humanPlayer,TurnManager.currPlayer))return;
                UnitGO go=MapGO.selectedUnitGO;
                if(!OwnVisible(go))return;
                Formation f=Board.FormationOf(go.unit);
                if(f==null||f.IsCommand)return;
                Tile t=go.tileGO.tile;if(t==null)return;
                double dx,dy;
                Vector3 centre=go.tileGO.transform.position;
                centre.z=go.unitSprite.transform.position.z;
                if(MarkGeometry.Direction(t.PosX,t.PosY,Board.Bearing(go.unit),out dx,out dy)){
                    if(arrow==null)arrow=MakeArrow();
                    if(front==null)front=Renderer("Brotherton selected front",arrow);
                    var v=new Vector3((float)dx,(float)dy,0);
                    front.transform.position=centre+v*2.20f;
                    front.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg-90f);
                    front.sortingLayerID=go.unitSprite.sortingLayerID;front.sortingOrder=go.unitSprite.sortingOrder+2;
                    front.color=new Color(.99f,.82f,.40f,.95f);front.enabled=true;
                }
                if(!settings.DoCommand||f.Parent==null)return;
                UnitGO hq=null;
                foreach(Unit u in go.unit.OwnerPlayer.ListOfUnits){
                    Formation parent=Board.FormationOf(u);
                    if(parent!=null&&parent.Key==f.Parent&&OwnVisible(u.unitGO)&&u.IsCommander&&
                        u.MaxHP>0&&2L*u.CurrHP>=u.MaxHP&&!u.IsTrain&&!u.IsOnBoat){hq=u.unitGO;break;}
                }
                if(hq==null)return;
                var h=hq.tileGO.tile;if(h==null)return;
                Vector3 end=hq.tileGO.transform.position;end.z=centre.z;
                Vector3 offset=end-centre;float length=offset.magnitude;
                if(length<=4.8f)return;
                Vector3 direction=offset/length;
                int distance=HexGrid.Distance(t.PosX,t.PosY,h.PosX,h.PosY);
                Color ink=distance<=settings.CommandRules.Reach
                    ?new Color(.78f,.88f,.67f,.72f):new Color(.98f,.61f,.34f,.82f);
                if(dash==null)dash=MakeDash();
                // Clip the relation line away from the counters. It is not a path.
                float available=length-4.4f;
                int count=Math.Min(32,Math.Max(1,(int)(available/.75f)));
                for(int i=0;i<count;i++){
                    while(links.Count<=i)links.Add(Renderer("Brotherton command link",dash));
                    if(links[i]==null)links[i]=Renderer("Brotherton command link",dash);
                    var r=links[i];r.transform.position=centre+direction*(2.2f+(i+.5f)*available/count);
                    r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                    r.transform.localScale=new Vector3(Math.Min(.48f,available/count*.7f),.085f,1f);
                    r.sortingLayerID=go.unitSprite.sortingLayerID;r.sortingOrder=go.unitSprite.sortingOrder-1;
                    r.color=ink;r.enabled=true;
                }
            }catch(Exception e){failed=true;DestroyAll();ModStore.Note("Selection marks disabled: "+e.Message);}
        }
    }
}
