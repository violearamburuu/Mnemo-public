# Builds the desktop version of Mnemo for Windows: a zip with a self-contained Mnemo.exe (no .NET needed).
#   powershell -ExecutionPolicy Bypass -File .\publish-desktop.ps1 [-SkipTests] [-Version 1.0.0]
# Output: artifacts\Mnemo-<version>-win-x64.zip
param(
    [switch]$SkipTests,
    [string]$Version
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Invoke-Step([string]$Name, [scriptblock]$Action) {
    Write-Host "==> $Name" -ForegroundColor Magenta
    & $Action
    if ($LASTEXITCODE -ne 0) { throw "Step failed: $Name (exit code $LASTEXITCODE)" }
}

if (-not $Version) { $Version = (& git rev-parse --short HEAD).Trim() }
$artifacts = Join-Path $PSScriptRoot 'artifacts'
$folder    = Join-Path $artifacts 'Mnemo'
$zip       = Join-Path $artifacts "Mnemo-$Version-win-x64.zip"

if (-not $SkipTests) {
    Invoke-Step 'Run tests' { dotnet test Mnemo.slnx --nologo -v q }
}

if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
# Single file: the folder the user opens holds Mnemo.exe, wwwroot and a few settings files instead of hundreds of DLLs.
Invoke-Step 'Publish' {
    dotnet publish src/Mnemo.Web/Mnemo.Web.csproj -c Release -r win-x64 --self-contained --nologo -v q `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o $folder
}

Remove-Item (Join-Path $folder 'appsettings.Development.json'), (Join-Path $folder 'web.config') -ErrorAction SilentlyContinue
Copy-Item desktop/appsettings.Desktop.json $folder
Copy-Item desktop/LEEME.txt $folder
Rename-Item (Join-Path $folder 'Mnemo.Web.exe') 'Mnemo.exe'

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $folder -DestinationPath $zip
Write-Host "Desktop build: $zip ($([math]::Round((Get-Item $zip).Length / 1MB)) MB)" -ForegroundColor Green
