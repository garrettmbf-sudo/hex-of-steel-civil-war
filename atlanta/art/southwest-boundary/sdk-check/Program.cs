using System;
using System.IO;
using System.Reflection;
static class Check {
 static void Need(bool ok,string note){if(!ok)throw new Exception(note);Console.WriteLine(note);}
 static void Main(string[] a){
  AppDomain.CurrentDomain.AssemblyResolve+=(_,e)=>{var p=Path.Combine(a[1],new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
  var sdk=Assembly.LoadFrom(Path.Combine(a[1],"Assembly-CSharp.dll"));
  var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
  Type T(string n)=>sdk.GetType(n,true);
  void Hook(string t,string n,Type output,params Type[] input)=>Need(T(t).GetMethod(n,flags,null,input,null)?.ReturnType==output,"SDK hook: "+t+"."+n);
  Hook("Utils","GetAllTilesNeighbours",typeof(void));
  Hook("TileGO","OnMouseEnter",typeof(void));
  Hook("TileGO","OnMouseOver",typeof(void));
  Hook("TileGO","SpawnUnit",typeof(bool),T("Unit"),typeof(bool),typeof(bool),typeof(bool));
  Hook("UnitGO","MoveUnitToTile",typeof(void),T("TileGO"));
  var mod=Assembly.LoadFrom(Path.GetFullPath(a[0]));
  var type=mod.GetType("GatesSouthwestBoundary",true);
  var cut=type.GetMethod("Cut",flags);var allowed=type.GetMethod("LinkAllowed",flags);
  int count=0,edgesRemoved=0;
  var cutmap=new bool[120,67];
  for(int x=0;x<120;x++)for(int y=0;y<67;y++){
   var model=(bool)cut.Invoke(null,new object[]{x,y});
   if(model!=(x>=90&&y<Math.Min(27,5+2*(x-90))))throw new Exception("Runtime mask differs from the packaged shape.");
   cutmap[x,y]=model;if(model)count++;
  }
  for(int x=0;x<120;x++)for(int y=0;y<67;y++){
   int parity=x%2==0?1:-1;
   foreach(var (dx,dy) in new[]{(0,-1),(0,1),(-1,0),(1,0),(-1,parity),(1,parity)}){
    int u=x+dx,v=y+dy;if(u<0||u>=120||v<0||v>=67)continue;
    bool aa=cutmap[x,y],bb=cutmap[u,v];
    bool result=(bool)allowed.Invoke(null,new object[]{aa,bb});
    if(result!=( !aa&&!bb))throw new Exception("Invalid cut edge.");
    if(!result)edgesRemoved++;
   }
  }
  Need(count==678&&edgesRemoved>0,$"Runtime boundary: {count} marked hexes isolated on every stock neighbor direction.");
 }
}
