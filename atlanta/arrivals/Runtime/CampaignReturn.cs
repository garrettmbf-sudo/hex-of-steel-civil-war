using System;
using System.Globalization;
using System.Linq;

namespace GatesOfGeorgia {
    public sealed class CampaignReturn {
        public const string Marker="GOG Ledger: Campaign Return / 1";
        public const string Separator="\n\nATLANTA CAMPAIGN RETURN\n";
        public sealed class Field {
            public readonly int Active,Ready,Reserve,Hp;
            public Field(int active,int ready,int reserve,int hp){Active=active;Ready=ready;Reserve=reserve;Hp=hp;}
        }
        public sealed class Report {
            public readonly char City;
            public readonly bool South,East,North;
            public readonly Field Federal,Confederate;
            public readonly int FederalDepots,ConfederateDepots;
            public Report(char city,bool south,bool east,bool north,Field federal,Field confederate,int unionDepots,int csDepots){
                City=city;South=south;East=east;North=north;Federal=federal;Confederate=confederate;
                FederalDepots=unionDepots;ConfederateDepots=csDepots;
            }
        }
        public sealed class Journal {
            public readonly int Day,Samples,ControlRun,FederalHeld,ConfederateHeld,FederalFirst,CsaIsolated,PeakFederal,PeakCsa,Changes;
            public readonly char Owner;
            public Journal(int day,int samples,char owner,int controlRun,int federalHeld,int csHeld,int first,
                int isolated,int peakFed,int peakCsa,int changes) {
                Day=day;Samples=samples;Owner=owner;ControlRun=controlRun;FederalHeld=federalHeld;
                ConfederateHeld=csHeld;FederalFirst=first;CsaIsolated=isolated;PeakFederal=peakFed;PeakCsa=peakCsa;Changes=changes;
            }
            public string Encode()=>string.Join("|",new[]{Day,Samples,(int)Owner,ControlRun,FederalHeld,ConfederateHeld,
                FederalFirst,CsaIsolated,PeakFederal,PeakCsa,Changes}.Select(x=>x.ToString(CultureInfo.InvariantCulture)));
        }
        public static Journal Decode(string raw){
            if(string.IsNullOrEmpty(raw))return null;
            var p=raw.Split('|');var a=new int[11];
            if(p.Length!=a.Length)return null;
            for(int i=0;i<a.Length;i++)if(!int.TryParse(p[i],NumberStyles.None,CultureInfo.InvariantCulture,out a[i]))return null;
            if(a[0]<1||a[0]>EntryRules.Limit||a[1]<1||a[1]>a[0]||(a[2]!='U'&&a[2]!='C'&&a[2]!='-')||
               a[3]>a[1]||a[4]+(long)a[5]>a[1]||a[6]>a[0]||a[7]>a[5]||a[10]>=a[1]||
               (a[2]=='-'&&a[3]!=0)||(a[2]=='U'&&(a[3]<1||a[4]<a[3]))||
               (a[2]=='C'&&(a[3]<1||a[5]<a[3]))||((a[4]==0)!=(a[6]==0)))return null;
            return new Journal(a[0],a[1],(char)a[2],a[3],a[4],a[5],a[6],a[7],a[8],a[9],a[10]);
        }
        public static Journal Observe(Journal before,int day,Report r){
            if(r==null||day<1||day>EntryRules.Limit||(before!=null&&day<=before.Day))return before;
            bool contiguous=before!=null&&day==before.Day+1;
            char own=r.City=='U'||r.City=='C'?r.City:'-';
            int run=own=='-'?0:contiguous&&before.Owner==own?before.ControlRun+1:1;
            int f=before?.FederalFirst??0;
            return new Journal(day,(before?.Samples??0)+1,own,run,
                (before?.FederalHeld??0)+(own=='U'?1:0),(before?.ConfederateHeld??0)+(own=='C'?1:0),
                f==0&&own=='U'?day:f,
                (before?.CsaIsolated??0)+(own=='C'&&!r.South&&!r.East?1:0),
                Math.Max(before?.PeakFederal??0,r.Federal.Hp),Math.Max(before?.PeakCsa??0,r.Confederate.Hp),
                (before?.Changes??0)+(contiguous&&before.Owner!='-'&&own!='-'&&before.Owner!=own?1:0));
        }
        static bool Spent(Field f,int peak)=>f.Ready<=2||
            (peak>0&&100L*f.Hp<45L*peak)||(f.Active>4&&2*f.Ready<f.Active);
        public static string Grade(Journal j,Report last){
            if(last.City=='U'){
                if(Spent(last.Federal,j?.PeakFederal??0))return "Atlanta taken, Federal field army depleted.";
                if(!last.North)return "Atlanta taken, but the Federal rail connection is not secure.";
                if(j?.Owner!='U'||j.ControlRun<3)return "Atlanta taken late; the Federal foothold is recent.";
                return "Atlanta secured and the Federal army remains in the field.";
            }
            if(last.City=='C'){
                if(!last.South&&!last.East&&Spent(last.Confederate,j?.PeakCsa??0))
                    return "Atlanta held, but isolated and the defending army depleted.";
                if(!last.South&&!last.East)return "Atlanta held under rail isolation.";
                if(Spent(last.Confederate,j?.PeakCsa??0))return "Atlanta held at severe cost to the field army.";
                return "Atlanta held with an open rail line and an effective field army.";
            }
            return "No side controls Atlanta at the final count.";
        }
        static string Route(bool value)=>value?"open":"cut";
        static string Condition(Field f,int peak)=>$"{f.Ready}/{f.Active} ready, {f.Reserve} in reserve; {f.Hp}/{Math.Max(f.Hp,peak)} field strength vs observed peak";
        public static string Text(Journal j,Report last){
            string town=last.City=='U'?"Federal":last.City=='C'?"Confederate":"uncontrolled";
            string history=j==null?"No daily record was available.":
                $"Observed mornings: Federal {j.FederalHeld}, Confederate {j.ConfederateHeld} in Atlanta; {j.Changes} observed changes of control. Confederate isolation: {j.CsaIsolated} mornings."+(j.FederalFirst>0?$" First Federal control observed on day {j.FederalFirst}.":"");
            return Grade(j,last)+"\n"+
                $"Atlanta: {town}. Federal connection from Chattanooga: {Route(last.North)}. Confederate lines into Atlanta: east {Route(last.East)}, south {Route(last.South)}.\n"+
                history+"\n"+
                $"Federal: {Condition(last.Federal,j?.PeakFederal??0)}; {last.FederalDepots} depots held.\n"+
                $"Confederate: {Condition(last.Confederate,j?.PeakCsa??0)}; {last.ConfederateDepots} depots held.\n"+
                "Strength and readiness are game values, not casualty or personnel counts.";
        }
        public static string Append(string baseline,string report)=>(baseline??string.Empty).Split(new[]{Separator},StringSplitOptions.None)[0]+Separator+report;
    }
}

