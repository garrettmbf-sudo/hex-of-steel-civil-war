"""Keep original art/sight arrays immutable; translate native local coordinates once."""
def change(p,a,b):
    s=p.read_text(encoding="utf-8-sig")
    if a not in s:raise ValueError(str(p)+": missing "+a)
    p.write_text(s.replace(a,b),encoding="utf-8")
def adapt(dest,name):
    if name=="Ana.FieldFire":
        p=dest/"FieldFireMod.cs"
        change(p,"x==SightBoard.Columns && y==SightBoard.Rows","x==16 && y==19")
        change(p,"survey.FireScreen(start.PosX,start.PosY,target.PosX,target.PosY)","survey.FireScreen(start.PosX+16,start.PosY+9,target.PosX+16,target.PosY+9)")
        p=dest/"BatterySight.cs"
        change(p,"public readonly int Q,R,Z;","public readonly int Q,R,Z,X,Y;")
        change(p,"public Hex(int q,int r,int z,bool forest){Q=q;R=r;Z=z;Forest=forest;}","public Hex(int q,int r,int z,bool forest,int x,int y){Q=q;R=r;Z=z;Forest=forest;X=x;Y=y;}")
        change(p,"new Hex(v[2],v[3],v[4],v[5]==1)","new Hex(v[2],v[3],v[4],v[5]==1,x,y)")
        change(p,"if(!InBounds(fromX,fromY)||!InBounds(toX,toY))","if(!InSector(fromX,fromY)||!InSector(toX,toY))")
        change(p,"||Distance(mid,b)!=1)continue;","||Distance(mid,b)!=1||!InSector(mid.X,mid.Y))continue;")
        change(p,"static bool InBounds(int x,int y)","static bool InSector(int x,int y)=>x>=16&&x<32&&y>=9&&y<28;\n        static bool InBounds(int x,int y)")
    else:
        p=dest/"LandscapeMod.cs"
        change(p,"Cols = 35, Rows = 30","Cols = 16, Rows = 19")
        change(p,"NativeX(x)-X0","NativeX(x+16)-X0")
        change(p,"NativeY(x,y)-Y0","NativeY(x+16,y+9)-Y0")
        # Original full HD plate retained; load only the 304 cropped sprites.
        change(p,"ana.hexofsteel.chickamauga.landscape","ana.hexofsteel.brotherton.landscape")
        change(p,'markGrid=File.Exists(Path.Combine(dir,"ShowHexGrid.option"));','markGrid=!File.Exists(Path.Combine(dir,"HideHexGrid.option"));')
        change(p,"p.r*.85f","p.r*.90f")
        change(p,"p.g*.85f","p.g*.90f")
        change(p,"p.b*.85f","p.b*.90f")
        p=dest/"FieldReadout.cs"
        change(p,"GroundElevation[x*Rows+y]","GroundElevation[(x+16)*30+y+9]")
        # Resolve a conflicting inherited alias: keep the native source roster name.
        change(p,'        {"ANA Fenner’s Louisiana Battery [stewart-battery]","Eufaula Artillery (Alabama Battery)"},','        // Use the scenario roster name for this representative battery.')
        p=dest/"TerrainLens.cs"
        change(p,"if (x==32 && y==13)","x+=16;y+=9;\n        if (x==32 && y==13)")
        change(p,"RoadNames.TryGetValue(x*Rows+y","RoadNames.TryGetValue((x+16)*30+y+9")
        change(p,"GroundLandmarks.TryGetValue(x*Rows+y","GroundLandmarks.TryGetValue((x+16)*30+y+9")
