using System.Collections.Generic;

// Ordered assets for the registered period grid only. Legacy grid selection
// is intentionally outside this type; neither list can cross that boundary.
internal static class RiverAtlasOptions
{
    internal static IEnumerable<(string File,int Scale)> For(int gpuLimit,int longestSide)
    {
        if (gpuLimit>=2*longestSide)
            yield return ("Vicksburg Campaign Transport Atlas.jpg",2);
        if (gpuLimit>=longestSide)
            yield return ("Vicksburg Campaign Transport Atlas SD.jpg",1);
        if (gpuLimit>=2*longestSide)
            yield return ("Vicksburg Campaign River Atlas.jpg",2);
    }
}
