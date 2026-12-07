#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
sdk=$(cd "${1:?Supply developer SDK libraries directory}" && pwd)
python tools/atlas-paint.py
dotnet build -c Release -p:HosSdkReferences="$sdk" Optional-Harmony/FieldDesk
cp Optional-Harmony/FieldDesk/bin/Release/net48/Ana.FieldDesk.dll Optional-Harmony/Libraries/
dotnet run --project tools/NativeCompiler -- "$sdk" "$PWD" > SDK_CHECKS.txt
dotnet run --project tools/Check.csproj -- "$sdk" "$PWD/A-Nation-Asunder" \
  "$PWD/Optional-Harmony/Libraries/Ana.Transport.dll" \
  "$PWD/Optional-Harmony/Libraries/Ana.FieldRules.dll" \
  "$PWD/Optional-Harmony/Libraries/Ana.FieldDesk.dll" >> SDK_CHECKS.txt
python tools/verify-native.py > Verification.json
