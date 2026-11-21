# 📋 Documentation API - Audit Logging Service

## 🔗 Base URL
- **Développement** : `http://localhost:44350`
- **Production** : `http://api.cmibills.ma:44350`
- **Swagger UI** : `http://localhost:44350/swagger`

## 🔐 Authentification

Toutes les API nécessitent un token JWT valide dans le header Authorization :
```http
Authorization: Bearer <your-jwt-token>
```

## 📚 Endpoints Principaux

### **Health Check**

#### `GET /api/audit-logging/health`
Vérifie l'état de santé du service et ses dépendances.

**Réponse :**
```json
{
  "status": "healthy",
  "service": "AuditLoggingService",
  "timestamp": "2025-09-08T10:30:00Z",
  "dependencies": {
    "database": "connected",
    "elasticsearch": "connected"
  }
}
```

### **Demo Endpoints**

#### `GET /api/audit-logging/demo/hello`
Endpoint de démonstration retournant un message simple.

**Réponse :**
```json
"Hello World!"
```

#### `GET /api/audit-logging/demo/hello-authorized`
Endpoint de démonstration avec authentification requise.

**Headers requis :**
```http
Authorization: Bearer <jwt-token>
```

**Réponse :**
```json
"Hello World (Authorized)!"
```

## 📊 Gestion des Logs d'Audit

### `GET /api/audit-logging/audit-logs`
Récupère la liste paginée des logs d'audit.

**Paramètres de requête :**
```
page? : int  # Numéro de page (défaut: 1)
pageSize? : int  # Taille de page (défaut: 10)
startTime? : datetime  # Filtre par date de début
endTime? : datetime  # Filtre par date de fin
userId? : string  # Filtre par utilisateur
action? : string  # Filtre par action
entityType? : string  # Filtre par type d'entité
entityId? : string  # Filtre par ID d'entité
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "userId": "user123",
      "userName": "john.doe",
      "action": "Create",
      "entityType": "User",
      "entityId": "entity123",
      "executionTime": "2025-09-08T10:30:00Z",
      "executionDuration": 150,
      "clientIpAddress": "192.168.1.100",
      "browserInfo": "Mozilla/5.0...",
      "httpMethod": "POST",
      "url": "/api/users",
      "httpStatusCode": 200,
      "comments": "User created successfully",
      "extraProperties": {
        "oldValues": {},
        "newValues": {
          "name": "John Doe",
          "email": "john@example.com"
        }
      }
    }
  ],
  "totalCount": 1000,
  "pageSize": 10,
  "currentPage": 1
}
```

### `GET /api/audit-logging/audit-logs/{id}`
Récupère les détails d'un log d'audit spécifique.

**Paramètres :**
```
id : guid  # ID du log d'audit
```

**Réponse :**
```json
{
  "id": "guid",
  "userId": "user123",
  "userName": "john.doe",
  "action": "Update",
  "entityType": "User",
  "entityId": "entity123",
  "executionTime": "2025-09-08T10:30:00Z",
  "executionDuration": 150,
  "clientIpAddress": "192.168.1.100",
  "browserInfo": "Mozilla/5.0...",
  "httpMethod": "PUT",
  "url": "/api/users/entity123",
  "httpStatusCode": 200,
  "comments": "User updated successfully",
  "extraProperties": {
    "oldValues": {
      "name": "John Smith",
      "email": "john.smith@example.com"
    },
    "newValues": {
      "name": "John Doe",
      "email": "john.doe@example.com"
    }
  },
  "concurrencyStamp": "abc123"
}
```

## 🔍 Recherche et Filtrage

### `POST /api/audit-logging/audit-logs/search`
Recherche avancée dans les logs d'audit.

**Corps de la requête :**
```json
{
  "startTime": "2025-09-01T00:00:00Z",
  "endTime": "2025-09-08T23:59:59Z",
  "userId": "user123",
  "actions": ["Create", "Update", "Delete"],
  "entityTypes": ["User", "Payment", "Transaction"],
  "searchText": "john doe",
  "page": 1,
  "pageSize": 20,
  "sortBy": "executionTime",
  "sortOrder": "desc"
}
```

**Réponse :**
```json
{
  "items": [...],
  "totalCount": 500,
  "pageSize": 20,
  "currentPage": 1,
  "facets": {
    "actions": [
      {"name": "Create", "count": 200},
      {"name": "Update", "count": 150},
      {"name": "Delete", "count": 50}
    ],
    "entityTypes": [
      {"name": "User", "count": 250},
      {"name": "Payment", "count": 150},
      {"name": "Transaction", "count": 100}
    ]
  }
}
```

## 📈 Statistiques et Rapports

### `GET /api/audit-logging/statistics`
Récupère les statistiques des logs d'audit.

**Paramètres :**
```
period? : string  # Période (today, week, month, year)
groupBy? : string  # Groupement (action, user, entityType)
```

**Réponse :**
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
  "topEntityTypes": [
    {"entityType": "User", "count": 6000},
    {"entityType": "Payment", "count": 4000},
    {"entityType": "Transaction", "count": 3000}
  ],
  "dailyActivity": [
    {"date": "2025-09-01", "count": 500},
    {"date": "2025-09-02", "count": 750},
    {"date": "2025-09-03", "count": 600}
  ]
}
```

### `GET /api/audit-logging/export`
Exporte les logs d'audit dans différents formats.

**Paramètres :**
```
format? : string  # Format d'export (excel, pdf, csv)
startTime? : datetime  # Date de début
endTime? : datetime  # Date de fin
filters? : string  # Filtres JSON encodés
```

**Réponse :**
```json
{
  "downloadUrl": "/api/audit-logging/export/download/abc123",
  "fileName": "audit-logs-2025-09-08.xlsx",
  "fileSize": 1024000,
  "expiresAt": "2025-09-08T11:30:00Z"
}
```

## 🚨 Alertes et Monitoring

### `GET /api/audit-logging/alerts`
Récupère les alertes d'audit actives.

**Réponse :**
```json
{
  "alerts": [
    {
      "id": "alert123",
      "type": "SuspiciousActivity",
      "severity": "High",
      "title": "Multiple failed login attempts",
      "description": "User 'john.doe' has 5 failed login attempts in 10 minutes",
      "userId": "user123",
      "timestamp": "2025-09-08T10:30:00Z",
      "isResolved": false,
      "metadata": {
        "attemptCount": 5,
        "timeWindow": "10 minutes",
        "ipAddress": "192.168.1.100"
      }
    }
  ],
  "totalCount": 5
}
```

### `POST /api/audit-logging/alerts/{id}/resolve`
Marque une alerte comme résolue.

**Corps de la requête :**
```json
{
  "resolution": "False positive - user was testing",
  "resolvedBy": "admin"
}
```

## 📊 Monitoring et Métriques

### `GET /metrics`
Endpoint Prometheus pour les métriques.

**Métriques disponibles :**
- `cmibills_audit_logs_total` : Total des logs d'audit
- `cmibills_audit_logs_by_action` : Logs par action
- `cmibills_audit_logs_by_user` : Logs par utilisateur
- `http_requests_total` : Total des requêtes HTTP
- `http_request_duration_seconds` : Durée des requêtes

### `GET /api/audit-logging/metrics`
Métriques customisées du service.

**Réponse :**
```json
{
  "totalLogs": 50000,
  "logsToday": 1500,
  "activeUsers": 25,
  "averageResponseTime": 45,
  "errorRate": 0.02,
  "uptime": "5d 12h 30m"
}
```

## ⚠️ Codes d'Erreur

| Code | Message | Description |
|------|---------|-------------|
| 400 | Bad Request | Données invalides |
| 401 | Unauthorized | Token manquant ou invalide |
| 403 | Forbidden | Permissions insuffisantes |
| 404 | Not Found | Log d'audit non trouvé |
| 409 | Conflict | Conflit de données |
| 500 | Internal Server Error | Erreur serveur interne |

## 🔄 Pagination

Tous les endpoints de liste supportent la pagination :
```
?page=1&pageSize=20&sortBy=executionTime&sortOrder=desc
```

## 🎯 Exemples d'Utilisation

### **Consultation des logs récents**
```bash
curl -X GET "http://localhost:44350/api/audit-logging/audit-logs?page=1&pageSize=10" \
  -H "Authorization: Bearer <token>"
```

### **Recherche avancée**
```bash
curl -X POST http://localhost:44350/api/audit-logging/audit-logs/search \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "startTime": "2025-09-01T00:00:00Z",
    "endTime": "2025-09-08T23:59:59Z",
    "actions": ["Create", "Update"],
    "searchText": "user"
  }'
```

### **Export des logs**
```bash
curl -X GET "http://localhost:44350/api/audit-logging/export?format=excel&startTime=2025-09-01T00:00:00Z" \
  -H "Authorization: Bearer <token>"
```

### **Health Check**
```bash
curl -X GET http://localhost:44350/api/audit-logging/health
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Couverture API** : 100% des endpoints documentés  
**👥 Public cible** : Développeurs, Intégrateurs, Administrateurs
