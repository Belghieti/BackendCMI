# migrate.ps1 - Smart migration script with persistent backup

param(
    [string]$Action = "update",  # update, add, remove, list
    [string]$MigrationName = "",
    [string]$ProjectPath = ".",
    [string]$ConfigFile = "appsettings.json",
    [string]$DbContext = "" ,
    [string]$MigrationPlusPath = ""
)

$ErrorActionPreference = "Stop"

# Colors
function Write-Info { Write-Host $args -ForegroundColor Cyan }
function Write-Success { Write-Host $args -ForegroundColor Green }
function Write-Error { Write-Host $args -ForegroundColor Red }
function Write-Warning { Write-Host $args -ForegroundColor Yellow }

# Paths
$ProjectPath = Resolve-Path $ProjectPath
$ConfigPath = Join-Path $ProjectPath $ConfigFile
$MigrationsPath = Join-Path $ProjectPath "Migrations"
$BackupBasePath = Join-Path $ProjectPath ".migrations_backup"
$StateFile = Join-Path $ProjectPath ".migration_state.json"

Write-Info "=== Smart Migration Tool ==="

# Check config exists
if (-not (Test-Path $ConfigPath)) {
    Write-Error "Config file not found: $ConfigPath"
    exit 1
}

# Read config
$config = Get-Content $ConfigPath -Raw | ConvertFrom-Json

# Determine active provider
$useOracle = $false
if ($config.Database.Oracle.IsEnabled -eq $true) {
    $useOracle = $true
}

$activeProvider = if ($useOracle) { "Oracle" } else { "PostgreSQL" }
$inactiveProvider = if ($useOracle) { "PostgreSQL" } else { "Oracle" }

Write-Info "Active Database: $activeProvider"

# Paths with provider-specific folders
$activeMigrationsPath = Join-Path $MigrationsPath $activeProvider
$inactiveMigrationsPath = Join-Path $MigrationsPath $inactiveProvider

$activeBackupPath = Join-Path $BackupBasePath $activeProvider
$inactiveBackupPath = Join-Path $BackupBasePath $inactiveProvider

# Ensure required folders exist
function Ensure-Folder {
    param([string]$FolderPath)
    
    if (-not (Test-Path $FolderPath)) {
        New-Item -ItemType Directory -Path $FolderPath -Force | Out-Null
        Write-Info "Created folder: $FolderPath"
    }
}

Ensure-Folder $activeMigrationsPath
Ensure-Folder $inactiveMigrationsPath
Ensure-Folder $BackupBasePath

# Read previous state
$previousState = $null
if (Test-Path $StateFile) {
    $previousState = Get-Content $StateFile -Raw | ConvertFrom-Json
}

# Check if database provider changed
$providerChanged = $false
if ($null -eq $previousState -or $previousState.ActiveProvider -ne $activeProvider) {
    $providerChanged = $true
    if ($null -ne $previousState) {
        Write-Warning "Database provider changed: $($previousState.ActiveProvider) -> $activeProvider"
    } else {
        Write-Info "First run detected"
    }
}

# Restore from backup
function Restore-FromBackup {
    param(
        [string]$Provider,
        [string]$TargetFolder
    )
    
    $backupFolder = Join-Path $BackupBasePath $Provider
    
    if (Test-Path $backupFolder) {
        $backupFiles = Get-ChildItem $backupFolder -File
        if ($backupFiles.Count -gt 0) {
            Ensure-Folder $TargetFolder
            Copy-Item -Path "$backupFolder\*" -Destination $TargetFolder -Recurse -Force
            Write-Success "Restored $($backupFiles.Count) migrations from backup (.migrations_backup/$Provider/) to Migrations/$Provider/"
            return $backupFiles.Count
        }
    }
    
    Write-Info "No backup found for $Provider"
    return 0
}

# Backup to provider-specific folder
function Backup-ToProviderFolder {
    param(
        [string]$Provider,
        [string]$SourceFolder
    )
    
    $backupFolder = Join-Path $BackupBasePath $Provider
    
    if (Test-Path $SourceFolder) {
        $sourceFiles = Get-ChildItem $SourceFolder -File
        
        if ($sourceFiles.Count -gt 0) {
            # Clear existing backup for this provider
            if (Test-Path $backupFolder) {
                Remove-Item -Path "$backupFolder\*" -Recurse -Force
            } else {
                New-Item -ItemType Directory -Path $backupFolder -Force | Out-Null
            }
            
            # Copy to backup
            Copy-Item -Path "$SourceFolder\*" -Destination $backupFolder -Recurse -Force
            
            # Remove from Migrations folder
            Remove-Item $SourceFolder -Recurse -Force
            
            Write-Success "Backed up $($sourceFiles.Count) $Provider migrations to .migrations_backup/$Provider/ and removed from Migrations/"
            return $sourceFiles.Count
        }
    }
    
    Write-Info "No migrations to backup for $Provider"
    return 0
}

# Main logic: Handle provider change or initialize
if ($providerChanged) {
    Write-Info "`n--- Swapping Migrations ---"
    
    # Restore the new active provider from backup
    $restoredCount = Restore-FromBackup -Provider $activeProvider -TargetFolder $activeMigrationsPath
    
    # Backup the new inactive provider
    $backedUpCount = Backup-ToProviderFolder -Provider $inactiveProvider -SourceFolder $inactiveMigrationsPath
    
    Write-Info "`nSwap complete:"
    Write-Info "  • Restored $restoredCount $activeProvider migrations"
    Write-Info "  • Backed up $backedUpCount $inactiveProvider migrations"
} else {
    Write-Info "`n--- Ensuring Proper State ---"
    
    # Make sure inactive migrations are backed up
    if (Test-Path $inactiveMigrationsPath) {
        Write-Warning "$inactiveProvider migrations found in Migrations/ folder (should be backed up)"
        $backedUpCount = Backup-ToProviderFolder -Provider $inactiveProvider -SourceFolder $inactiveMigrationsPath
    } else {
        Write-Success "$inactiveProvider migrations already backed up"
        
        # Check backup exists
        $backupFolder = Join-Path $BackupBasePath $inactiveProvider
        if (Test-Path $backupFolder) {
            $backupCount = (Get-ChildItem $backupFolder -File).Count
            Write-Info "  Backup contains: $backupCount files in .migrations_backup/$inactiveProvider/"
        }
    }
}

# Verify active migrations exist
$activeMigrationFiles = Get-ChildItem $activeMigrationsPath -File -ErrorAction SilentlyContinue
$activeCount = if ($activeMigrationFiles) { $activeMigrationFiles.Count } else { 0 }
Write-Info "`nActive migrations: $activeCount files in Migrations/$activeProvider/"

# Execute EF command
try {
    Push-Location $ProjectPath
    
    $contextOption = ""
    if (-not [string]::IsNullOrWhiteSpace($DbContext)) {
        $contextOption = "--context $DbContext"
    }

    $migrationPathOption = ""
    if (-not [string]::IsNullOrWhiteSpace($MigrationPlusPath)) {
        $migrationPathOption = "/$MigrationPlusPath"
    }

    switch ($Action.ToLower()) {
        "update" {
            Write-Info "`n--- Updating Database for $activeProvider ---"
            $command = "dotnet ef database update $contextOption"
            Write-Info "Executing: $command"
            Invoke-Expression $command
            $exitCode = $LASTEXITCODE
        }
        
        "add" {
            if ([string]::IsNullOrWhiteSpace($MigrationName)) {
                Write-Error "Migration name required for 'add' action"
                Write-Info "Usage: .\migrate.ps1 -Action add -MigrationName YourMigrationName"
                exit 1
            }
            
            Write-Info "`n--- Adding Migration: $MigrationName for $activeProvider ---"
            $command = "dotnet ef migrations add $MigrationName --output-dir Migrations/$activeProvider$migrationPathOption $contextOption"
            Write-Info "Executing: $command"
            Invoke-Expression $command
            $exitCode = $LASTEXITCODE

            if ($exitCode -eq 0) {
                $newFiles = Get-ChildItem $activeMigrationsPath -File | Where-Object { $_.Name -like "*$MigrationName*" }
                Write-Success ("`nCreated {0} new migration files in Migrations/{1}{2}:" -f $newFiles.Count, $activeProvider, $migrationPathOption)
                foreach ($file in $newFiles) {
                    Write-Success "  • $($file.Name)"
                }

                Write-Warning "`n??  REMINDER: Create the same migration for $inactiveProvider"
                $newIsEnabledValue = if ($useOracle) { 'false' } else { 'true' }
                Write-Info "  1. Update $ConfigFile`: Set Database`:Oracle`:IsEnabled = $newIsEnabledValue"
                Write-Info "  2. Run`: .\migrate.ps1 -Action add -MigrationName $MigrationName"
            }
        }
        
        "remove" {
            Write-Info "`n--- Removing Last Migration for $activeProvider ---"
            $command = "dotnet ef migrations remove -f $contextOption"
            Write-Info "Executing: $command"
            Invoke-Expression $command
            $exitCode = $LASTEXITCODE
        }
        
        "list" {
            Write-Info "`n--- Listing Migrations for $activeProvider ---"
            $command = "dotnet ef migrations list $contextOption"
            Write-Info "Executing: $command"
            Invoke-Expression $command
            $exitCode = $LASTEXITCODE
        }
        
        default {
            Write-Error "Unknown action: $Action"
            Write-Info "Available actions: update, add, remove, list"
            exit 1
        }
    }

    Pop-Location
} catch {
    Write-Error "An error occurred: $_"
    Pop-Location
    exit 1
}

# Save current state
$state = @{
    ActiveProvider = $activeProvider
    InactiveProvider = $inactiveProvider
    LastRun = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    Action = $Action
} | ConvertTo-Json

Set-Content -Path $StateFile -Value $state

if ($exitCode -eq 0) {
    Write-Success "`n? Operation completed successfully for $activeProvider!"
} else {
    Write-Error "`n? Operation failed!"
    exit $exitCode
}

Write-Info "`n=== Current Status ==="
Write-Info "Active Provider:   $activeProvider"
Write-Info "  Location:        Migrations/$activeProvider/ ($activeCount files)"
Write-Info ""
Write-Info "Inactive Provider: $inactiveProvider"

$inactiveBackupFolder = Join-Path $BackupBasePath $inactiveProvider
if (Test-Path $inactiveBackupFolder) {
    $inactiveBackupCount = (Get-ChildItem $inactiveBackupFolder -File).Count
    Write-Info "  Location:        .migrations_backup/$inactiveProvider/ ($inactiveBackupCount files)"
} else {
    Write-Info "  Location:        .migrations_backup/$inactiveProvider/ (empty)"
}

Write-Info ""
Write-Info "State file:        $StateFile"
Write-Info "`n=== Done ==="