using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GatesOfGeorgia {
    public sealed class FieldworkRules {
        public const string Record="GOG Ledger: Fieldworks / 1";
        public readonly struct Worker {
            public readonly int Unit;
            public readonly char Side;
            public readonly bool Engineer;
            public Worker(int unit,char side,bool engineer=false){Unit=unit;Side=side;Engineer=engineer;}
            public bool Present=>Unit>0&&(Side=='U'||Side=='C');
        }
        public sealed class Site {
            public readonly int Cell,BaseCover,Cover;
            public readonly string Original,Title,Artwork;
            public Site(int cell,string original,int protection,string title,int cover){
                Cell=cell;Original=original;BaseCover=protection;Title=title;Cover=cover;
                Artwork="GOG Fieldworks - "+title;
            }
        }
        public sealed class Ledger {
            public readonly int Day;
            internal readonly SortedDictionary<int,Worker> Work;
            internal readonly SortedSet<int> Complete;
            internal Ledger(int day,SortedDictionary<int,Worker> work,SortedSet<int> complete){
                Day=day;Work=work;Complete=complete;
            }
            public bool Done(int cell)=>Complete.Contains(cell);
            public bool InProgress(int cell)=>Work.ContainsKey(cell);
            public string Encode()=>Day.ToString(CultureInfo.InvariantCulture)+"|"+
                string.Join(";",Work.Select(x=>$"{x.Key},{x.Value.Unit},{x.Value.Side}"))+"|"+
                string.Join(";",Complete);
        }
        readonly SortedDictionary<int,Site> sites=new SortedDictionary<int,Site>();
        public IEnumerable<Site> Sites=>sites.Values;
        public FieldworkRules(TextReader reader){
            string line;
            while((line=reader.ReadLine())!=null){
                var f=line.Split('|');
                if(f.Length!=5||!int.TryParse(f[0],out int i)||i<0||i>=EntryRules.Width*EntryRules.Height||
                   f[1].Length==0||f[2].Length==0||!int.TryParse(f[3],out int baseline)||
                   !int.TryParse(f[4],out int cover)||baseline<0||cover!=baseline+10||cover>40)
                    throw new InvalidDataException("Bad Atlanta fieldwork site");
                sites.Add(i,new Site(i,f[2],baseline,f[1],cover));
            }
            if((sites.Count!=6&&sites.Count!=8))throw new InvalidDataException("Unexpected Atlanta fieldwork sites");
        }
        public Ledger Decode(string raw){
            if(string.IsNullOrEmpty(raw))return null;
            var t=raw.Split('|');
            if(t.Length!=3||!int.TryParse(t[0],out int day)||day<0||day>EntryRules.Limit)return null;
            var work=new SortedDictionary<int,Worker>();var complete=new SortedSet<int>();
            if(t[2].Length>0)foreach(var f in t[2].Split(';')){
                if(!int.TryParse(f,out int id)||!sites.ContainsKey(id)||!complete.Add(id))return null;
            }
            if(t[1].Length>0)foreach(var token in t[1].Split(';')){
                var f=token.Split(',');
                if(f.Length!=3||!int.TryParse(f[0],out int id)||!int.TryParse(f[1],out int unit)||
                    f[2].Length!=1||!sites.ContainsKey(id)||work.ContainsKey(id)||complete.Contains(id))return null;
                var w=new Worker(unit,f[2][0]);if(!w.Present)return null;
                work.Add(id,w);
            }
            if(day==0&&(work.Count!=0||complete.Count!=0))return null;
            return new Ledger(day,work,complete);
        }
        public Ledger Advance(Ledger previous,int day,Func<Site,Worker> assigned,Func<Site,bool> build) {
            if(previous==null||day<=previous.Day||day>EntryRules.Limit)return previous;
            var work=new SortedDictionary<int,Worker>();
            var complete=new SortedSet<int>(previous.Complete);
            foreach(var site in Sites){
                if(complete.Contains(site.Cell))continue;
                var w=assigned(site);
                if(!w.Present)continue;
                bool ready=previous.Day+1==day&&previous.Work.TryGetValue(site.Cell,out var former)&&
                    former.Unit==w.Unit&&former.Side==w.Side;
                if((ready||w.Engineer)&&build(site))complete.Add(site.Cell);
                else work.Add(site.Cell,w);
            }
            return new Ledger(day,work,complete);
        }
    }
}
