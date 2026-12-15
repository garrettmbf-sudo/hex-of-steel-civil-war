using System;
using System.Globalization;
namespace GatesOfGeorgia.Field {
    // The refresh round and readiness are inseparable in the native property bag.
    public static class RefreshState {
        public static string Encode(int round,int strain) {
            if(round<1 || strain<0 || strain>Cohesion.Max)throw new ArgumentOutOfRangeException();
            return "1;"+round.ToString(CultureInfo.InvariantCulture)+";"+strain.ToString(CultureInfo.InvariantCulture);
        }
        public static bool TryDecode(string raw,out int round,out int strain) {
            round=0;strain=0;
            if(string.IsNullOrEmpty(raw))return false;
            string[] p=raw.Split(';');
            int r,s;
            if(p.Length!=3 || p[0]!="1" ||
               !int.TryParse(p[1],NumberStyles.None,CultureInfo.InvariantCulture,out r) ||
               !int.TryParse(p[2],NumberStyles.None,CultureInfo.InvariantCulture,out s) ||
               r<1 || s<0 || s>Cohesion.Max)return false;
            round=r;strain=s;return true;
        }
    }
}
