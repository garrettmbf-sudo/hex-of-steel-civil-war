using System;
using System.Linq;
void Is(bool b){if(!b)throw new Exception("Wrong river atlas fallback");}
var expected=new[]{("Vicksburg Campaign Transport Atlas.jpg",2),
 ("Vicksburg Campaign Transport Atlas SD.jpg",1),("Vicksburg Campaign River Atlas.jpg",2)};
Is(RiverAtlasOptions.For(8192,2646).SequenceEqual(expected));
Is(RiverAtlasOptions.For(5292,2646).SequenceEqual(expected));
Is(RiverAtlasOptions.For(5291,2646).SequenceEqual(expected.Skip(1).Take(1)));
Is(RiverAtlasOptions.For(4096,2646).SequenceEqual(expected.Skip(1).Take(1)));
Is(RiverAtlasOptions.For(2646,2646).SequenceEqual(expected.Skip(1).Take(1)));
Is(!RiverAtlasOptions.For(2645,2646).Any());
Console.WriteLine("Six texture-limit/fallback checks passed.");
