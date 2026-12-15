namespace GatesOfGeorgia.Field {
    public static class TacticalReadiness {
        public static bool CanConverge(bool infantry,int hp,int maxHp,int ammunition,bool transport,int strain) {
            return infantry && !transport && maxHp>0 && hp>0 && hp<=maxHp &&
                2L*hp>=maxHp && ammunition>0 && strain>=0 && strain<75;
        }
    }
}
