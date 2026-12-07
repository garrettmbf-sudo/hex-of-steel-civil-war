using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

public sealed partial class LandscapeMod
{
    static readonly Dictionary<UnitGO,SpriteRenderer> footings=new Dictionary<UnitGO,SpriteRenderer>();
    static Sprite footing;
    static Texture2D footingTexture;
    static bool fieldFailed;
    static UnitGO lastUnit;
    static Tile lastGround;
    static float lastReadout;

    static readonly Dictionary<string,string> displayNames=new Dictionary<string,string>(StringComparer.Ordinal) {
        {"ANA King Brigade [baird-2]","John H. King’s Brigade"},
        {"ANA King Brigade [reynolds-2]","Edward A. King’s Brigade"},
        {"ANA Beatty Brigade [negley-1]","John Beatty’s Brigade"},
        {"ANA Beatty (Samuel) Brigade [vancleve-1]","Samuel Beatty’s Brigade"},
        {"ANA Wood Brigade [cleburne-1]","S. A. M. Wood’s Brigade"},
        {"ANA Law Brigade [hood-1]","Law’s Alabama Brigade"},
        {"ANA Robertson Brigade [hood-2]","Robertson’s Texas Brigade"},
        {"ANA Battery E, 1st Ohio [wood-battery]","8th Indiana Light Battery"},
        {"ANA Fenner’s Louisiana Battery [stewart-battery]","Eufaula Artillery (Alabama Battery)"},
    };
    public static string DisplayName(string key) {
        if(key==null||!key.StartsWith("ANA ",StringComparison.Ordinal))return key;
        if(displayNames.TryGetValue(key,out var value))return value;
        int split=key.LastIndexOf(" [",StringComparison.Ordinal);
        return split>4&&key.EndsWith("]",StringComparison.Ordinal)?key.Substring(4,split-4):key;
    }
    public static string GroundName(string key,string kind,bool bridge,bool destroyed) {
        if(bridge||destroyed)return destroyed?"Bridge out":"Timber crossing";
        if(key?.StartsWith("ANA Woodland Road",StringComparison.Ordinal)==true)return "Woodland road";
        switch(kind) {
            case "Road":return "Road";
            case "Forest":return "Woods";
            case "Hill":return "Ridge";
            case "River":return "Creek";
            case "Plain":return "Open ground";
            default:return kind??"Ground";
        }
    }
    void InstallFieldHooks(Harmony h) {
        fieldFailed=false;
        InstallTerrainLens(h);
        Install(h,typeof(Unit),"GetUnitName",typeof(string),nameof(NameReturn));
        Install(h,typeof(UnitGO),"SelectUnit",typeof(void),nameof(SelectedGround),typeof(bool));
        Install(h,typeof(UnitGO),"UpdateCounter",typeof(void),nameof(CounterFooting));
    }
    static void Install(Harmony h,Type type,string target,Type result,string post,params Type[] args) {
        var m=AccessTools.Method(type,target,args);
        if(m?.ReturnType==result)h.Patch(m,postfix:new HarmonyMethod(typeof(LandscapeMod),post));
        else Log("Presentation hook unavailable: "+target);
    }
    static void NameReturn(Unit __instance,ref string __result) {
        if(__instance==null||__result!=__instance.Name||!LocalBoard())return;
        __result=DisplayName(__result);
    }
    public static int SurveyHeight(int x,int y) => x<0||y<0||x>=Cols||y>=Rows
        ?0:GroundElevation[x*Rows+y];
    static void SelectedGround(UnitGO __instance) {
        if(!LocalBoard()||__instance==null||__instance!=MapGO.selectedUnitGO||
           __instance.tileGO?.isInFogOfWar!=false||TurnManager.humanPlayer==null||
           __instance.unit?.OwnerPlayer==null||
           !TurnManager.humanPlayer.IsAlliedWith(__instance.unit.OwnerPlayer))return;
        var t=__instance.tileGO.tile;if(t==null)return;
        if(lastUnit==__instance&&ReferenceEquals(lastGround,t)&&Time.unscaledTime-lastReadout<2f)return;
        lastUnit=__instance;lastGround=t;lastReadout=Time.unscaledTime;
        var where=GroundName(t.Name,t.Type,t.Bridge,t.IsBridgeDestroyed);
        string details=t.IsBridgeDestroyed?"Bridge destroyed":
            $"{t.MPCost} base move cost"+(t.DamageModificator==0?"":$" · terrain protection {t.DamageModificator}");
        int elevation=SurveyHeight(t.PosX,t.PosY);
        if(elevation>0)details+=$" · {elevation} ft terrain";
        string place=LandmarkAt(t.PosX,t.PosY), road=RoadAt(t.PosX,t.PosY);
        var location=(place??road);
        if(location!=null) where=location+" · "+where;
        UIManager.ShowMessage($"{__instance.unit.GetUnitName()}  |  {where} · {details}",3.8f);
    }
    static void CounterFooting(UnitGO __instance) {
        if(fieldFailed||!LocalBoard()||__instance==null)return;
        var gun=__instance.unit;
        var r=__instance.unitSprite;
        if(gun?.Name?.StartsWith("ANA ",StringComparison.Ordinal)!=true||r==null)return;
        bool visible=!gun.IsDead&&__instance.tileGO?.isInFogOfWar==false&&r.color.a>.05f;
        try {
            if(!footings.TryGetValue(__instance,out var f)) {
                if(!visible)return;
                if(footing==null)MakeFooting();
                var o=new GameObject("ANA counter ground contact");
                o.transform.SetParent(__instance.transform,false);
                o.transform.localPosition=new Vector3(0,-.65f,.065f);
                f=o.AddComponent<SpriteRenderer>();f.sprite=footing;
                f.sortingLayerID=r.sortingLayerID;f.sortingOrder=r.sortingOrder-1;
                footings.Add(__instance,f);
                if(footings.Count>110){
                    var stale=new List<UnitGO>();
                    foreach(var u in footings.Keys)if(u==null)stale.Add(u);
                    foreach(var u in stale)footings.Remove(u);
                }
            }
            if(f==null)return;
            f.enabled=visible;
            if(visible) {
                var tile=__instance.tileGO.tile;
                bool woods=tile!=null&&(tile.Type=="Forest"||tile.Name?.StartsWith("ANA Woodland Road",StringComparison.Ordinal)==true);
                f.color=woods?new Color(.12f,.17f,.10f,r.color.a*.92f):
                    new Color(.26f,.19f,.12f,r.color.a*.85f);
            }
        } catch(Exception e) {
            fieldFailed=true;ClearFieldHooks();Log("Ground-contact shading disabled: "+e.Message);
        }
    }
    static void MakeFooting() {
        int w=96,h=40;var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float a=(x+.5f-w*.5f)/(w*.5f),b=(y+.5f-h*.5f)/(h*.5f);
            float opacity=Math.Max(0,1-a*a-b*b);
            pixels[y*w+x]=new Color32(255,255,255,(byte)(opacity*opacity*105));
        }
        footingTexture=new Texture2D(w,h,TextureFormat.RGBA32,false);
        footingTexture.SetPixels32(pixels);footingTexture.Apply(false,true);
        footing=Sprite.Create(footingTexture,new Rect(0,0,w,h),new Vector2(.5f,.5f),31f);
    }
    static void ClearFieldHooks() {
        foreach(var s in footings.Values)if(s!=null)UnityEngine.Object.Destroy(s.gameObject);
        footings.Clear();
        if(footing!=null)UnityEngine.Object.Destroy(footing);
        if(footingTexture!=null)UnityEngine.Object.Destroy(footingTexture);
        footing=null;footingTexture=null;lastUnit=null;lastGround=null;lastReadout=0;
    }
}
