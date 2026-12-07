using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using static AtlasGeometry;

void Check(bool b,string msg){if(!b)throw new Exception(msg);}
Check(Size==112&&Across==10,"new tile density and page target");
Check(Assaults.Width*3==6000&&Assaults.Height*3==6540,"tactical sheet extent");
Check(Campaign.Width*2==5292&&Campaign.Height*2==3968,"operational sheet extent");
Check(Math.Abs(Size/Assaults.Ppu-56f*5.1f/Assaults.Spacing)<.00001f,"world footprint unchanged");
var data=JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray().ToArray();
foreach(var (board,want,works) in new[]{(Assaults,2850,40),(Campaign,4599,3)}) {
 var cells=data.Single(a=>a.GetProperty("Key").GetString()==board.Key).GetProperty("Cells");
 var seen=new HashSet<int>();
 int count=0,water=0,forts=0,bridges=0;
 foreach(var c in cells.EnumerateArray()){
    int x=c.GetProperty("X").GetInt32(),y=c.GetProperty("Y").GetInt32();
    float e=c.GetProperty("x").GetSingle(),s=c.GetProperty("y").GetSingle();
    if(board==Campaign){e=e/1828.8f*36+36;s=s/1828.8f*36+24;}
    Check(Math.Abs(board.East(x,y)-e)<.002f&&Math.Abs(board.South(x)-s)<.002f,"shift "+board.Key+" "+x+","+y);
    Check(x>=0&&x<board.Columns&&y>=0&&y<board.Rows&&seen.Add(x*board.Rows+y),"collision");
    Check(board.EastPixel(x,y,0)<e&&board.EastPixel(x,y,Size-1)>e,"east orientation");
    Check(board.SouthPixel(x,0)<s&&board.SouthPixel(x,Size-1)>s,"south orientation");
    Check(e-board.Spacing*.5f>=-.01f&&e+board.Spacing*.5f<=board.Width+.01f&&s-board.Pitch*2/3>=-.01f&&s+board.Pitch*2/3<=board.Height,"clipped map");
    if(c.GetProperty("Kind").GetString()=="River")water++;
    if(c.GetProperty("Works").GetBoolean())forts++;
    if(c.GetProperty("Bridge").GetBoolean())bridges++;
    count++;
 }
 Check(count==want&&forts==works&&water>0&&bridges==(board==Campaign?3:0),"inventory");
 string name="ANA - Vicksburg 1863 - "+board.Key+" - ";
 foreach(var side in new[]{"Union","Confederate"})Check(Select(name+side,board.Columns,board.Rows)==board,"scope");
 Check(Select(name+"Union",board.Columns+1,board.Rows)==null&&Select(name+"Test",board.Columns,board.Rows)==null,"scope leak");
 int probes=0;
 for(int ix=0;ix<900;ix++)
 for(int iy=0;iy<520;iy++){
    float u=ix*.01f,v=iy*.01f;
    bool covered=false;
    for(int col=-1;col<=3&&!covered;col++)
    for(int row=-1;row<=2&&!covered;row++){
        int px=(int)Math.Floor((u-col*4.42)*board.Ppu+Size*.5);
        int py=(int)Math.Floor((v-(row+((col&1)==0?.5:0))*5.1)*board.Ppu+Size*.5);
        covered=px>=0&&px<Size&&py>=0&&py<Size&&board.Inside(px,py);
    }
    Check(covered,board.Key+" software raster seam at "+u+","+v);probes++;
 }
 Console.WriteLine($"{board.Key}: {count:N0} matched hex centers; {probes:N0} software raster seam probes; {bridges} bridge slots.");
}
Check(Select("ANA - Chickamauga 1863 - Union",35,30)==null,"unrelated map");
Console.WriteLine("Atlas scope matches only the two Assaults and two Campaign variants.");
