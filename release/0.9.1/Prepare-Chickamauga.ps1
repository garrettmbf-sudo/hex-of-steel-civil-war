# Requires Windows PowerShell 5.1 or PowerShell 7. No admin, downloads or game changes.
param([switch]$Native)
$ErrorActionPreference = 'Stop'
$profile = if ($Native) { 'native' } else { 'full' }
$name = if ($Native) { 'Chickamauga-Native-Ready' } else { 'Chickamauga-Full-Ready' }
$plan = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "assembly/$profile.json") |
    ConvertFrom-Json
$source = Join-Path $PSScriptRoot 'dist'
$destination = Join-Path $PSScriptRoot $name
if (Test-Path -LiteralPath $destination) { throw "$name already exists. Move it out first." }
foreach ($part in $plan.componentSha256.PSObject.Properties) {
    $archive = Join-Path $source $part.Name
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ine $part.Value) {
        throw "Invalid or incomplete archive: $($part.Name)"
    }
}
$stage = Join-Path $PSScriptRoot ('.chickamauga-' + [guid]::NewGuid().ToString('N'))
$pack = Join-Path $stage 'archives'
$ready = Join-Path $stage 'ready'
try {
    New-Item -ItemType Directory -Path $pack,$ready | Out-Null
    foreach ($part in $plan.componentSha256.PSObject.Properties) {
        # Each archive is extracted separately. The plan explicitly selects which
        # copy of each file wins; implicit overwrite order cannot change a map.
        $dest = Join-Path $pack ([IO.Path]::GetFileNameWithoutExtension($part.Name))
        Expand-Archive -LiteralPath (Join-Path $source $part.Name) -DestinationPath $dest
    }
    foreach ($member in $plan.payloadSha256.PSObject.Properties) {
        $out = Join-Path $ready $member.Name
        $choice = $plan.sources.PSObject.Properties[$member.Name].Value
        if (-not $choice) { throw "No source registered for $($member.Name)" }
        $from = if ($choice.component) {
            Join-Path (Join-Path $pack ([IO.Path]::GetFileNameWithoutExtension($choice.component))) $choice.path
        } else {
            Join-Path $PSScriptRoot $choice.path
        }
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out)) | Out-Null
        Copy-Item -LiteralPath $from -Destination $out
        if ((Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash -ine $member.Value) {
            throw "Assembled file does not match the release: $($member.Name)"
        }
    }
    foreach ($doc in @('START HERE.md','ART CREDITS.md')) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $doc) -Destination $ready
    }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "assembly/$profile.json") -Destination (Join-Path $ready 'RELEASE-MANIFEST.json')
    [IO.Directory]::Move($ready, $destination)
    Write-Host "Verified $($plan.checks.nativeMaps) native scenarios, $($plan.checks.units) counters and $($plan.checks.harmonyModules) ANA modules."
    Write-Host "Open $destination. Copy its A-Nation-Asunder folder into the game's local MODS folder."
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
