#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
sdk="${HOS_SDK_REFERENCES:-$(realpath ../../gog-dev/sdk/Example-Mod-Harmony-*/Libraries)}"
export DOTNET_ROOT="${DOTNET_ROOT:-$(realpath ../../gog-dev/net)}"
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$(realpath ../../gog-dev/dotnet-home)}"
"$DOTNET_ROOT/dotnet" run --project Tests -c Release -p:HosSdkReferences="$sdk"
