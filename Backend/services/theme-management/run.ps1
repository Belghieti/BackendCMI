# Script pour tester le service ThemeManagement avec dotnet
Write-Host "Démarrage du service ThemeManagement..." -ForegroundColor Green

# Aller dans le dossier du projet principal
Set-Location "CMIBills.ThemeManagement"

# Restaurer les packages NuGet
Write-Host "Restauration des packages NuGet..." -ForegroundColor Yellow
dotnet restore

# Construire le projet
Write-Host "Construction du projet..." -ForegroundColor Yellow
dotnet build

# Lancer le service
Write-Host "Lancement du service sur http://localhost:44339" -ForegroundColor Green
Write-Host "Swagger UI disponible sur: http://localhost:44339/swagger" -ForegroundColor Cyan
Write-Host "Health Check disponible sur: http://localhost:44339/health-status" -ForegroundColor Cyan
Write-Host "Appuyez sur Ctrl+C pour arrêter le service" -ForegroundColor Red

dotnet run
