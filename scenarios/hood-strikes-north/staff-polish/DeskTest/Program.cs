using System;
using HSN.Spring;
static void Same(string label,string got,string expected){
 if(got!=expected)throw new Exception(label+": "+got+" != "+expected);
 Console.WriteLine("PASS "+label+" | "+got.Replace("\n"," / "));
}
Same("normal",""+Replacements.Status(120,4,9,100,2,65,3,100,3,true),
 "Replacements: 120 available\n+3 HP for 100 manpower and 3 cash · Use HP resupply");
Same("cannot afford",Replacements.Status(70,4,9,100,2,65,3,100,3,true),
 "Replacements: 70 available\n+3 HP for 100 manpower and 3 cash · Short 30 manpower");
Same("spent action",Replacements.Status(120,4,9,100,1,65,3,100,3,true),
 "Replacements: 120 available\nNeeds both actions · Replenish before acting");
Same("blocked supply",Replacements.Status(120,4,9,0,2,65,0,0,0,true),
 "Replacements: 120 available\nNo supply · Replenish unavailable");
Same("thin supply",Replacements.Status(120,4,9,8,2,65,0,0,0,true),
 "Replacements: 120 available\nSupply is too low to restore 1 HP");
Same("cash shortage",Replacements.Status(120,4,9,100,2,1,3,100,3,true),
 "Replacements: 120 available\n+3 HP for 100 manpower and 3 cash · Short 2 cash");
Same("undamaged",Replacements.Status(120,9,9,100,2,65,0,0,0,true),
 "Replacements: 120 available\nSelected unit is at full strength");
Same("no selection",Replacements.Status(120,0,0,0,0,65,0,0,0,true),
 "Replacements: 120 available\nSelect a friendly unit to see its cost");
Same("settings do not enforce finite stock",Replacements.Status(2,4,9,100,2,65,3,100,3,false),
 "Replacements: 2 available (not enforced)\n+3 HP for 3 cash (no finite manpower) · Use HP resupply");
