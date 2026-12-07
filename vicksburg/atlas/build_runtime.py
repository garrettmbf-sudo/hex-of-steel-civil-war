"""Build Atlas with matching local game references; no reference DLLs are copied."""
from pathlib import Path
import argparse, hashlib, json, subprocess, tempfile

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--dotnet', type=Path, required=True)
    p.add_argument('--sdk', type=Path, required=True)
    p.add_argument('--managed', type=Path, required=True)
    p.add_argument('--output', type=Path, required=True)
    a = p.parse_args()
    dotnet, sdk, managed, output = (x.resolve() for x in (a.dotnet, a.sdk, a.managed, a.output))
    compilers = sorted((dotnet.parent / 'sdk').glob('*/Roslyn/bincore/csc.dll'))
    if not compilers:
        raise SystemExit('A local .NET SDK installation is required.')
    refs = [managed / n for n in ('mscorlib.dll', 'System.dll', 'System.Core.dll', 'netstandard.dll')]
    refs += [sdk / n for n in ('Assembly-CSharp.dll', '0Harmony.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.ImageConversionModule.dll', 'Unity.TextMeshPro.dll', 'UnityEngine.UI.dll', 'PhotonUnityNetworking.dll')]
    if not all(x.is_file() for x in refs):
        raise SystemExit('Missing reference files: ' + ', '.join(str(x) for x in refs if not x.is_file()))
    if (managed / 'Assembly-CSharp.dll').read_bytes() != (sdk / 'Assembly-CSharp.dll').read_bytes():
        raise SystemExit('Authoring SDK and installed game Assembly-CSharp.dll differ.')
    output.parent.mkdir(parents=True, exist_ok=True)
    args = ['-nostdlib+', '-target:library', '-langversion:latest', '-warnaserror+', '-out:' + str(output)]
    args += ['-r:' + str(x) for x in refs]
    args += [str(x) for x in sorted(Path(__file__).resolve().parent.glob('*.cs'))]
    with tempfile.TemporaryDirectory(prefix='vicks-atlas-') as tmp:
        rsp = Path(tmp) / 'build.rsp'
        rsp.write_text('\n'.join('"' + x + '"' for x in args), encoding='utf-8')
        subprocess.run([str(dotnet), str(compilers[-1]), '-noconfig', '@' + str(rsp)], check=True)
    print(json.dumps({'sha256': hashlib.sha256(output.read_bytes()).hexdigest(), 'compilerWarningsAsErrors': True}))

if __name__ == '__main__':
    main()
