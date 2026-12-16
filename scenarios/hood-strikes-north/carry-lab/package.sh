#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
sdk="${HOS_SDK_REFERENCES:-$(realpath ../../gog-dev/sdk/Example-Mod-Harmony-*/Libraries)}"
export DOTNET_ROOT="${DOTNET_ROOT:-$(realpath ../../gog-dev/net)}"
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$(realpath ../../gog-dev/dotnet-home)}"
export HOS_SDK_REFERENCES="$sdk"
stage="${1:-../polished}"
bash run.sh
python3 prepare.py "$stage"
"$DOTNET_ROOT/dotnet" run --project work/ColumbiaCompiler -c Release -- "$sdk" "$(realpath work)" columbia.json
"$DOTNET_ROOT/dotnet" run --project work/Compiler -c Release -- "$sdk" "$(realpath work)"
python3 verify_package.py "$stage"
