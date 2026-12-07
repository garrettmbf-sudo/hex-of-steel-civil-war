using System;
using System.Collections.Generic;

namespace GatesOfGeorgia {
    /// Future-foot-march estimate on native neighbor links. Never grants a move.
    public static class RouteProgress {
        public const int NoRoute=int.MaxValue;
        public static int[] Remaining(int count,int goal,IEnumerable<int> required,
            Func<int,IEnumerable<int>> adjacent,Func<int,int> entryCost,int budget=320){
            var cost=new int[count];var estimate=new int[count];
            for(int i=0;i<count;i++)estimate[i]=NoRoute;
            if(goal<0||goal>=count||budget<1)return estimate;
            int Enter(int node){
                if(cost[node]==0){
                    int n=entryCost(node);
                    cost[node]=n>0?n:-1;
                }
                return cost[node];
            }
            if(Enter(goal)<0)return estimate;
            var pending=new HashSet<int>(required);
            var work=new SortedSet<(int cost,int cell)>();
            estimate[goal]=0;work.Add((0,goal));
            while(work.Count>0&&pending.Count>0){
                var item=work.Min;work.Remove(item);
                if(item.cost!=estimate[item.cell])continue;
                pending.Remove(item.cell);
                int step=Enter(item.cell);
                if(step>budget-item.cost)continue;
                int next=item.cost+step;
                // Reverse search: the forward move pays entry into item.cell,
                // not into the cell it would be leaving.
                foreach(int prev in adjacent(item.cell)){
                    if(prev<0||prev>=count||Enter(prev)<0||next>=estimate[prev])continue;
                    estimate[prev]=next;
                    work.Add((next,prev));
                }
            }
            return estimate;
        }
        public static int Pick(int origin,int[] costs,
            IEnumerable<RailIntent.Step> options){
            if(origin<0||origin>=costs.Length||costs[origin]==NoRoute)return -1;
            var resolved=new List<RailIntent.Step>();
            foreach(var s in options)
                if(s.Id>=0&&s.Id<costs.Length&&costs[s.Id]!=NoRoute)
                    resolved.Add(new RailIntent.Step(s.Id,costs[s.Id],s.Cost,s.Road,s.Gain,s.Threatened));
            return RailIntent.PickStep(costs[origin],resolved);
        }
    }
}
