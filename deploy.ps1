# Builds Mnemo on this PC and deploys it to the home server.
#   powershell -ExecutionPolicy Bypass -File .\deploy.ps1 [-SkipTests]
# Steps: tests -> docker build -> send image over SSH -> copy compose.yaml -> compose up -> health check.
param([switch]$SkipTests)

$ErrorActionPreference = 'Stop'

# Server settings come from deploy.local.ps1 (not committed, copy deploy.local.example.ps1)
# or from environment variables, so no server name or address lives in the repo.
$Server    = $env:MNEMO_DEPLOY_SERVER
$RemoteDir = $env:MNEMO_DEPLOY_DIR
$AppUrls   = @($env:MNEMO_APP_URLS -split ';' | Where-Object { $_ })
$localConfig = Join-Path $PSScriptRoot 'deploy.local.ps1'
if (Test-Path $localConfig) { . $localConfig }

$missing = @()
if (-not $Server)    { $missing += 'Server (MNEMO_DEPLOY_SERVER), e.g. user@my-server' }
if (-not $RemoteDir) { $missing += 'RemoteDir (MNEMO_DEPLOY_DIR), e.g. apps/mnemo' }
if (-not $AppUrls)   { $missing += 'AppUrls (MNEMO_APP_URLS, separated by ;), e.g. http://my-server:8090' }
if ($missing) {
    Write-Host 'Deploy settings are missing:' -ForegroundColor Red
    $missing | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    Write-Host 'Copy deploy.local.example.ps1 to deploy.local.ps1 and fill it in, or set the environment variables.' -ForegroundColor Red
    exit 1
}

$Image      = 'mnemo'
$HealthUrl  = 'http://localhost:8090/health'
$SshOptions = @('-o', 'BatchMode=yes', '-o', 'ConnectTimeout=10')

function Invoke-Step([string]$Name, [scriptblock]$Action) {
    Write-Host "==> $Name" -ForegroundColor Magenta
    & $Action
    if ($LASTEXITCODE -ne 0) { throw "Step failed: $Name (exit code $LASTEXITCODE)" }
}

function Invoke-Remote([string]$Command) {
    & ssh @SshOptions $Server $Command
}

Set-Location $PSScriptRoot
$version = (& git rev-parse --short HEAD).Trim()
if (& git status --porcelain) { $version = "$version-dirty" }

if (-not $SkipTests) {
    Invoke-Step 'Run tests' { dotnet test Mnemo.slnx --nologo -v q }
}

Invoke-Step "Build image $Image`:$version" { docker build -t "${Image}:latest" -t "${Image}:$version" . }

# PowerShell 5.1 pipes re-encode binary data, so the image is streamed through cmd instead.
Invoke-Step 'Send image to server' {
    cmd /c "docker save ${Image}:latest ${Image}:$version | ssh -o BatchMode=yes $Server docker load"
}

Invoke-Step 'Prepare server folder' { Invoke-Remote "mkdir -p $RemoteDir/data $RemoteDir/notes" }
Invoke-Step 'Copy compose.yaml' { scp @SshOptions -q compose.yaml "${Server}:$RemoteDir/compose.yaml" }
# --force-recreate: compose doesn't notice that the local "latest" tag now points to a new image.
Invoke-Step 'Start container' { Invoke-Remote "cd $RemoteDir && docker compose up -d --force-recreate --remove-orphans && docker image prune -f > /dev/null" }

Invoke-Step 'Check running image' {
    Invoke-Remote "test `$(docker inspect -f {{.Image}} mnemo) = `$(docker image inspect -f {{.Id}} ${Image}:$version) || { echo container is not running ${Image}:$version; exit 1; }"
}

Invoke-Step 'Wait for /health' {
    # No double quotes in remote commands: PowerShell 5.1 drops them when calling native programs.
    Invoke-Remote "for i in `$(seq 1 30); do curl -sf -m 3 -o /dev/null $HealthUrl && exit 0; sleep 2; done; docker logs --tail 30 mnemo; exit 1"
}

# Without this script the pages render but nothing on them is interactive (it once went missing from the image).
Invoke-Step 'Check Blazor script' { Invoke-Remote "curl -sf -m 5 -o /dev/null http://localhost:8090/_framework/blazor.web.js || { echo blazor.web.js is not served; exit 1; }" }

Write-Host "Deployed $Image`:$version -> $($AppUrls -join ' | ')" -ForegroundColor Green
