using System;
using System.Collections.Generic;

namespace GatesOfGeorgia {
    // Preserve the state stored on each cell, not the opening atlas mask:
    // deliberately cut rails stay cut when a save reloads.
    internal sealed class RailLoadState<T> where T:class {
        readonly List<(T cell,bool rail)> saved=new List<(T,bool)>();
        internal static RailLoadState<T> Capture(IEnumerable<T> cells,Func<T,bool> rail){
            var state=new RailLoadState<T>();
            foreach(var cell in cells)if(cell!=null)state.saved.Add((cell,rail(cell)));
            return state;
        }
        internal int Restore(Func<T,bool> read,Action<T,bool> write){
            int changed=0;
            foreach(var entry in saved)if(read(entry.cell)!=entry.rail){
                write(entry.cell,entry.rail);changed++;
            }
            return changed;
        }
    }
}
