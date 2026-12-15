[CmdletBinding()]
param(
  [Parameter(Mandatory=$true)][string]$ModRoot,
  [Parameter(Mandatory=$true)][string]$Managed,
  [Parameter(Mandatory=$true)][string]$HarmonyDll,
  [string]$CompilerPath,
  [switch]$Install
)
$ErrorActionPreference = 'Stop'
$ModRoot = (Resolve-Path -LiteralPath $ModRoot).Path
$Managed = (Resolve-Path -LiteralPath $Managed).Path
$HarmonyDll = (Resolve-Path -LiteralPath $HarmonyDll).Path
$base = Join-Path $ModRoot 'Libraries\Ana.Brotherton.Field.dll'
$expected = '7db4045cc747609d4968dcc39466eda424b3cd476ddc68bdbe5f1093113a097a'
if ((Get-FileHash -LiteralPath $base -Algorithm SHA256).Hash.ToLowerInvariant() -ne $expected) { throw 'Exact Clash of Corps 0.1.1 Field DLL required; no files changed.' }
$manifest = Get-Content -LiteralPath (Join-Path $ModRoot 'Manifest.json') -Raw | ConvertFrom-Json
if ($manifest.modVersion -ne '0.1.1' -or $manifest.modName -notlike '*Clash of Corps*') { throw 'Expected the Clash of Corps 0.1.1 mod folder.' }
if (!$CompilerPath) {
  $CompilerPath = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe", "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if (!$CompilerPath) { throw 'C# compiler not found. Supply -CompilerPath.' }
$CompilerPath = (Resolve-Path -LiteralPath $CompilerPath).Path
$destination = Join-Path $ModRoot 'Libraries\Ana.BattleLine.Visual.dll'
if ($Install -and (Test-Path -LiteralPath $destination)) { throw 'An add-on DLL already exists. Back it up and remove it first.' }
$source = Join-Path $PSScriptRoot 'BattleLineMarks.cs'
$refs = @($base,$HarmonyDll)
foreach ($n in @('Assembly-CSharp.dll','UnityEngine.CoreModule.dll','PhotonUnityNetworking.dll','Unity.TextMeshPro.dll','UnityEngine.UI.dll')) {
  $p = Join-Path $Managed $n
  if (!(Test-Path -LiteralPath $p -PathType Leaf)) { throw "Missing SDK/client dependency: $p" }
  $refs += $p
}
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('ClashBattleLine-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmp | Out-Null
try {
  $out = Join-Path $tmp 'Ana.BattleLine.Visual.dll'
  $arguments = @('/nologo','/target:library','/optimize+','/langversion:5',('/out:'+$out))
  $arguments += $refs | ForEach-Object { '/reference:' + $_ }
  $arguments += $source
  & $CompilerPath @arguments
  if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $out -PathType Leaf)) { throw 'Build failed. Original mod not changed.' }
  if ($Install) {
    # No Force: do not replace an existing file even if it appeared during compilation.
    [IO.File]::Copy($out,$destination,$false)
    Write-Host "Added $destination. Start a fresh local test with HarmonyCore."
  } else {
    $local = Join-Path $PSScriptRoot 'Ana.BattleLine.Visual.dll'
    if (Test-Path -LiteralPath $local) { throw 'Local output already exists. Back it up and remove it.' }
    [IO.File]::Copy($out,$local,$false)
    Write-Host "Built $local. Mod folder unchanged."
  }
} finally { Remove-Item -LiteralPath $tmp -Recurse -Force }
