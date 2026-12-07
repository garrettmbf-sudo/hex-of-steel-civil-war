using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public sealed partial class LandscapeMod : GameModification
{
    const string PatchId = "ana.hexofsteel.chickamauga.landscape";
    const int Width = 3142, Height = 3121, HDWidth=4713, HDHeight=4682, Cols = 35, Rows = 30, TilePixels = 192, Slots = 10;
    const float Ppu = 30f, X0 = -3.4f, Y0 = -2.8f;
    const string Prefix = "ANA - Chickamauga 1863 - ";
    const string FileName = "Chickamauga Landscape.jpg";
    static string imagePath, hdPath, dioramaHD, dioramaSD;
    static bool markGrid;
    public static float WorldPixelX(int x,float density)=>(NativeX(x)-X0)*density;
    public static float WorldPixelY(int x,int y,float density)=>(NativeY(x,y)-Y0)*density;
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
        var dir=Path.Combine(mod.InstallLocation,"Landscape");
        imagePath = Path.Combine(dir,FileName);
        hdPath=Path.Combine(dir,"Chickamauga Registered HD.jpg");
        dioramaHD=Path.Combine(dir,"Chickamauga Diorama HD.jpg");
        dioramaSD=Path.Combine(dir,"Chickamauga Diorama SD.jpg");
        markGrid=File.Exists(Path.Combine(dir,"ShowHexGrid.option"));
        if (!File.Exists(hdPath)&&!File.Exists(imagePath)&&!File.Exists(dioramaHD)&&!File.Exists(dioramaSD)) { Log("art file missing; original tile artwork kept."); return; }
        failed = false;
        patches = new Harmony(PatchId);
        try {
            patches.Patch(target,postfix:new HarmonyMethod(typeof(LandscapeMod),nameof(Repaint)));
            InstallFieldHooks(patches);
            Log("registered in-game tile-render and ground readout hooks.");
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
            var limit=SystemInfo.maxTextureSize;
            float density=0;
            foreach(var p in new[]{(dioramaHD,HDWidth,HDHeight,30f),(dioramaSD,Width,Height,20f),
                                    (hdPath,HDWidth,HDHeight,30f),(imagePath,Width,Height,20f)}) {
                if(limit<Math.Max(p.Item2,p.Item3)||!File.Exists(p.Item1))continue;
                try {
                    ReadImage(incoming,p.Item1,p.Item2,p.Item3);
                    density=p.Item4;
                    break;
                } catch(Exception e) { Log("Skipping "+Path.GetFileName(p.Item1)+": "+e.Message); }
            }
            if(density==0)throw new InvalidDataException("No compatible ground plate.");
            int w=incoming.width,h=incoming.height;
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
                    int ax=(i%Slots)*TilePixels,ay=(i/Slots)*TilePixels;
                    float x0=WorldPixelX(c,density),y0=WorldPixelY(c,r,density);
                    for(int y=0;y<TilePixels;y++) {
                        int row=(ay+y)*aw+ax;
                        float yy=(y+.5f-TilePixels*.5f)/Ppu;
                        for(int x=0;x<TilePixels;x++) {
                            float xx=(x+.5f-TilePixels*.5f)/Ppu;
                            var p=Sample(sample,w,h,x0+xx*density,y0+yy*density);
                            if(markGrid&&GridInk(xx,yy)) {
                                p.r=(byte)(p.r*.85f);p.g=(byte)(p.g*.85f);p.b=(byte)(p.b*.85f);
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

    static void ReadImage(Texture2D into,string path,int w,int h) {
        var f=new FileInfo(path);
        if(!f.Exists||f.Length>14*1024*1024||!ImageConversion.LoadImage(into,File.ReadAllBytes(path),false)||
            into.width!=w||into.height!=h)throw new InvalidDataException("Plate does not match its registered extent.");
    }
    static Color32 Sample(Color32[] pixels,int w,int h,float x,float y) {
        x=Mathf.Clamp(x-.5f,0,w-1);y=Mathf.Clamp(y-.5f,0,h-1);
        int a=(int)x,b=(int)y,c=Math.Min(a+1,w-1),d=Math.Min(b+1,h-1);
        return Color32.Lerp(Color32.Lerp(pixels[b*w+a],pixels[b*w+c],x-a),
            Color32.Lerp(pixels[d*w+a],pixels[d*w+c],x-a),y-b);
    }
    public static bool GridInk(float worldX,float worldY) {
        // Equal-distance boundary for one ideal pointy-on-X hex, including the stagger.
        float x=Math.Abs(worldX),y=Math.Abs(worldY);
        float edge=Math.Min(Math.Abs(y-2.55f),Math.Abs(x*.8660254f+y*.5f-2.551f));
        return edge<.065f;
    }
    static bool LocalBoard() {
        var g=GameData.Instance;var m=g?.map;
        return m!=null&&!g.isPBEM&&!g.offlinePBEM&&!g.isFromMapEditor&&!MultiplayerManager.IsRealtimeMultiplayer()
            &&Scope(m.ScenarioName,m.SizeX,m.SizeY);
    }
    static void Repaint(TileGO __instance)
    {
        if (failed || __instance == null) return;
        try {
            if(!LocalBoard())return;
            var tile=__instance.tile;
            if (tile == null || tile.Name?.StartsWith("ANA ",StringComparison.Ordinal)!=true
                || tile.PosX<0 || tile.PosX>=Cols || tile.PosY<0 || tile.PosY>=Rows) return;
            var spriteRenderer=(SpriteRenderer)renderer.GetValue(__instance);
            if (spriteRenderer == null) return;
            if(tile.IsBridgeDestroyed) {
                if(IsLandscape(spriteRenderer.sprite)&&replaced.TryGetValue(spriteRenderer,out var original))
                    spriteRenderer.sprite=original;
                replaced.Remove(spriteRenderer);return;
            }
            LoadAtlas();
            if(replaced.Count>2200) { // stale objects from old scenes can be collected
                var stale=new List<SpriteRenderer>();
                foreach(var o in replaced.Keys) if(o==null) stale.Add(o);
                foreach(var o in stale) replaced.Remove(o);
            }
            if(!IsLandscape(spriteRenderer.sprite))replaced[spriteRenderer]=spriteRenderer.sprite;
            spriteRenderer.sprite=pieces[tile.PosX*Rows+tile.PosY];
        } catch(Exception ex) {
            failed=true;ClearAssets();Log("original tile artwork restored: "+ex.Message);
        }
    }

    static bool IsLandscape(Sprite s)=>s!=null&&s.name.StartsWith("ANA Landscape ",StringComparison.Ordinal);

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
        ClearFieldHooks();
        ClearAssets();
    }
}
