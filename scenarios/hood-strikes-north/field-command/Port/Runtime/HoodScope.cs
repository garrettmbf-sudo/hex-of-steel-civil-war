namespace GatesOfGeorgia.Field;
public static class HoodScope {
 public static bool Supports(string title,int w,int h) =>
  w==46 && h==33 && (title=="HSN - Columbia Field Trial - Union" || title=="HSN - Columbia Field Trial - Confederate");
 public static string LineGroup(Formation f) {
  if(f==null||f.Role!=FieldRole.Division)return null;
  // These are composite/attached counters, not brigades in one fictitious division.
  if(f.Key=="cheatham"||f.Key=="stewart"||f.Key=="ruger")return f.Key;
  return f.Parent;
 }
 public static string Park(string side)=>side=="HSN Union"?"Union wagon park":side=="HSN Confederacy"?"Lee’s issue point":null;
}
