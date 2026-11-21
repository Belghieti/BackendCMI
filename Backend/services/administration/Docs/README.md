# 🎨 Administration Service - CMI Bills

## 📋 Vue d'ensemble

Le **Administration Service** est le service central de gestion et d'administration du système CMI Bills. Il fournit les fonctionnalités de gestion des référentiels, utilisateurs, permissions, et la supervision globale de la plateforme de paiement.

## 🎯 Objectifs

- ✅ Gestion centralisée des utilisateurs et permissions
- ✅ Administration des référentiels (TPE, PDV, Créanciers, Créances)
- ✅ Supervision et monitoring de la plateforme
- ✅ Intégration avec Keycloak pour l'authentification
- ✅ API RESTful pour l'intégration backoffice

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
cd services/administration

# Restaurer les packages
dotnet restore

# Lancer les services dépendants
docker-compose up -d

# Exécuter les migrations
dotnet ef database update

# Lancer l'application
dotnet run --project CMIBills.AdministrationService
```

### **Accès aux interfaces**
- **Swagger UI** : http://localhost:44340/swagger
- **Health Check** : http://localhost:44340/api/administration/health
- **Metrics** : http://localhost:44340/metrics

## 🔧 Fonctionnalités Principales

### **Gestion des Utilisateurs**
- Création, modification, suppression d'utilisateurs
- Gestion des rôles et permissions
- Intégration Keycloak pour SSO

### **Administration des Référentiels**
- **TPE** : Gestion des terminaux de paiement
- **PDV** : Points de vente et agences
- **Créanciers** : Entités bénéficiaires des paiements
- **Créances** : Types de dettes et factures

### **Monitoring et Supervision**
- Dashboards temps réel
- Logs centralisés avec ELK Stack
- Métriques Prometheus
- Health checks automatisés

### **Sécurité**
- Authentification JWT
- Autorisation basée sur les permissions
- Logs d'audit complets
- Chiffrement des données sensibles

## 📊 Environnements

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44340 | Environnement local |
| **Staging** | http://staging.cmibills.ma | 44340 | Pré-production |
| **Production** | http://api.cmibills.ma | 44340 | Production live |

## 🤝 Intégrations

### **Services Internes**
- **Identity Service** : Authentification et autorisation
- **Payment Service** : Traitement des transactions
- **Reporting Service** : Génération de rapports

### **Services Externes**
- **Keycloak** : Gestion des identités
- **Elasticsearch** : Centralisation des logs
- **Salesforce** : Gestion des réclamations
- **Fatourati** : Système de paiement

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

- **Temps de réponse API** : < 100ms
- **Disponibilité** : 99.9%
- **Charge maximale** : 1000 req/s
- **Stockage données** : PostgreSQL clusteré

---

**📅 Version** : 1.0.0  
**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Équipe** : CMI Bills Development Team  
**📧 Contact** : dev@cmibills.ma
