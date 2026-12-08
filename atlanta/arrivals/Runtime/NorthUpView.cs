using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace GatesOfGeorgia.NorthUp {
internal sealed class GatesNorthUpView {
    const string Id="ana.hexofsteel.atlanta.north-up.core";
    static readonly Quaternion Turn=Quaternion.AngleAxis(90f,Vector3.forward);
    static readonly List<(Transform t,Vector3 p,Quaternion r)> drawn=new List<(Transform,Vector3,Quaternion)>();
    static readonly List<TileGO> places=new List<TileGO>();
    static readonly Dictionary<Camera,Quaternion> compass=new Dictionary<Camera,Quaternion>();
    static Camera rendering;
    static readonly Dictionary<LineRenderer,(float width,Color start,Color end)> borders=
        new Dictionary<LineRenderer,(float,Color,Color)>();
    static Map registered;
    Harmony h;
    internal void Start(){
        if(h!=null)return;
        try{
            if(GraphicsSettings.currentRenderPipeline!=null)
                throw new InvalidOperationException("North-up view requires the built-in renderer.");
            h=new Harmony(Id);
            Link(typeof(CameraGO),"Start",null,nameof(MainReady));
            Link(typeof(CameraGO),"Update",nameof(MainReady),null);
            Link(typeof(CameraGO),"CheckKeyboardInput",nameof(BeforePan),nameof(AfterPan));
            Link(typeof(CameraGO),"MoveCameraWithEdge",nameof(BeforePan),nameof(AfterPan));
            foreach(var n in new[]{"JumpUpSideMap","JumpDownSideMap","JumpLeftSideMap","JumpRightSideMap"})
                Link(typeof(CameraGO),n,nameof(Jump),null);
            Link(typeof(NewMinimap),"Awake",null,nameof(MiniReady));
            Link(typeof(NewMinimap),"Update",nameof(BeforeMini),nameof(AfterMini));
            Link(typeof(TileGO),"SetVPFlag",null,nameof(RegisterPlace));
            Link(typeof(TileGO),"SetCityName",null,nameof(RegisterPlace));
            Link(typeof(MapGO),"DrawBordersOnMap",null,nameof(ToneBorders));
            Camera.onPreCull+=BeforeRender;
            Camera.onPostRender+=AfterRender;
            Debug.Log("Gates of Georgia: north-up campaign view registered.");
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia: native view retained: "+e.Message);}
    }
    void Link(Type t,string n,string pre,string post){
        var m=AccessTools.Method(t,n,Type.EmptyTypes);
        if(m?.ReturnType!=typeof(void))throw new MissingMethodException(t.Name,n);
        HarmonyMethod P(string x)=>x==null?null:new HarmonyMethod(typeof(GatesNorthUpView),x);
        h.Patch(m,prefix:P(pre),postfix:P(post));
    }
    internal void Stop(){
        Camera.onPreCull-=BeforeRender;
        Camera.onPostRender-=AfterRender;
        ClearCamera();
        h?.UnpatchAll(Id);h=null;
        foreach(var b in borders)if(b.Key!=null){
            b.Key.widthMultiplier=b.Value.width;b.Key.startColor=b.Value.start;b.Key.endColor=b.Value.end;
        }
        borders.Clear();
    }
    static void ClearCamera(){
        RestoreRender();
        foreach(var c in compass)if(c.Key!=null)c.Key.transform.rotation=c.Value;
        compass.Clear();places.Clear();registered=null;
    }
    static Map Active(){
        var d=GameData.Instance;var m=d?.map;
        return m!=null&&Orientation.Local(m.ScenarioName,m.SizeX,m.SizeY,d.isFromMapEditor,
            d.isPBEM||d.offlinePBEM||MultiplayerManager.IsRealtimeMultiplayer())?m:null;
    }
    static bool Begin(Camera c){
        var m=Active();
        if(m==null){if(registered!=null)ClearCamera();return false;}
        if(m!=registered){ClearCamera();registered=m;}
        if(c==null||!c.orthographic)return false;
        if(!compass.ContainsKey(c)){compass.Add(c,c.transform.rotation);c.transform.rotation=Turn*c.transform.rotation;}
        return true;
    }
    static void MainReady(CameraGO __instance){Begin(__instance.cam);}
    static void MiniReady(NewMinimap __instance){
        var cam=__instance.minimapCamera;
        if(!Begin(cam))return;
        // The portrait-oriented board must fit vertically even in a very
        // narrow minimap. Use registered native centers and pad the edge.
        var m=registered;
        cam.orthographicSize=Math.Max(cam.orthographicSize,
            Orientation.MiniHalfHeight(m.SizeX,m.SizeY,cam.aspect));
    }
    static void RegisterPlace(TileGO __instance){
        if(__instance==null||__instance.tile==null||(!__instance.tile.IsVictoryPoint
            &&string.IsNullOrEmpty(__instance.tile.CityName)))return;
        var m=Active();if(m==null)return;
        if(m!=registered){ClearCamera();registered=m;}
        if(!places.Contains(__instance))places.Add(__instance);
    }
    static void BeforePan(CameraGO __instance,out Vector3? __state)
        =>__state=Begin(__instance.cam)?__instance.transform.position:(Vector3?)null;
    static void AfterPan(CameraGO __instance,Vector3? __state){
        if(__state.HasValue)TurnPan(__instance.transform,__state.Value);
    }
    static void TurnPan(Transform a,Vector3 old){
        Vector3 delta=a.position-old;
        var p=Orientation.World(delta.x,delta.y);
        a.position=old+new Vector3(p.x,p.y,delta.z);
    }
    static bool Jump(CameraGO __instance,MethodBase __originalMethod){
        if(!Begin(__instance.cam))return true;
        var m=registered;var p=__instance.transform.position;var t=m.TilesTable;
        var first=t[0,0]?.tileGO;
        var last=t[m.SizeX-1,m.SizeY-1]?.tileGO;
        if(first==null||last==null)return true;
        switch(__originalMethod.Name){
            case "JumpUpSideMap":p.x=first.transform.position.x;break;
            case "JumpDownSideMap":p.x=last.transform.position.x;break;
            case "JumpLeftSideMap":p.y=first.transform.position.y;break;
            case "JumpRightSideMap":p.y=last.transform.position.y;break;
            default:return true;
        }
        __instance.transform.position=p;
        return false;
    }
    static void BeforeMini(NewMinimap __instance,out Vector3? __state)
        =>__state=Begin(__instance.minimapCamera)?__instance.minimapCamera.transform.position:(Vector3?)null;
    static void AfterMini(NewMinimap __instance,Vector3? __state){
        if(!__state.HasValue)return;
        TurnPan(__instance.minimapCamera.transform,__state.Value);
        var main=CameraGO.instance?.cam;
        if(main!=null&&__instance.rectangle!=null)
            __instance.rectangle.size=new Vector2(2*main.orthographicSize,2*main.orthographicSize*main.aspect);
    }
    static void ToneBorders(){
        var m=Active();if(m==null)return;
        foreach(var t in m.TilesTable){
            var line=t?.tileGO?.lineRenderer;
            var owner=t?.terrainOwner?.Country;
            if(line==null||!line.enabled||(owner!="GOG Union"&&owner!="GOG Confederacy"))continue;
            if(!borders.TryGetValue(line,out var old)){
                old=(line.widthMultiplier,line.startColor,line.endColor);borders.Add(line,old);
            }
            line.widthMultiplier=old.width*.64f;
            var ink=owner=="GOG Union"?new Color(.28f,.44f,.57f,.86f):new Color(.52f,.30f,.23f,.86f);
            line.startColor=ink;line.endColor=ink;
        }
    }
    static void Aim(Transform t,Vector3 anchor){
        drawn.Add((t,t.position,t.rotation));
        t.position=anchor+Turn*(t.position-anchor);
        t.rotation=Turn*t.rotation;
    }
    static void BeforeRender(Camera camera){
        if(!compass.ContainsKey(camera)||Active()!=registered)return;
        // Temporarily turn only visual markers during camera rendering.
        // Native transforms, physics, saved positions and targeting are not edited.
        RestoreRender();rendering=camera;
        try{
            foreach(var tile in places){
                if(tile==null)continue;
                if(tile.cityNameGO!=null)Aim(tile.cityNameGO.transform,tile.transform.position);
                if(tile.flagGO!=null)Aim(tile.flagGO.transform,tile.transform.position);
            }
            var units=MapGO.instance?.unitsParent;
            if(units!=null)for(int i=0;i<units.childCount;i++){
                var child=units.GetChild(i);
                if(child.GetComponent<UnitGO>()!=null)Aim(child,child.position);
            }
        }catch(Exception e){ClearCamera();Debug.Log("Gates of Georgia: map view reset: "+e.Message);}
    }
    static void AfterRender(Camera camera){if(rendering==camera)RestoreRender();}
    static void RestoreRender(){
        for(int i=drawn.Count-1;i>=0;i--){
            var item=drawn[i];if(item.t==null)continue;
            item.t.SetPositionAndRotation(item.p,item.r);
        }
        drawn.Clear();rendering=null;
    }
}
}
