"""Generate derivative compilers in the lab working directory, never patch baseline."""
from pathlib import Path
import shutil, sys
source=Path(sys.argv[1]).resolve()
lab=Path('work').resolve()
if source==lab or not (source/'Inputs/columbia.json').is_file():
    raise ValueError('Point this at a rebuilt 0.7.1 source staging directory')
mod='Hood-Strikes-North-Columbia'
for dir in ('Inputs', f'Package/{mod}/CSV',f'Package/{mod}/Graphics'):
    shutil.copytree(source/dir,lab/dir,dirs_exist_ok=True)
for name, first in (('ColumbiaCompiler',True),('Compiler',False)):
    folder=lab/name;folder.mkdir(exist_ok=True)
    f=source/name/'Program.cs';s=f.read_text()
    shutil.copyfile(source/name/'Compiler.csproj',folder/'Compiler.csproj')
    def replace(a,b):
        global s
        if s.count(a)!=1:raise ValueError(a)
        s=s.replace(a,b)
    replace('    var title=J(stage,"title");','''    var title=J(stage,"title");
    if(J(stage,"human")!="Union")continue;
    const string labName = "HSN Carry Lab - '''+('1 Columbia' if first else '2 Spring Hill')+'''";''')
    if first:replace('turns=12;','turns=1;')
    replace('Set(map,"FileName",title);','Set(map,"FileName",labName);')
    replace('Set(map,"IsCampaign",false);','Set(map,"IsCampaign",true); Set(map,"OriginalCampaignCountry",blue);')
    hook='    string obj=J(stage,"objective");'
    if first:
        replace(hook,'''    Set(map,"NextMap","HSN Carry Lab - 2 Spring Hill");
    Set(map,"NextMapDefeat","HSN Carry Lab - 2 Spring Hill");
'''+hook)
    replace('    Set(map,"NumberOfTurnsToWin",turns);', '''    Set(map,"ScenarioDescription","'''+('CARRY LAB | ONE-ROUND TEST. Leave Reilly in place and end your turn once; check his strength and ammo before continuing. Click Spring Hill after the result. This does not replace regular Columbia.' if first else 'CARRY LAB | Inspect Reilly one hex east of Cox at (15,27). His Columbia strength and ammo should match exactly. Starting this file directly instead uses the authored full-strength unit. This does not replace regular Spring Hill.')+'''");
    Set(map,"NumberOfTurnsToWin",turns);''')
    if first:
        replace('        Set(unit,"IsCoreUnit",false);','''        Set(unit,"IsCoreUnit",false);
        if(key=="reilly"){
            Set(unit,"CurrHP",4); Set(unit,"CurrAmmo",0);
            Set(unit,"HPmodifierOnScenarioStart",(byte)45); Set(unit,"NoAmmoTurn1",true);
        }''')
    replace('title+".sav"','labName+".sav"')
    (folder/'Program.cs').write_text(s)
