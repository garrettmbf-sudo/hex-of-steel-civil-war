using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

// Presentation only. The native game owns all values and indicator visibility.
internal sealed class CounterDock {
    const string Id="ana.hexofsteel.brotherton.counterdock.1";
    static readonly string[] Main={"HP_TextMesh","canMove_Sprite","canAttack_Sprite","ammo_Sprite","fuel_Sprite","morale_GO"};
    static readonly string[] Extra={"range","movementPoint","softAttack","hardAttack","airAttack","number_textMesh"};
    static readonly Dictionary<string,FieldInfo> fields=new Dictionary<string,FieldInfo>();
    static readonly Dictionary<UnitGO,Dictionary<Transform,Original>> originals=new Dictionary<UnitGO,Dictionary<Transform,Original>>();
    static readonly HashSet<string> keys=new HashSet<string>(StringComparer.Ordinal) {
        "ANA Cruft Brigade [palmer-1]","ANA Hazen Brigade [palmer-2]","ANA Grose Brigade [palmer-3]",
        "ANA Battery F, 1st Ohio [palmer-battery]","ANA John M. Palmer [HQ palmer]",
        "ANA Brown Brigade [stewart-1]","ANA Clayton Brigade [stewart-2]","ANA Bate Brigade [stewart-3]",
        "ANA Eufaula Artillery [stewart-battery]","ANA Alexander P. Stewart [HQ stewart]"
    };
    sealed class Original {
        public Vector3 Position,Scale;
        public Quaternion Rotation;
        public SpriteRenderer SpriteRenderer;
        public Sprite NativeSprite;
        public bool ChangedSprite;
    }
    static Func<Sprite> wagon;
    Harmony patch;
    static bool failed;
    public static bool CheckSdk(){
        foreach(string name in Main)if(!FieldOk(name))return false;
        foreach(string name in Extra)if(!FieldOk(name))return false;
        foreach(string n in new[]{"SetSprite","UpdateCounter","UpdateCounterValues","SetUnitRotation"})
            if(AccessTools.Method(typeof(UnitGO),n)?.ReturnType!=typeof(void))return false;
        return true;
    }
    static bool FieldOk(string name){
        var f=AccessTools.Field(typeof(UnitGO),name);
        return f!=null && (typeof(SpriteRenderer).IsAssignableFrom(f.FieldType)||typeof(TMP_Text).IsAssignableFrom(f.FieldType));
    }
    public void Start(Func<Sprite> icon){
        if(patch!=null)return;
        try{
            if(!CheckSdk())throw new MissingMethodException("native overlay contract");
            wagon=icon;failed=false;
            fields.Clear();
            foreach(string n in Main)fields[n]=AccessTools.Field(typeof(UnitGO),n);
            foreach(string n in Extra)fields[n]=AccessTools.Field(typeof(UnitGO),n);
            patch=new Harmony(Id);
            foreach(string name in new[]{"SetSprite","UpdateCounter","UpdateCounterValues","SetUnitRotation"})
                patch.Patch(AccessTools.Method(typeof(UnitGO),name),postfix:new HarmonyMethod(typeof(CounterDock),nameof(After)){priority=Priority.Last});
            Debug.Log("Brotherton: native readiness dock registered.");
        }catch(Exception e){Stop();Debug.Log("Brotherton: stock layout retained: "+e.Message);}
    }
    public void Stop(){
        patch?.UnpatchAll(Id);patch=null;
        RestoreAll();wagon=null;fields.Clear();
    }
    static bool Scope(UnitGO go){
        var game=GameData.Instance;var map=game?.map;var u=go?.unit;
        return map!=null && u!=null && !u.IsTrain && !u.IsOnBoat &&
            BrothertonCounters.LocalMatch(map.ScenarioName,map.SizeX,map.SizeY,game.isPBEM||game.offlinePBEM,
                 MultiplayerManager.IsRealtimeMultiplayer(),game.isFromMapEditor,UIManager.isNATO)
            && keys.Contains(u.Name) && go.unitSprite?.sprite!=null &&
            string.Equals(go.unitSprite.sprite.name,u.Country+" "+u.Name,StringComparison.Ordinal);
    }
    static void Restore(UnitGO go){
        if(!originals.TryGetValue(go,out var states))return;
        foreach(var p in states){
            if(p.Key==null)continue;
            var a=p.Value;p.Key.localPosition=a.Position;p.Key.localScale=a.Scale;p.Key.localRotation=a.Rotation;
            if(a.ChangedSprite&&a.SpriteRenderer!=null)a.SpriteRenderer.sprite=a.NativeSprite;
        }
        originals.Remove(go);
    }
    static void RestoreAll(){foreach(var go in new List<UnitGO>(originals.Keys))Restore(go);}
    static void After(UnitGO __instance){
        if(failed||__instance==null)return;
        try{
            if(!Scope(__instance)){Restore(__instance);return;}
            if(!originals.TryGetValue(__instance,out var states)){
                states=new Dictionary<Transform,Original>();originals.Add(__instance,states);
            }
            // HP, move, fire have the first row to themselves. Ammo, wagon
            // and morale occupy the second. The optional stats sit beside the art.
            for(int i=0;i<6;i++){
                Place(__instance,states,Main[i],92+100*(i%3),i<3?278:325,88,40);
                Place(__instance,states,Extra[i],i<3?65:318,128+50*(i%3),44,42);
            }
            if(originals.Count>30)foreach(var go in new List<UnitGO>(originals.Keys))if(go==null)Restore(go);
        }catch(Exception e){
            failed=true;RestoreAll();Debug.Log("Brotherton: native overlay layout restored: "+e.Message);
        }
    }
    static void Place(UnitGO go,Dictionary<Transform,Original> states,string name,float x,float y,float width,float height){
        var component=fields[name].GetValue(go) as Component;
        if(component==null)return;
        var t=component.transform;
        if(t==go.transform||t==go.unitSprite.transform)return;
        if(!states.TryGetValue(t,out var a)){
            a=new Original{Position=t.localPosition,Scale=t.localScale,Rotation=t.localRotation,
                SpriteRenderer=component as SpriteRenderer};
            if(a.SpriteRenderer!=null)a.NativeSprite=a.SpriteRenderer.sprite;
            states[t]=a;
        }
        if(name=="fuel_Sprite"&&a.SpriteRenderer!=null&&wagon!=null){
            Sprite symbol=wagon();
            if(symbol!=null&&a.SpriteRenderer.sprite!=symbol){
                a.NativeSprite=a.SpriteRenderer.sprite;a.SpriteRenderer.sprite=symbol;a.ChangedSprite=true;
            }
        }
        t.localScale=a.Scale;
        var b=go.unitSprite.sprite.bounds;
        Vector3 pos=go.unitSprite.transform.TransformPoint(new Vector3(b.min.x+x/384f*b.size.x,b.max.y-y/384f*b.size.y,0));
        pos.z=t.position.z;
        t.rotation=Quaternion.identity;t.position=pos;
        var renderer=component.GetComponent<Renderer>();
        if(renderer==null||!component.gameObject.activeInHierarchy||!renderer.enabled)return;
        Bounds art=go.unitSprite.bounds;
        Bounds item=renderer.bounds;
        if(item.size.x<=0||item.size.y<=0)return;
        float scale=Math.Min(1f,Math.Min(art.size.x*width/384f/item.size.x,art.size.y*height/384f/item.size.y));
        if(scale>0&&scale<1)t.localScale=a.Scale*scale;
        item=renderer.bounds;
        Vector3 delta=pos-item.center;delta.z=0;t.position+=delta;
    }
}
