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
               "east-point","jonesborough","decatur","stone","atlanta","dallas","kennesaw"})
                if(!targets.ContainsKey(id))throw new InvalidDataException("Missing waypoint "+id);
            if(targets.Count!=14)throw new InvalidDataException("Unknown Atlanta waypoint");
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
        static readonly string[] central={"stanley","newton","wood","davis","williams","geary","butterfield"};
        static readonly string[] northernReserve={"cleburne","bate"};
        static readonly string[] southernReserve={"french","loring","walker"};
        static readonly string[] easternReserve={"stevenson","stewart"};
        public const int ResacaRail=ResacaBanks.Rail, ResacaWagon=ResacaBanks.Wagon, LaysFerry=ResacaBanks.Ferry;
        public bool IsFerryWing(string name) => Key(name)=="sweeny"||Key(name)=="veatch";
        public int OostanaulaCrossing(string name,int resacaDistance,int ferryDistance,int supply,
            bool defended,bool railClosed,bool wagonOpen,bool ferryOpen,bool ferrySafe) {
            if(!western.Contains(Key(name))||resacaDistance<1||resacaDistance>8||supply<50) return -1;
            if(IsFerryWing(name)&&ferryOpen&&ferrySafe&&ferryDistance>0&&ferryDistance<=8&&(defended||railClosed))
                return LaysFerry;
            if(railClosed&&wagonOpen&&!defended) return ResacaWagon;
            // Preserve stock contact and the existing Atlanta objective rather than
            // sending line infantry to wait at an unbuilt pontoon.
            return -1;
        }
        public bool IsChattahoocheeWing(string name){
            var k=Key(name);
            return k=="cox"||k=="stanley"||k=="wood"||k=="newton"||IsFerryWing(name);
        }
        public bool IsRailGuard(string name)=>guard.Contains(Key(name));
        public bool Assigned(string name,string side) {
            var k=Key(name);
            return side==DepotBook.Union?
                western.Contains(k)||south.Contains(k)||east.Contains(k)||guard.Contains(k)||central.Contains(k):
                side==DepotBook.Confederate&&(northernReserve.Contains(k)||southernReserve.Contains(k)||easternReserve.Contains(k));
        }
        public Target Decide(string name,string side,Func<int,bool> friendly,Func<int,bool> threatened,Func<int,int> distance){
            var k=Key(name);
            if(!Assigned(name,side))return null;
            if(side==DepotBook.Union)return Federal(name,friendly,threatened,distance,70,_=>0);
            if(northernReserve.Contains(k))return Response(new[]{"resaca","cartersville","marietta"},friendly,threatened,distance);
            if(southernReserve.Contains(k))return Response(new[]{"east-point","jonesborough","atlanta"},friendly,threatened,distance);
            return Response(new[]{"decatur","stone","atlanta"},friendly,threatened,distance);
        }
        public Target Federal(string name,Func<int,bool> friendly,Func<int,bool> observedThreat,
            Func<int,int> distance,int supply,Func<int,int> gain){
            var k=Key(name);
            if(!Assigned(name,DepotBook.Union))return null;
            int D(string id)=>distance(Get(id).Cell);
            bool Hold(string id)=>friendly(Get(id).Cell);
            if(guard.Contains(k))
                return Response(new[]{"chattanooga","ringgold","dalton","resaca","cartersville","marietta"},friendly,observedThreat,distance);
            // Once Atlanta is taken, don't pull the army off the city for an
            // intermediate waypoint. Stock tactical and garrison logic remains.
            if(Hold("atlanta")||supply<35)return null;
            // Forward support / center restores an actual usable railhead.
            // The committed western wing doesn't all pivot back to the same town.
            if(!western.Contains(k)||supply<50){
                var id=AtlantaApproach.ChooseRail(new[]{"dalton","resaca","cartersville","marietta"}
                    .Select(Get).Where(t=>distance(t.Cell)>0&&distance(t.Cell)<=6)
                    .Select(t=>new AtlantaApproach.SupplyGain(t.Cell,distance(t.Cell),gain(t.Cell))),supply);
                if(id>=0)return targets.Values.Single(t=>t.Cell==id);
            }
            if(western.Contains(k)&&D("snake")>0&&D("snake")<=16&&D("resaca")>=D("snake")+3)
                return Get("snake");
            // A flank is pressure on Atlanta, not a chain of victories.
            // Don't send depleted formations on another wide march.
            if(supply>=55&&western.Contains(k)&&D("dallas")>0&&D("dallas")<=12&&
               D("atlanta")>=D("dallas")+5&&D("kennesaw")<=15&&observedThreat(Get("kennesaw").Cell))
                return Get("dallas");
            if(supply>=55&&D("atlanta")>1){
                if(south.Contains(k)&&D("east-point")>0&&D("east-point")<=8&&!Hold("east-point")&&
                    observedThreat(Get("atlanta").Cell))return Get("east-point");
                if(east.Contains(k)&&D("decatur")>0&&D("decatur")<=8&&!Hold("decatur")&&
                    observedThreat(Get("atlanta").Cell))return Get("decatur");
            }
            return Get("atlanta");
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
