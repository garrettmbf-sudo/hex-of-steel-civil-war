using System;
namespace GatesOfGeorgia.Field {
    // The original landscape's flat-top native grid, row stagger included.
    // Pure visual geometry only; the live game still owns movement and facing.
    public static class MarkGeometry {
        public static bool Direction(int col,int row,int halfFace,out double dx,out double dy) {
            dx=dy=0;
            if(halfFace<0||halfFace>=12)return false;
            int f=halfFace/2;
            double ax,ay; Face(col,row,f,out ax,out ay);
            dx=ax;dy=ay;
            if((halfFace&1)!=0) {
                double bx,by;Face(col,row,(f+1)%6,out bx,out by);
                dx+=bx;dy+=by;
            }
            double length=Math.Sqrt(dx*dx+dy*dy);
            if(length<0.00001)return false;
            dx/=length;dy/=length;return true;
        }
        static void Face(int x,int y,int f,out double dx,out double dy) {
            int nx,ny;HexGrid.Step(x,y,f,out nx,out ny);
            dx=(nx-x)*4.42;
            dy=(ny-y+((nx&1)==0?.5:0)-((x&1)==0?.5:0))*5.1;
        }
    }
}
