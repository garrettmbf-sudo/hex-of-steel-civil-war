using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace GatesOfGeorgia {
    public sealed class EntryRules {
        public const int Width=120, Height=67, Dormant=32767, Limit=135;
        public const string NamePrefix="GOG - Atlanta 1864 - Campaign Preview - ";
        public const string RailPrefix="GOG - Atlanta 1864 - Rail Campaign Preview - ";
        public const string AiPrefix="GOG - Atlanta 1864 - Operations Preview - ";
        public const string ReturnPrefix="GOG - Atlanta 1864 - Campaign Return Preview - ";
        public const string EventPrefix="GOG Reinforcement: ";
        public static bool IsLocalScenario(string n,int w,int h,bool pbem,bool realtime,bool editor) =>
            !pbem&&!realtime&&!editor&&w==Width&&h==Height&&
            (n==NamePrefix+"Union"||n==NamePrefix+"Confederate"||IsRailScenario(n));
        public static bool IsRailScenario(string n)=>n==RailPrefix+"Union"||n==RailPrefix+"Confederate"||IsAiScenario(n);
        public static bool IsAiScenario(string n)=>n==AiPrefix+"Union"||n==AiPrefix+"Confederate"||IsReturnScenario(n);
        public static bool IsReturnScenario(string n)=>n==ReturnPrefix+"Union"||n==ReturnPrefix+"Confederate";
        public sealed class Order {
            public readonly string Key,Side;
            public readonly int Due,Source,Alternate;
            public Order(string key,string side,int due,int src,int dst) {Key=key;Side=side;Due=due;Source=src;Alternate=dst;}
        }
        readonly Dictionary<string,Order> rows=new Dictionary<string,Order>(StringComparer.Ordinal);
        readonly Dictionary<int,List<int>> edges=new Dictionary<int,List<int>>();
        public IEnumerable<Order> Orders=>rows.Values;
        static int I(string s)=>int.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
        static bool Board(int x)=>x>=0&&x<Width*Height;
        public EntryRules(TextReader source){
            string line;
            while((line=source.ReadLine())!=null) {
                var f=line.Split('|');
                if(f[0]=="edge"){
                    if(f.Length!=3)throw new InvalidDataException(line);
                    int a=I(f[1]),b=I(f[2]); if(!Board(a)||!Board(b)||a==b)throw new InvalidDataException(line);
                    Link(a,b);Link(b,a);continue;
                }
                if(f.Length!=5||!f[0].StartsWith("GOG ",StringComparison.Ordinal)||
                   (f[1]!="GOG Union"&&f[1]!="GOG Confederacy")||
                   I(f[2])<2||I(f[2])>Limit||!Board(I(f[3]))||!Board(I(f[4]))||I(f[3])==I(f[4]))
                    throw new InvalidDataException(line);
                rows.Add(f[0],new Order(f[0],f[1],I(f[2]),I(f[3]),I(f[4])));
            }
            if(rows.Count!=6||rows.Values.Any(e=>!edges.ContainsKey(e.Source)||!edges.ContainsKey(e.Alternate)))
                throw new InvalidDataException("Incomplete Atlanta reinforcement table");
            foreach(var kv in edges)kv.Value.Sort();
        }
        void Link(int a,int b){
            if(!edges.TryGetValue(a,out var e))edges.Add(a,e=new List<int>());
            if(e.Contains(b))throw new InvalidDataException("Duplicate graph edge");
            e.Add(b);
        }
        public bool Recognizes(string key,string side,int due,int origin,out Order order) {
            order=null;
            if(key==null||!rows.TryGetValue(key,out var x)||x.Side!=side||x.Due!=due||x.Source!=origin)return false;
            order=x;
            return true;
        }
        public bool IsDue(Order o,int turn,int left,bool processed)=>o!=null&&turn>=o.Due&&turn<=Limit&&ArrivalReceipt.Pending(left,processed);
        public HashSet<int> Connected(IEnumerable<int> roots,Func<int,bool> pass,Func<int,int,bool> liveEdge){
            var q=new Queue<int>();var reach=new HashSet<int>();
            foreach(int r in roots)if(pass(r)&&reach.Add(r))q.Enqueue(r);
            while(q.Count>0){
                var a=q.Dequeue();
                if(!edges.TryGetValue(a,out var e))continue;
                foreach(var b in e)
                    if(!reach.Contains(b)&&pass(b)&&liveEdge(a,b)&&reach.Add(b))q.Enqueue(b);
            }
            return reach;
        }
        public int Pick(Order row,Func<int,bool> pass,Func<int,bool> empty,Func<int,int,bool> liveEdge){
            if(row==null)return -1;
            var reach=Connected(new[]{row.Source},pass,liveEdge);
            var considered=new HashSet<int>();
            foreach(var k in new[]{row.Source,row.Alternate}){
                if(!reach.Contains(k))continue;
                if(considered.Add(k)&&empty(k))return k;
                foreach(int b in edges[k])
                    if(reach.Contains(b)&&liveEdge(k,b)&&considered.Add(b)&&empty(b))return b;
            }
            return -1;
        }
    }
}




