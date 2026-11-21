# Script d'arrêt Docker pour CMIBills Notification Service
Write-Host "🛑 Arrêt du service de notification CMIBills..." -ForegroundColor Red

# Variables de configuration
$DOCKER_CONTEXT = "cmibills-tcp"
$SERVICE_NAME = "cmibills-notification"

# Utiliser le bon contexte Docker
Write-Host "🔍 Utilisation du contexte Docker..." -ForegroundColor Cyan
docker context use $DOCKER_CONTEXT

# Arrêter les services
Write-Host "🛑 Arrêt des services Docker Compose..." -ForegroundColor Red
docker-compose down

# Optionnel : supprimer les volumes
$deleteVolumes = Read-Host "Voulez-vous supprimer les volumes de données? (y/N)"
if ($deleteVolumes -eq "y" -or $deleteVolumes -eq "Y") {
    Write-Host "🗑️ Suppression des volumes..." -ForegroundColor Yellow
    docker-compose down -v
}

# Vérifier l'état
Write-Host "🔍 Vérification de l'état des services..." -ForegroundColor Cyan
docker-compose ps

Write-Host "✅ Services arrêtés!" -ForegroundColor Green
Write-Host "🔄 Pour redémarrer: .\deploy-docker.ps1" -ForegroundColor Yellow
