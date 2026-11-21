# 📚 Index de Documentation - Merchant Configuration Service

## 🎯 Navigation Rapide

| 📖 Document | 👥 Audience | 📋 Description |
|-------------|-------------|----------------|
| **[README.md](README.md)** | Tous | Vue d'ensemble et démarrage rapide |
| **[API_DOCUMENTATION.md](API_DOCUMENTATION.md)** | Développeurs | Référence complète des endpoints |
| **[USER_GUIDE.md](USER_GUIDE.md)** | Utilisateurs | Guide d'utilisation de la configuration marchande |
| **[TECHNICAL_SPECS.md](TECHNICAL_SPECS.md)** | Architectes | Spécifications techniques détaillées |
| **[INTEGRATION_GUIDE.md](INTEGRATION_GUIDE.md)** | Développeurs | Guide d'intégration avec autres services |
| **[BACKOFFICE_GUIDE.md](BACKOFFICE_GUIDE.md)** | Développeurs Frontend | Intégration backoffice web |
| **[DEPLOYMENT_GUIDE.md](DEPLOYMENT_GUIDE.md)** | DevOps | Procédures de déploiement |
| **[TESTING_GUIDE.md](TESTING_GUIDE.md)** | QA/Dev | Stratégie et outils de tests |
| **[END_TO_END_TESTS.md](END_TO_END_TESTS.md)** | Testeurs | Tests complets avec résultats |
| **[TESTING_CHECKLIST.md](TESTING_CHECKLIST.md)** | Testeurs | Checklist de validation |
| **[PROJECT_MANAGEMENT.md](PROJECT_MANAGEMENT.md)** | Managers | Gestion de projet et KPIs |
| **[CHANGELOG.md](CHANGELOG.md)** | Tous | Historique des changements |
| **[RELEASE_NOTES.md](RELEASE_NOTES.md)** | Tous | Notes de version |

## 🚀 Démarrage Rapide par Rôle

### **🔰 Nouveaux Utilisateurs**
1. Commencer par **[README.md](README.md)** pour la vue d'ensemble
2. Consulter **[USER_GUIDE.md](USER_GUIDE.md)** pour l'utilisation de la configuration marchande

### **👨‍💻 Développeurs**
1. Lire **[TECHNICAL_SPECS.md](TECHNICAL_SPECS.md)** pour l'architecture
2. Suivre **[INTEGRATION_GUIDE.md](INTEGRATION_GUIDE.md)** pour intégrer
3. Utiliser **[API_DOCUMENTATION.md](API_DOCUMENTATION.md)** comme référence

### **🚀 DevOps**
1. Suivre **[DEPLOYMENT_GUIDE.md](DEPLOYMENT_GUIDE.md)** pour déployer
2. Configurer monitoring selon **[TESTING_GUIDE.md](TESTING_GUIDE.md)**
3. Utiliser scripts PowerShell fournis

### **📊 Managers**
1. Consulter **[PROJECT_MANAGEMENT.md](PROJECT_MANAGEMENT.md)** pour KPIs
2. Lire **[RELEASE_NOTES.md](RELEASE_NOTES.md)** pour les accomplissements
3. Suivre **[CHANGELOG.md](CHANGELOG.md)** pour évolutions

## 🎨 Exemples Pratiques

### **Test Rapide du Service**
```bash
# Health check
curl http://localhost:44390/api/merchant-configuration/health

# Endpoint demo
curl http://localhost:44390/api/merchant-configuration/demo/hello

# Configuration TPE
curl http://localhost:44390/api/merchant-configuration/demo/tpe-config

# Diagnostic TPE
curl http://localhost:44390/api/merchant-configuration/demo/diagnostic
```

### **Accès Swagger UI**
```
http://localhost:44390/swagger
```

## 📋 Ressources par Rôle

### **👨‍💻 Développeurs Backend**
- **[API_DOCUMENTATION.md](API_DOCUMENTATION.md)** : Endpoints et modèles
- **[INTEGRATION_GUIDE.md](INTEGRATION_GUIDE.md)** : Intégration services
- **Code source** : Commenté et structuré

### **🎨 Développeurs Frontend**
- **[BACKOFFICE_GUIDE.md](BACKOFFICE_GUIDE.md)** : Intégration backoffice
- **Modèles de données** : Structures compatibles
- **API Documentation** : Appels HTTP documentés

### **🧪 Équipe QA**
- **[TESTING_GUIDE.md](TESTING_GUIDE.md)** : Stratégie complète
- **[TESTING_CHECKLIST.md](TESTING_CHECKLIST.md)** : Checklist validation
- **Collection Postman** : Tests automatisés

### **🚀 Équipe DevOps**
- **[DEPLOYMENT_GUIDE.md](DEPLOYMENT_GUIDE.md)** : Procédures complètes
- **Scripts PowerShell** : Déploiement automatisé
- **Docker** : Configuration conteneur

### **👥 Utilisateurs Métier**
- **[USER_GUIDE.md](USER_GUIDE.md)** : Guide d'utilisation de la configuration marchande
- **Permissions** : Gestion des accès
- **Monitoring** : Configuration supervision

## 🔗 Liens Utiles

### **Environnements**
- **Développement** : http://localhost:44390
- **Production** : http://192.168.88.132:44390
- **Swagger UI** : http://localhost:44390/swagger
- **Health Check** : http://localhost:44390/api/merchant-configuration/health

### **Outils**
- **Registry Docker** : http://192.168.88.132:5001
- **Portainer** : http://192.168.88.132:9443
- **Grafana** : http://192.168.88.132:3001
- **Kibana** : http://192.168.88.132:5601

## 📞 Support

### **Documentation**
- **Questions techniques** : Consulter [TECHNICAL_SPECS.md](TECHNICAL_SPECS.md)
- **Problèmes d'intégration** : Voir [INTEGRATION_GUIDE.md](INTEGRATION_GUIDE.md)
- **Issues de déploiement** : Suivre [DEPLOYMENT_GUIDE.md](DEPLOYMENT_GUIDE.md)

### **Contact**
- **Support technique** : support@cmibills.ma
- **Équipe développement** : dev@cmibills.ma
- **Questions métier** : business@cmibills.ma

---

**📚 Documentation maintenue par** : Équipe CMI Bills  
**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Statut** : Documentation complète et à jour
