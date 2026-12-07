using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using static AtlasGeometry;

public sealed class VicksAtlas : GameModification
{
    const string Id="ana.hexofsteel.vicksburg.atlas";
    const string SpritePrefix="ANA Vicks Plate ";
    static string folder;
    static AtlasGeometry active;
    static readonly HashSet<AtlasGeometry> failed=new HashSet<AtlasGeometry>();
    static Color32[] sheet;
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
        try { patch.Patch(target,postfix:new HarmonyMethod(typeof(VicksAtlas),nameof(Repaint))); }
        catch(Exception e) { OnModUnloaded();Log(e.Message); }
    }
    static void Log(string s)=>Debug.Log("ANA Vicksburg Atlas: "+s);
    static bool[] MakeMask(){
        var result=new bool[Size*Size];
        for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)result[y*Size+x]=active.Inside(x,y);
        return result;
    }
    static void Load(){
        if(sheet!=null)return;
        string file=Path.Combine(folder,active.FileName);
        var t=new Texture2D(2,2,TextureFormat.RGB24,false);
        try {
            var info=new FileInfo(file);
            if(info.Length>6*1024*1024 || !ImageConversion.LoadImage(t,File.ReadAllBytes(file),false)
               || t.width!=active.Width || t.height!=active.Height)
                throw new InvalidDataException("Invalid "+active.Key+" plate dimensions.");
            sheet=t.GetPixels32();
        } finally { UnityEngine.Object.Destroy(t); }
    }
    static int Lerp(int a,int b,float t)=>(int)(a+(b-a)*t+.5f);
    static Color32 Sample(float east,float south,bool alpha){
        int Width=active.Width,Height=active.Height;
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
        try {
            var g=GameData.Instance;
            var m=g?.map;
            if(m==null||g.isPBEM||g.isFromMapEditor||MultiplayerManager.IsRealtimeMultiplayer())return;
            board=Select(m.ScenarioName,m.SizeX,m.SizeY);
            if(board!=null&&failed.Contains(board))return;
            if(board!=active){
                Clear();active=board;
                if(active!=null)mask=MakeMask();
            }
            if(board==null||failed.Contains(board))return;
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
            if(board!=null)failed.Add(board);
            Clear();Log("Atlas disabled for this board; using original tiles: "+e.Message);
        }
    }
    static void Clear(){
        foreach(var p in originals)if(p.Key!=null&&IsAtlas(p.Key.sprite))p.Key.sprite=p.Value;
        originals.Clear();
        foreach(var page in pages.Values)foreach(var s in page)if(s!=null)UnityEngine.Object.Destroy(s);
        pages.Clear();
        foreach(var t in textures)if(t!=null)UnityEngine.Object.Destroy(t);
        textures.Clear();sheet=null;mask=null;active=null;
    }
    public override void OnModUnloaded(){patch?.UnpatchAll(Id);patch=null;Clear();}
}
