using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GatesOfGeorgia {
    /// Select a waypoint and one already reachable step. No game/Unity inputs
    /// are consulted here. Caller supplies stock moves and observed facts.
    public sealed class RailIntent {
        public sealed class Target {
            public readonly string Id;public readonly int Cell;
            public Target(string name,int cell){Id=name;Cell=cell;}
        }
        public sealed class Step {
            public readonly int Id,Remaining,Cost;public readonly bool Road,Gain,Threatened;
            public Step(int id,int remaining,int cost,bool road,bool gain,bool threatened){
                Id=id;Remaining=remaining;Cost=cost;Road=road;Gain=gain;Threatened=threatened;
            }
        }
        readonly Dictionary<string,Target> targets=new Dictionary<string,Target>(StringComparer.Ordinal);
        public RailIntent(TextReader source){
            string line;var claimed=new HashSet<int>();
            while((line=source.ReadLine())!=null){
                var t=line.Split('|');
                if(t.Length!=2||string.IsNullOrEmpty(t[0])||!int.TryParse(t[1],out var i)||
                   i<0||i>=EntryRules.Width*EntryRules.Height||!claimed.Add(i))throw new InvalidDataException("Invalid Atlanta waypoint");
                targets.Add(t[0],new Target(t[0],i));
            }
            foreach(var id in new[]{"chattanooga","ringgold","dalton","snake","resaca","cartersville","marietta",
               "east-point","jonesborough","decatur","stone","atlanta"})
                if(!targets.ContainsKey(id))throw new InvalidDataException("Missing waypoint "+id);
            if(targets.Count!=12)throw new InvalidDataException("Unknown Atlanta waypoint");
        }
        public Target Get(string name)=>targets[name];
        static string Key(string name) {
            if(name==null||!name.StartsWith("GOG ",StringComparison.Ordinal)||!name.EndsWith("]",StringComparison.Ordinal))return null;
            int start=name.LastIndexOf(" [",StringComparison.Ordinal);
            return start>=4?name.Substring(start+2,name.Length-start-3):null;
        }
        static readonly string[] western={"osterhaus","morgan-smith","harrow","veatch","sweeny"};
        static readonly string[] south={"veatch","sweeny","leggett"};
        static readonly string[] east={"cox","hovey","seventeenth-four"};
        static readonly string[] guard={"richard-johnson","baird"};
        static readonly string[] northernReserve={"cleburne","bate"};
        static readonly string[] southernReserve={"french","loring","walker"};
        static readonly string[] easternReserve={"stevenson","stewart"};
        public bool Assigned(string name,string side) {
            var k=Key(name);
            return side==DepotBook.Union?
                western.Contains(k)||south.Contains(k)||east.Contains(k)||guard.Contains(k):
                side==DepotBook.Confederate&&(northernReserve.Contains(k)||southernReserve.Contains(k)||easternReserve.Contains(k));
        }
        public Target Decide(string name,string side,Func<int,bool> friendly,Func<int,bool> threatened,Func<int,int> distance){
            var k=Key(name);
            if(!Assigned(name,side))return null;
            Func<string,bool> holds=id=>friendly(Get(id).Cell);
            Func<string,int> dist=id=>distance(Get(id).Cell);
            if(side==DepotBook.Union){
                if(guard.Contains(k))
                    return Response(new[]{"chattanooga","ringgold","dalton","resaca"},friendly,threatened,distance);
                if(south.Contains(k)&&holds("marietta")&&dist("east-point")<=12){
                    if(!holds("east-point"))return Get("east-point");
                    if(!holds("jonesborough")&&dist("jonesborough")<=12)return Get("jonesborough");
                    return null;
                }
                if(east.Contains(k)&&holds("marietta")&&dist("decatur")<=12){
                    if(!holds("decatur"))return Get("decatur");
                    if(!holds("stone")&&dist("stone")<=12)return Get("stone");
                    return null;
                }
                if(!western.Contains(k))return null;
                if(!holds("resaca")){
                    // Don't pull divisions back uphill into the gap after they've
                    // passed it, or route a distant army around the whole theater.
                    if(!holds("snake")&&dist("snake")<=16&&dist("resaca")>=dist("snake")+3)
                        return Get("snake");
                    return dist("resaca")<=15?Get("resaca"):null;
                }
                if(!holds("cartersville")&&dist("cartersville")<=15)return Get("cartersville");
                return null;
            }
            if(northernReserve.Contains(k))return Response(new[]{"resaca","cartersville","marietta"},friendly,threatened,distance);
            if(southernReserve.Contains(k))return Response(new[]{"east-point","jonesborough","atlanta"},friendly,threatened,distance);
            return Response(new[]{"decatur","stone","atlanta"},friendly,threatened,distance);
        }
        Target Response(IEnumerable<string> lane,Func<int,bool> own,Func<int,bool> observed,Func<int,int> distance){
            return lane.Select(Get).Where(x=>own(x.Cell)&&distance(x.Cell)>=1&&distance(x.Cell)<=9&&observed(x.Cell))
                .OrderBy(x=>distance(x.Cell)).ThenBy(x=>x.Cell).FirstOrDefault();
        }
        public static bool VisibleEnemy(bool visible,Func<bool> inspect)=>visible&&inspect();
        public static bool MayChange(bool isAssigned,bool repair,bool special,bool localContact,bool adjacentStockCapture,
            bool available,int strength,int ammunition,int movement,int supply) =>
            isAssigned&&!repair&&!special&&!localContact&&!adjacentStockCapture&&available&&
            strength>=55&&ammunition>=2&&movement>0&&supply>=35;
        public static int PickStep(int currentDistance,IEnumerable<Step> moves){
            var t=moves.Where(x=>x.Remaining<currentDistance&&!x.Threatened)
                .OrderByDescending(x=>10*(currentDistance-x.Remaining)+(x.Road?2:0)+(x.Gain?1:0)-Math.Min(4,x.Cost))
                .ThenBy(x=>x.Id).FirstOrDefault();
            return t==null?-1:t.Id;
        }
    }
}


