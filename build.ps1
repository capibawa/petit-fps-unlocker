<#
.SYNOPSIS
    Builds the launcher into dist\.

.PARAMETER Configuration
    Debug or Release.

.PARAMETER BuildDir
    Where intermediate files go.
#>
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',
    [string] $BuildDir = (Join-Path $PSScriptRoot 'build'),
    [string] $DistDir = (Join-Path $PSScriptRoot 'dist')
)

$ErrorActionPreference = 'Stop'

# A running launcher locks its exe, and publishing over it fails with an access error deep in the SDK.
$distExe = Join-Path $DistDir 'PetitFpsUnlocker.exe'
if (Test-Path $distExe) {
    try { [IO.File]::Open($distExe, 'Open', 'ReadWrite', 'None').Dispose() }
    catch { throw "$distExe is in use. Exit Petit FPS Unlocker (check the tray), then build again." }
}

Write-Host "Building ($Configuration)..."
dotnet publish (Join-Path $PSScriptRoot 'launcher\launcher.csproj') -nologo -c $Configuration `
    --self-contained false -p:PublishSingleFile=true `
    "-p:BaseIntermediateOutputPath=$(Join-Path $BuildDir 'obj\launcher')\" `
    "-p:BaseOutputPath=$(Join-Path $BuildDir 'bin\launcher')\" `
    -o $DistDir
if ($LASTEXITCODE) { throw 'Build failed.' }

Get-ChildItem $DistDir -Filter *.pdb | Remove-Item
Write-Host "Done: $(Join-Path $DistDir 'PetitFpsUnlocker.exe')"
