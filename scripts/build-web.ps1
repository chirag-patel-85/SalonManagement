$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location (Join-Path $repoRoot 'frontend')
try {
    npm ci
    if ($LASTEXITCODE -ne 0) { throw 'Frontend dependency install failed.' }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed.' }
    $destination = Join-Path $repoRoot 'backend/SalonManagement.Api/wwwroot'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Copy-Item -Path './dist/*' -Destination $destination -Recurse -Force
} finally {
    Pop-Location
}
