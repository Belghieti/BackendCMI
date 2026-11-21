param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [switch]$DryRun
)

# Script to run all services' deploy-tar.ps1, collect generated .tar files
# and move them into etc/docker/images/<Version>/<category> renamed to _<Version>

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$imagesRoot = Join-Path $scriptDir 'images'

Write-Host "Version: $Version"
Write-Host "Images root: $imagesRoot"

# Define category buckets (adjust if you have more services)
# Mirrors the v1.0.0 / v1.0.1 packaged layout.
$business = @('merchantconfiguration', 'payment', 'posauthentication', 'notification', 'thememanagement')
$core = @()
$front = @('webgateway', 'authserver')

function Get-Category([string]$serviceKey) {
    $k = $serviceKey.ToLower()
    if ($business -contains $k) { return 'business' }
    if ($front -contains $k) { return 'front' }
    return 'core'
}

# Find all deploy-tar.ps1 scripts under services/, apps/, and gateways/
$repoRoot = Resolve-Path (Join-Path $scriptDir '..\..')
$searchPaths = @(
    (Join-Path $repoRoot 'services'),
    (Join-Path $repoRoot 'apps'),
    (Join-Path $repoRoot 'gateways')
)

Write-Host "Searching for deploy-tar.ps1 scripts in:"
$searchPaths | ForEach-Object { Write-Host "  $_" }

$deployScripts = @()
foreach ($path in $searchPaths) {
    if (Test-Path $path) {
        $deployScripts += Get-ChildItem -Path $path -Recurse -Filter 'deploy-tar.ps1' -ErrorAction SilentlyContinue
    }
}

if (-not $deployScripts) {
    Write-Host "No deploy-tar.ps1 scripts found. Exiting."
    exit 0
}

foreach ($script in $deployScripts) {
    Write-Host "\n---- Processing: $($script.FullName) ----"
    $serviceDir = $script.DirectoryName
    if ($DryRun) {
        Write-Host "DRY RUN: Would run script in $serviceDir with version $Version"
    }
    else {
        Push-Location $serviceDir
        try {
            Write-Host "Running $($script.Name) with version $Version..."
            & $script.FullName -Version $Version
            if ($LASTEXITCODE -ne 0) {
                Write-Warning "Script returned non-zero exit code: $LASTEXITCODE"
            }
        }
        catch {
            Write-Warning "Failed to run script: $_"
        }
        finally {
            Pop-Location
        }
    }

    # Look for produced tar files with the version tag
    $foundTars = Get-ChildItem -Path $serviceDir -Recurse -Include "*_${Version}.tar" -ErrorAction SilentlyContinue
    if (-not $foundTars) {
        Write-Host "No generated *_${Version}.tar found for this service. Skipping."
        continue
    }

    foreach ($tar in $foundTars) {
        $tarName = $tar.Name
        # derive service key from filename: cmibills_<key>_latest.tar
        $serviceKey = $tarName
        if ($serviceKey.StartsWith('cmibills_')) { $serviceKey = $serviceKey.Substring(9) }
        $serviceKey = [regex]::Replace($serviceKey, "_${Version}\.tar$", '')
        $category = Get-Category $serviceKey
        $targetDir = Join-Path $imagesRoot (Join-Path $Version $category)

        if ($DryRun) {
            Write-Host "DRY RUN: Would move $($tar.FullName) -> $targetDir\$tarName"
            continue
        }

        if (-not (Test-Path $targetDir)) {
            New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
        }

        $destPath = Join-Path $targetDir $tarName

        try {
            Move-Item -Path $tar.FullName -Destination $destPath -Force
            Write-Host "Moved: $($tar.FullName) -> $destPath"
        }
        catch {
            Write-Warning "Failed to move tar: $_"
        }
    }
}

Write-Host "\nDone. Versioned images available under: $imagesRoot\$Version"
Get-ChildItem -Path (Join-Path $imagesRoot $Version) -Recurse -File | ForEach-Object { Write-Host $_.FullName }
