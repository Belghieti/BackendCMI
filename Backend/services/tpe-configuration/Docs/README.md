# ⚙️ CMI Bills - TPE Configuration Service

## 📋 Vue d'ensemble

Le **Service TPE Configuration** est un microservice ABP.IO dédié à la gestion centralisée des configurations des terminaux de paiement électronique (TPE) dans l'écosystème CMI Bills. Il fournit une interface simple et efficace pour récupérer et mettre à jour les configurations TPE au format JSON.

## 🎯 Objectifs

- **Centralisation** : Gestion unique des configurations TPE
- **Simplicité** : API REST simple pour lecture/écriture de configurations
- **Performance** : Accès rapide aux fichiers de configuration JSON
- **Fiabilité** : Gestion d'erreurs robuste avec logs détaillés
- **Intégration** : Compatible avec l'architecture ABP.IO existante

## 🏗️ Architecture

### **Technologies Utilisées**
- **Framework** : ABP.IO Framework
- **Backend** : ASP.NET Core 9.0
- **API** : REST avec Swagger/OpenAPI
- **Stockage** : Fichiers JSON dans le système de fichiers
- **Validation** : Gestion d'erreurs et logs structurés
- **Déploiement** : Docker + Registry privé

### **Structure du Projet**
```
TPEConfiguration/
├── Controllers/              # Contrôleurs API REST
│   └── TpeConfigurationController.cs    # Gestion CRUD des configurations
├── Services/                 # Services métier
│   └── TpeConfiguration/    # Services de configuration
├── Resources/                # Ressources statiques
│   └── tpe_payment_config_mock.json     # Configuration mock
├── CMIBillsTpeConfigurationModule.cs    # Module ABP.IO
└── Docs/                     # Documentation
    ├── README.md                    # Ce fichier
    ├── API_DOCUMENTATION.md         # Documentation API
    ├── DEPLOYMENT_GUIDE.md          # Guide de déploiement
    ├── TECHNICAL_SPECIFICATIONS.md  # Spécifications techniques
    └── USER_GUIDE.md                # Guide utilisateur
```

## 🚀 Démarrage Rapide

### **Prérequis**
- .NET 9.0 SDK
- ABP.IO Framework
- Docker (pour déploiement)
- Accès au réseau CMI Bills (192.168.88.132)

### **Démarrage Local**
```bash
cd services/tpe-configuration
dotnet run --project CMIBills.TpeConfiguration.csproj
```

### **Démarrage Docker**
```bash
# Local
docker build -t tpeconfiguration .
docker run -p 44337:44337 tpeconfiguration

# Production (serveur distant)
./deploy.ps1
```

## 📚 Documentation

| Document | Description | Audience |
|----------|-------------|----------|
| [API Documentation](API_DOCUMENTATION.md) | Référence complète des endpoints | Développeurs |
| [Technical Specifications](TECHNICAL_SPECIFICATIONS.md) | Spécifications techniques détaillées | Architectes |
| [Deployment Guide](DEPLOYMENT_GUIDE.md) | Guide de déploiement et configuration | DevOps |
| [User Guide](USER_GUIDE.md) | Guide d'utilisation pour les administrateurs | Utilisateurs |

## 🔗 Liens Utiles

- **Swagger UI** : http://192.168.88.132:44337/swagger
- **Health Check** : http://192.168.88.132:44337/api/tpe-configuration/health
- **Configuration** : http://192.168.88.132:44337/api/tpe-configuration
- **Registry Docker** : http://192.168.88.132:5001

## 📞 Support

- **Équipe** : B3G
- **Email** : b.zouiri@b3gtech.com
- **Documentation** : [Wiki interne]
- **Issues** : [Système de tickets]

---

**Version** : 1.0.3
**Dernière mise à jour** : 24/09/2025
**Statut** : ✅ Production Ready
