# migrate.ps1 - Provider-Specific Hot-Swapping with .bak protection
param(
    [string]$Action = "update", 
    [string]$MigrationName = "",
    [string]$ProjectPath = ".",
    [string]$ConfigFile = "appsettings.json",
    [string]$DbContext = "" 
)

$ErrorActionPreference = "Stop"

function Write-Info { Write-Host $args -ForegroundColor Cyan }
function Write-Success { Write-Host $args -ForegroundColor Green }
function Write-Error { Write-Host $args -ForegroundColor Red }
function Write-Warning { Write-Host $args -ForegroundColor Yellow }

$ProjectPath = Resolve-Path $ProjectPath
$MigrationsRoot = Join-Path $ProjectPath "Migrations"
$BackupBasePath = Join-Path $ProjectPath ".migrations_backup"
$StateFile = Join-Path $ProjectPath ".migration_state.json"

# 1. Determine Provider
$config = Get-Content (Join-Path $ProjectPath $ConfigFile) -Raw | ConvertFrom-Json
$activeProvider = if ($config.Database.Oracle.IsEnabled -eq $true) { "Oracle" } else { "PostgreSQL" }

# 2. Load State
$previousState = if (Test-Path $StateFile) { Get-Content $StateFile -Raw | ConvertFrom-Json } else { $null }
$lastProvider = if ($previousState) { $previousState.ActiveProvider } else { $null }

# --- HELPER: BACKUP (Rename .cs -> .bak) ---
function Backup-Provider {
    param([string]$Provider)

    if (-not (Test-Path $MigrationsRoot)) { return }

    $targetDir = Join-Path $BackupBasePath $Provider
    if (-not (Test-Path $targetDir)) {
        New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
    }

    Write-Warning "Backing up $Provider (Moving .cs -> .bak)..."

    Get-ChildItem -Path $MigrationsRoot -Filter "*.cs" | ForEach-Object {
        Move-Item -Path $_.FullName `
            -Destination (Join-Path $targetDir ($_.Name + ".bak")) `
            -Force
    }
}


# --- HELPER: RESTORE (Rename .bak -> .cs) ---
function Restore-Provider {
    param([string]$Provider)

    $sourceDir = Join-Path $BackupBasePath $Provider
    if (-not (Test-Path $sourceDir)) { return }

    Write-Info "Restoring $Provider (Moving .bak -> .cs)..."

    if (-not (Test-Path $MigrationsRoot)) {
        New-Item -ItemType Directory -Path $MigrationsRoot -Force | Out-Null
    }

    Get-ChildItem -Path $sourceDir -Filter "*.bak" | ForEach-Object {
        $newName = $_.Name.Replace(".bak", "")
        Move-Item -Path $_.FullName `
            -Destination (Join-Path $MigrationsRoot $newName) `
            -Force
    }

    # Clean empty provider backup dir
    if (-not (Get-ChildItem $sourceDir -Recurse -ErrorAction SilentlyContinue)) {
        Remove-Item $sourceDir -Force
    }
}


# 3. Handle the Swap
if ($null -ne $lastProvider -and $lastProvider -ne $activeProvider) {
    Write-Info "Detected Provider Change: $lastProvider -> $activeProvider"
    Backup-Provider -Provider $lastProvider
    Restore-Provider -Provider $activeProvider
}
elseif ($null -eq $lastProvider) {
    # First time run: ensure if folder is empty we try to restore
    if (-not (Test-Path (Join-Path $MigrationsRoot "*ModelSnapshot.cs"))) {
        Restore-Provider -Provider $activeProvider
    }
}

# 4. Execute EF Tool
try {
    Push-Location $ProjectPath
    $ctx = if ($DbContext) { "--context $DbContext" } else { "" }

    switch ($Action.ToLower()) {
        "add" {
            if (-not $MigrationName) { throw "MigrationName required" }
            Invoke-Expression "dotnet ef migrations add $MigrationName $ctx"
        }
        "update" {
            Invoke-Expression "dotnet ef database update $ctx"
        }
        "remove" {
            Invoke-Expression "dotnet ef migrations remove $ctx"
        }
    }
}
finally {
    Pop-Location
}

# 5. Always Update Backup after Action (Auto-save the snapshot state)
Backup-Provider -Provider $activeProvider
Restore-Provider -Provider $activeProvider # Put them back so you can build the project

# 6. Save State
@{ ActiveProvider = $activeProvider } | ConvertTo-Json | Set-Content $StateFile
Write-Success "Success! Active state is now $activeProvider."