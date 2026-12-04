<#
.SYNOPSIS
    Builds the native stub, then the launcher with the stub embedded, into dist\.

.PARAMETER Configuration
    Debug or Release.

.PARAMETER BuildDir
    Where intermediate files go. Pass a short path if the repo lives somewhere deep enough to hit
    the 260-character path limit of the C++ build.
#>
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',
    [string] $BuildDir = (Join-Path $PSScriptRoot 'build'),
    [string] $DistDir = (Join-Path $PSScriptRoot 'dist')
)

$ErrorActionPreference = 'Stop'

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild with the C++ x64 tools was not found. Install Visual Studio with "Desktop development with C++".' }

$stubOut = Join-Path $BuildDir 'stub'

# A running launcher locks its exe, and publishing over it fails with an access error deep in the SDK.
$distExe = Join-Path $DistDir 'PetitFpsUnlocker.exe'
if (Test-Path $distExe) {
    try { [IO.File]::Open($distExe, 'Open', 'ReadWrite', 'None').Dispose() }
    catch { throw "$distExe is in use. Exit Petit FPS Unlocker (check the tray), then build again." }
}

Write-Host "Building stub ($Configuration)..."
& $msbuild (Join-Path $PSScriptRoot 'stub\stub.vcxproj') -nologo -verbosity:minimal `
    "-p:Configuration=$Configuration" -p:Platform=x64 `
    "-p:StubOutDir=$stubOut" "-p:StubIntDir=$(Join-Path $BuildDir 'obj\stub')"
if ($LASTEXITCODE) { throw 'Stub build failed.' }

Write-Host "Building launcher ($Configuration)..."
dotnet publish (Join-Path $PSScriptRoot 'launcher\launcher.csproj') -nologo -c $Configuration `
    --self-contained false -p:PublishSingleFile=true `
    "-p:StubPath=$(Join-Path $stubOut 'petit_fps_unlocker.dll')" `
    "-p:BaseIntermediateOutputPath=$(Join-Path $BuildDir 'obj\launcher')\" `
    "-p:BaseOutputPath=$(Join-Path $BuildDir 'bin\launcher')\" `
    -o $DistDir
if ($LASTEXITCODE) { throw 'Launcher build failed.' }

Get-ChildItem $DistDir -Filter *.pdb | Remove-Item
Write-Host "Done: $(Join-Path $DistDir 'PetitFpsUnlocker.exe')"
