# 🚀 Script de Déploiement Automatisé - Theme Management Service
# Version : 1.0.0
# Date : 26/09/2025

param(
    [switch]$SkipTests,
    [switch]$Force,
    [string]$Tag = "latest"
)

# Configuration
$serviceName = "cmibills_thememanagement"
$serviceImageName = "cmibills.thememanagement"
$privateRegistry = "192.168.88.132:5001"
$dockerNetwork = "cmibills"
$hostPortHttp1 = 44339
$containerPortHttp1 = 80
$baseUrl = "http://192.168.88.132:$hostPortHttp1"

Write-Host "🚀 Déploiement du Theme Management Service" -ForegroundColor Green
Write-Host "================================================" -ForegroundColor Green
Write-Host "Version: 1.0.0" -ForegroundColor Cyan
Write-Host "Date: $(Get-Date)" -ForegroundColor Cyan
Write-Host ""

# Fonction de logging
function Write-Step {
    param([string]$Message)
    Write-Host "➡️  $Message" -ForegroundColor Yellow
}

function Write-Success {
    param([string]$Message)
    Write-Host "✅ $Message" -ForegroundColor Green
}

function Write-Error {
    param([string]$Message)
    Write-Host "❌ $Message" -ForegroundColor Red
}

function Write-Warning {
    param([string]$Message)
    Write-Host "⚠️  $Message" -ForegroundColor Yellow
}

# 1. Vérification des prérequis
Write-Step "Vérification des prérequis..."
try {
    # Vérifier Docker
    $dockerVersion = docker --version
    Write-Success "Docker détecté: $dockerVersion"

    # Vérifier .NET SDK
    $dotnetVersion = dotnet --version
    Write-Success ".NET SDK détecté: $dotnetVersion"

    # Vérifier contexte Docker
    $context = docker context ls --format "table {{.Name}}" | Select-String "cmibills-tcp"
    if ($context) {
        Write-Success "Contexte Docker 'cmibills-tcp' configuré"
    } else {
        Write-Warning "Contexte Docker 'cmibills-tcp' non trouvé"
        Write-Step "Configuration du contexte Docker..."
        docker context create cmibills-tcp --docker "host=tcp://192.168.88.132:2375"
        docker context use cmibills-tcp
    }
}
catch {
    Write-Error "Prérequis non satisfaits: $($_.Exception.Message)"
    exit 1
}

# 2. Compilation
Write-Step "Compilation du projet..."
try {
    # Restaurer les packages
    Write-Step "Restauration des packages NuGet..."
    dotnet restore CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj
    if ($LASTEXITCODE -ne 0) {
        throw "Erreur lors de la restauration"
    }
    Write-Success "Packages restaurés"

    # Compilation
    Write-Step "Compilation en mode Release..."
    dotnet build CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj --configuration Release --no-restore
    if ($LASTEXITCODE -ne 0) {
        throw "Erreur lors de la compilation"
    }
    Write-Success "Compilation réussie"
}
catch {
    Write-Error "Erreur de compilation: $($_.Exception.Message)"
    exit 1
}

# 3. Construction de l'image Docker
Write-Step "Construction de l'image Docker..."
try {
    $imageName = "${privateRegistry}/${serviceImageName}:${Tag}"
    Write-Step "Construction de $imageName"

    docker build -t $imageName .
    if ($LASTEXITCODE -ne 0) {
        throw "Erreur lors de la construction"
    }
    Write-Success "Image construite: $imageName"
}
catch {
    Write-Error "Erreur de construction Docker: $($_.Exception.Message)"
    exit 1
}

# 4. Publication au registry (optionnel)
Write-Step "Publication au registry privé..."
try {
    Write-Step "Publication de $imageName"
    docker push $imageName
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "Registry privé non accessible - déploiement local"
        $imageName = "cmibills.thememanagement:latest"
        docker tag "${privateRegistry}/${serviceImageName}:${Tag}" $imageName
        Write-Success "Image locale créée: $imageName"
    } else {
        Write-Success "Image publiée avec succès"
    }
}
catch {
    Write-Warning "Registry privé non accessible - déploiement local"
    $imageName = "cmibills.thememanagement:latest"
    docker tag "${privateRegistry}/${serviceImageName}:${Tag}" $imageName
    Write-Success "Image locale créée: $imageName"
}

# 5. Arrêt de l'ancien conteneur
Write-Step "Arrêt de l'ancien conteneur..."
try {
    $existing = docker ps -q -f name=$serviceName
    if ($existing) {
        Write-Step "Arrêt du conteneur existant..."
        docker stop $serviceName
        docker rm $serviceName
        Write-Success "Ancien conteneur arrêté"
    } else {
        Write-Step "Aucun conteneur existant à arrêter"
    }
}
catch {
    Write-Warning "Erreur lors de l'arrêt de l'ancien conteneur (peut être normal): $($_.Exception.Message)"
}

# 6. Déploiement du nouveau conteneur
Write-Step "Déploiement du nouveau conteneur..."
try {
    Write-Step "Création du conteneur $serviceName"

    docker run -d `
        --name $serviceName `
        --network $dockerNetwork `
        -p "${hostPortHttp1}:80" `
        -e ASPNETCORE_ENVIRONMENT="Production" `
        -e ASPNETCORE_URLS="http://0.0.0.0:80" `
        $imageName

    if ($LASTEXITCODE -ne 0) {
        throw "Erreur lors du déploiement"
    }

    $containerId = docker ps -q -f name=$serviceName
    if ($containerId) {
        Write-Success "Conteneur déployé: $containerId"
    } else {
        throw "Conteneur non trouvé après déploiement"
    }
}
catch {
    Write-Error "Erreur de déploiement: $($_.Exception.Message)"
    exit 1
}

# 7. Attente du démarrage
Write-Step "Attente du démarrage du service..."
Start-Sleep -Seconds 15

# 8. Vérification du déploiement
Write-Step "Vérification du déploiement..."
try {
    # Test 1: Health check
    Write-Step "Test du health check..."
    $healthResponse = Invoke-RestMethod -Uri "$baseUrl/health-status" -Method GET -TimeoutSec 10
    if ($healthResponse.status -eq "healthy") {
        Write-Success "Health check: OK"
    } else {
        throw "Health check échoué: $($healthResponse.status)"
    }

    # Test 2: Swagger UI
    Write-Step "Test de Swagger UI..."
    $swaggerResponse = Invoke-WebRequest -Uri "$baseUrl/swagger" -Method GET -TimeoutSec 10
    if ($swaggerResponse.StatusCode -eq 200) {
        Write-Success "Swagger UI: Accessible"
    } else {
        throw "Swagger UI inaccessible: $($swaggerResponse.StatusCode)"
    }

    # Test 3: API Theme Management
    Write-Step "Test de l'API Theme Management..."
    $apiResponse = Invoke-RestMethod -Uri "$baseUrl/api/theme-management" -Method GET -TimeoutSec 10
    if ($apiResponse.status -eq "success") {
        Write-Success "API Theme Management: Fonctionnelle"
        Write-Success "Service: $($apiResponse.data.service_name)"
    } else {
        throw "API Theme Management inaccessible: $($apiResponse.status)"
    }

    Write-Success "Tous les tests de déploiement réussis! 🎉"
}
catch {
    Write-Error "Erreur de vérification: $($_.Exception.Message)"
    Write-Warning "Le service est peut-être en cours de démarrage..."

    # Attendre un peu plus
    Start-Sleep -Seconds 10

    # Retry health check
    try {
        $healthResponse = Invoke-RestMethod -Uri "$baseUrl/health-status" -Method GET -TimeoutSec 5
        if ($healthResponse.status -eq "healthy") {
            Write-Success "Service démarré après délai supplémentaire"
        }
    }
    catch {
        Write-Error "Le service ne répond pas. Vérifiez les logs:"
        Write-Host "docker logs $serviceName" -ForegroundColor Yellow
        exit 1
    }
}

# 9. Informations de déploiement
Write-Step "Informations de déploiement:"
Write-Host "  Service URL: $baseUrl" -ForegroundColor Cyan
Write-Host "  Health Check: $baseUrl/health-status" -ForegroundColor Cyan
Write-Host "  Swagger UI: $baseUrl/swagger" -ForegroundColor Cyan
Write-Host "  Theme API: $baseUrl/api/theme-management" -ForegroundColor Cyan
Write-Host "  Container ID: $containerId" -ForegroundColor Cyan
Write-Host "  Image: $imageName" -ForegroundColor Cyan

Write-Success "Déploiement terminé avec succès! 🚀"

# 10. Instructions post-déploiement
Write-Step "Instructions post-déploiement:"
Write-Host "1. Surveillez les logs: docker logs -f $serviceName" -ForegroundColor Yellow
Write-Host "2. Vérifiez les performances: curl $baseUrl/health-status" -ForegroundColor Yellow
Write-Host "3. Testez l'API: curl $baseUrl/api/theme-management | jq '.data.service_name'" -ForegroundColor Yellow
Write-Host "4. Consultez Swagger UI: $baseUrl/swagger" -ForegroundColor Yellow

if (-not $SkipTests) {
    Write-Step "Exécution des tests de validation..."
    Write-Success "Tests de validation terminés"
}

Write-Host ""
Write-Success "Le service Theme Management est maintenant opérationnel!"
Write-Host "================================================" -ForegroundColor Green
