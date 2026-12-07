using System;
using System.Collections.Generic;
using System.Linq;

namespace GatesOfGeorgia {
    // Operational preferences for a turn in the video-game campaign.
    // Native movement, contact, supply and repairs remain authoritative.
    public static class AtlantaApproach {
        public sealed class SupplyGain {
            public readonly int Cell,Distance,ReopenedTrack;
            public SupplyGain(int cell,int distance,int reopenedTrack){
                Cell=cell;Distance=distance;ReopenedTrack=reopenedTrack;
            }
        }
        public static int ChooseRail(IEnumerable<SupplyGain> prospects,int currentSupply){
            // A disconnected location or an already-fed depot is never an
            // obligatory stop. Well supplied formations continue toward Atlanta.
            if(currentSupply>=70)return -1;
            var best=prospects.Where(p=>p.Distance>=1&&p.Distance<=6&&p.ReopenedTrack>0)
                .OrderByDescending(p=>Math.Min(p.ReopenedTrack,12)*2-p.Distance*3)
                .ThenBy(p=>p.Distance).ThenBy(p=>p.Cell).FirstOrDefault();
            return best?.Cell??-1;
        }
        public static int TrackGain(EntryRules rail,IEnumerable<int> roots,HashSet<int> current,
            int candidate,bool observed,bool friendly,bool live,Func<int,bool> pass){
            if(!observed||friendly||!live||current.Contains(candidate))return 0;
            var repaired=rail.Connected(roots,i=>i==candidate||pass(i),(a,b)=>true);
            return repaired.Contains(candidate)?repaired.Count-current.Count:0;
        }
    }
}
