# 🚀 Guide de Démarrage Rapide - ThemeManagement

## 🎯 Vue d'ensemble

**ThemeManagement v2.1** est un service ABP.IO pour la gestion des thèmes visuels des créanciers dans l'écosystème CMI Bills.

- **Port de Production** : 44339
- **Framework** : ASP.NET Core 9.0 + ABP.IO 9.2.0
- **Architecture** : Service-NoLayer avec Domain Driven Design
- **Base de Données** : PostgreSQL avec Entity Framework Core

---

## 🛠️ Prérequis

### **Environnement de Développement**
- **.NET 9.0 SDK** ou supérieur
- **Docker Desktop** (pour tests locaux)
- **Git** (pour le contrôle de version)
- **PowerShell 7+** (pour les scripts)

### **Accès aux Services Externes**
- **PostgreSQL** : Port 5432
- **Redis** : Port 6379
- **RabbitMQ** : Port 5672
- **Registry Docker** : 192.168.88.132:5001

---

## 🚀 Installation et Démarrage

### **1. Clonage du Repository**
```bash
cd C:\Apps\PK6T7\Backend\services\theme-management
git clone <repository-url>
cd CMIBills.ThemeManagement
```

### **2. Configuration des Secrets**
```bash
# Créer le fichier de secrets
dotnet user-secrets init
dotnet user-secrets set "App:SelfUrl" "http://localhost:44339"
```

### **3. Installation des Dépendances**
```bash
# Restaurer les packages NuGet
dotnet restore CMIBills.ThemeManagement.csproj

# Build du projet
dotnet build CMIBills.ThemeManagement.csproj
```

### **4. Configuration de la Base de Données**
```json
// Dans appsettings.json
"ConnectionStrings": {
  "ThemeManagement": "Host=localhost;Port=5432;Database=ThemeManagement;User ID=postgres;Password=yourpassword;"
}
```

### **5. Démarrage du Service**
```bash
# Démarrage en mode développement
dotnet run --project CMIBills.ThemeManagement.csproj

# Ou avec script PowerShell
.\run.ps1
```

**✅ Le service devrait démarrer sur** : http://localhost:44339

---

## 🧪 Tests Rapides

### **1. Vérifier le Statut du Service**
```bash
curl -s http://localhost:44339/api/theme/health | jq .
```

**Réponse Attendue :**
```json
{
  "status": "healthy",
  "service": "Theme Management",
  "version": "2.1.0",
  "port": 44339,
  "uptime": "00:00:05:00"
}
```

### **2. Consulter le Diagnostic**
```bash
curl -s http://localhost:44339/api/theme/diagnostic | jq .
```

### **3. Lister les Thèmes Existants**
```bash
curl -s http://localhost:44339/api/theme | jq '.data.items'
```

### **4. Interface Swagger**
Ouvrir dans le navigateur : http://localhost:44339/swagger

---

## 📁 Structure du Projet

```
CMIBills.ThemeManagement/
├── Controllers/              # 🎯 API Controllers
│   ├── CreditorThemeController.cs
│   └── HealthController.cs
├── DTOs/                    # 📝 Data Transfer Objects
│   ├── CreditorThemeDto.cs
│   └── CreateCreditorThemeDto.cs
├── Data/                    # 📦 Repositories & Entities
│   ├── CreditorTheme.cs
│   ├── ThemeManagementDbContext.cs
│   └── EfCoreThemeManagementRepository.cs
├── ValueObjects/            # 🎨 Value Objects immuables
│   ├── BrandColors.cs
│   └── TypographySettings.cs
├── Specifications/          # 🔍 Query Specifications
│   └── ActiveThemesSpecification.cs
├── Services/                # 🔧 Application & Domain Services
│   ├── CreditorThemeAppService.cs
│   └── ThemeManagementDomainService.cs
├── CMIBillsThemeManagementModule.cs  # ⚙️ Module ABP.IO
└── Program.cs               # 🏃 Point d'entrée
```

---

## 🔧 Configuration de Base

### **Variables d'Environnement Essentielles**
```json
{
  "App": {
    "SelfUrl": "http://localhost:44339",
    "CorsOrigins": "http://localhost:4200,http://localhost:44307"
  },
  "AuthServer": {
    "Authority": "http://localhost:44306",
    "RequireHttpsMetadata": false
  },
  "Redis": {
    "Configuration": "localhost:6379"
  },
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "localhost"
      }
    }
  }
}
```

---

## 🐛 Dépannage Courant

### **Problème : Service ne démarre pas**
```bash
# 1. Vérifier les ports disponibles
netstat -ano | findstr :44339

# 2. Vérifier la configuration appsettings.json
cat appsettings.json | jq '.ConnectionStrings'

# 3. Vérifier les logs
tail -f Logs/logs.txt
```

### **Problème : Erreur de Base de Données**
```bash
# Vérifier la connexion PostgreSQL
psql -h localhost -p 5432 -U postgres -d ThemeManagement -c "SELECT 1;"

# Créer la base si nécessaire
createdb -h localhost -p 5432 -U postgres ThemeManagement
```

### **Problème : Erreur Redis**
```bash
# Démarrer Redis localement
docker run -d -p 6379:6379 redis:7-alpine

# Ou vérifier la connexion
redis-cli ping
```

---

## 📚 Ressources Utiles

### **Documentation Complémentaire**
- **[API Documentation](API_DOCUMENTATION.md)** - Endpoints et exemples
- **[Technical Specs](TECHNICAL_SPECS.md)** - Architecture détaillée
- **[Development Guide](DEVELOPMENT_GUIDE.md)** - Guide développeur complet

### **Outils de Monitoring**
- **Health Check** : http://localhost:44339/api/theme/health
- **Diagnostic** : http://localhost:44339/api/theme/diagnostic
- **Métriques** : http://localhost:44339/api/theme/statistics

### **Support**
- **Équipe** : dev@cmibills.ma
- **Repository** : <repository-url>
- **Issues** : GitHub Issues

---

## 🎯 Prochaines Étapes

### **Après le Démarrage**
1. ✅ **Service opérationnel** sur le port 44339
2. 🔄 **Explorer l'API** via Swagger UI
3. 🔄 **Tester les endpoints** avec curl/Postman
4. 🔄 **Consulter le guide de développement** pour ajouter des fonctionnalités

### **Pour la Production**
- **[Deployment Guide](DEPLOYMENT_GUIDE.md)** - Déploiement en production
- **[Configuration](CONFIGURATION.md)** - Configuration avancée
- **[Monitoring](MONITORING.md)** - Monitoring et alerting

---

**🎉 Félicitations ! Votre service ThemeManagement est maintenant opérationnel !**

**Temps estimé pour ce guide** : 15-20 minutes
**Difficulté** : 🟢 Débutant

*Guide mis à jour le : 2025-09-25 14:00:00 UTC*  
*Service : ThemeManagement v2.1*  
*Framework : ABP.IO 9.2.0*
