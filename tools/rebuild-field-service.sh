#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
sdk=$(cd "${1:?Supply developer SDK libraries directory}" && pwd)
python tools/field-sounds.py
python tools/route-ink.py
dotnet run --project tools/NativeCompiler -- "$sdk" "$PWD" > SDK_CHECKS.txt
dotnet run --project tools/Check.csproj -- "$sdk" "$PWD/A-Nation-Asunder" \
    "$PWD/Optional-Harmony/Libraries/Ana.Transport.dll" \
    "$PWD/Optional-Harmony/Libraries/Ana.FieldRules.dll" \
    "$PWD/Optional-Harmony/Libraries/Ana.FieldDesk.dll" >> SDK_CHECKS.txt
python tools/verify-native.py > Verification.json
