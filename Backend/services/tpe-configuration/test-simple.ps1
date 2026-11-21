# Test simple pour voir l'erreur exacte

Write-Host "🧪 Test Simple API POST" -ForegroundColor Green

$postData = @{
    status = "success"
    message = "Configuration TPE"
    data = @{
        tpeInfo = @{
            terminalId = "TPE_CMI_2025_001"
            serialNumber = "SN789456123"
            macAddress = "00:1B:44:11:3A:B7"
            model = "Nexgo N5"
            firmwareVersion = "2.1.4"
            lastConfigUpdate = "2025-01-20T10:30:00Z"
            status = "active"
        }
        pushConfiguration = @{
            pushModeActive = $true
        }
        menuConfiguration = @(
            @{ show = $true; label = "payer une créance" }
            @{ show = $true; label = "Declarer une créance" }
        )
    }
} | ConvertTo-Json -Depth 10

Write-Host "JSON envoyé:" -ForegroundColor Yellow
Write-Host $postData -ForegroundColor White

try {
    $response = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method POST -Body $postData -ContentType "application/json"
    Write-Host "✅ Succès" -ForegroundColor Green
    Write-Host "Réponse: $($response | ConvertTo-Json -Depth 5)" -ForegroundColor Cyan
} catch {
    Write-Host "❌ Erreur: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Status Code: $($_.Exception.Response.StatusCode)" -ForegroundColor Red
    Write-Host "Status Description: $($_.Exception.Response.StatusDescription)" -ForegroundColor Red
}
