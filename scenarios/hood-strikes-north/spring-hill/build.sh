#!/usr/bin/env bash
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
cd "$here"
sdk="${HOS_SDK_REFERENCES:-$(realpath ../../gog-dev/sdk/Example-Mod-Harmony-*/Libraries)}"
export DOTNET_ROOT="${DOTNET_ROOT:-$(realpath ../../gog-dev/net)}"
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"
dotnet="$DOTNET_ROOT/dotnet"
for t in Port/HSN.FieldCommand.csproj Orders/Runtime.csproj; do
 "$dotnet" build "$t" -c Release -p:HosSdkReferences="$sdk" -nologo
done
mod=Package/Hood-Strikes-North-Columbia
cp Port/bin/Release/netstandard2.1/HSN.FieldCommand.dll Orders/bin/Release/netstandard2.1/HSN.SpringHill.FieldOrders.dll "$mod/Libraries/"
"$dotnet" run --project Compiler -c Release -- "$sdk" "$here"
