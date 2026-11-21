# 👥 Guide Utilisateur - Audit Logging Service

## 🎯 Introduction

Ce guide explique comment utiliser le service d'audit-logging pour consulter, analyser et exporter les logs d'audit du système CMI Bills. Ce service fournit une traçabilité complète des actions utilisateurs et des opérations système.

## 🚀 Accès au Service

### **Interface Web**
- **URL** : http://localhost:44350/swagger
- **Utilisation** : Interface graphique pour tester les API et consulter la documentation

### **API REST**
- **Base URL** : http://localhost:44350/api/audit-logging
- **Format** : JSON
- **Méthodes** : GET, POST, PUT, DELETE
- **Authentification** : JWT Bearer Token requis

## 📝 Exemples d'Usage

### **Exemple 1 : Consultation des Logs d'Audit**

#### **Récupérer la liste des logs récents**
```bash
curl -X GET "http://localhost:44350/api/audit-logging/audit-logs?page=1&pageSize=10" \
  -H "Authorization: Bearer <your-jwt-token>"
```

#### **Réponse attendue :**
```json
{
  "items": [
    {
      "id": "123e4567-e89b-12d3-a456-426614174000",
      "userId": "admin",
      "userName": "Administrator",
      "action": "Create",
      "entityType": "User",
      "entityId": "user123",
      "executionTime": "2025-09-08T10:30:00Z",
      "executionDuration": 150,
      "clientIpAddress": "192.168.1.100",
      "httpMethod": "POST",
      "url": "/api/users",
      "httpStatusCode": 200,
      "comments": "User created successfully"
    }
  ],
  "totalCount": 1000,
  "pageSize": 10,
  "currentPage": 1
}
```

### **Exemple 2 : Recherche Avancée**

#### **Rechercher des logs par critères spécifiques**
```bash
curl -X POST "http://localhost:44350/api/audit-logging/audit-logs/search" \
  -H "Authorization: Bearer <your-jwt-token>" \
  -H "Content-Type: application/json" \
  -d '{
    "startTime": "2025-09-01T00:00:00Z",
    "endTime": "2025-09-08T23:59:59Z",
    "userId": "admin",
    "actions": ["Create", "Update", "Delete"],
    "entityTypes": ["User", "Payment"],
    "searchText": "john",
    "page": 1,
    "pageSize": 20
  }'
```

#### **Réponse attendue :**
```json
{
  "items": [...],
  "totalCount": 150,
  "pageSize": 20,
  "currentPage": 1,
  "facets": {
    "actions": [
      {"name": "Create", "count": 80},
      {"name": "Update", "count": 50},
      {"name": "Delete", "count": 20}
    ],
    "entityTypes": [
      {"name": "User", "count": 100},
      {"name": "Payment", "count": 50}
    ]
  }
}
```

### **Exemple 3 : Consultation des Statistiques**

#### **Récupérer les statistiques des logs**
```bash
curl -X GET "http://localhost:44350/api/audit-logging/statistics?period=month&groupBy=action" \
  -H "Authorization: Bearer <your-jwt-token>"
```

#### **Réponse attendue :**
```json
{
  "period": "month",
  "totalLogs": 15000,
  "uniqueUsers": 45,
  "topActions": [
    {"action": "Read", "count": 8000},
    {"action": "Create", "count": 3000},
    {"action": "Update", "count": 2500},
    {"action": "Delete", "count": 1500}
  ],
  "topUsers": [
    {"userId": "admin", "userName": "Administrator", "count": 5000},
    {"userId": "user123", "userName": "John Doe", "count": 2000}
  ],
  "dailyActivity": [
    {"date": "2025-09-01", "count": 500},
    {"date": "2025-09-02", "count": 750}
  ]
}
```

### **Exemple 4 : Export des Logs**

#### **Exporter les logs en format Excel**
```bash
curl -X GET "http://localhost:44350/api/audit-logging/export?format=excel&startTime=2025-09-01T00:00:00Z&endTime=2025-09-08T23:59:59Z" \
  -H "Authorization: Bearer <your-jwt-token>"
```

#### **Réponse attendue :**
```json
{
  "downloadUrl": "/api/audit-logging/export/download/abc123",
  "fileName": "audit-logs-2025-09-08.xlsx",
  "fileSize": 1024000,
  "expiresAt": "2025-09-08T11:30:00Z"
}
```

## 🔍 Cas d'Usage Spécifiques

### **UC-BO-024 : Consultation des Logs d'Audit**

#### **1. Accès au Module des Logs d'Audit**
- Se connecter au backoffice CMI BILLS
- Naviguer vers le module "Logs d'Audit"
- Vérifier les droits d'administration

#### **2. Consultation des Logs avec Filtrage**
- Utiliser les filtres par utilisateur, action, période
- Appliquer des critères de recherche avancés
- Consulter les détails d'une action spécifique

#### **3. Export des Logs**
- Sélectionner les critères d'export
- Choisir le format (Excel, PDF, CSV)
- Télécharger le fichier généré

#### **4. Analyse des Patterns d'Utilisation**
- Consulter les statistiques d'utilisation
- Identifier les comportements suspects
- Analyser les tendances d'activité

## 📊 Types de Logs Disponibles

### **Logs d'Authentification**
- Connexions utilisateurs
- Échecs de connexion
- Changements de mot de passe
- Réinitialisations de compte

### **Logs d'Administration**
- Création/modification/suppression d'utilisateurs
- Gestion des rôles et permissions
- Configuration des paramètres système
- Gestion des référentiels

### **Logs de Transactions**
- Création de paiements
- Traitement des transactions
- Annulations et remboursements
- Réconciliations

### **Logs Système**
- Démarrages/arrêts de services
- Erreurs applicatives
- Modifications de configuration
- Intégrations externes

## 🔐 Sécurité et Permissions

### **Permissions Requises**
- **AuditLoggingService.AuditLogs.Read** : Consultation des logs
- **AuditLoggingService.AuditLogs.Export** : Export des logs
- **AuditLoggingService.AuditLogs.Statistics** : Consultation des statistiques

### **Données Sensibles**
- Les mots de passe ne sont jamais loggés
- Les données sensibles sont masquées dans les logs
- Chiffrement des logs en base de données
- Rétention configurable des données

## 📈 Monitoring et Alertes

### **Métriques Disponibles**
- Nombre total de logs par période
- Temps de réponse des opérations
- Taux d'erreur des intégrations
- Utilisation des ressources

### **Alertes Configurées**
- Actions suspectes détectées
- Échecs d'intégration répétés
- Surcharge du système
- Erreurs de synchronisation

## 🛠️ Dépannage

### **Problèmes Courants**

#### **Erreur 401 - Non autorisé**
- Vérifier la validité du token JWT
- S'assurer d'avoir les permissions requises
- Contacter l'administrateur système

#### **Erreur 404 - Log non trouvé**
- Vérifier l'ID du log d'audit
- S'assurer que le log existe dans la période de rétention
- Vérifier les filtres de recherche

#### **Erreur 500 - Erreur serveur**
- Consulter les logs du service
- Vérifier la connectivité à la base de données
- Contacter l'équipe technique

### **Logs de Diagnostic**
- Consulter les logs dans `Logs/logs.txt`
- Vérifier les métriques Prometheus
- Utiliser l'endpoint de health check

## 📞 Support

### **Contact Technique**
- **Email** : support@cmibills.ma
- **Téléphone** : +212 5XX XXX XXX
- **Horaires** : 8h00 - 18h00 (Lun-Ven)

### **Documentation Supplémentaire**
- **API Documentation** : http://localhost:44350/swagger
- **Guide Technique** : [TECHNICAL_SPECS.md](TECHNICAL_SPECS.md)
- **Guide d'Intégration** : [INTEGRATION_GUIDE.md](INTEGRATION_GUIDE.md)

---

**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Public cible** : Administrateurs, Utilisateurs métier  
**📧 Contact** : support@cmibills.ma
