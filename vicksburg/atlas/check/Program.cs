using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using static AtlasGeometry;

void Check(bool b,string msg){if(!b)throw new Exception(msg);}
var cells=JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray()
  .Single(a=>a.GetProperty("Key").GetString()=="Assaults").GetProperty("Cells");
var seen=new System.Collections.Generic.HashSet<int>();
int count=0,woods=0,water=0,forts=0;
foreach(var c in cells.EnumerateArray()){
    int x=c.GetProperty("X").GetInt32(),y=c.GetProperty("Y").GetInt32();
    float e=c.GetProperty("x").GetSingle(),s=c.GetProperty("y").GetSingle();
    Check(Math.Abs(East(x,y)-e)<.0015f&&Math.Abs(South(x)-s)<.0015f,"shift "+x+","+y);
    Check(x>=0&&x<Columns&&y>=0&&y<Rows&&seen.Add(x*Rows+y),"collision");
    Check(EastPixel(x,y,0)<e&&EastPixel(x,y,Size-1)>e,"east orientation");
    Check(SouthPixel(x,0)<s&&SouthPixel(x,Size-1)>s,"south orientation");
    Check(e-20.785f>=-.01f&&e+20.785f<=Width+.01f&&s-24>=0&&s+24<=Height,"clipped map");
    var type=c.GetProperty("Kind").GetString();
    if(type=="River")water++;
    if(type=="Forest")woods++;
    if(c.GetProperty("Works").GetBoolean())forts++;
    count++;
}
Check(count==2850&&forts==40&&water>0&&woods>0,"expected map inventory");
Check(Scope(Prefix+"Union",60,48)&&Scope(Prefix+"Confederate",60,48),"missing title");
Check(!Scope(Prefix+"Union",63,73)&&!Scope(Prefix+"Test",60,48)&&!Scope("ANA - Vicksburg 1863 - Campaign - Union",63,73),"unwanted patch");
Check(Inside(Size/2,Size/2)&&!Inside(0,0)&&!Inside(Size-1,Size-1),"malformed raster");
int probes=0;
// Every fractional sample close to each edge/junction must be covered
// by at least one of the corresponding neighboring rasterized pieces.
for(int ix=0;ix<900;ix++)
for(int iy=0;iy<520;iy++){
    float x=(float)ix/100,y=(float)iy/100;
    bool covered=false;
    for(int col=-1;col<=3&&!covered;col++)
    for(int row=-1;row<=2&&!covered;row++){
        int px=(int)Math.Floor((x-col*4.42)*Ppu+Size*.5);
        int py=(int)Math.Floor((y-(row+((col&1)==0?.5:0))*5.1)*Ppu+Size*.5);
        covered=px>=0&&px<Size&&py>=0&&py<Size&&Inside(px,py);
    }
    Check(covered,"raster seam at "+x+","+y);probes++;
}
Console.WriteLine($"{count:N0} centers and unique atlas slots match native authoring data. {forts} works, {woods} forest and {water} water cells.");
Console.WriteLine($"{probes:N0} software raster coverage probes passed, including joins and triple junctions.");
Console.WriteLine("Only the two 60×48 Assaults titles match. North-up art maps onto the native axes.");
