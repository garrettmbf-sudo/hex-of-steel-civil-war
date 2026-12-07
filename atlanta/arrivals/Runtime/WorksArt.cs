using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GatesOfGeorgia;
using HarmonyLib;
using UnityEngine;

internal sealed class GatesWorksArt {
    const string Id="ana.hexofsteel.atlanta.works-art.1";
    static readonly Dictionary<int,string> Keys=new Dictionary<int,string>{
        {1362,"GOG Works - Rocky Face"},{1296,"GOG Works - Crow Valley"},
        {1297,"GOG Works - East Spur"},{1697,"GOG Works - Dug Gap"},{5148,"GOG Roswell Shallow Ford"},
        {5394,"GOG Fieldworks - New Hope Church"},{5329,"GOG Fieldworks - Pickett’s Mill"},
        {5338,"GOG Fieldworks - Little Kennesaw"},{5471,"GOG Fieldworks - Cheatham Hill"},
        {6145,"GOG Fieldworks - Turner’s Ferry Line"},{6484,"GOG Fieldworks - Atlanta Exterior Line"},
        {2436,"GOG Fieldworks - Resaca · Camp Creek"},{2303,"GOG Fieldworks - Resaca · North Ridge"},
        {2770,"GOG Lay’s Ferry Pontoon"}
    };
    static readonly Dictionary<int,(SpriteRenderer layer,Texture2D texture,Sprite sprite)> Layers=
        new Dictionary<int,(SpriteRenderer,Texture2D,Sprite)>();
    static Map current;
    static string folder;
    static string NativePaint="GOG Ground / ";
    static FieldInfo renderer;
    static bool failed;
    Harmony harmony;

    public void Start(string install){
        try {
            folder=Path.Combine(install,"Landscape","Works");
            renderer=AccessTools.Field(typeof(TileGO),"_spriteRenderer");
            var seam=AccessTools.Method(typeof(TileGO),"SetSprite",Type.EmptyTypes);
            if(renderer?.FieldType!=typeof(SpriteRenderer)||seam?.ReturnType!=typeof(void))
                throw new MissingMethodException("Stock sprite contract changed");
            harmony=new Harmony(Id);
            var method=new HarmonyMethod(typeof(GatesWorksArt),nameof(Show)){
                priority=Priority.Last,
                after=new[]{"ana.hexofsteel.atlanta.ground.1"}
            };
            harmony.Patch(seam,postfix:method);
        }catch(Exception e){Stop();Debug.Log("Gates of Georgia painted works unavailable: "+e.Message);}
    }

    public void Stop(){
        harmony?.UnpatchAll(Id);harmony=null;Clear();current=null;failed=false;
    }
    static void Clear(){
        foreach(var p in Layers.Values){
            if(p.layer!=null)UnityEngine.Object.Destroy(p.layer.gameObject);
            if(p.sprite!=null)UnityEngine.Object.Destroy(p.sprite);
            if(p.texture!=null)UnityEngine.Object.Destroy(p.texture);
        }
        Layers.Clear();
    }
    static void Show(TileGO __instance){
        if(__instance==null)return;
        var tile=__instance.tile;
        if(tile==null||tile.PosY<0||tile.PosY>=EntryRules.Height)return;
        int id=tile.PosX*EntryRules.Height+tile.PosY;
        if(!Keys.TryGetValue(id,out var key))return;
        try{
            var d=GameData.Instance;var m=d?.map;
            if(m!=current){Clear();failed=false;current=m;}
            if(failed||m==null||!EntryRules.IsLocalScenario(m.ScenarioName,m.SizeX,m.SizeY,
                 d.isPBEM||d.offlinePBEM,MultiplayerManager.IsRealtimeMultiplayer(),d.isFromMapEditor))return;
            var r=(SpriteRenderer)renderer.GetValue(__instance);
            var s=r==null?null:r.sprite;
            bool painted=(id!=2770||!tile.IsBridgeDestroyed)&&tile.Name==key&&s!=null&&s.name.StartsWith(NativePaint,StringComparison.Ordinal);
            if(Layers.TryGetValue(id,out var found)){
                if(found.layer!=null){
                    found.layer.enabled=painted;
                    if(painted){found.layer.color=r.color;found.layer.sortingOrder=r.sortingOrder+1;}
                    return;
                }
                if(found.texture!=null)UnityEngine.Object.Destroy(found.texture);
                if(found.sprite!=null)UnityEngine.Object.Destroy(found.sprite);
                Layers.Remove(id);
            }
            // The normal terrain sprite already contains the works. Add a
            // separate transparent plate only over the optional atlas.
            if(!painted)return;
            var file=new FileInfo(Path.Combine(folder,id+".png"));
            if(!file.Exists||file.Length>256*1024)return;
            Texture2D texture=null;Sprite sprite=null;GameObject go=null;
            try {
                texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(file.FullName),true)||texture.width!=512||texture.height!=512)
                    throw new InvalidDataException("Bad optional works plate");
                texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
                float ppu=texture.width/(s.rect.width/s.pixelsPerUnit);
                sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),ppu,0,SpriteMeshType.FullRect);
                go=new GameObject("GOG terrain detail");go.layer=r.gameObject.layer;
                go.transform.SetParent(r.transform,false);
                var layer=go.AddComponent<SpriteRenderer>();
                layer.sprite=sprite;layer.color=r.color;layer.sortingLayerID=r.sortingLayerID;
                layer.sortingOrder=r.sortingOrder+1;layer.maskInteraction=r.maskInteraction;
                Layers.Add(id,(layer,texture,sprite));
            }catch{
                if(go!=null)UnityEngine.Object.Destroy(go);
                if(sprite!=null)UnityEngine.Object.Destroy(sprite);
                if(texture!=null)UnityEngine.Object.Destroy(texture);
                throw;
            }
        }catch(Exception e){failed=true;Clear();Debug.Log("Gates of Georgia: optional works art skipped. "+e.Message);}
    }
}
