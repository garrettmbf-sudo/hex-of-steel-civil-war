using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public sealed class GatesGroundMod : GameModification {
    const string PatchId="ana.hexofsteel.atlanta.ground.1";
    const string Title="GOG - Atlanta 1864 - Campaign Return Preview - ";
    const string ArtSprite="GOG Ground / ",CrossingSprite="GOG Crossing / ";
    const int CrossingSize=264;
    const int Columns=120,Rows=67,Size=132,Across=10,PerPage=100;
    const float Ppu=Size/6.12f,Spacing=5.1f*Ppu,Pitch=Spacing*.866025403784f;
    static string folder;
    static Map current;
    static bool failed;
    static int W,H,Band;
    static float east0,south0;
    static string rails;
    static FieldInfo renderer;
    static Harmony patch;
    static readonly Dictionary<int,Color32[]> source=new Dictionary<int,Color32[]>();
    static readonly Queue<int> order=new Queue<int>();
    static readonly Dictionary<int,Sprite[]> pages=new Dictionary<int,Sprite[]>();
    static readonly List<Texture2D> textures=new List<Texture2D>();
    static readonly Dictionary<SpriteRenderer,Sprite> previous=new Dictionary<SpriteRenderer,Sprite>();
    static readonly bool[] mask=Mask(Size);
    static readonly bool[] crossingMask=Mask(CrossingSize);
    static readonly Dictionary<string,Sprite> crossings=new Dictionary<string,Sprite>();
    static readonly HashSet<int> towns=new HashSet<int>();
    static readonly HashSet<int> closeDetail=new HashSet<int>();
    static readonly HashSet<int> waterwayBridges=new HashSet<int>();
    static readonly HashSet<string> missingCrossings=new HashSet<string>();
    public GatesGroundMod(Mod mod):base(mod){}
    public override void OnModInitialization(Mod mod){
        if(patch!=null)return;
        try{
            folder=Path.Combine(mod.InstallLocation,"Landscape");
            var hook=AccessTools.Method(typeof(TileGO),"SetSprite",Type.EmptyTypes);
            renderer=AccessTools.Field(typeof(TileGO),"_spriteRenderer");
            if(hook?.ReturnType!=typeof(void)||renderer?.FieldType!=typeof(SpriteRenderer))
                throw new MissingMethodException("Native terrain renderer changed");
            patch=new Harmony(PatchId);
            patch.Patch(hook,postfix:new HarmonyMethod(typeof(GatesGroundMod),nameof(Repaint)));
            Log("Painted Ground registered. Existing map and rules are unchanged.");
        }catch(Exception ex){OnModUnloaded();Log("Native terrain retained: "+ex.Message);}
    }
    public override void OnModUnloaded(){patch?.UnpatchAll(PatchId);patch=null;Clear();current=null;failed=false;folder=null;}
    static void Log(string s)=>Debug.Log("Gates of Georgia ground: "+s);
    static Map Board(){
        var d=GameData.Instance;var m=d?.map;
        return m!=null&&m.SizeX==Columns&&m.SizeY==Rows&&!d.isPBEM&&!d.offlinePBEM&&!d.isFromMapEditor&&
            (m.ScenarioName==Title+"Union"||m.ScenarioName==Title+"Confederate")&&!MultiplayerManager.IsRealtimeMultiplayer()?m:null;
    }
    static void Settings(){
        var vals=File.ReadAllText(Path.Combine(folder,"layout.txt")).Trim().Split('|');
        if(vals.Length!=5)throw new InvalidDataException("Bad ground layout.");
        W=int.Parse(vals[0],CultureInfo.InvariantCulture);H=int.Parse(vals[1],CultureInfo.InvariantCulture);
        Band=int.Parse(vals[2],CultureInfo.InvariantCulture);
        east0=float.Parse(vals[3],CultureInfo.InvariantCulture);south0=float.Parse(vals[4],CultureInfo.InvariantCulture);
        rails=File.ReadAllText(Path.Combine(folder,"rails.txt")).Trim();
        var townIndex=Path.Combine(folder,"towns.txt");
        if(File.Exists(townIndex)){
            foreach(var row in File.ReadAllLines(townIndex)){
                if(!int.TryParse(row,NumberStyles.None,CultureInfo.InvariantCulture,out var tile)
                    ||tile<0||tile>=Columns*Rows||!towns.Add(tile))
                    throw new InvalidDataException("Invalid town art registration.");
            }
        }
        var waterIndex=Path.Combine(folder,"waterways.txt");
        if(File.Exists(waterIndex)){
            foreach(var row in File.ReadAllLines(waterIndex)){
                if(!int.TryParse(row,NumberStyles.None,CultureInfo.InvariantCulture,out var tile)||
                   tile<0||tile>=Columns*Rows||!waterwayBridges.Add(tile))
                    throw new InvalidDataException("Invalid waterways crossing registration.");
            }
            if(waterwayBridges.Count!=10)throw new InvalidDataException("Expected ten waterways state groups.");
        }
        var closeIndex=Path.Combine(folder,"close-detail.txt");
        if(File.Exists(closeIndex)){
            foreach(var row in File.ReadAllLines(closeIndex))
                if(!int.TryParse(row,NumberStyles.None,CultureInfo.InvariantCulture,out var tile)
                   ||tile<0||tile>=Columns*Rows||!closeDetail.Add(tile))
                    throw new InvalidDataException("Invalid close-detail registration.");
        }
        if(W<7600||W>8192||H<11500||H>12400||Band!=512||rails.Length!=Columns*Rows||
           east0<100||south0<100||east0+Spacing*Rows+Size>W||
           south0+Pitch*(Columns-1)+Size>H||W>SystemInfo.maxTextureSize||
           !SystemInfo.SupportsTextureFormat(TextureFormat.DXT5))
            throw new InvalidDataException("Matching dimensions and DXT5 desktop texture support required.");
    }
    static bool[] Mask(int size){
        var m=new bool[size*size];float ppu=size/6.12f;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=Math.Abs((x+.5f-size*.5f)/ppu),dy=Math.Abs((y+.5f-size*.5f)/ppu);
            m[y*size+x]=dy<=2.65f&&dx<=3.06f*(1f-.5f*dy/2.65f);
        }
        return m;
    }
    static Color32[] Source(int i){
        if(source.TryGetValue(i,out var pixels))return pixels;
        if(order.Count>=2)source.Remove(order.Dequeue());
        string file=Path.Combine(folder,"ground-"+i.ToString("D2",CultureInfo.InvariantCulture)+".jpg");
        var entry=new FileInfo(file);
        if(!entry.Exists||entry.Length>4*1024*1024)throw new InvalidDataException("Invalid band "+i);
        var read=new Texture2D(2,2,TextureFormat.RGB24,false);
        try{
            if(!ImageConversion.LoadImage(read,File.ReadAllBytes(file),false)||
                read.width!=W||read.height!=Math.Min(Band,H-i*Band))throw new InvalidDataException("Wrong band resolution "+i);
            pixels=read.GetPixels32();
            source.Add(i,pixels);order.Enqueue(i);
            return pixels;
        }finally{UnityEngine.Object.Destroy(read);}
    }
    static Color32[] Row(int y,out int offset){
        int i=y/Band, local=y-i*Band, rows=Math.Min(Band,H-i*Band);
        offset=(rows-1-local)*W;return Source(i);
    }
    static byte Blend(byte a,byte b,byte c,byte d,float u,float v)=>
        (byte)((a+(b-a)*u)*(1-v)+(c+(d-c)*u)*v+.5f);
    static Sprite Piece(int id){
        int p=id/PerPage;
        if(!pages.TryGetValue(p,out var pieces)){
            int start=p*PerPage,count=Math.Min(PerPage,Columns*Rows-start);
            int w=Across*Size,h=((count+Across-1)/Across)*Size;
            var pixels=new Color32[w*h];
            for(int i=0;i<count;i++){
                int cell=start+i,x=cell/Rows,y=cell%Rows;
                float e=east0+Spacing*(y+(x%2==0?.5f:0f));
                float s=south0+Pitch*x;
                int ox=i%Across*Size,oy=i/Across*Size;
                // Only two source-row lookups per sample column, instead
                // of a hash lookup for each of the four pixels of each texel.
                for(int sx=0;sx<Size;sx++){
                    float south=s+(sx+.5f-Size*.5f)*Pitch/(4.42f*Ppu)-.5f;
                    int iy=(int)south;float v=south-iy;
                    var row0=Row(iy,out int off0);var row1=Row(iy+1,out int off1);
                    float eStart=e-Size*.5f;
                    int j0=(int)eStart;float u=eStart-j0;
                    for(int sy=0;sy<Size;sy++){
                        if(!mask[sy*Size+sx])continue;
                        int j=j0+sy;
                        var a=row0[off0+j];var b=row0[off0+j+1];var c=row1[off1+j];var d=row1[off1+j+1];
                        pixels[(oy+sy)*w+ox+sx]=new Color32(Blend(a.r,b.r,c.r,d.r,u,v),
                          Blend(a.g,b.g,c.g,d.g,u,v),Blend(a.b,b.b,c.b,d.b,u,v),255);
                    }
                }
            }
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            textures.Add(tex);
            tex.name="GOG Ground page "+p;tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);tex.Apply(false,false);tex.Compress(false);
            if(tex.format!=TextureFormat.DXT5)throw new InvalidDataException("Texture page compression unavailable.");
            tex.Apply(false,true);
            pieces=new Sprite[count];pages.Add(p,pieces);
            for(int i=0;i<count;i++){
                pieces[i]=Sprite.Create(tex,new Rect(i%Across*Size,i/Across*Size,Size,Size),new Vector2(.5f,.5f),Ppu,0,SpriteMeshType.FullRect);
                pieces[i].name=ArtSprite+(start+i);
            }
            if(pages.Count==(Columns*Rows+PerPage-1)/PerPage){source.Clear();order.Clear();Log("All 8040 terrain pieces registered.");}
        }
        return pieces[id%PerPage];
    }
    static bool Painted(Sprite s)=>s!=null&&(s.name.StartsWith(ArtSprite,StringComparison.Ordinal)||
        s.name.StartsWith(CrossingSprite,StringComparison.Ordinal));
    static bool SouthernBoard;
    static Sprite Crossing(int id,Tile t){
        // All local plates use the exact Resaca Atlas footprint.
        if(W!=7763||H!=11785||Math.Abs(east0-224)>.01f||Math.Abs(south0-224)>.01f)return null;
        string number=id.ToString(CultureInfo.InvariantCulture);
        if(waterwayBridges.Contains(id)&&t.Bridge){
            string state=t.IsBridgeDestroyed?"closed":rails[id]=='1'&&!t.Railroad?"untracked":"open";
            return Plate(number+"-"+state,false);
        }
        bool fordSite=id==5546||id==5613||id==5747;
        bool oldSite=id==2505||id==2571||id==2770;
        bool dug=id==1697||id==1698||id==1763;
        bool road=SouthernBoard&&id>=5406&&id<=6286&&(t.Type=="Road"||id==5406);
        if(!dug&&!road&&!(t.Bridge&&(oldSite||SouthernBoard&&fordSite)))return null;
        string key=(oldSite||fordSite) && t.Bridge?number+"-"+
            (t.IsBridgeDestroyed?"closed":id==2505&&!t.Railroad?"untracked":"open"):number+"-road";
        return Plate(key,dug);
    }
    static Sprite Plate(string key,bool ground){
        if(crossings.TryGetValue(key,out var sprite))return sprite;
        if(missingCrossings.Contains(key))return null;
        string file=Path.Combine(folder,"Crossings",key+".png");
        if(!File.Exists(file)){missingCrossings.Add(key);return null;}
        Texture2D decode=null,tex=null;
        try{
            if(new FileInfo(file).Length>256*1024)throw new InvalidDataException("Oversized crossing sprite");
            // PNG loading replaces Unity texture metadata, so decode into a
            // staging texture and explicitly create the mipmapped game sprite.
            decode=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(!ImageConversion.LoadImage(decode,File.ReadAllBytes(file),false)||
                decode.width!=CrossingSize||decode.height!=CrossingSize)
                throw new InvalidDataException("Wrong crossing sprite resolution");
            var pixels=decode.GetPixels32();
            for(int i=0;i<pixels.Length;i++)if(!crossingMask[i])pixels[i].a=0;
            tex=new Texture2D(CrossingSize,CrossingSize,TextureFormat.RGBA32,true);
            tex.name=CrossingSprite+key;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);tex.Apply(true,true);
            sprite=Sprite.Create(tex,new Rect(0,0,CrossingSize,CrossingSize),new Vector2(.5f,.5f),
                CrossingSize/6.12f,0,SpriteMeshType.FullRect);
            sprite.name=(ground?ArtSprite:CrossingSprite)+key;
            textures.Add(tex);tex=null;crossings.Add(key,sprite);
            return sprite;
        }catch(Exception e){missingCrossings.Add(key);Log("Crossing "+key+" kept its previous art: "+e.Message);return null;}
        finally{
            if(decode!=null)UnityEngine.Object.Destroy(decode);
            if(tex!=null)UnityEngine.Object.Destroy(tex);
        }
    }
    static void Repaint(TileGO __instance){
        if(__instance==null)return;
        try{
            var m=Board();
            if(m!=current){
                Clear();current=m;failed=false;
                if(m!=null){
                    var wagon=m.TilesTable[38,25];
                    if(wagon?.Name?.StartsWith("GOG Resaca Wagon Bridge",StringComparison.Ordinal)!=true)
                        throw new InvalidDataException("0.6.7 crossing board required; use a fresh campaign.");
                    Settings();
                    SouthernBoard=m.TilesTable[82,52]?.Name?.StartsWith("GOG Isom’s Ferry Pontoon",StringComparison.Ordinal)==true;
                    // 5546 corresponds to (82,52) on the 67-row board.
                }
            }
            if(m==null||failed)return;
            var t=__instance.tile;
            if(t==null||t.Name?.StartsWith("GOG ",StringComparison.Ordinal)!=true||
               t.PosX<0||t.PosX>=Columns||t.PosY<0||t.PosY>=Rows)return;
            var r=(SpriteRenderer)renderer.GetValue(__instance);
            if(r==null||r.sprite==null)return;
            int id=t.PosX*Rows+t.PosY;
            // These complete crossing variants keep the continuous atlas
            // terrain. The previous optional pontoon layer only recognizes
            // ArtSprite and therefore stays hidden when the variant is used.
            var crossing=Crossing(id,t);
            if(crossing==null&&((id!=2770&&t.IsBridgeDestroyed)||(rails[id]=='1'&&!t.Railroad))){
                if(Painted(r.sprite)&&previous.TryGetValue(r,out var original))r.sprite=original;
                previous.Remove(r);
                return;
            }
            if(!Painted(r.sprite))previous[r]=r.sprite;
            // A town detail plate is a full hex in the same rendering
            // registration. Check state-specific crossing art first and
            // retain the stock fallback for genuinely cut track.
            var town=crossing==null&&SouthernBoard&&towns.Contains(id)
                ?Plate(id.ToString(CultureInfo.InvariantCulture)+"-town",true):null;
            var detail=crossing==null&&town==null&&closeDetail.Contains(id)&&
                W==7763&&H==11785&&Math.Abs(east0-224)<.01f&&Math.Abs(south0-224)<.01f
                ?Plate(id.ToString(CultureInfo.InvariantCulture)+"-detail",true):null;
            r.sprite=crossing??town??detail??Piece(id);
        }catch(Exception e){
            failed=true;Clear();Log("Paint disabled for this load; native terrain retained. "+e.Message);
        }
    }
    static void Clear(){
        foreach(var x in previous)if(x.Key!=null&&Painted(x.Key.sprite))x.Key.sprite=x.Value;
        previous.Clear();
        foreach(var a in pages.Values)foreach(var s in a)if(s!=null)UnityEngine.Object.Destroy(s);
        pages.Clear();
        foreach(var s in crossings.Values)if(s!=null)UnityEngine.Object.Destroy(s);
        crossings.Clear();missingCrossings.Clear();
        foreach(var t in textures)if(t!=null)UnityEngine.Object.Destroy(t);
        textures.Clear();source.Clear();order.Clear();towns.Clear();closeDetail.Clear();waterwayBridges.Clear();rails=null;SouthernBoard=false;
    }
}
