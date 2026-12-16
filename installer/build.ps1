# Builds artifacts\installer\ProMetronomeSetup-<version>.exe. The version comes from MetronomeApp.csproj.
# Needs Inno Setup 7: winget install JRSoftware.InnoSetup.7
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$publishDir = Join-Path $root 'artifacts\publish'

$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe"
    "$env:ProgramFiles\Inno Setup 7\ISCC.exe"
    "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 7 not found. Install it with: winget install JRSoftware.InnoSetup.7' }

# Files left from an earlier publish would end up in the installer.
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

# Self-contained: the other PC doesn't need .NET.
dotnet publish "$root\src\MetronomeApp\MetronomeApp.csproj" -c Release -r win-x64 --self-contained `
    -p:PublishReadyToRun=true -p:DebugType=none -p:SatelliteResourceLanguages=en -o $publishDir
if ($LASTEXITCODE) { throw 'dotnet publish failed.' }

& $iscc /Qp "$PSScriptRoot\ProMetronome.iss"
if ($LASTEXITCODE) { throw 'Inno Setup failed.' }

Get-ChildItem "$root\artifacts\installer\*.exe" | Select-Object FullName, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
