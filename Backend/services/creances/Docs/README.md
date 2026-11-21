# 🎨 Créances Service - CMI Bills

## 📋 Vue d'ensemble

Le **Créances Service** est le service central de gestion des créances et factures du système CMI Bills. Il fournit les fonctionnalités de création, modification, suivi et paramétrage des créances pour permettre aux créanciers de gérer leurs dettes et factures de manière efficace.

## 🎯 Objectifs

- ✅ Gestion complète des créances et factures
- ✅ Paramétrage des créances autorisées par créancier
- ✅ Synchronisation avec Fatourati pour les paiements
- ✅ Gestion des échéances et pénalités
- ✅ Support des créances récurrentes
- ✅ Import en lot de créances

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
cd services/creances

# Restaurer les packages
dotnet restore

# Lancer les services dépendants
docker-compose up -d

# Exécuter les migrations
dotnet ef database update

# Lancer l'application
dotnet run --project CMIBills.Creances
```

### **Accès aux interfaces**
- **Swagger UI** : http://localhost:44360/swagger
- **Health Check** : http://localhost:44360/api/creances/health
- **Metrics** : http://localhost:44360/metrics

## 🔧 Fonctionnalités Principales

### **Gestion des Créances (UC-BO-008)**
- **Création** : Création de nouvelles créances avec validation
- **Modification** : Mise à jour des informations de créances existantes
- **Association** : Liaison des créances avec les créanciers
- **Configuration** : Paramétrage des échéances et pénalités
- **Récurrence** : Gestion des créances récurrentes
- **Import** : Import en lot via fichiers Excel

### **Paramétrage des Créances (UC-BO-031)**
- **Autorisation** : Activation/désactivation des créances par créancier
- **Seuils** : Configuration des seuils de paiement
- **Messages** : Personnalisation des messages de paiement
- **Récurrence** : Configuration des créances récurrentes

### **Synchronisation Fatourati**
- **Intégration** : Synchronisation automatique avec Fatourati
- **Statuts** : Suivi des statuts de paiement
- **Réconciliation** : Alignement des données entre systèmes

### **Monitoring et Supervision**
- **Dashboards** : Vue d'ensemble des créances
- **Logs centralisés** : Traçabilité des opérations
- **Métriques** : Indicateurs de performance
- **Alertes** : Notifications sur les événements critiques

## 📊 Environnements

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44360 | Environnement local |
| **Staging** | http://staging.cmibills.ma | 44360 | Pré-production |
| **Production** | http://api.cmibills.ma | 44360 | Production live |

## 🤝 Intégrations

### **Services Internes**
- **Administration Service** : Gestion des créanciers et utilisateurs
- **Payment Service** : Traitement des paiements
- **Audit Logging Service** : Traçabilité des opérations

### **Services Externes**
- **Fatourati** : Système de paiement principal
- **Keycloak** : Gestion des identités
- **Elasticsearch** : Centralisation des logs

## 🐛 Support et Dépannage

### **Problèmes Courants**
- **Connexion base de données** : Vérifier les variables d'environnement
- **Authentification** : Configurer Keycloak correctement
- **Migrations** : Exécuter `dotnet ef database update`
- **Synchronisation Fatourati** : Vérifier la connectivité et les credentials

### **Logs et Diagnostics**
- Consulter les logs dans `Logs/logs.txt`
- Vérifier les métriques Prometheus
- Utiliser Swagger pour tester les API

## 📈 Métriques de Performance

- **Temps de réponse API** : < 100ms
- **Disponibilité** : 99.9%
- **Charge maximale** : 1000 req/s
- **Stockage données** : PostgreSQL clusteré

## 🔍 Cas d'Usage Principaux

### **UC-BO-008 : Gestion des Créances**
- Création et modification des créances
- Association avec les créanciers
- Configuration des échéances et pénalités
- Gestion des créances récurrentes
- Import en lot de créances

### **UC-BO-031 : Paramétrage des Créances Autorisées**
- Activation/désactivation des créances par créancier
- Configuration des seuils de paiement
- Personnalisation des messages
- Gestion des créances récurrentes

---

**📅 Version** : 1.0.0  
**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Équipe** : CMI Bills Development Team  
**📧 Contact** : dev@cmibills.ma
