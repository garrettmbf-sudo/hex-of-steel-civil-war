namespace GatesOfGeorgia {
    public static class BridgeSupplyRules {
        public const int Minimum=35;
        public enum Work { Ready, OutOfStores, NoBankRoute, WeakRoute, Unavailable }

        public static Work Assess(int carried,float connected,bool tracedBank,bool complex){
            if(carried<=0)return Work.OutOfStores;
            if(complex&&!tracedBank)return Work.NoBankRoute;
            if(float.IsNaN(connected)||float.IsInfinity(connected)||connected<0||connected>100)
                return Work.Unavailable;
            return connected>=Minimum?Work.Ready:Work.WeakRoute;
        }
        public static bool Allows(int carried,float connected,bool tracedBank,bool complex)
            => Assess(carried,connected,tracedBank,complex)==Work.Ready;

        // Stock movement spends one action and consumes the site's cost in
        // stores. Use a conservative final step from an adjacent friendly bank.
        public static bool MayEnterFromBank(int actions,int movement,int stores,int deckCost,
            bool infiniteStores,float bankSupply,bool friendlyBank,bool threatFree){
            int cost=System.Math.Max(1,deckCost);
            return friendlyBank&&threatFree&&actions>=2&&movement>=cost&&
                stores>(infiniteStores?0:cost)&&bankSupply>=Minimum&&bankSupply<=100;
        }
    }
}
