namespace GatesOfGeorgia.NorthUp {
    internal static class Orientation {
        // Live board native positive X is geographic south, positive Y east.
        internal static (float east,float north) Screen(float nativeX,float nativeY)=>(nativeY,-nativeX);
        internal static (float x,float y) World(float east,float north)=>(-north,east);
        internal static bool Local(string title,int w,int h,bool editor,bool network)=>
            !editor&&!network&&w==120&&h==67&&
            (title=="GOG - Atlanta 1864 - Campaign Return Preview - Union"||
             title=="GOG - Atlanta 1864 - Campaign Return Preview - Confederate");
    }
}
