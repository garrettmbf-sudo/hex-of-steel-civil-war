using System;
using System.IO;
using System.Globalization;

namespace GatesOfGeorgia {
    // A deliberately coarse observation rule for the 2,000-yard campaign
    // grid. No trajectory, weapon tables, or unit occupancy in the height map.
    internal sealed class Observation {
        internal const int Width=120,Height=67;
        readonly (int level,int screen)[] ground=new (int,int)[Width*Height];
        internal Observation(TextReader r) {
            for(int i=0;i<ground.Length;i++){
                var f=r.ReadLine()?.Split('|');
                if(f==null||f.Length!=2||!int.TryParse(f[0],NumberStyles.Integer,CultureInfo.InvariantCulture,out int h)||
                    !int.TryParse(f[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out int s)||
                    h < -50||h>2500||s<0||s>75)throw new InvalidDataException("Invalid Atlanta observation grid "+i);
                ground[i]=(h,s);
            }
            if(r.ReadLine()!=null)throw new InvalidDataException("Excess Atlanta observation data");
        }
        static bool Board(int x,int y)=>x>=0&&y>=0&&x<Width&&y<Height;
        static int Q(int x,int y)=>y-(x+1)/2;
        internal static int Distance(int x1,int y1,int x2,int y2) {
            int q=Q(x1,y1)-Q(x2,y2), r=x1-x2;
            return (Math.Abs(q)+Math.Abs(r)+Math.Abs(q+r))/2;
        }
        internal bool CanSee(int x1,int y1,int x2,int y2,int maxRange) {
            if(!Board(x1,y1)||!Board(x2,y2))return false;
            int dist=Distance(x1,y1,x2,y2);
            if(dist<1||dist>maxRange||dist>2)return false;
            // An adjacent hex is a shared frontage; cover, not a second
            // terrain screen, models the defender inside that frontage.
            if(dist==1)return true;
            int endpoints=ground[x1*Height+y1].level+ground[x2*Height+y2].level;
            for(int x=x1-1;x<=x1+1;x++)for(int y=y1-1;y<=y1+1;y++){
                if(!Board(x,y)||Distance(x1,y1,x,y)!=1||Distance(x,y,x2,y2)!=1)continue;
                var mid=ground[x*Height+y];
                // On a shared edge either clear intervening hex is sufficient.
                // Undulations below the sightline and bare level ground do not block.
                if(2*(mid.level+mid.screen)<endpoints+12)return true;
            }
            return false;
        }
    }
}
