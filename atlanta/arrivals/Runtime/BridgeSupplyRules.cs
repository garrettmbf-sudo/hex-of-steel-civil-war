namespace GatesOfGeorgia {
    public static class BridgeSupplyRules {
        public const int Minimum=35;
        public static bool Allows(int carried,float connected,bool tracedBank,bool complex)
            => carried>0&&connected>=Minimum&&(!complex||tracedBank);
    }
}
