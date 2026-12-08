using System;
using GatesOfGeorgia.NorthUp;
static void Check(bool ok,string rule){if(!ok)throw new InvalidOperationException(rule);}
Check(Orientation.Screen(-1,0)==(0,1),"geographic north must go up");
Check(Orientation.Screen(0,1)==(1,0),"geographic east must go right");
Check(Orientation.World(0,1)==(-1,0),"up key pans toward Chattanooga");
Check(Orientation.World(1,0)==(0,1),"right key pans east");
Check(Orientation.World(5,-7)==(7,5),"screen-space diagonal input");
for(int x=0;x<120;x++)for(int y=0;y<67;y++){
    float X=x*4.42f,Y=y*5.1f+(x%2==0?2.55f:0);
    var s=Orientation.Screen(X,Y);Check(Orientation.World(s.east,s.north)==(X,Y),"native anchor round trip");
}
const string title="GOG - Atlanta 1864 - Campaign Return Preview - Confederate";
Check(Orientation.Local(title,120,67,false,false),"Atlanta only");
Check(!Orientation.Local(title,120,67,true,false)&&!Orientation.Local(title,120,67,false,true)
      &&!Orientation.Local(title,67,120,false,false)&&!Orientation.Local("Other",120,67,false,false),"scope isolated");
Check(Orientation.Local(title.Replace("Confederate","Union"),120,67,false,false),"both campaign sides");
foreach(float aspect in new float[]{.55f,1f,1.8f}){
    var height=Orientation.MiniHalfHeight(120,67,aspect);
    Check(height>265f&&height*aspect>170f,"north-up minimap fits geographic extents");
}
Console.WriteLine("PASS: all 8,040 native centers round-trip, compass and pan directions match, scenario guards isolate the change.");
