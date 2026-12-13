"""Compile the reflection authoring tool locally; never distribute game libraries."""
from pathlib import Path
import os,json,subprocess
ROOT=Path(__file__).resolve().parents[1]
DOTNET=Path(os.environ.get('SHILOH_DOTNET',str(ROOT.parents[1]/'vicksburg-hex-of-steel/.tools/dotnet/dotnet.exe')))
MANAGED=Path(os.environ.get('HOS_MANAGED','C:/Program Files (x86)/Steam/steamapps/common/Hex of Steel/Hex of Steel_Data/Managed'))
output=ROOT/'.build';output.mkdir(exist_ok=True)
dll=output/'CorinthTerrainCompiler.dll'
refs=next((DOTNET.parent/'packs/Microsoft.NETCore.App.Ref').iterdir())/'ref/net8.0'
csc=next((DOTNET.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))
args=['-nostdlib+','-target:exe','-langversion:latest','-out:'+str(dll)]
args+=['-r:'+str(p) for p in refs.glob('*.dll')]+[str(ROOT/'tools/CompileTerrain.cs')]
rsp=output/'compile.rsp';rsp.write_text('\n'.join('"'+a+'"' for a in args),encoding='utf-8')
subprocess.run([str(DOTNET),str(csc),'-noconfig','@'+str(rsp)],check=True)
(output/'CorinthTerrainCompiler.runtimeconfig.json').write_text(json.dumps(dict(runtimeOptions=dict(tfm='net8.0',framework=dict(name='Microsoft.NETCore.App',version='8.0.0'),configProperties={'System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization':True}))))
subprocess.run([str(DOTNET),str(dll),str(MANAGED),str(ROOT)],check=True)
