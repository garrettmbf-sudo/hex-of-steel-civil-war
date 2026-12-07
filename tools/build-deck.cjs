'use strict';
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
const input=path.resolve(process.argv[2]??'../chickamauga-dispatch');
const {openPack}=require(path.join(input,'pack.cjs'));
const board=require(path.join(input,'board.json')),roster=require(path.join(input,'roster.json')), E=openPack({board,roster});
const s=E.fresh(),root=path.resolve(__dirname,'..'),us='ANA Union',cs='ANA Confederacy';
const csv=(file,data)=>{
 const keys=Object.keys(data[0]);fs.writeFileSync(path.join(root,file),[keys,...data.map(r=>keys.map(k=>r[k]))].map(row=>row.map(v=>'"'+String(v??'').replaceAll('"','""')+'"').join(',')).join('\r\n')+'\r\n');
};
const country=a=>a==='us'?us:cs, no='ALL';
const role={
 infantry:{Type:'Infantry',FilterType:'FilterInfantry',MaxMP:4,SoftDamage:4,Range:1,Visibility:2,MaxAmmo:6},
 cavalry:{Type:'Infantry',FilterType:'FilterInfantry',MaxMP:6,SoftDamage:3,Range:1,Visibility:3,MaxAmmo:5,IsCavalry:true,IsRecon:true},
 artillery:{Type:'Artillery',FilterType:'FilterArtillery',MaxMP:3,SoftDamage:5,Range:2,Visibility:2,MaxAmmo:5,MoveOrAttack:true,NoCapture:true},
 commander:{Type:'Infantry',FilterType:'FilterInfantry',MaxMP:4,SoftDamage:0,HardDamage:0,MaxHP:6,Range:2,Visibility:2,MaxAmmo:0,IsCommander:true,NoCapture:true,CommanderTargets:'FilterInfantry'},
 partisans:{Type:'Infantry',FilterType:'FilterInfantry',MaxMP:5,SoftDamage:2,Range:1,Visibility:2,MaxAmmo:4,IsPartisans:true},
 engineers:{Type:'Infantry',FilterType:'FilterInfantry',MaxMP:4,SoftDamage:3,Range:1,Visibility:2,MaxAmmo:5,IsEngineers:true},
 ironclad:{Type:'Boat',FilterType:'FilterBoat',MaxMP:3,SoftDamage:5,Range:2,Visibility:2,MaxAmmo:6,CanAttackShips:true,NoCapture:true}
};
const defaults={MaxHP:10,Armour:0,Visibility:2,Range:1,SoftDamage:3,HardDamage:1,AirDamage:0,MaxAmmo:5,MaxMP:4,MaxAutonomy:10,ProductionYear:1861,ProductionMonth:1,EndUseYear:1865,CustomCost:0,AvailabilityOption:no,MoveOrAttack:false,IsCommander:false,IsPartisans:false,IsRecon:false,IsCavalry:false,IsEngineers:false,NoCapture:false,CanAttackShips:false,PermanentDeath:true,NoLendLease:true,CommanderTargets:''};
const row=(a,name,kind)=>({Country:country(a),Name:name,...defaults,...role[kind]});
const merged=s.units.map(u=>{
 const b=E.B[u.key],c=E.division[b.hq],p=E.grid[u.p];
 const a=b.side,kind=E.gun(u)?'artillery':b.hq==='wilder'||b.hq==='minty'?'cavalry':'infantry';
 // Wilder's brigade was mounted infantry, not a cavalry brigade. The sheet calls out that distinction.
 const actual=b.hq==='wilder'&&!E.gun(u)?'infantry':kind;
 return {kind,actual,a,id:u.key,name:'ANA '+b.name+' ['+u.key+']',p,c,b,strength:u.men,state:u.pending?'Scheduled':'Opening',wave:board.reinforce[u.key]??''};
});
const commanders=Object.entries(E.division).map(([id,c])=>({id,a:c.side,name:'ANA '+c.commander+' [HQ '+id+']',c,p:E.grid[s.hq[id].p],state:'Command marker; site must be checked',wave:''}));
const units=[...merged.map(i=>{
 const u=row(i.a,i.name,i.actual),battery=i.actual==='artillery';
 u.MaxHP=battery?(i.strength>=65?8:6):Math.max(7,Math.min(13,Math.round(i.strength/170)));
 if(battery){
  if(i.id==='wilder-battery')Object.assign(u,{SoftDamage:6,MaxAmmo:6,MaxMP:3});
  else if(i.strength>=65)Object.assign(u,{SoftDamage:5,MaxAmmo:5,MaxMP:3});
  else Object.assign(u,{SoftDamage:4,MaxAmmo:4,MaxMP:4});
 }else if(i.id==='wilder-1'){
  // Mounted infantry according to the National Park Service; values are game tuning.
  Object.assign(u,{MaxMP:6,SoftDamage:6,MaxAmmo:8,Visibility:3});
 }else if(i.actual==='infantry'&&i.strength<=1300){
  Object.assign(u,{MaxMP:5,SoftDamage:3,MaxAmmo:5}); // Smaller formation: quicker, less fire and fewer supplies.
 }else if(i.actual==='infantry'&&i.strength>=1850){
  Object.assign(u,{MaxMP:4,SoftDamage:5,MaxAmmo:6});
 }
 return u;
}),...commanders.map(i=>row(i.a,i.name,'commander'))];
for(const a of ['us','cs'])for(const [kind,label] of Object.entries({infantry:'Infantry Brigade',cavalry:'Cavalry Brigade',artillery:'Field Battery',commander:'Division Headquarters',partisans:'Partisan Detachment',engineers:'Engineer Detachment',ironclad:'River Ironclad'}))units.push(row(a,'ANA '+label,kind));
csv('A-Nation-Asunder/CSV/Countries.csv',[{Country:us},{Country:cs}]);
csv('A-Nation-Asunder/CSV/Units.csv',units);
csv('Chickamauga-Editor-Workbook/Placement.csv',[...merged,...commanders].map(i=>({Id:i.id,Country:country(i.a),Unit:i.name,Formation:i.c.name,Corps:i.c.corps,Hex:i.p.id,Q:i.p.q,R:i.p.r,State:i.state,SourceRound:i.wave,HistoricalCommander:i.b?E.officers[i.b.leader]?.[0]:i.c.commander,ModeledEffectives:i.strength})));
csv('Chickamauga-Editor-Workbook/Terrain.csv',E.tiles.map(t=>({Hex:t.id,Q:t.q,R:t.r,SourceElevation:t.z,Terrain:t.t,EditorBase:t.t==='woods'?'Forest':'Plain'})));
csv('Chickamauga-Editor-Workbook/Objectives.csv',E.points.map(p=>({Name:p.name,Hex:p.id,Owner:country(p.side),ExistingScenarioWeight:p.weight})));
csv('Chickamauga-Editor-Workbook/Creek-Edges.csv',board.bankEdges.map(([a,b])=>({HexA:a,HexB:b,NativelyImpassableInSource:!board.crossingEdges.some(([c,d])=>[c,d].includes(a)&&[c,d].includes(b)),RegisteredCrossing:board.crossingEdges.find(([c,d])=>[c,d].includes(a)&&[c,d].includes(b))?.[2]??''})));
const keys=new Set(units.map(x=>x.Country+'|'+x.Name));
assert.equal(keys.size,111);
assert.equal(merged.length,75);assert.equal(merged.filter(x=>x.state==='Opening').length,56);
assert.equal(new Set(merged.filter(x=>x.state==='Opening').map(x=>x.p.id)).size,56);
assert.equal(commanders.length,22);assert.equal(E.tiles.length,1015);assert.equal(E.points.length,11);
assert(merged.filter(x=>x.actual==='artillery').every(x=>units.find(r=>r.Name===x.name).MoveOrAttack));
assert(units.every(x=>x.AvailabilityOption===no));
fs.writeFileSync(path.join(root,'Roster_Verification.json'),JSON.stringify({unitEntries:units.length,openingFormations:56,scheduledFormations:19,divisionHQ:22,genericArchetypes:14,goals:11,sourceHexes:1015,groundScaleYards:450,crossings:board.crossingEdges.map(edge=>edge[2]),nativeGameRun:false},null,2)+'\n');
const manifest={modName:"A Nation Asunder - Civil War Field Kit",modVersion:"0.4.0",modAuthor:"A Nation Asunder",supportedGameVersion:"8.5.2+",dependencies:"None",modDescription:"Original American Civil War roster and tactical unit archetypes. Includes two native Chickamauga scenario previews."};
fs.writeFileSync(path.join(root,'A-Nation-Asunder/Manifest.json'),JSON.stringify(manifest,null,2)+'\n');
