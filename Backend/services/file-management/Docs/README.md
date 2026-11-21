# 🎨 File Management Service - CMI Bills

## 📋 Vue d'ensemble

Le **File Management Service** est le service central de gestion des fichiers du système CMI Bills. Il fournit les fonctionnalités d'upload, de stockage, de partage et de gestion des fichiers pour permettre aux utilisateurs de gérer leurs documents de manière sécurisée et efficace.

## 🎯 Objectifs

- ✅ Gestion complète des fichiers et documents
- ✅ Upload et téléchargement sécurisé
- ✅ Stockage distribué avec réplication
- ✅ Partage de fichiers avec permissions granulaires
- ✅ Versioning et historique des fichiers
- ✅ Intégration avec les autres services CMI Bills

## 🏗️ Architecture

### **Technologies Utilisées**
- **Framework** : ASP.NET Core 9.0 avec ABP Framework
- **API** : REST avec Swagger/OpenAPI
- **Base de données** : PostgreSQL avec Entity Framework Core
- **Stockage** : ABP File Management + Blob Storage
- **Authentification** : JWT Bearer + Keycloak
- **Logging** : Serilog avec Elasticsearch
- **Monitoring** : Prometheus metrics
- **Déploiement** : Docker + Docker Compose

### **Pattern Architectural**
- **Style** : Microservice RESTful
- **Framework** : ABP Framework (Application Building Blocks)
- **Pattern** : Domain-Driven Design (DDD)
- **Stockage** : PostgreSQL + Blob Storage avec migrations EF Core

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
cd services/file-management

# Restaurer les packages
dotnet restore

# Lancer les services dépendants
docker-compose up -d

# Exécuter les migrations
dotnet ef database update

# Lancer l'application
dotnet run --project CMIBills.FileManagementService
```

### **Accès aux interfaces**
- **Swagger UI** : http://localhost:44370/swagger
- **Health Check** : http://localhost:44370/api/file-management/health
- **Metrics** : http://localhost:44370/metrics

## 🔧 Fonctionnalités Principales

### **Gestion des Fichiers**
- **Upload** : Upload de fichiers avec validation de type et taille
- **Téléchargement** : Téléchargement sécurisé avec authentification
- **Partage** : Partage de fichiers avec permissions granulaires
- **Versioning** : Gestion des versions de fichiers
- **Métadonnées** : Gestion des informations sur les fichiers

### **Sécurité et Permissions**
- **Authentification** : Intégration avec Keycloak
- **Autorisation** : Permissions granulaires par fichier
- **Chiffrement** : Chiffrement des fichiers sensibles
- **Audit** : Traçabilité des accès et modifications

### **Stockage et Performance**
- **Stockage distribué** : Réplication automatique des fichiers
- **Cache intelligent** : Cache Redis pour optimiser les performances
- **Compression** : Compression automatique des fichiers volumineux
- **CDN** : Intégration avec CDN pour la distribution

### **Monitoring et Supervision**
- **Dashboards** : Vue d'ensemble de l'utilisation des fichiers
- **Logs centralisés** : Traçabilité des opérations
- **Métriques** : Indicateurs de performance et utilisation
- **Alertes** : Notifications sur les événements critiques

## 📊 Environnements

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44370 | Environnement local |
| **Staging** | http://staging.cmibills.ma | 44370 | Pré-production |
| **Production** | http://api.cmibills.ma | 44370 | Production live |

## 🤝 Intégrations

### **Services Internes**
- **Administration Service** : Gestion des utilisateurs et permissions
- **Audit Logging Service** : Traçabilité des opérations
- **GDPR Service** : Conformité et gestion des données personnelles

### **Services Externes**
- **Keycloak** : Gestion des identités
- **Elasticsearch** : Centralisation des logs
- **CDN** : Distribution de contenu

## 🐛 Support et Dépannage

### **Problèmes Courants**
- **Connexion base de données** : Vérifier les variables d'environnement
- **Authentification** : Configurer Keycloak correctement
- **Migrations** : Exécuter `dotnet ef database update`
- **Stockage** : Vérifier la configuration du blob storage

### **Logs et Diagnostics**
- Consulter les logs dans `Logs/logs.txt`
- Vérifier les métriques Prometheus
- Utiliser Swagger pour tester les API

## 📈 Métriques de Performance

- **Temps de réponse API** : < 200ms
- **Disponibilité** : 99.9%
- **Charge maximale** : 500 req/s
- **Stockage données** : PostgreSQL + Blob Storage

## 🔍 Cas d'Usage Principaux

### **Gestion de Documents**
- Upload de documents de paiement
- Partage de factures entre créanciers
- Archivage des documents anciens
- Recherche et filtrage des fichiers

### **Sécurité et Conformité**
- Chiffrement des documents sensibles
- Audit des accès aux fichiers
- Conformité GDPR
- Rétention des données

---

**📅 Version** : 1.0.0  
**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Équipe** : CMI Bills Development Team  
**📧 Contact** : dev@cmibills.ma
