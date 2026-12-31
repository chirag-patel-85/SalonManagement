param([switch]$RequireVisualStudio)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot
try {
    $dotnetCommand = Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1
    $sdkVersion = (& $dotnetCommand.Source --version).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'The SDK pinned by global.json is unavailable. Install that SDK before building.' }
    $sdkLine = & $dotnetCommand.Source --list-sdks | Where-Object { $_ -match ('^' + [regex]::Escape($sdkVersion) + '\s') } | Select-Object -First 1
    if (!$sdkLine -or $sdkLine -notmatch '\[(.+)\]') { throw 'Could not locate the selected .NET SDK directory.' }
    $sdkPath = Join-Path $Matches[1] $sdkVersion
    $minimum = [version](Get-Content (Join-Path $sdkPath 'minimumMSBuildVersion') -Raw).Trim()
    Write-Host "Selected SDK: $sdkVersion ($sdkPath)"
    Write-Host "Minimum MSBuild to load this SDK: $minimum"
    Write-Host 'Use dotnet build SalonManagement.slnx for the SDK-bundled MSBuild.'
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $compatible = $false
    if (Test-Path -LiteralPath $vswhere) {
        $instances = & $vswhere -all -products '*' -format json | ConvertFrom-Json
        foreach ($instance in $instances) {
            $msbuild = Join-Path $instance.installationPath 'MSBuild/Current/Bin/amd64/MSBuild.exe'
            if (!(Test-Path -LiteralPath $msbuild)) { $msbuild = Join-Path $instance.installationPath 'MSBuild/Current/Bin/MSBuild.exe' }
            if (!(Test-Path -LiteralPath $msbuild)) { continue }
            $buildVersionText = & $msbuild -version -nologo | Where-Object { $_ -match '^\d+(\.\d+)+' } | Select-Object -First 1
            $buildVersion = [version]$buildVersionText.Trim()
            $canLoad = $buildVersion -ge $minimum
            # SDK loading and supported net11.0 targeting have different minimums.
            $canTarget = ([version]$instance.installationVersion) -ge [version]'18.12'
            Write-Host "$($instance.displayName) $($instance.installationVersion): MSBuild $buildVersion; SDK load=$canLoad; supported net11.0 target=$canTarget"
            if ($canLoad -and $canTarget) { $compatible = $true }
        }
    }
    if (!$compatible) {
        $message = 'Update Visual Studio 2026 to 18.12+ with ASP.NET and web development, then reopen the solution. Installing the SDK alone does not upgrade Visual Studio MSBuild. CLI builds can still work.'
        if ($RequireVisualStudio) { throw $message }
        Write-Warning $message
    }
} finally { Pop-Location }
