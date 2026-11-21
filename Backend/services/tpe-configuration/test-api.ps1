# Script de test pour l'API TPE Configuration

Write-Host "🧪 Test de l'API TPE Configuration" -ForegroundColor Green

# Test 1: Health Check
Write-Host "`n1. Test Health Check..." -ForegroundColor Yellow
try {
    $healthResponse = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration/health" -Method GET
    Write-Host "✅ Health Check: $($healthResponse.status)" -ForegroundColor Green
} catch {
    Write-Host "❌ Health Check failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test 2: Configuration GET
Write-Host "`n2. Test Configuration GET..." -ForegroundColor Yellow
try {
    $configResponse = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method GET
    Write-Host "✅ Configuration GET: $($configResponse.status)" -ForegroundColor Green
    Write-Host "   Menu Configuration: $($configResponse.data.menuConfiguration.Count) items" -ForegroundColor Cyan
} catch {
    Write-Host "❌ Configuration GET failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test 3: Configuration POST avec Push Activé
Write-Host "`n3. Test Configuration POST (Push Activé)..." -ForegroundColor Yellow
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
            @{ show = $true; label = "scanner un qr code fatourati" }
            @{ show = $false; label = "Dérniere créance en attente" }
            @{ show = $true; label = "Vérifier le paiement d'une créance" }
        )
    }
} | ConvertTo-Json -Depth 10

try {
    $postResponse = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method POST -Body $postData -ContentType "application/json"
    Write-Host "✅ Configuration POST (Push Activé): $($postResponse.status)" -ForegroundColor Green
    Write-Host "   Push Mode: $($postResponse.push_mode_active)" -ForegroundColor Cyan
    Write-Host "   Menu Count: $($postResponse.menu_configuration_count)" -ForegroundColor Cyan
} catch {
    Write-Host "❌ Configuration POST failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test 4: Configuration POST avec Push Désactivé
Write-Host "`n4. Test Configuration POST (Push Désactivé)..." -ForegroundColor Yellow
$postDataDisabled = @{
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
            pushModeActive = $false
        }
        menuConfiguration = @(
            @{ show = $true; label = "payer une créance" }
            @{ show = $true; label = "Declarer une créance" }
        )
    }
} | ConvertTo-Json -Depth 10

try {
    $postResponseDisabled = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method POST -Body $postDataDisabled -ContentType "application/json"
    Write-Host "✅ Configuration POST (Push Désactivé): $($postResponseDisabled.status)" -ForegroundColor Green
    Write-Host "   Push Mode: $($postResponseDisabled.push_mode_active)" -ForegroundColor Cyan
    Write-Host "   Menu Count: $($postResponseDisabled.menu_configuration_count)" -ForegroundColor Cyan
} catch {
    Write-Host "❌ Configuration POST (Push Désactivé) failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Test 5: Vérification après POST
Write-Host "`n5. Vérification après POST..." -ForegroundColor Yellow
try {
    $finalResponse = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method GET
    Write-Host "✅ Configuration finale: $($finalResponse.status)" -ForegroundColor Green
    Write-Host "   Menu Configuration: $($finalResponse.data.menuConfiguration.Count) items" -ForegroundColor Cyan
    if ($finalResponse.data.menuConfiguration) {
        Write-Host "   Menus disponibles:" -ForegroundColor Cyan
        foreach ($menu in $finalResponse.data.menuConfiguration) {
            $status = if ($menu.show) { "✅" } else { "❌" }
            Write-Host "     $status $($menu.label)" -ForegroundColor White
        }
    }
} catch {
    Write-Host "❌ Vérification finale failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "`n🎯 Tests terminés!" -ForegroundColor Green
