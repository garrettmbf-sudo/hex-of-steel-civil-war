using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ANA.VicksSiege {
    public sealed class ArrivalBook {
        public const int Bruinsburg=3949, LandingStores=3881, GrandGulf=3371;
        public const int Canton=357, Jackson=1956, CrystalSprings=3553;
        public const string Union="ANA Union", Confederacy="ANA Confederacy";
        readonly Dictionary<string,(string side,int origin,int due,int[] anchors)> entries
            = new Dictionary<string,(string,int,int,int[])>(StringComparer.Ordinal);
        public int Count=>entries.Count;

        public ArrivalBook(TextReader source) {
            string line;
            while((line=source.ReadLine())!=null){
                var p=line.Split('|');
                if(p.Length!=5||!p[0].StartsWith("ANA ",StringComparison.Ordinal))throw new InvalidDataException("Bad arrival record");
                var side=p[1]=="us"?Union:p[1]=="cs"?Confederacy:null;
                var origin=Number(p[2]);var due=Number(p[3]);
                var candidates=p[4].Split(',').Select(Number).ToArray();
                if(side==null||due<2||due>70||origin>=4599||candidates.Length==0||
                   candidates.Distinct().Count()!=candidates.Length||
                   candidates.Any(i=>!ValidAnchor(side,i)))throw new InvalidDataException("Bad reinforcement schedule");
                entries.Add(p[0],(side,origin,due,candidates));
            }
            if(entries.Count!=27)throw new InvalidDataException("Incomplete reinforcement schedule");
        }
        static int Number(string input)=>int.Parse(input,NumberStyles.None,CultureInfo.InvariantCulture);
        static bool ValidAnchor(string side,int id)=>side==Union?
            id==Bruinsburg||id==LandingStores||id==GrandGulf:
            id==Jackson||id==Canton||id==CrystalSprings;
        public bool Recognizes(string name,string side,int due,int origin) =>
            name!=null&&entries.TryGetValue(name,out var e)&&e.side==side&&e.due==due
            // A save from 0.2–0.4 might already carry a substituted position.
            &&origin>=0&&origin<4599;
        public int Origin(string name)=>entries[name].origin;
        public (int anchor,int tile) Plan(string name,Func<int,bool> muster,Func<int,bool> ground,
                                           Func<int,IEnumerable<int>> connected) {
            if(name==null||!entries.TryGetValue(name,out var e))return(-1,-1);
            foreach(int a in e.anchors){
                if(!muster(a))continue;
                if(ground(a))return(a,a);
                foreach(int n in connected(a).Distinct().OrderBy(x=>x)){
                    if(n!=a&&ground(n))return(a,n);
                }
            }
            return(-1,-1);
        }
        public static string Label(int id) {
            switch(id){
              case Bruinsburg:return "Bruinsburg";
              case LandingStores:return "Federal Landing Stores";
              case GrandGulf:return "Grand Gulf";
              case Jackson:return "Jackson";
              case Canton:return "Canton";
              case CrystalSprings:return "Crystal Springs road";
              default:return null;
            }
        }
    }
}
