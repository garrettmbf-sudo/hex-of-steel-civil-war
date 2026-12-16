namespace HSN.Spring {
 public static class Replacements {
  public static string Status(int reserve,int hp,int max,float supply,int actions,int cash,int amount,int men,int price,bool finite){
   var heading="Replacements: "+reserve+" available"+(finite?"":" (not enforced)")+"\n";
   if(max<=0)return heading+"Select a friendly unit to see its cost";
   if(hp>=max)return heading+"Selected unit is at full strength";
   if(!(supply>0))return heading+"No supply · Replenish unavailable";
   if(actions<2)return heading+"Needs both actions · Replenish before acting";
   if(amount<=0)return heading+"Supply is too low to restore 1 HP";
   var quote="+"+amount+" HP for "+men+" manpower and "+price+" cash";
   if(!finite)quote="+"+amount+" HP for "+price+" cash (no finite manpower)";
   if(finite&&reserve<men)return heading+quote+" · Short "+(men-reserve)+" manpower";
   if(cash<price)return heading+quote+" · Short "+(price-cash)+" cash";
   return heading+quote+" · Use HP resupply";
  }
 }
}
