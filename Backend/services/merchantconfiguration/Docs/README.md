# 🎨 Merchant Configuration Service - CMI Bills

## 📋 Vue d'ensemble

Le **Merchant Configuration Service** est le service central de configuration des marchands et des terminaux de paiement du système CMI Bills. Il fournit les fonctionnalités de gestion des acteurs, des terminaux, des points de vente et de la configuration TPE pour permettre une configuration complète et flexible du réseau de paiement.

## 🎯 Objectifs

- ✅ Gestion complète des acteurs marchands (Billers, Operators, Actors)
- ✅ Configuration des terminaux de paiement (TPE)
- ✅ Gestion des points de vente (PDV)
- ✅ Configuration des types d'acteurs et relations
- ✅ Gestion des méthodes de paiement par acteur
- ✅ Intégration gRPC pour la communication inter-services

## 🏗️ Architecture

### **Technologies Utilisées**
- **Framework** : ASP.NET Core 9.0 avec ABP Framework
- **API** : REST + gRPC avec Swagger/OpenAPI
- **Base de données** : PostgreSQL avec Entity Framework Core
- **Communication** : gRPC pour les appels inter-services
- **Authentification** : JWT Bearer + Keycloak
- **Logging** : Serilog avec Elasticsearch
- **Monitoring** : Prometheus metrics
- **Déploiement** : Docker + Docker Compose

### **Pattern Architectural**
- **Style** : Microservice RESTful + gRPC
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
cd services/merchantconfiguration

# Restaurer les packages
dotnet restore

# Lancer les services dépendants
docker-compose up -d

# Exécuter les migrations
dotnet ef database update

# Lancer l'application
dotnet run --project CMIBills.MerchantConfiguration
```

### **Accès aux interfaces**
- **Swagger UI** : http://localhost:44390/swagger
- **Health Check** : http://localhost:44390/api/merchant-configuration/health
- **Metrics** : http://localhost:44390/metrics

## 🔧 Fonctionnalités Principales

### **Gestion des Acteurs**
- **Actors** : Gestion des acteurs du système
- **ActorTypes** : Types d'acteurs (Merchant, Operator, etc.)
- **ActorRelations** : Relations entre acteurs
- **ActorRelationTypes** : Types de relations

### **Gestion des Marchands**
- **Billers** : Gestion des créanciers/facturiers
- **Operators** : Gestion des opérateurs
- **OperatorTypes** : Types d'opérateurs
- **OperatorBillers** : Relations opérateur-créancier

### **Gestion des Terminaux**
- **TerminalBrands** : Marques de terminaux
- **TerminalModels** : Modèles de terminaux
- **TerminalTypes** : Types de terminaux
- **TerminalStatuses** : Statuts des terminaux
- **TerminalOperatingSystems** : Systèmes d'exploitation
- **TerminalCapacities** : Capacités des terminaux

### **Gestion des Points de Vente**
- **PointsOfServices** : Points de vente
- **PdvTypes** : Types de points de vente
- **ActorPaymentMethods** : Méthodes de paiement par acteur

### **Configuration TPE**
- **Configuration JSON** : Configuration complète des TPE
- **Diagnostic** : Diagnostic du système TPE
- **Mise à jour** : Mise à jour de la configuration

## 📊 Environnements

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44390 | Environnement local |
| **Staging** | http://staging.cmibills.ma | 44390 | Pré-production |
| **Production** | http://api.cmibills.ma | 44390 | Production live |

## 🤝 Intégrations

### **Services Internes**
- **Administration Service** : Gestion des utilisateurs et permissions
- **Payment Service** : Traitement des paiements
- **Audit Logging Service** : Traçabilité des opérations

### **Services Externes**
- **Keycloak** : Gestion des identités
- **Elasticsearch** : Centralisation des logs
- **Fatourati** : Système de paiement principal

## 🐛 Support et Dépannage

### **Problèmes Courants**
- **Connexion base de données** : Vérifier les variables d'environnement
- **Authentification** : Configurer Keycloak correctement
- **Migrations** : Exécuter `dotnet ef database update`
- **Configuration TPE** : Vérifier le fichier JSON de configuration

### **Logs et Diagnostics**
- Consulter les logs dans `Logs/logs.txt`
- Vérifier les métriques Prometheus
- Utiliser Swagger pour tester les API
- Utiliser l'endpoint de diagnostic TPE

## 📈 Métriques de Performance

- **Temps de réponse API** : < 150ms
- **Disponibilité** : 99.9%
- **Charge maximale** : 800 req/s
- **Stockage données** : PostgreSQL clusteré

## 🔍 Cas d'Usage Principaux

### **Configuration Marchande**
- Création et gestion des acteurs marchands
- Configuration des terminaux de paiement
- Gestion des points de vente
- Configuration des méthodes de paiement

### **Gestion des Relations**
- Relations entre acteurs
- Relations opérateur-créancier
- Configuration des permissions

### **Configuration TPE**
- Configuration des terminaux de paiement
- Diagnostic du système
- Mise à jour de la configuration

---

**📅 Version** : 1.0.0  
**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Équipe** : CMI Bills Development Team  
**📧 Contact** : dev@cmibills.ma
