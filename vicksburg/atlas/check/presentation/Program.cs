using System;

void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
// A positive camera roll means the world turns clockwise on the screen.
var east = PresentationPolicy.ToScreen(1, 0, true);
var north = PresentationPolicy.ToScreen(0, 1, true);
Check(Math.Abs(east.x)<.00001 && Math.Abs(east.y+1)<.00001, "world east must appear below after clockwise quarter turn");
Check(Math.Abs(north.x-1)<.00001 && Math.Abs(north.y)<.00001, "world north must appear to the right");
foreach (float input in new[]{-2f,2f,0f,float.NaN,float.PositiveInfinity}) {
    var scale=PresentationPolicy.PrintedScale(input);
    Check(scale>0 && !float.IsInfinity(scale) && !float.IsNaN(scale), "printed names must not inherit reflected or invalid scale");
}
Check(!PresentationPolicy.RestoreInfo(true,true,true), "fallback must not reveal a formerly visible unit now in fog");
Check(!PresentationPolicy.RestoreInfo(false,false,true), "fallback must keep native-hidden information hidden");
Check(!PresentationPolicy.RestoreInfo(true,false,false), "fallback must not show dead-unit information");
Check(PresentationPolicy.RestoreInfo(true,false,true), "fallback restores visible living-unit information");
Console.WriteLine("Presentation behavior: clockwise quarter-turn, unreflected positive scale and fog-safe fallback passed.");
