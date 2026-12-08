using System;
using System.Collections.Generic;
using System.Linq;

namespace GatesOfGeorgia {
    // A small approach rule over the existing AI; no turn script, hidden
    // intelligence, free movement, engineering, or supply of its own.
    public sealed class ChattahoocheePlan {
        public const int Bolton=6014, Roswell=5148, Isom=5546, Power=5613, Pace=5747, Atlanta=6353;
        public static readonly int[] Ferries={Isom,Power,Pace};
        public static int Landing(int id)=>id==Isom||id==Power?5614:id==Pace?5748:-1;
        readonly HashSet<int> west,east;
        ChattahoocheePlan(HashSet<int> w,HashSet<int> e){west=w;east=e;}
        public bool West(int id)=>west.Contains(id);
        public bool East(int id)=>east.Contains(id);
        public bool Ferry(int id)=>Array.IndexOf(Ferries,id)>=0;
        public static ChattahoocheePlan Build(Func<int,IEnumerable<int>> edges,Func<int,bool> dry,Func<int,bool> local){
            var gates=new HashSet<int>(Ferries){Bolton,Roswell};
            HashSet<int> Trace(int root){
                var seen=new HashSet<int>();var todo=new Queue<int>();
                if(local(root)&&dry(root)){seen.Add(root);todo.Enqueue(root);}
                while(todo.Count!=0){
                    foreach(var n in edges(todo.Dequeue()))
                        if(!gates.Contains(n)&&local(n)&&dry(n)&&seen.Add(n))todo.Enqueue(n);
                }
                return seen;
            }
            var w=Trace(5746);var e=Trace(5748);
            return w.Contains(5479)&&w.Contains(5612)&&e.Contains(5614)&&e.Contains(Atlanta)&&
                !w.Overlaps(e)?new ChattahoocheePlan(w,e):null;
        }
        public bool Corridor(int from,int aim,int cell){
            if(West(from)&&Ferry(aim))return cell==aim||West(cell);
            if(aim==Atlanta&&(East(from)||Ferry(from)))return cell==from||East(cell);
            if(Ferry(from)&&aim==Landing(from))return cell==from||East(cell);
            return false;
        }
        public IEnumerable<int> Plans(int origin,bool assigned,int supply,bool boltonBlocked,
             Func<int,bool> observedOpen,Func<int,bool> safeLanding,Func<int,bool> confirmedBridgehead,
             Func<int,int> distance,Func<int,bool> occupied=null) {
            if(!assigned||origin==Atlanta||supply<35)yield break;
            // Test reports before inspecting occupancy. Friendly units can
            // block a deck or landing just as completely as a hostile unit.
            bool ClearLanding(int gate){
                int landing=Landing(gate);
                return safeLanding(landing)&&!(occupied?.Invoke(landing)??false);
            }
            if(Ferry(origin)){
                if(observedOpen(origin)&&ClearLanding(origin))yield return Landing(origin);
                yield break;
            }
            if(East(origin)){
                if(Ferries.Any(f=>confirmedBridgehead(Landing(f))))yield return Atlanta;
                yield break;
            }
            if(!West(origin)||supply<50||!boltonBlocked)yield break;
            foreach(var gate in Ferries.Where(f=>distance(f)<=8&&observedOpen(f)&&!(occupied?.Invoke(f)??false)&&ClearLanding(f))
                .OrderBy(distance).ThenBy(f=>f))yield return gate;
        }
    }
}
