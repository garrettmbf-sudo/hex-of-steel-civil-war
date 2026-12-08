# The Gates of Georgia - Field Command: build and check.
#
# Builds with the C# compiler that ships with the .NET Framework, so no SDK
# install is needed on a machine that can already run the game. The source is
# kept inside C# 5 for that reason; it compiles unchanged under the repository's
# normal `dotnet build` as well.
#
#   .\build.ps1                 build, run the offline checks
#   .\build.ps1 -Install        and copy the DLL and tables into the live mod
#   .\build.ps1 -SkipChecks     build only
#
# Reference assemblies come from the installed game and from HarmonyCore
# (Steam Workshop 3574617535), which is where 0Harmony.dll actually lives -
# the game does not ship it.

param(
    [string]$Game = "C:\Program Files (x86)\Steam\steamapps\common\Hex of Steel",
    [string]$Workshop = "C:\Program Files (x86)\Steam\steamapps\workshop\content\1240630",
    [string]$ModRoot = "$env:USERPROFILE\AppData\LocalLow\War Frogs Studio\Hex of Steel\MODS\The-Gates-of-Georgia",
    [string]$Out = "$PSScriptRoot\..\build",
    [switch]$Install,
    [switch]$SkipChecks
)

$ErrorActionPreference = "Stop"
$field = Resolve-Path "$PSScriptRoot\.."
$managed = Join-Path $Game "Hex of Steel_Data\Managed"
$harmony = Join-Path $Workshop "3574617535\Libraries\0Harmony.dll"
$framework = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $framework "csc.exe"

foreach ($needed in @($csc, (Join-Path $managed "Assembly-CSharp.dll"), (Join-Path $managed "netstandard.dll"), $harmony)) {
    if (-not (Test-Path -LiteralPath $needed)) { throw "missing reference: $needed" }
}

New-Item -ItemType Directory -Force -Path $Out | Out-Null
$rules = (Get-ChildItem -LiteralPath "$field\Rules" -Filter *.cs | ForEach-Object { $_.FullName })
$runtime = (Get-ChildItem -LiteralPath "$field\Runtime" -Filter *.cs | ForEach-Object { $_.FullName })
$tests = @("$field\Tests\Program.cs")

$core = @(
    "/r:$framework\mscorlib.dll"
    "/r:$framework\System.dll"
    "/r:$framework\System.Core.dll"
)

# ---- the offline checks: the pure rules, with no game reference at all ----
if (-not $SkipChecks) {
    Write-Host "building checks..." -ForegroundColor Cyan
    $checkExe = Join-Path $Out "Gates.Field.Checks.exe"
    & $csc /nologo /target:exe /nostdlib+ /warnaserror- "/out:$checkExe" @core ($rules + $tests)
    if ($LASTEXITCODE -ne 0) { throw "checks did not compile" }

    Write-Host "running checks..." -ForegroundColor Cyan
    & $checkExe "$field\Runtime"
    if ($LASTEXITCODE -ne 0) { throw "checks FAILED" }
}

# ---- the mod ----
Write-Host "building Gates.Field.dll..." -ForegroundColor Cyan
$dll = Join-Path $Out "Gates.Field.dll"
& $csc /nologo /target:library /optimize+ /nostdlib+ "/out:$dll" @core `
    "/r:$managed\netstandard.dll" `
    "/r:$managed\Assembly-CSharp.dll" `
    "/r:$managed\UnityEngine.CoreModule.dll" `
    "/r:$managed\UnityEngine.dll" `
    "/r:$managed\PhotonUnityNetworking.dll" `
    "/r:$managed\PhotonRealtime.dll" `
    "/r:$harmony" `
    "/resource:$field\Runtime\field-rules.txt,GatesOfGeorgia.Field.Rules" `
    "/resource:$field\Runtime\order-of-battle.txt,GatesOfGeorgia.Field.OrderOfBattle" `
    ($rules + $runtime)
if ($LASTEXITCODE -ne 0) { throw "the mod did not compile" }

$size = (Get-Item -LiteralPath $dll).Length
Write-Host "built $dll ($size bytes)" -ForegroundColor Green

# ---- pre-flight: load the built assembly the way the game will ----
if (-not $SkipChecks) {
    Write-Host "pre-flight..." -ForegroundColor Cyan
    $pre = Join-Path $Out "Gates.Field.Preflight.exe"
    & $csc /nologo /target:exe /nostdlib+ "/out:$pre" @core "$field\tools\Preflight\Program.cs"
    if ($LASTEXITCODE -ne 0) { throw "pre-flight did not compile" }
    & $pre $dll $managed $harmony
    if ($LASTEXITCODE -ne 0) { throw "pre-flight FAILED" }
}

if ($Install) {
    $libraries = Join-Path $ModRoot "Libraries"
    if (-not (Test-Path -LiteralPath $libraries)) { throw "no Libraries folder at $libraries" }
    Copy-Item -LiteralPath $dll -Destination $libraries -Force
    Write-Host "installed into $libraries" -ForegroundColor Green
    Write-Host "HarmonyCore (Workshop 3574617535) must be subscribed and active." -ForegroundColor Yellow
}
