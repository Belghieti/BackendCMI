# 🎨 Notification Service - CMI Bills

## 📋 Vue d'ensemble

Le **Notification Service** est le service central de gestion des notifications du système CMI Bills. Il fournit les fonctionnalités d'envoi, de réception et de gestion des notifications pour permettre une communication efficace entre les utilisateurs et le système.

## 🎯 Objectifs

- ✅ Gestion complète des notifications
- ✅ Envoi multi-canal (Email, SMS, Push, In-App)
- ✅ Templates de notifications personnalisables
- ✅ Gestion des préférences utilisateur
- ✅ Historique et traçabilité des notifications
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
cd services/notification

# Restaurer les packages
dotnet restore

# Lancer les services dépendants
docker-compose up -d

# Exécuter les migrations
dotnet ef database update

# Lancer l'application
dotnet run --project CMIBills.Notification
```

### **Accès aux interfaces**
- **Swagger UI** : http://localhost:44400/swagger
- **Health Check** : http://localhost:44400/api/notification/health
- **Metrics** : http://localhost:44400/metrics

## 🔧 Fonctionnalités Principales

### **Gestion des Notifications**
- **Envoi** : Envoi de notifications multi-canal
- **Templates** : Gestion des templates de notifications
- **Préférences** : Gestion des préférences utilisateur
- **Historique** : Traçabilité des notifications envoyées

### **Canaux de Notification**
- **Email** : Notifications par email
- **SMS** : Notifications par SMS
- **Push** : Notifications push mobiles
- **In-App** : Notifications dans l'application

### **Gestion des Utilisateurs**
- **Préférences** : Configuration des préférences de notification
- **Abonnements** : Gestion des abonnements aux notifications
- **Historique** : Consultation de l'historique des notifications

### **Monitoring et Analytics**
- **Statistiques** : Statistiques d'envoi et de réception
- **Rapports** : Rapports de performance des notifications
- **Alertes** : Alertes sur les échecs d'envoi

## 📊 Environnements

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44400 | Environnement local |
| **Staging** | http://staging.cmibills.ma | 44400 | Pré-production |
| **Production** | http://api.cmibills.ma | 44400 | Production live |

## 🤝 Intégrations

### **Services Internes**
- **Administration Service** : Gestion des utilisateurs et permissions
- **Payment Service** : Notifications de paiement
- **Audit Logging Service** : Traçabilité des opérations

### **Services Externes**
- **Keycloak** : Gestion des identités
- **Elasticsearch** : Centralisation des logs
- **Fournisseurs SMS** : Envoi de SMS
- **Fournisseurs Email** : Envoi d'emails

## 🐛 Support et Dépannage

### **Problèmes Courants**
- **Connexion base de données** : Vérifier les variables d'environnement
- **Authentification** : Configurer Keycloak correctement
- **Migrations** : Exécuter `dotnet ef database update`
- **Envoi de notifications** : Vérifier la configuration des fournisseurs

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

### **Notifications de Paiement**
- Confirmation de paiement
- Échec de paiement
- Remboursement
- Facturation

### **Notifications Système**
- Maintenance programmée
- Alertes de sécurité
- Mises à jour de compte
- Changements de configuration

### **Notifications Marketing**
- Offres promotionnelles
- Nouvelles fonctionnalités
- Rappels de paiement
- Communications générales

---

**📅 Version** : 1.0.0  
**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Équipe** : CMI Bills Development Team  
**📧 Contact** : dev@cmibills.ma
