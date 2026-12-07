using System;

internal static class AtlasGeometry
{
    internal const int Columns=60, Rows=48, Width=2000, Height=2180;
    internal const int Size=56, Across=16, PageSize=Across*Across;
    internal const float Ppu=41.56922f/5.1f;
    internal const string Prefix="ANA - Vicksburg 1863 - Assaults - ";

    internal static bool Scope(string title,int x,int y) =>
        x==Columns && y==Rows && (title==Prefix+"Union" || title==Prefix+"Confederate");

    // The Hex of Steel X axis points down the historical sheet. Native Y
    // points east, with even columns staggered by half a hex.
    internal static float East(int x,int y) => 41.56922f*(y + ((x&1)==0 ? .5f : 0f));
    internal static float South(int x) => 24f+36f*x;
    internal static float InTile(int p) => (p+.5f-Size*.5f)/Ppu;
    internal static float EastPixel(int x,int y,int by) => East(x,y)+InTile(by)*41.56922f/5.1f;
    internal static float SouthPixel(int x,int bx) => South(x)+InTile(bx)*36f/4.42f;
    internal static bool Inside(int px,int py) {
        float dx=Math.Abs(InTile(px)),dy=Math.Abs(InTile(py));
        // Minor visual bleed covers pixel-rounding seams without changing hitboxes.
        return dy<=2.63f && dx<=3.04f*(1f-.5f*dy/2.63f);
    }
}
