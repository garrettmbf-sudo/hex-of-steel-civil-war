using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

namespace ANA.FieldFire
{
    // Board-game sight rule for native Chickamauga's two-hex battery fire.
    public sealed class SightBoard
    {
        public const int Columns=35, Rows=30;
        const int Canopy=38, Clearance=12;
        readonly Hex[,] grid=new Hex[Columns,Rows];
        readonly Dictionary<(int,int),Hex> axial=new Dictionary<(int,int),Hex>();
        static readonly (int q,int r)[] steps={ (1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1) };
        sealed class Hex {
            public readonly int Q,R,Z;
            public readonly bool Forest;
            public Hex(int q,int r,int z,bool forest){Q=q;R=r;Z=z;Forest=forest;}
        }
        public int Count=>axial.Count;
        public SightBoard(TextReader source){
            string line;
            while((line=source.ReadLine())!=null){
                if(line.Length==0||line[0]=='#')continue;
                var row=line.Split(',');
                if(row.Length!=6)throw new InvalidDataException("Invalid survey cell");
                var v=Array.ConvertAll(row,x=>int.Parse(x,CultureInfo.InvariantCulture));
                int x=v[0],y=v[1];
                if(x<0||y<0||x>=Columns||y>=Rows||grid[x,y]!=null||v[4]<0||(v[5]!=0&&v[5]!=1))
                    throw new InvalidDataException("Invalid native survey coordinate");
                var cell=new Hex(v[2],v[3],v[4],v[5]==1);
                grid[x,y]=cell;
                axial.Add((cell.Q,cell.R),cell);
            }
            if(Count!=1015)throw new InvalidDataException("Wrong Chickamauga terrain survey");
        }
        static int Distance(Hex a,Hex b){
            int dq=a.Q-b.Q,dr=a.R-b.R;
            return (Math.Abs(dq)+Math.Abs(dr)+Math.Abs(dq+dr))/2;
        }
        // Permit only when the underlying engine also allows the shot. This method
        // never grants a target, ranges beyond two hexes, or fog-of-war visibility.
        public string FireScreen(int fromX,int fromY,int toX,int toY) {
            if(!InBounds(fromX,fromY)||!InBounds(toX,toY))return "stock";
            var a=grid[fromX,fromY];var b=grid[toX,toY];
            if(a==null||b==null||Distance(a,b)!=2)return "stock";
            int compared=0;bool ridge=false,woods=false;
            foreach(var d in steps){
                if(!axial.TryGetValue((a.Q+d.q,a.R+d.r),out var mid)||Distance(mid,b)!=1)continue;
                compared++;
                int line2=a.Z+b.Z+2*Clearance;
                if(2*mid.Z>=line2){ridge=true;continue;}
                if(mid.Forest&&2*(mid.Z+Canopy)>=line2){woods=true;continue;}
                // At a shared hexside, a clear alternative is enough.
                return "clear";
            }
            if(compared==0)return "stock";
            return ridge&&woods?"ridge and woods":ridge?"ridge":woods?"woods":"stock";
        }
        static bool InBounds(int x,int y)=>x>=0&&x<Columns&&y>=0&&y<Rows;
    }
}
