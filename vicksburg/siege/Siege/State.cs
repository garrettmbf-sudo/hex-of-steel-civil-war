using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ANA.VicksSiege {
    public sealed class Magazine {
        public const int Capacity=42;
        public int Day,Loads,IsolatedDays,SpentDays,Deliveries;
        public bool Held,Connected;
        public static Magazine Opening(int day) => new Magazine {Day=day,Loads=Capacity,Held=true,Connected=true};
        public int SupplyCap => !Held ? 100 : Loads==0 ? 0 : Loads<ReserveFloor ? 35 : Connected ? 100 : 70;
        public int MoraleCost => !Held || Loads>=ReserveFloor ? 0 : Loads==0 ? 11 : 6;
        public bool CanIssue => Held && Loads>0;
        public float SourceOutput => !CanIssue ? 0f : Math.Min(.82f, SupplyCap/100f);
        public const int ReserveFloor=9;
        public static int Demand(int hp) => hp<=0?0:hp>80?3:hp>45?2:1;
        public static int NetDelivery(int hp) => Math.Max(0,4-Demand(hp));

        public bool Advance(int day,bool held,bool connected,int garrisonHP) {
            if(day<=Day)return false;
            Day=day;Held=held;Connected=held&&connected;
            if(!held){Loads=0;return true;}
            if(Connected) {
                // Supply comes through a real line and does not refill instantly.
                int received=Math.Min(Capacity-Loads,NetDelivery(garrisonHP));
                Loads+=received;Deliveries+=received;
            } else {
                IsolatedDays++;
                Loads=Math.Max(0,Loads-Demand(garrisonHP));
                if(Loads==0&&garrisonHP>0)SpentDays++;
            }
            return true;
        }
        public string Encode() => string.Format(CultureInfo.InvariantCulture,"1|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
            Day,Loads,Held?1:0,Connected?1:0,IsolatedDays,SpentDays,Deliveries);
        public static bool Decode(string s,out Magazine ledger) {
            ledger=null;
            if(string.IsNullOrEmpty(s))return false;
            var p=s.Split('|');var v=new int[8];
            if(p.Length!=v.Length)return false;
            for(int i=0;i<v.Length;i++)
                if(!int.TryParse(p[i],NumberStyles.None,CultureInfo.InvariantCulture,out v[i]))return false;
            if(v[0]!=1||v[1]>100||v[2]>Capacity||v[3]>1||v[4]>v[3]||v[5]>v[1]||v[6]>v[5]||v[7]>Capacity*100||
                (v[3]==0&&v[2]!=0))return false;
            ledger=new Magazine {Day=v[1],Loads=v[2],Held=v[3]==1,Connected=v[4]==1,IsolatedDays=v[5],SpentDays=v[6],Deliveries=v[7]};
            return true;
        }
    }

    public static class SiegeDispatch {
        static string Days(int days) => days==1?"1 day":$"{days} days";
        public static string Describe(Magazine magazine,int strength,string depot) {
            if(!magazine.Held)return "Vicksburg is lost. The city magazine can no longer issue stores.";
            string tally=$"Magazine: {magazine.Loads}/{Magazine.Capacity} loads.";
            if(!magazine.Connected) {
                if(magazine.Loads==0)return $"Vicksburg isolated. {tally} No issues until a road reopens.";
                int demand=Magazine.Demand(strength);
                if(demand==0)return $"Vicksburg isolated. {tally} No garrison drawing stores.";
                int days=(magazine.Loads+demand-1)/demand;
                return $"Vicksburg isolated. {tally} About {Days(days)} left at this strength.";
            }
            string line=string.IsNullOrEmpty(depot)?"Convoy road open":$"Convoy road open from {depot}";
            int net=Magazine.NetDelivery(strength);
            if(magazine.Loads<Magazine.ReserveFloor) {
                int days=(Magazine.ReserveFloor-magazine.Loads+net-1)/net;
                string wait=days==1?"1 more day":$"{days} more days";
                return $"{line}. {tally} Short rations for about {wait} if the road holds and strength is unchanged.";
            }
            return $"{line}. {tally} Reserve adequate.";
        }
    }

    // Node and edge IDs refer to the actual authored road/rail cells. No
    // hexside is opened merely because nearby road tiles happen to touch.
    public sealed class Corridors {
        readonly Dictionary<int,List<int>> edges=new Dictionary<int,List<int>>();
        readonly HashSet<int> depots=new HashSet<int>();
        public readonly int City;
        public int NodeCount=>edges.Count;
        public Corridors(TextReader source) {
            var p=source.ReadLine().Split(',');
            if(p.Length!=5)throw new InvalidDataException("Vicksburg corridor header");
            City=Id(p[0]);
            for(int i=1;i<p.Length;i++)if(!depots.Add(Id(p[i])))throw new InvalidDataException("Duplicate depot");
            string line;
            while((line=source.ReadLine())!=null){
                var row=line.Split(',');if(row.Length!=2)throw new InvalidDataException("Invalid corridor");
                int a=Id(row[0]),b=Id(row[1]);if(a==b)throw new InvalidDataException("Loop");
                Add(a,b);Add(b,a);
            }
            if(!edges.ContainsKey(City)||edges.Count<200)throw new InvalidDataException("Incomplete corridor source");
        }
        static int Id(string s) {
            int n;
            if(!int.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out n)||n<0||n>=63*73)
                throw new InvalidDataException("Invalid native corridor coordinate");
            return n;
        }
        void Add(int a,int b) {
            if(!edges.TryGetValue(a,out var targets))edges[a]=targets=new List<int>();
            if(targets.Contains(b))throw new InvalidDataException("Duplicate corridor");
            targets.Add(b);
        }
        public IEnumerable<int> Neighbors(int i)=>edges.TryGetValue(i,out var list)?(IEnumerable<int>)list:Array.Empty<int>();
        public bool Connected(Func<int,bool> transit,Func<int,bool> activeDepot) =>
            FindSource(transit,activeDepot)>=0;
        public int FindSource(Func<int,bool> transit,Func<int,bool> activeDepot) {
            if(!transit(City))return -1;
            var seen=new HashSet<int>{City};
            var queue=new Queue<int>();
            queue.Enqueue(City);
            while(queue.Count>0){
                var here=queue.Dequeue();
                if(depots.Contains(here)&&activeDepot(here))return here;
                foreach(var next in edges[here]) if(seen.Add(next)&&transit(next))queue.Enqueue(next);
            }
            return -1;
        }
    }
}
