param(
    [string]$GameManaged = 'C:\Program Files (x86)\Steam\steamapps\common\Hex of Steel\Hex of Steel_Data\Managed',
    [string]$Harmony = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\1240630\3574617535\Libraries\0Harmony.dll'
)
$ErrorActionPreference = 'Stop'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$destination = Join-Path $PSScriptRoot 'optional-facing\A-Nation-Asunder\Libraries'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
$keys = Import-Csv -LiteralPath (Join-Path $PSScriptRoot 'source\Units.csv') | ForEach-Object { $_.Country + "`t" + $_.Name }
$keyPath = Join-Path $PSScriptRoot 'source\counter-keys.txt'
[System.IO.File]::WriteAllLines($keyPath, $keys, [System.Text.UTF8Encoding]::new($false))
$refs = @('Assembly-CSharp.dll','UnityEngine.CoreModule.dll','PhotonUnityNetworking.dll','PhotonRealtime.dll','Photon3Unity3D.dll','netstandard.dll') | ForEach-Object { '/reference:' + (Join-Path $GameManaged $_) }
& $compiler /nologo /target:library /optimize+ /out:"$destination\Ana.CounterIdentity.dll" $refs "/reference:$Harmony" "/resource:$keyPath,CounterIdentity.Keys.txt" "$PSScriptRoot\CounterIdentityMod.cs"
if ($LASTEXITCODE -ne 0) { throw 'Counter identity build failed' }
Get-FileHash -LiteralPath "$destination\Ana.CounterIdentity.dll" -Algorithm SHA256
