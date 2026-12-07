using System;

internal sealed class AtlasGeometry
{
    internal const int Size=112, Across=10, PageSize=Across*Across;
    internal static readonly AtlasGeometry Assaults=new AtlasGeometry("Assaults",60,48,2000,2180,41.56922f,36f);
    internal static readonly AtlasGeometry Campaign=new AtlasGeometry("Campaign",63,73,2646,1984,36f,31.176915f);
    internal readonly string Key,FileName;
    internal readonly int Columns,Rows,Width,Height;
    internal readonly float Spacing,Pitch,Ppu;
    AtlasGeometry(string key,int columns,int rows,int width,int height,float spacing,float pitch) {
        Key=key;FileName="Vicksburg "+key+" Atlas.jpg";
        Columns=columns;Rows=rows;Width=width;Height=height;Spacing=spacing;Pitch=pitch;Ppu=(Size/56f)*Spacing/5.1f;
    }
    bool Matches(string title,int x,int y) {
        string prefix="ANA - Vicksburg 1863 - "+Key+" - ";
        return x==Columns&&y==Rows&&(title==prefix+"Union"||title==prefix+"Confederate");
    }
    internal static AtlasGeometry Select(string title,int x,int y) =>
        Assaults.Matches(title,x,y) ? Assaults : Campaign.Matches(title,x,y) ? Campaign : null;

    // The game's X points south on the north-up sheet. Its Y points east;
    // even X columns are staggered half a hex.
    internal float East(int x,int y)=> (Key=="Campaign"?18f:0f)+Spacing*(y+((x&1)==0?.5f:0f));
    internal float South(int x)=>24f+Pitch*x;
    float InTile(int p)=>(p+.5f-Size*.5f)/Ppu;
    internal float EastPixel(int x,int y,int py)=>East(x,y)+InTile(py)*Spacing/5.1f;
    internal float SouthPixel(int x,int px)=>South(x)+InTile(px)*Pitch/4.42f;
    internal bool Inside(int px,int py) {
        float dx=Math.Abs(InTile(px)),dy=Math.Abs(InTile(py));
        // Match the native hitbox plus half a texture sample; never changes input.
        return dy<=2.65f && dx<=3.06f*(1f-.5f*dy/2.65f);
    }
}
