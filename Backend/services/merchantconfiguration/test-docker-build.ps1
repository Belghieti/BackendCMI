# Script de test pour vérifier que le build Docker fonctionne avec les fichiers TPE Configuration
Write-Host "=== Test Docker Build pour TPE Configuration ===" -ForegroundColor Green

# Variables
$imageName = "cmibills.merchantconfiguration.test"
$testContainerName = "merchantconfig-test"

try {
    Write-Host "1. Nettoyage des anciens containers/images de test..." -ForegroundColor Yellow
    
    # Arrêter et supprimer le container de test s'il existe
    $existingContainer = docker ps -aq -f "name=$testContainerName"
    if ($existingContainer) {
        docker stop $existingContainer
        docker rm $existingContainer
    }
    
    # Supprimer l'image de test si elle existe
    $existingImage = docker images -q $imageName
    if ($existingImage) {
        docker rmi $imageName
    }

    Write-Host "2. Build de l'application en mode Release..." -ForegroundColor Yellow
    dotnet publish CMIBills.MerchantConfiguration -c Release -o ./bin/Release/net9.0/publish/

    Write-Host "3. Vérification que le fichier JSON est présent..." -ForegroundColor Yellow
    $jsonFile = ".\bin\Release\net9.0\publish\Resources\tpe_payment_config_mock.json"
    if (Test-Path $jsonFile) {
        Write-Host "✅ Fichier JSON trouvé: $jsonFile" -ForegroundColor Green
        $fileSize = (Get-Item $jsonFile).Length
        Write-Host "   Taille: $fileSize bytes" -ForegroundColor Cyan
    } else {
        Write-Host "❌ Fichier JSON manquant: $jsonFile" -ForegroundColor Red
        exit 1
    }

    Write-Host "4. Build de l'image Docker..." -ForegroundColor Yellow
    docker build -t $imageName -f CMIBills.MerchantConfiguration/Dockerfile .

    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ Échec du build Docker" -ForegroundColor Red
        exit 1
    }

    Write-Host "5. Test de lancement du container..." -ForegroundColor Yellow
    
    # Démarrer le container en arrière-plan
    $containerId = docker run -d --name $testContainerName -p 44399:44301 $imageName
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ Échec du lancement du container" -ForegroundColor Red
        exit 1
    }

    Write-Host "6. Attente du démarrage de l'application..." -ForegroundColor Yellow
    Start-Sleep -Seconds 10

    Write-Host "7. Vérification que le fichier JSON est accessible dans le container..." -ForegroundColor Yellow
    $containerLs = docker exec $testContainerName ls -la /app/Resources/
    Write-Host "Contenu du dossier Resources dans le container:" -ForegroundColor Cyan
    Write-Host $containerLs

    if ($containerLs -match "tpe_payment_config_mock.json") {
        Write-Host "✅ Fichier JSON présent dans le container" -ForegroundColor Green
    } else {
        Write-Host "❌ Fichier JSON absent du container" -ForegroundColor Red
    }

    Write-Host "8. Test de l'endpoint de démonstration..." -ForegroundColor Yellow
    
    try {
        $response = Invoke-RestMethod -Uri "http://localhost:44399/api/merchant-configuration/tpe-demo/system-info" -Method Get -TimeoutSec 30
        Write-Host "✅ API accessible, réponse reçue:" -ForegroundColor Green
        Write-Host ($response | ConvertTo-Json -Depth 3) -ForegroundColor Cyan
    } catch {
        Write-Host "⚠️  Endpoint non accessible (peut-être normal si l'app démarre encore): $($_.Exception.Message)" -ForegroundColor Yellow
    }

    Write-Host "9. Logs du container:" -ForegroundColor Yellow
    docker logs $testContainerName --tail 20

} catch {
    Write-Host "❌ Erreur durant le test: $($_.Exception.Message)" -ForegroundColor Red
} finally {
    Write-Host "10. Nettoyage..." -ForegroundColor Yellow
    
    # Arrêter et supprimer le container de test
    if ($containerId) {
        docker stop $testContainerName
        docker rm $testContainerName
    }
    
    # Garder l'image pour inspection si besoin
    Write-Host "Image de test conservée: $imageName" -ForegroundColor Cyan
    Write-Host "Pour la supprimer: docker rmi $imageName" -ForegroundColor Cyan
}

Write-Host "=== Test terminé ===" -ForegroundColor Green
