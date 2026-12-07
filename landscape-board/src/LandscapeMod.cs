using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public sealed class LandscapeMod : GameModification
{
    const string PatchId = "ana.hexofsteel.chickamauga.landscape";
    const int Width = 3142, Height = 3121, Cols = 35, Rows = 30, TilePixels = 128, Slots = 16;
    const float Ppu = 20f, X0 = -3.4f, Y0 = -2.8f;
    const string Prefix = "ANA - Chickamauga 1863 - ";
    const string FileName = "Chickamauga Landscape.jpg";
    static string imagePath;
    static bool failed;
    static readonly Dictionary<int,Sprite> pieces = new Dictionary<int,Sprite>();
    static readonly List<Texture2D> pages = new List<Texture2D>();
    static readonly Dictionary<SpriteRenderer,Sprite> replaced = new Dictionary<SpriteRenderer,Sprite>();
    static FieldInfo renderer;
    Harmony patches;

    public LandscapeMod(Mod mod) : base(mod) {}

    public static bool Scope(string title,int columns,int rows) =>
        columns == Cols && rows == Rows &&
        (title == Prefix + "Union" || title == Prefix + "Confederate");
    public static float NativeX(int x) => x * 4.42f;
    public static float NativeY(int x,int y) => 5.1f * (y + (x % 2 == 0 ? .5f : 0f));
    public static int PixelX(int x) => 68 + (442 * x) / 5;
    public static int PixelY(int x,int y) => 56 + 102*y + (x%2==0 ? 51 : 0);
    public static bool InsidePiece(int x,int y)
    {
        // Original hitboxes stay in place. A small graphics-only overlap
        // removes hairlines when sprite rasterization rounds neighboring pieces.
        float dx = Math.Abs((x+.5f-TilePixels/2)/Ppu);
        float dy = Math.Abs((y+.5f-TilePixels/2)/Ppu);
        return dy <= 2.73f && dx <= 3.14f * (1f - .5f * dy / 2.73f);
    }

    public override void OnModInitialization(Mod mod)
    {
        if (patches != null) return;
        var target = AccessTools.Method(typeof(TileGO), "SetSprite", Type.EmptyTypes);
        renderer = AccessTools.Field(typeof(TileGO), "_spriteRenderer");
        if (target == null || target.ReturnType != typeof(void) || renderer?.FieldType != typeof(SpriteRenderer)) {
            Log("incompatible client; original tile artwork kept."); return;
        }
        imagePath = Path.Combine(mod.InstallLocation,"Landscape",FileName);
        if (!File.Exists(imagePath)) { Log("art file missing; original tile artwork kept."); return; }
        failed = false;
        patches = new Harmony(PatchId);
        try {
            patches.Patch(target,postfix:new HarmonyMethod(typeof(LandscapeMod),nameof(Repaint)));
            Log("registered in-game tile-render hook.");
        } catch (Exception ex) {
            OnModUnloaded(); Log("could not load extension: "+ex.Message);
        }
    }

    static void Log(string text) => Debug.Log("ANA Landscape: "+text);

    static void LoadAtlas()
    {
        if (pieces.Count == Cols * Rows) return;
        var incoming = new Texture2D(2,2,TextureFormat.RGB24,false);
        try {
            if (!ImageConversion.LoadImage(incoming,File.ReadAllBytes(imagePath),false)
                || incoming.width != Width || incoming.height != Height) {
                throw new InvalidDataException("The registered landscape must be 3142×3121.");
            }
            var sample = incoming.GetPixels32();
            var mask = new bool[TilePixels * TilePixels];
            for(int y=0;y<TilePixels;y++)for(int x=0;x<TilePixels;x++)mask[y*TilePixels+x]=InsidePiece(x,y);
            const int capacity=Slots*Slots;
            for(int first=0;first<Cols*Rows;first+=capacity) {
                int count=Math.Min(capacity,Cols*Rows-first);
                int aw=Math.Min(Slots,count)*TilePixels;
                int ah=((count+Slots-1)/Slots)*TilePixels;
                var pixel = new Color32[aw*ah];
                for(int i=0;i<count;i++) {
                    int id=first+i,c=id/Rows,r=id%Rows;
                    int x0=PixelX(c)-TilePixels/2,y0=PixelY(c,r)-TilePixels/2;
                    int frac=(442*c)%5;
                    int ax=(i%Slots)*TilePixels,ay=(i/Slots)*TilePixels;
                    for(int y=0;y<TilePixels;y++) {
                        int sy=Math.Max(0,Math.Min(Height-1,y0+y)), row=(ay+y)*aw+ax;
                        for(int x=0;x<TilePixels;x++) {
                            int sx=Math.Max(0,Math.Min(Width-1,x0+x));
                            var p=sample[sy*Width+sx];
                            if (frac != 0) {
                                var q=sample[sy*Width+Math.Min(Width-1,sx+1)];
                                p.r=(byte)((p.r*(5-frac)+q.r*frac+2)/5);
                                p.g=(byte)((p.g*(5-frac)+q.g*frac+2)/5);
                                p.b=(byte)((p.b*(5-frac)+q.b*frac+2)/5);
                            }
                            p.a=(byte)(mask[y*TilePixels+x]?255:0);pixel[row+x]=p;
                        }
                    }
                }
                var page = new Texture2D(aw,ah,TextureFormat.RGBA32,false);
                pages.Add(page);
                page.name="ANA landscape page "+(first/capacity);
                page.filterMode=FilterMode.Bilinear;
                page.wrapMode=TextureWrapMode.Clamp;
                page.SetPixels32(pixel);
                page.Apply(false,true);
                for(int i=0;i<count;i++) {
                    var p=Sprite.Create(page,new Rect((i%Slots)*TilePixels,(i/Slots)*TilePixels,TilePixels,TilePixels),
                        new Vector2(.5f,.5f),Ppu,0,SpriteMeshType.FullRect);
                    p.name="ANA Landscape "+(first+i);
                    pieces.Add(first+i,p);
                }
            }
        } finally {
            UnityEngine.Object.Destroy(incoming);
        }
        Log($"{pieces.Count} board pieces registered. Native terrain, fog and hitboxes retained.");
    }

    static void Repaint(TileGO __instance)
    {
        if (failed || __instance == null) return;
        try {
            var game=GameData.Instance;
            var map=game?.map;
            if (map == null || game.isPBEM || game.isFromMapEditor || MultiplayerManager.IsRealtimeMultiplayer()
                || !Scope(map.ScenarioName,map.SizeX,map.SizeY)) return;
            var tile=__instance.tile;
            if (tile == null || tile.Name?.StartsWith("ANA ",StringComparison.Ordinal)!=true
                || tile.IsBridgeDestroyed || tile.PosX<0 || tile.PosX>=Cols || tile.PosY<0 || tile.PosY>=Rows) return;
            var spriteRenderer=(SpriteRenderer)renderer.GetValue(__instance);
            if (spriteRenderer == null) return;
            LoadAtlas();
            if(replaced.Count>2200) { // stale objects from old scenes can be collected
                var stale=new List<SpriteRenderer>();
                foreach(var o in replaced.Keys) if(o==null) stale.Add(o);
                foreach(var o in stale) replaced.Remove(o);
            }
            replaced[spriteRenderer]=spriteRenderer.sprite;
            spriteRenderer.sprite=pieces[tile.PosX*Rows+tile.PosY];
        } catch(Exception ex) {
            failed=true;ClearAssets();Log("original tile artwork restored: "+ex.Message);
        }
    }

    static void ClearAssets()
    {
        foreach(var p in replaced) if(p.Key!=null && p.Key.sprite!=null
            && p.Key.sprite.name.StartsWith("ANA Landscape ",StringComparison.Ordinal)) p.Key.sprite=p.Value;
        replaced.Clear();
        foreach(var p in pieces.Values) if(p!=null) UnityEngine.Object.Destroy(p);
        pieces.Clear();
        foreach(var p in pages) if(p!=null) UnityEngine.Object.Destroy(p);
        pages.Clear();
    }
    public override void OnModUnloaded()
    {
        patches?.UnpatchAll(PatchId);
        patches=null;
        ClearAssets();
    }
}
