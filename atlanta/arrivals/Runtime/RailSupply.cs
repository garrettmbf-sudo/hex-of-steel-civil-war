using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GatesOfGeorgia {
    public sealed class DepotBook {
        public sealed class Depot {
            public readonly int Id; public readonly string Name,Feed;
            public Depot(int id,string name,string feed){Id=id;Name=name;Feed=feed;}
        }
        public const string Union="GOG Union", Confederate="GOG Confederacy";
        public const int Capacity=6;
        readonly SortedDictionary<int,Depot> spec=new SortedDictionary<int,Depot>();
        public IEnumerable<Depot> Depots=>spec.Values;
        public DepotBook(TextReader reader){
            string s;
            while((s=reader.ReadLine())!=null){
                var f=s.Split('|');
                if(f.Length!=3 || !int.TryParse(f[0],NumberStyles.None,CultureInfo.InvariantCulture,out int i) ||
                    i<0 || i>=EntryRules.Width*EntryRules.Height || f[1].Length==0 ||
                    (f[2]!=""&&f[2]!=Union&&f[2]!=Confederate))throw new InvalidDataException("Bad depot record");
                spec.Add(i,new Depot(i,f[1],f[2]));
            }
            if(spec.Count!=14 || spec.Values.Count(x=>x.Feed==Union)!=1 ||
               spec.Values.Count(x=>x.Feed==Confederate)!=2)throw new InvalidDataException("Wrong Atlanta depot table");
        }
        public Depot Find(int id)=>spec.TryGetValue(id,out var d)?d:null;
        public IEnumerable<int> Sources(string side)=>spec.Values.Where(x=>x.Feed==side).Select(x=>x.Id);
        public static char Side(string x)=>x==Union?'U':x==Confederate?'C':'-';
        public sealed class Snapshot {
            public readonly char Owner;
            public readonly int Reserve;
            public readonly bool Fed;
            public Snapshot(char owner,int reserve,bool fed){Owner=owner;Reserve=reserve;Fed=fed;}
            public float Factor {
                get {
                    if(Owner=='-'||Reserve==0)return 0f;
                    if(Fed&&Reserve==Capacity)return 1f;
                    return Reserve<=3?.35f:.70f;
                }
            }
            public float ForCurrentOwner(string owner)=>ForCurrentOwner(owner,Fed);
            public float ForCurrentOwner(string owner,bool railLive) {
                char c=Side(owner);
                if(c=='-'||Reserve==0)return 0f;
                if(c!=Owner)return .35f;
                // The state saved at dawn owns the reserve balance. A live
                // cut/reconnect can change distribution today, never the balance.
                if(railLive&&Reserve==Capacity)return 1f;
                return Reserve<=3?.35f:.70f;
            }
        }
        public sealed class Ledger {
            public readonly int Day;
            readonly SortedDictionary<int,Snapshot> states;
            public Ledger(int day,SortedDictionary<int,Snapshot> s){Day=day;states=s;}
            public Snapshot At(int i)=>states[i];
            public string Encode()=>Day.ToString(CultureInfo.InvariantCulture)+"|"+
                string.Join(";",states.Select(x=>$"{x.Key},{x.Value.Owner},{x.Value.Reserve},{(x.Value.Fed?1:0)}"));
        }
        public Ledger Decode(string raw){
            if(string.IsNullOrEmpty(raw))return null;
            var parts=raw.Split('|');if(parts.Length!=2||!int.TryParse(parts[0],out int day)||day<1||day>EntryRules.Limit)return null;
            var s=new SortedDictionary<int,Snapshot>();
            foreach(var entry in parts[1].Split(';')){
                var f=entry.Split(',');
                if(f.Length!=4||!int.TryParse(f[0],out int i)||!spec.ContainsKey(i)||s.ContainsKey(i)||
                   f[1].Length!=1||"UC-".IndexOf(f[1][0])<0||
                   !int.TryParse(f[2],out int r)||r<0||r>Capacity||(f[3]!="0"&&f[3]!="1")||
                   (f[1]=="-"&&(r!=0||f[3]!="0")))return null;
                s.Add(i,new Snapshot(f[1][0],r,f[3]=="1"));
            }
            return s.Count==spec.Count?new Ledger(day,s):null;
        }
        public Ledger Advance(Ledger prior,int day,Func<int,string> owner,Func<int,string,bool> connected){
            if(day<1||day>EntryRules.Limit||(prior!=null&&day<=prior.Day))return prior;
            int step=prior==null?0:day-prior.Day;
            var result=new SortedDictionary<int,Snapshot>();
            foreach(var d in spec.Values){
                string controller=owner(d.Id);char actor=Side(controller);
                if(actor=='-'){result.Add(d.Id,new Snapshot(actor,0,false));continue;}
                bool fed=connected(d.Id,controller);
                int r;
                if(prior==null)r=fed?Capacity:2;
                else {
                    var old=prior.At(d.Id);
                    r=old.Owner==actor?old.Reserve:Math.Min(old.Reserve,2);
                    // A new occupant salvages only what was left. No instant refill on capture.
                    if(old.Owner==actor)r=fed?Math.Min(Capacity,r+2*step):Math.Max(0,r-step);
                }
                result.Add(d.Id,new Snapshot(actor,r,fed));
            }
            return new Ledger(day,result);
        }
    }
}
