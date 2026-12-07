using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using TMPro;
using UnityEngine;

public sealed partial class VicksAtlas
{
    sealed class Chit {
        internal TextMeshPro Strip;
        internal Vector3 Scale;
        internal GameObject Info;
        internal bool InfoWasVisible;
    }
    static readonly Dictionary<UnitGO,Chit> chits=new Dictionary<UnitGO,Chit>();
    static readonly Dictionary<Transform,Quaternion> cityRotations=new Dictionary<Transform,Quaternion>();
    static readonly Dictionary<Transform,Vector3> cityPositions=new Dictionary<Transform,Vector3>();
    static Transform rolledCamera;
    static Quaternion originalRoll;
    static bool northTrial,presentationFault;
    static Quaternion BoardRoll=>Quaternion.Euler(0,0,PresentationPolicy.CameraRoll(northTrial));

    void InstallPresentationHooks(Harmony h) {
        presentationFault=false;
        northTrial=File.Exists(Path.Combine(folder,"Clockwise90.enabled"))||File.Exists(Path.Combine(folder,"NorthUp.experimental"));
        Add(h,typeof(UnitGO),"UpdateCounter",nameof(PolishCounter));
        Add(h,typeof(MapGO),"ShowPotentialtileColor",nameof(QuietMovement),typeof(bool));
        Add(h,typeof(UnitGO),"ShowMovementPath",nameof(ThinRoute),typeof(List<TileGO>));
        Add(h,typeof(TileGO),"SetCityName",nameof(PlaceCityName));
        if(northTrial) {
            var update=AccessTools.Method(typeof(CameraGO),"Update",Type.EmptyTypes);
            if(update?.ReturnType==typeof(void))
                h.Patch(update,prefix:new HarmonyMethod(typeof(VicksAtlas),nameof(RollCamera)));
            foreach(var name in new[]{"CheckKeyboardInput","MoveCameraWithEdge"}) {
                var m=AccessTools.Method(typeof(CameraGO),name,Type.EmptyTypes);
                if(m?.ReturnType==typeof(void))h.Patch(m,
                    prefix:new HarmonyMethod(typeof(VicksAtlas),nameof(PanStart)),
                    postfix:new HarmonyMethod(typeof(VicksAtlas),nameof(PanEnd)));
            }
        }
    }
    static void Add(Harmony h,Type t,string target,string postfix,params Type[] args) {
        var m=AccessTools.Method(t,target,args);
        if(m?.ReturnType==typeof(void))h.Patch(m,postfix:new HarmonyMethod(typeof(VicksAtlas),postfix));
        else Log("Optional presentation hook unavailable: "+target);
    }
    static void PolishCounter(UnitGO __instance) {
        if(presentationFault||__instance==null)return;
        try {
            if(LiveBoard()==null||UIManager.isNATO) {
                if(chits.TryGetValue(__instance,out var prior)) {
                    RestoreChit(__instance,prior,true);
                    chits.Remove(__instance);
                }
                return;
            }
            UpdatePrintedChit(__instance);
        } catch(Exception e) {
            presentationFault=true;
            foreach(var p in chits)if(p.Key!=null)RestoreChit(p.Key,p.Value,false);
            chits.Clear();
            Log("Counter presentation fell back to stock: "+e.Message);
        }
    }
    static void UpdatePrintedChit(UnitGO __instance) {
        if(__instance.tileGO==null)return;
        var u=__instance.unit;
        var r=__instance.unitSprite;
        var original=__instance.HP_TextMesh;
        if(u?.Name?.StartsWith("ANA ",StringComparison.Ordinal)!=true||r==null||r.sprite==null||original==null||
           __instance.unitInfoContainer==null)return;
        if(!chits.TryGetValue(__instance,out var c)) {
            var strip=UnityEngine.Object.Instantiate(original,r.transform);
            strip.name="ANA counter return";
            strip.rectTransform.localRotation=Quaternion.identity;
            strip.rectTransform.localScale=Vector3.one;
            strip.rectTransform.localPosition=new Vector3(0,-r.sprite.bounds.extents.y*.93f,-.04f);
            strip.fontSize=8f;
            strip.enableWordWrapping=false;
            strip.alignment=TextAlignmentOptions.Center;
            strip.color=new Color32(250,235,195,255);
            c=new Chit {Strip=strip,Scale=r.transform.localScale,Info=__instance.unitInfoContainer,InfoWasVisible=__instance.unitInfoContainer.activeSelf};
            chits.Add(__instance,c);
        }
        r.transform.localScale=new Vector3(PresentationPolicy.PrintedScale(c.Scale.x),PresentationPolicy.PrintedScale(c.Scale.y),c.Scale.z);
        r.transform.rotation=BoardRoll;
        // UpdateCounter has just applied the current native fog/visibility.
        c.InfoWasVisible=c.Info.activeSelf;
        bool shown=!u.IsDead&&!__instance.tileGO.isInFogOfWar&&r.color.a>.05f&&r.gameObject.activeInHierarchy;
        if(shown) {
            string hp=original.text;
            bool own=TurnManager.humanPlayer!=null && u.OwnerPlayer!=null &&
                TurnManager.humanPlayer.IsAlliedWith(u.OwnerPlayer);
            string state=own ? (u.ActionPoints<=0 || u.AsleepState==AsleepStates.SLEEP ||
                u.AsleepState==AsleepStates.SKIP || (u.MoveOrAttack&&(u.HasMoved||u.HasAttacked)) ?
                " · SPENT":" · READY") : "";
            c.Strip.text=PlayerSettings.Instance.HideUnitsStats?"":hp+state;
        }
        c.Strip.gameObject.SetActive(shown&&!PlayerSettings.Instance.HideUnitsStats);
        if(c.Info!=r.gameObject&&!r.transform.IsChildOf(c.Info.transform))c.Info.SetActive(false);
        if(chits.Count>180) {
            var dead=new List<UnitGO>();
            foreach(var k in chits.Keys)if(k==null)dead.Add(k);
            foreach(var k in dead)chits.Remove(k);
        }
    }
    static void QuietMovement(MapGO __instance,bool __0) {
        if(__0||LiveBoard()==null||__instance?.potentialTiles_parent==null)return;
        foreach(var r in __instance.potentialTiles_parent.GetComponentsInChildren<SpriteRenderer>(true))
            if(r!=null)r.color=new Color(.65f,.78f,.66f,.22f);
    }
    static void ThinRoute() {
        if(LiveBoard()==null||UIManager.instance?.unitMovePath==null)return;
        foreach(var r in UIManager.instance.unitMovePath.GetComponentsInChildren<LineRenderer>(true)) {
            // Native ShowMovementPath creates fresh renderers on each call.
            // Do not retain destroyed preview objects or instance IDs.
            r.widthMultiplier*=.45f;
            r.startColor=new Color(.90f,.79f,.50f,.87f);
            r.endColor=r.startColor;
        }
    }
    static void PlaceCityName(TileGO __instance) {
        if(LiveBoard()==null||__instance?.cityNameGO==null)return;
        var label=__instance.cityNameGO.transform;
        if(!cityRotations.ContainsKey(label)) {
            cityRotations.Add(label,label.rotation);
            cityPositions.Add(label,label.localPosition);
        }
        var offset=BoardRoll*new Vector3(0,-3.1f,0);
        label.position=new Vector3(__instance.transform.position.x+offset.x,__instance.transform.position.y+offset.y,-.9f);
        label.rotation=BoardRoll;
    }
    static void RollCamera(CameraGO __instance) {
        var camera=__instance?.cam;
        if(!northTrial||camera==null||LiveBoard()==null) {RestoreCamera();return;}
        if(rolledCamera!=camera.transform) {
            RestoreCamera();rolledCamera=camera.transform;originalRoll=rolledCamera.rotation;
        }
        rolledCamera.rotation=BoardRoll*originalRoll;
    }
    static void PanStart(CameraGO __instance,out Vector3 __state)=>__state=__instance.transform.position;
    static void PanEnd(CameraGO __instance,Vector3 __state) {
        if(rolledCamera!=null&&LiveBoard()!=null)
            __instance.transform.position=__state+BoardRoll*(__instance.transform.position-__state);
    }
    static void RestoreCamera() {
        if(rolledCamera!=null)rolledCamera.rotation=originalRoll;
        rolledCamera=null;
    }
    static void RestoreChit(UnitGO unit,Chit chit,bool nativeIsCurrent) {
        var r=unit.unitSprite;
        if(r!=null){r.transform.localScale=chit.Scale;if(!nativeIsCurrent)r.transform.rotation=BoardRoll;}
        if(!nativeIsCurrent&&chit.Info!=null)chit.Info.SetActive(PresentationPolicy.RestoreInfo(
            chit.InfoWasVisible,unit.tileGO==null||unit.tileGO.isInFogOfWar,unit.unit!=null&&!unit.unit.IsDead));
        if(chit.Strip!=null) {
            chit.Strip.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(chit.Strip.gameObject);
        }
    }
    static void RestorePresentation() {
        RestoreCamera();northTrial=false;
        foreach(var p in chits)if(p.Key!=null)RestoreChit(p.Key,p.Value,false);
        chits.Clear();
        foreach(var p in cityRotations)if(p.Key!=null) {
            p.Key.rotation=p.Value;p.Key.localPosition=cityPositions[p.Key];
        }
        cityRotations.Clear();cityPositions.Clear();northTrial=false;
    }
}
