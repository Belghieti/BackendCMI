# 🎨 Audit Logging Service - CMI Bills

## 📋 Vue d'ensemble

Le **Audit Logging Service** est le service central de traçabilité et d'audit du système CMI Bills. Il fournit les fonctionnalités de journalisation des actions utilisateurs, traçabilité des opérations, et génération de rapports d'audit pour assurer la conformité et la sécurité de la plateforme de paiement.

## 🎯 Objectifs

- ✅ Journalisation complète des actions utilisateurs et système
- ✅ Traçabilité des opérations de paiement et transactions
- ✅ Génération de rapports d'audit pour la conformité
- ✅ Intégration avec Elasticsearch pour l'analyse des logs
- ✅ API RESTful pour la consultation et l'export des logs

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
- Elasticsearch (optionnel)

### **Installation**
```bash
# Cloner le repository
git clone <repository-url>
cd services/audit-logging

# Restaurer les packages
dotnet restore

# Lancer les services dépendants
docker-compose up -d

# Exécuter les migrations
dotnet ef database update

# Lancer l'application
dotnet run --project CMIBills.AuditLoggingService
```

### **Accès aux interfaces**
- **Swagger UI** : http://localhost:44350/swagger
- **Health Check** : http://localhost:44350/api/audit-logging/health
- **Metrics** : http://localhost:44350/metrics

## 🔧 Fonctionnalités Principales

### **Journalisation des Actions**
- Enregistrement automatique des actions utilisateurs
- Traçabilité des modifications de données
- Logs des opérations système critiques
- Intégration avec les services ABP

### **Gestion des Logs d'Audit**
- **Création** : Enregistrement automatique des événements
- **Consultation** : Recherche et filtrage des logs
- **Export** : Génération de rapports Excel/PDF
- **Archivage** : Gestion du cycle de vie des logs

### **Monitoring et Supervision**
- Dashboards temps réel des activités
- Logs centralisés avec ELK Stack
- Métriques Prometheus
- Alertes sur actions sensibles

### **Sécurité et Conformité**
- Chiffrement des données sensibles
- Rétention configurable des logs
- Conformité aux standards d'audit
- Traçabilité complète des accès

## 📊 Environnements

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44350 | Environnement local |
| **Staging** | http://staging.cmibills.ma | 44350 | Pré-production |
| **Production** | http://api.cmibills.ma | 44350 | Production live |

## 🤝 Intégrations

### **Services Internes**
- **Administration Service** : Logs des actions administratives
- **Payment Service** : Traçabilité des transactions
- **Identity Service** : Logs d'authentification

### **Services Externes**
- **Keycloak** : Logs d'authentification et autorisation
- **Elasticsearch** : Centralisation et analyse des logs
- **Salesforce** : Intégration des réclamations

## 🐛 Support et Dépannage

### **Problèmes Courants**
- **Connexion base de données** : Vérifier les variables d'environnement
- **Authentification** : Configurer Keycloak correctement
- **Migrations** : Exécuter `dotnet ef database update`

### **Logs et Diagnostics**
- Consulter les logs dans `Logs/logs.txt`
- Vérifier les métriques Prometheus
- Utiliser Swagger pour tester les API

## 📈 Métriques de Performance

- **Temps de réponse API** : < 50ms
- **Disponibilité** : 99.9%
- **Charge maximale** : 2000 req/s
- **Stockage données** : PostgreSQL clusteré

## 🔍 Cas d'Usage Principaux

### **UC-BO-024 : Consultation des Logs d'Audit**
- Consultation des logs par utilisateur, action, période
- Filtrage avancé et recherche textuelle
- Export des logs en format Excel/PDF
- Alertes sur actions sensibles

### **Analyse des Patterns d'Utilisation**
- Identification des comportements suspects
- Analyse des tendances d'utilisation
- Détection d'anomalies
- Rapports de conformité

---

**📅 Version** : 1.0.0  
**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Équipe** : CMI Bills Development Team  
**📧 Contact** : dev@cmibills.ma
