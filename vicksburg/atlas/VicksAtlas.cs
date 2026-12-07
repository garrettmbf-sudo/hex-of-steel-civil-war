using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using static AtlasGeometry;

public sealed partial class VicksAtlas : GameModification
{
    const string Id="ana.hexofsteel.vicksburg.atlas";
    const string SpritePrefix="ANA Vicks Plate ";
    static string folder;
    static AtlasGeometry active;
    static bool registeredRiver;
    static readonly HashSet<(AtlasGeometry,bool)> failed=new HashSet<(AtlasGeometry,bool)>();
    static Color32[] sheet;
    static int sheetScale=1;
    static FieldInfo field;
    static bool[] mask;
    static readonly Dictionary<int, Sprite[]> pages=new Dictionary<int, Sprite[]>();
    static readonly List<Texture2D> textures=new List<Texture2D>();
    static readonly Dictionary<SpriteRenderer,Sprite> originals=new Dictionary<SpriteRenderer,Sprite>();
    Harmony patch;

    public VicksAtlas(Mod mod):base(mod) {}
    public override void OnModInitialization(Mod mod)
    {
        if(patch!=null)return;
        folder=Path.Combine(mod.InstallLocation,"Landscape");
        var target=AccessTools.Method(typeof(TileGO),"SetSprite",Type.EmptyTypes);
        field=AccessTools.Field(typeof(TileGO),"_spriteRenderer");
        if (target?.ReturnType!=typeof(void)||field?.FieldType!=typeof(SpriteRenderer)) {
            Log("Asset or compatible tile hook unavailable. Using the native board.");return;
        }
        failed.Clear();
        patch=new Harmony(Id);
        try {
            patch.Patch(target,postfix:new HarmonyMethod(typeof(VicksAtlas),nameof(Repaint)));
            var facing=AccessTools.Method(typeof(UnitGO),"SetUnitRotation",Type.EmptyTypes);
            if(facing?.ReturnType==typeof(void))
                patch.Patch(facing,postfix:new HarmonyMethod(typeof(VicksAtlas),nameof(KeepCounterUpright)) { priority=Priority.Last });
            else Log("Compatible counter orientation hook not available.");
            InstallPresentationHooks(patch);
            Log("Polish test hooks registered; corrected and legacy campaign atlases remain separate.");
        } catch(Exception e) { OnModUnloaded();Log(e.Message); }
    }
    static AtlasGeometry LiveBoard() {
        var g=GameData.Instance;var m=g?.map;
        if(m==null||g.isPBEM||g.offlinePBEM||g.isFromMapEditor||MultiplayerManager.IsRealtimeMultiplayer())return null;
        return Select(m.ScenarioName,m.SizeX,m.SizeY);
    }
    static void KeepCounterUpright(UnitGO __instance) {
        // These are printed chits, not the native rotating stock unit art.
        // Only the sprite is reset. Facing, movement and attack state stay native.
        if(__instance?.unitSprite==null||__instance.unit?.Name?.StartsWith("ANA ",StringComparison.Ordinal)!=true)return;
        if(LiveBoard()==null||UIManager.isNATO)return;
        __instance.unitSprite.transform.rotation=BoardRoll;
    }
    static void Log(string s)=>Debug.Log("ANA Vicksburg Atlas: "+s);
    static bool[] MakeMask(){
        var result=new bool[Size*Size];
        for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)result[y*Size+x]=active.Inside(x,y);
        return result;
    }
    static bool HasPeriodBend(AtlasGeometry board) {
        if(board!=Campaign)return false;
        var tiles=GameData.Instance?.map?.TilesTable;
        if(tiles==null||tiles.GetLength(0)!=Campaign.Columns||tiles.GetLength(1)!=Campaign.Rows)return false;
        // The old board has a dry 11:22 slot. The corrected board has two
        // newly flooded tiles; use both markers before replacing an atlas.
        return Water(tiles[22,22])&&Water(tiles[21,22]);
    }
    static bool Water(Tile tile) => tile?.Name=="ANA Vicks Water"
        || tile?.Name?.StartsWith("ANA Vicks River ",StringComparison.Ordinal)==true;
    static void Load(){
        if(sheet!=null)return;
        var hd=Path.Combine(folder,"Vicksburg "+active.Key+" Atlas HD.jpg");
        sheetScale=1;
        if(registeredRiver){
            foreach(var candidate in RiverAtlasOptions.For(SystemInfo.maxTextureSize,Math.Max(active.Width,active.Height))){
                var path=Path.Combine(folder,candidate.File);
                if(!File.Exists(path))continue;
                try {
                    sheet=ReadSheet(path,candidate.Scale);
                    sheetScale=candidate.Scale;
                    Log("Loaded "+candidate.File+" at scale "+sheetScale+" for the corrected campaign.");
                    return;
                } catch(Exception e) { Log("Skipping "+candidate.File+": "+e.Message); }
            }
            throw new InvalidDataException("No compatible registered-river sheet. Using the native board.");
        }
        var ground=Path.Combine(folder,"Vicksburg "+active.Key+" Ground.jpg");
        int groundScale=active==AtlasGeometry.Assaults?3:2;
        if(File.Exists(ground)&&Math.Max(active.Width,active.Height)*groundScale<=SystemInfo.maxTextureSize) {
            try { sheet=ReadSheet(ground,groundScale);sheetScale=groundScale;Log("Loaded "+Path.GetFileName(ground)+" for "+active.Key+".");return; }
            catch(Exception e){Log("Continuous ground unavailable; trying the prior atlas: "+e.Message);}
        }
        if(File.Exists(hd)&&Math.Max(active.Width,active.Height)*2<=SystemInfo.maxTextureSize) {
            try { sheet=ReadSheet(hd,2);sheetScale=2;return; }
            catch(Exception e){Log("HD sheet unavailable; using the standard plate: "+e.Message);}
        }
        sheet=ReadSheet(Path.Combine(folder,active.FileName),1);
    }
    static Color32[] ReadSheet(string file,int scale) {
        var info=new FileInfo(file);
        if(!info.Exists||info.Length>16*1024*1024)throw new InvalidDataException("Invalid art file size.");
        var t=new Texture2D(2,2,TextureFormat.RGB24,false);
        try {
            if(!ImageConversion.LoadImage(t,File.ReadAllBytes(file),false)
               ||t.width!=active.Width*scale||t.height!=active.Height*scale)
                throw new InvalidDataException("Invalid "+active.Key+" plate dimensions.");
            return t.GetPixels32();
        } finally { UnityEngine.Object.Destroy(t); }
    }
    static int Lerp(int a,int b,float t)=>(int)(a+(b-a)*t+.5f);
    static Color32 Sample(float east,float south,bool alpha){
        int Width=active.Width*sheetScale,Height=active.Height*sheetScale;
        east*=sheetScale;south*=sheetScale;
        float x=Math.Max(0f,Math.Min(Width-1,east-.5f));
        float y=Math.Max(0f,Math.Min(Height-1,Height-.5f-south));
        int ix=(int)x,iy=(int)y,jx=Math.Min(ix+1,Width-1),jy=Math.Min(iy+1,Height-1);
        float u=x-ix,v=y-iy;
        var a=sheet[iy*Width+ix];var b=sheet[iy*Width+jx];
        var c=sheet[jy*Width+ix];var d=sheet[jy*Width+jx];
        return new Color32((byte)Lerp(Lerp(a.r,b.r,u),Lerp(c.r,d.r,u),v),
          (byte)Lerp(Lerp(a.g,b.g,u),Lerp(c.g,d.g,u),v),(byte)Lerp(Lerp(a.b,b.b,u),Lerp(c.b,d.b,u),v),
          alpha?(byte)255:(byte)0);
    }
    static Sprite SpriteAt(int id)
    {
        int Columns=active.Columns, Rows=active.Rows;
        int pageNumber=id/PageSize;
        if(!pages.TryGetValue(pageNumber,out var sprites)){
            Load();
            int start=pageNumber*PageSize,count=Math.Min(PageSize,Columns*Rows-start);
            int w=Math.Min(count,Across)*Size,h=((count+Across-1)/Across)*Size;
            var pixel=new Color32[w*h];
            for(int i=0;i<count;i++){
                int k=start+i,x=k/Rows,y=k%Rows,ax=(i%Across)*Size,ay=(i/Across)*Size;
                for(int py=0;py<Size;py++){
                    float east=active.EastPixel(x,y,py);
                    for(int px=0;px<Size;px++)pixel[(ay+py)*w+ax+px]=Sample(east,active.SouthPixel(x,px),mask[py*Size+px]);
                }
            }
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            textures.Add(tex);
            tex.name="ANA Vicksburg atlas page "+pageNumber;tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            tex.SetPixels32(pixel);tex.Apply(false,true);
            sprites=new Sprite[count];pages.Add(pageNumber,sprites);
            for(int i=0;i<count;i++){
                sprites[i]=Sprite.Create(tex,new Rect((i%Across)*Size,(i/Across)*Size,Size,Size),
                    new Vector2(.5f,.5f),active.Ppu,0,SpriteMeshType.FullRect);
                sprites[i].name=SpritePrefix+(start+i);
            }
            if (pages.Count==(Columns*Rows+PageSize-1)/PageSize) sheet=null;
        }
        return sprites[id%PageSize];
    }
    static bool IsAtlas(Sprite s)=>s!=null && s.name.StartsWith(SpritePrefix,StringComparison.Ordinal);
    static void Repaint(TileGO __instance)
    {
        if(__instance==null)return;
        AtlasGeometry board=null;
        bool corrected=false;
        try {
            board=LiveBoard();
            corrected=HasPeriodBend(board);
            if(board!=null&&failed.Contains((board,corrected)))return;
            if(board!=active||corrected!=registeredRiver){
                Clear();active=board;registeredRiver=corrected;
                if(active!=null)mask=MakeMask();
            }
            if(board==null||failed.Contains((board,corrected)))return;
            int Columns=board.Columns,Rows=board.Rows;
            var t=__instance.tile;
            if(t==null||t.Name?.StartsWith("ANA ",StringComparison.Ordinal)!=true||t.PosX<0||t.PosX>=Columns||t.PosY<0||t.PosY>=Rows)return;
            var r=(SpriteRenderer)field.GetValue(__instance);
            if(r==null||r.sprite==null)return;
            if(t.IsBridgeDestroyed) {
                if(IsAtlas(r.sprite)&&originals.TryGetValue(r,out var prior))r.sprite=prior;
                originals.Remove(r);return;
            }
            if(originals.Count>Columns*Rows+64){
                var stale=new List<SpriteRenderer>();
                foreach(var o in originals.Keys)if(o==null)stale.Add(o);
                foreach(var o in stale)originals.Remove(o);
            }
            if(!IsAtlas(r.sprite))originals[r]=r.sprite;
            r.sprite=SpriteAt(t.PosX*Rows+t.PosY);
        } catch(Exception e) {
            if(board!=null)failed.Add((board,corrected));
            Clear();Log("Atlas disabled for this board; using original tiles: "+e.Message);
        }
    }
    static void Clear(){
        foreach(var p in originals)if(p.Key!=null&&IsAtlas(p.Key.sprite))p.Key.sprite=p.Value;
        originals.Clear();
        foreach(var page in pages.Values)foreach(var s in page)if(s!=null)UnityEngine.Object.Destroy(s);
        pages.Clear();
        foreach(var t in textures)if(t!=null)UnityEngine.Object.Destroy(t);
        textures.Clear();sheet=null;sheetScale=1;mask=null;active=null;registeredRiver=false;
    }
    public override void OnModUnloaded(){patch?.UnpatchAll(Id);patch=null;RestorePresentation();Clear();}
}

