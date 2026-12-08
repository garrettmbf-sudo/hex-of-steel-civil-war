using System.Collections.Generic;
using System.Linq;

namespace GatesOfGeorgia {
    public static class EngineeringRules {
        public static readonly int[] Crossings={2505,2571,2770,4315,4457,4517,5546,5613,5747,6014};
        public static bool IsDetail(string unit,string side)=>
            side==DepotBook.Union?unit=="GOG 1st Michigan Engineers Detachment [michigan-engineers]":
            side==DepotBook.Confederate&&unit=="GOG Presstman’s Engineer Detachment [presstman-engineers]";
        public static bool NeedsTerminalException(string name,string side,int cell,bool bridge,bool broken,bool land,bool listed)=>
            bridge&&broken&&land&&listed&&Crossings.Contains(cell)&&IsDetail(name,side);
        public sealed class Bank {
            public readonly int Cell,Cost;
            public readonly bool Adjacent,NativeReachable,FriendlyDry,KnownClear,NearSide;
            public Bank(int cell,int cost,bool adjacent,bool nativeReachable,bool friendlyDry,bool knownClear,bool nearSide){
                Cell=cell;Cost=cost;Adjacent=adjacent;NativeReachable=nativeReachable;
                FriendlyDry=friendlyDry;KnownClear=knownClear;NearSide=nearSide;
            }
        }
        // Return to friendly ground; favor the north-side approach for the
        // Federal ferry/Resaca crews when both banks are available.
        public static int ClearDeck(IEnumerable<Bank> choices)=>choices
           .Where(b=>b.Adjacent&&b.NativeReachable&&b.FriendlyDry&&b.KnownClear&&b.Cost>0)
           .OrderByDescending(b=>b.NearSide).ThenBy(b=>b.Cost).ThenBy(b=>b.Cell)
           .Select(b=>b.Cell).DefaultIfEmpty(-1).First();
        public sealed class Job {
            public readonly int Cell,Distance;
            public readonly bool Rail,Observed,Damaged,FriendlyApproach,Occupied,Threatened;
            public Job(int cell,int distance,bool rail,bool observed,bool damaged,bool friendlyApproach,bool occupied,bool threatened){
                Cell=cell;Distance=distance;Rail=rail;Observed=observed;Damaged=damaged;
                FriendlyApproach=friendlyApproach;Occupied=occupied;Threatened=threatened;
            }
        }
        public static IEnumerable<Job> NearbyWorks(IEnumerable<Job> jobs)=>jobs.Where(j=>
            Crossings.Contains(j.Cell)&&j.Distance>=1&&j.Distance<=9&&j.Observed&&j.Damaged&&
            j.FriendlyApproach&&!j.Occupied&&!j.Threatened)
            .OrderBy(j=>j.Distance*3-(j.Rail?4:0)).ThenBy(j=>j.Cell);
    }
}
