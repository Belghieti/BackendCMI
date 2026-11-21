# 🎨 GDPR Service - CMI Bills

## 📋 Vue d'ensemble

Le **GDPR Service** est le service central de conformité et de protection des données personnelles du système CMI Bills. Il fournit les fonctionnalités de gestion des consentements, de portabilité des données, de suppression des données et de conformité réglementaire pour assurer le respect du RGPD.

## 🎯 Objectifs

- ✅ Conformité RGPD complète
- ✅ Gestion des consentements utilisateurs
- ✅ Portabilité des données personnelles
- ✅ Droit à l'oubli et suppression des données
- ✅ Audit et traçabilité des données
- ✅ Intégration avec les autres services CMI Bills

## 🏗️ Architecture

### **Technologies Utilisées**
- **Framework** : ASP.NET Core 9.0 avec ABP Framework
- **API** : REST avec Swagger/OpenAPI
- **Base de données** : PostgreSQL avec Entity Framework Core
- **Authentification** : JWT Bearer + Keycloak
- **Logging** : Serilog avec Elasticsearch
- **Monitoring** : Prometheus metrics
- **Déploiement** : Docker + Docker Compose

### **Pattern Architectural**
- **Style** : Microservice RESTful
- **Framework** : ABP Framework (Application Building Blocks)
- **Pattern** : Domain-Driven Design (DDD)
- **Stockage** : PostgreSQL avec migrations EF Core

## 🚀 Démarrage Rapide

### **Prérequis**
- .NET 9.0 SDK
- Docker et Docker Compose
- PostgreSQL 15+
- Keycloak instance

### **Installation**
```bash
# Cloner le repository
git clone <repository-url>
cd services/gdpr

# Restaurer les packages
dotnet restore

# Lancer les services dépendants
docker-compose up -d

# Exécuter les migrations
dotnet ef database update

# Lancer l'application
dotnet run --project CMIBills.GdprService
```

### **Accès aux interfaces**
- **Swagger UI** : http://localhost:44380/swagger
- **Health Check** : http://localhost:44380/api/gdpr/health
- **Metrics** : http://localhost:44380/metrics

## 🔧 Fonctionnalités Principales

### **Gestion des Consentements**
- **Enregistrement** : Enregistrement des consentements utilisateurs
- **Validation** : Validation des consentements selon les règles RGPD
- **Révocation** : Possibilité de révoquer les consentements
- **Historique** : Traçabilité des changements de consentement

### **Portabilité des Données**
- **Export** : Export des données personnelles en format structuré
- **Format standard** : Export en JSON/XML selon les standards
- **Vérification** : Vérification de l'intégrité des données exportées
- **Sécurité** : Chiffrement des exports sensibles

### **Droit à l'Oubli**
- **Suppression** : Suppression complète des données personnelles
- **Anonymisation** : Anonymisation des données non supprimables
- **Vérification** : Vérification de la suppression effective
- **Audit** : Traçabilité des suppressions effectuées

### **Conformité et Audit**
- **Rapports** : Génération de rapports de conformité
- **Audit trail** : Traçabilité complète des opérations
- **Alertes** : Alertes sur les violations potentielles
- **Documentation** : Documentation des processus de conformité

## 📊 Environnements

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44380 | Environnement local |
| **Staging** | http://staging.cmibills.ma | 44380 | Pré-production |
| **Production** | http://api.cmibills.ma | 44380 | Production live |

## 🤝 Intégrations

### **Services Internes**
- **Administration Service** : Gestion des utilisateurs et permissions
- **File Management Service** : Gestion des fichiers personnels
- **Audit Logging Service** : Traçabilité des opérations

### **Services Externes**
- **Keycloak** : Gestion des identités
- **Elasticsearch** : Centralisation des logs
- **Autorités de contrôle** : Notification des violations

## 🐛 Support et Dépannage

### **Problèmes Courants**
- **Connexion base de données** : Vérifier les variables d'environnement
- **Authentification** : Configurer Keycloak correctement
- **Migrations** : Exécuter `dotnet ef database update`
- **Conformité** : Vérifier les règles RGPD configurées

### **Logs et Diagnostics**
- Consulter les logs dans `Logs/logs.txt`
- Vérifier les métriques Prometheus
- Utiliser Swagger pour tester les API

## 📈 Métriques de Performance

- **Temps de réponse API** : < 100ms
- **Disponibilité** : 99.9%
- **Charge maximale** : 500 req/s
- **Stockage données** : PostgreSQL clusteré

## 🔍 Cas d'Usage Principaux

### **Gestion des Consentements**
- Enregistrement des consentements lors de l'inscription
- Gestion des préférences de communication
- Révocation des consentements
- Audit des changements de consentement

### **Portabilité des Données**
- Export des données personnelles à la demande
- Format standard pour faciliter la portabilité
- Vérification de l'intégrité des données
- Sécurisation des exports

### **Droit à l'Oubli**
- Suppression des données à la demande
- Anonymisation des données non supprimables
- Vérification de la suppression effective
- Audit des suppressions effectuées

---

**📅 Version** : 1.0.0  
**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Équipe** : CMI Bills Development Team  
**📧 Contact** : dev@cmibills.ma
