# Script PowerShell pour l'insertion en masse de terminaux
param(
    [Parameter(Mandatory=$true)]
    [string]$CsvFilePath,
    
    [Parameter(Mandatory=$true)]
    [string]$ApiBaseUrl = "http://192.168.88.132:44324",
    
    [Parameter(Mandatory=$false)]
    [string]$AuthToken = ""
)

Write-Host "=== Script d'insertion en masse de terminaux ===" -ForegroundColor Green

# Vérifier que le fichier CSV existe
if (-not (Test-Path $CsvFilePath)) {
    Write-Host "Erreur: Le fichier CSV '$CsvFilePath' n'existe pas." -ForegroundColor Red
    exit 1
}

# Lire le fichier CSV
Write-Host "Lecture du fichier CSV: $CsvFilePath" -ForegroundColor Yellow
$terminals = Import-Csv -Path $CsvFilePath -Encoding UTF8

Write-Host "Nombre de terminaux à insérer: $($terminals.Count)" -ForegroundColor Cyan

# Configuration de l'API
$apiUrl = "$ApiBaseUrl/api/app/terminals"
$headers = @{
    "Content-Type" = "application/json"
}

if ($AuthToken) {
    $headers["Authorization"] = "Bearer $AuthToken"
}

$successCount = 0
$errorCount = 0
$errors = @()

# Traiter chaque terminal
foreach ($terminal in $terminals) {
    try {
        # Préparer les données du terminal
        $terminalData = @{
            ActorId = [Guid]::Parse($terminal.ActorId)
            PdvId = if ($terminal.PdvId) { [Guid]::Parse($terminal.PdvId) } else { [Guid]::Empty }
            TerminalBrandId = [Guid]::Parse($terminal.TerminalBrandId)
            TerminalModelId = [Guid]::Parse($terminal.TerminalModelId)
            TerminalOsId = [Guid]::Parse($terminal.TerminalOsId)
            TerminalTypeId = [Guid]::Parse($terminal.TerminalTypeId)
            TerminalCapacityId = [Guid]::Parse($terminal.TerminalCapacityId)
            TerminalStatusId = [Guid]::Parse($terminal.TerminalStatusId)
            SerialNumber = $terminal.SerialNumber
            MacAddress = $terminal.MacAddress
            IpAddress = $terminal.IpAddress
            InstallationDate = if ($terminal.InstallationDate) { [DateTime]::Parse($terminal.InstallationDate) } else { Get-Date }
            LastActivity = if ($terminal.LastActivity) { [DateTime]::Parse($terminal.LastActivity) } else { Get-Date }
            BatteryLevel = if ($terminal.BatteryLevel) { [int]$terminal.BatteryLevel } else { 100 }
            SignalStrength = if ($terminal.SignalStrength) { [int]$terminal.SignalStrength } else { 100 }
            Temperature = if ($terminal.Temperature) { [double]$terminal.Temperature } else { 25.0 }
            Uptime = if ($terminal.Uptime) { [long]$terminal.Uptime } else { 0 }
            LastRebootTime = if ($terminal.LastRebootTime) { [DateTime]::Parse($terminal.LastRebootTime) } else { Get-Date }
            ConfigurationHash = if ($terminal.ConfigurationHash) { $terminal.ConfigurationHash } else { "BULK_IMPORT_$(Get-Date -Format 'yyyyMMddHHmmss')" }
            Imprint = if ($terminal.Imprint) { $terminal.Imprint } else { "BULK_IMPRINT_$(Get-Random)" }
            PublicKey = if ($terminal.PublicKey) { $terminal.PublicKey } else { "BULK_PUBLIC_KEY_$(Get-Random)" }
            ParentActorId = if ($terminal.ParentActorId) { [Guid]::Parse($terminal.ParentActorId) } else { [Guid]::Empty }
        }

        # Convertir en JSON
        $jsonData = $terminalData | ConvertTo-Json -Depth 10

        # Appel API
        $response = Invoke-RestMethod -Uri $apiUrl -Method POST -Body $jsonData -Headers $headers

        Write-Host "✓ Terminal '$($terminal.SerialNumber)' inséré avec succès" -ForegroundColor Green
        $successCount++
    }
    catch {
        $errorMessage = "Erreur pour le terminal '$($terminal.SerialNumber)': $($_.Exception.Message)"
        Write-Host "✗ $errorMessage" -ForegroundColor Red
        $errors += $errorMessage
        $errorCount++
    }
}

# Résumé
Write-Host "`n=== Résumé de l'import ===" -ForegroundColor Cyan
Write-Host "Terminaux insérés avec succès: $successCount" -ForegroundColor Green
Write-Host "Erreurs: $errorCount" -ForegroundColor Red

if ($errors.Count -gt 0) {
    Write-Host "`n=== Détail des erreurs ===" -ForegroundColor Red
    foreach ($error in $errors) {
        Write-Host "- $error" -ForegroundColor Red
    }
}

Write-Host "`nImport terminé!" -ForegroundColor Green
