using System;
using System.Globalization;

namespace GatesOfGeorgia {
    public static class ReplacementRules {
        public const string Record="GOG Ledger: Replacements / 1";
        public const int UnionOpening=4800, ConfederateOpening=2600;
        public const int UnionWeekly=250, ConfederateWeekly=125;
        public const int WeeklySlots=19;
        public static int Opening(string country)=>country==DepotBook.Union?UnionOpening:
            country==DepotBook.Confederate?ConfederateOpening:0;
        public static int Weekly(string country)=>country==DepotBook.Union?UnionWeekly:
            country==DepotBook.Confederate?ConfederateWeekly:0;
        public static int Week(int day)=>Math.Min(WeeklySlots,Math.Max(0,(day-1)/7));
        public static bool Decode(string text,out int processed)=>int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out processed)
            &&processed>=0&&processed<=WeeklySlots;
        public static int Grant(int day,int processed,string country,bool activeHead)=>
            day>=1&&day<=EntryRules.Limit&&Week(day)>processed&&activeHead?Weekly(country):0;
        public static int Affordable(int nativeAmount,int available,Func<int,int> stockCost){
            if(nativeAmount<=0||available<=0)return 0;
            // Native cost is monotonic. Guard zero-cost placeholders rather
            // than giving them a free heal inside this finite reserve.
            if(stockCost(1)<=0)return 0;
            int low=0,high=nativeAmount;
            while(low<high){
                int n=low+(high-low+1)/2;
                int cost=stockCost(n);
                if(cost>0&&cost<=available)low=n;
                else high=n-1;
            }
            return low;
        }
    }
}
