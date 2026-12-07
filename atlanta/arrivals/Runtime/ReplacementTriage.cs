using System;
using System.Collections.Generic;

namespace GatesOfGeorgia {
    public static class ReplacementTriage {
        public readonly struct Claim {
            public readonly bool Critical;
            public readonly int Manpower,Credits;
            public Claim(bool critical,int manpower,int credits){
                Critical=critical;Manpower=manpower;Credits=credits;
            }
            public bool Valid=>Manpower>0&&Credits>=0;
            public bool Fits(int manpower,int credits)=>Valid&&Manpower<=manpower&&Credits<=credits;
        }
        public static bool Critical(bool fieldUnit,int current,int maximum)=>
            fieldUnit&&current>0&&maximum>0&&current*2L<=maximum;

        public static bool Defer(Claim requested,int manpower,int credits,IEnumerable<Claim> otherClaims) {
            if(requested.Critical||!requested.Fits(manpower,credits))return false;
            foreach(var claim in otherClaims){
                if(claim.Critical&&claim.Fits(manpower,credits)&&
                   !claim.Fits(manpower-requested.Manpower,credits-requested.Credits))
                    return true;
            }
            return false;
        }
    }
}
