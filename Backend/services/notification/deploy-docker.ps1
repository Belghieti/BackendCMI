# Script de déploiement Docker pour CMIBills Notification Service
Write-Host "🚀 Déploiement du service de notification CMIBills en cours..." -ForegroundColor Green

# Variables de configuration
$DOCKER_CONTEXT = "cmibills-tcp"
$NETWORK_NAME = "cmibills-network"
$SERVICE_NAME = "cmibills-notification"

# Vérifier le contexte Docker
Write-Host "🔍 Vérification du contexte Docker..." -ForegroundColor Cyan
docker context use $DOCKER_CONTEXT

# Créer le réseau Docker si nécessaire
Write-Host "🌐 Création du réseau Docker..." -ForegroundColor Cyan
docker network create $NETWORK_NAME 2>$null | Out-Null
if ($LASTEXITCODE -eq 0) {
    Write-Host "Réseau créé avec succès" -ForegroundColor Green
} else {
    Write-Host "Réseau déjà existant" -ForegroundColor Yellow
}

# Build de l'image
Write-Host "🔨 Build de l'image Docker..." -ForegroundColor Cyan
docker build -t "${SERVICE_NAME}:latest" -f "CMIBills.Notification/Dockerfile" .

# Déploiement avec docker-compose
Write-Host "🐳 Déploiement avec Docker Compose..." -ForegroundColor Cyan
docker-compose up -d

# Attendre que les services démarrent
Write-Host "⏳ Attente du démarrage des services..." -ForegroundColor Cyan
Start-Sleep -Seconds 30

# Vérifier l'état des services
Write-Host "🔍 Vérification de l'état des services..." -ForegroundColor Cyan
docker-compose ps

Write-Host "✅ Déploiement terminé!" -ForegroundColor Green
Write-Host "📱 Service de notification accessible sur http://192.168.88.132:44336" -ForegroundColor Yellow
Write-Host "🔧 Pour voir les logs: docker-compose logs -f" -ForegroundColor Yellow
Write-Host "🛑 Pour arrêter: docker-compose down" -ForegroundColor Yellow
