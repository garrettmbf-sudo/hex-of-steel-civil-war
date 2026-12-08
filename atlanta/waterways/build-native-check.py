"""Compile and run the read-only native pontoon fixture without Unity or downloads."""
import argparse
import os
from pathlib import Path
import subprocess
import tempfile


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("managed", type=Path, help="Hex of Steel_Data/Managed directory")
    parser.add_argument("units_csv", type=Path)
    args = parser.parse_args()
    source = Path(__file__).with_name("NativePontoonCheck.cs")
    compiler = Path(os.environ.get("WINDIR", r"C:\Windows")) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    if not compiler.is_file():
        parser.error("The installed Windows .NET Framework C# compiler was not found: " + str(compiler))
    with tempfile.TemporaryDirectory(prefix="gog-native-pontoon-") as temporary:
        executable = Path(temporary) / "NativePontoonCheck.exe"
        subprocess.run([str(compiler), "/nologo", "/warnaserror+", "/out:" + str(executable), str(source)], check=True)
        return subprocess.run([str(executable), str(args.managed.resolve()), str(args.units_csv.resolve())]).returncode


if __name__ == "__main__":
    raise SystemExit(main())
