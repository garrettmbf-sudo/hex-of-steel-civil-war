using System;
using System.Collections.Generic;

namespace GatesOfGeorgia
{
    /// Operational bank sectors derived from the native tile graph. Nothing
    /// about ownership, visibility or occupying units is used to define geography.
    public sealed class ResacaBanks
    {
        public const int Rail=2505, Wagon=2571, Ferry=2770, Calhoun=2839;
        public const int NorthLanding=2703, SouthLanding=2837, WagonSouthLanding=2572;
        readonly HashSet<int> north, south;
        ResacaBanks(HashSet<int> n,HashSet<int> s){north=n;south=s;}
        public static ResacaBanks Build(Func<int,IEnumerable<int>> links,Func<int,bool> dry,Func<int,bool> local)
        {
            HashSet<int> Walk(int root) {
                var found=new HashSet<int>();var queue=new Queue<int>();
                if(!local(root)||!dry(root))return found;
                found.Add(root);queue.Enqueue(root);
                while(queue.Count>0){
                    foreach(int i in links(queue.Dequeue()))
                        if(i!=Rail&&i!=Wagon&&i!=Ferry&&local(i)&&dry(i)&&found.Add(i))queue.Enqueue(i);
                }
                return found;
            }
            var n=Walk(NorthLanding);var s=Walk(SouthLanding);
            // Revisions must never silently fall back to an ambiguous bank.
            return n.Count>0&&s.Contains(Calhoun)&&!n.Overlaps(s)?new ResacaBanks(n,s):null;
        }
        public bool North(int i)=>north.Contains(i);
        public bool South(int i)=>south.Contains(i);
        public bool Allows(int origin,int goal,int cell)
        {
            if(goal==Calhoun&&(origin==Ferry||origin==Wagon||South(origin)))
                return cell==origin||South(cell);
            if(North(origin)&&(goal==Ferry||goal==Wagon))
                return cell==goal||North(cell);
            return false;
        }
        public bool FinishLanding(int origin,bool assigned,int supply,bool approachingCalhoun,
            bool confirmedLanding,bool safe){
            return assigned&&supply>=35&&origin!=Calhoun&&South(origin)&&
                approachingCalhoun&&confirmedLanding&&safe;
        }

        public int Objective(int origin,int approach,bool ferryOpen,bool wagonOpen)
        {
            if(origin==Ferry&&ferryOpen||origin==Wagon&&wagonOpen)return Calhoun;
            if(!North(origin))return -1;
            if(approach==Ferry&&ferryOpen||approach==Wagon&&wagonOpen)return approach;
            return -1;
        }
    }
}
