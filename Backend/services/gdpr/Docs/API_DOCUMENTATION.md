# 📋 Documentation API - GDPR Service

## 🔗 Base URL
- **Développement** : `http://localhost:44380`
- **Production** : `http://api.cmibills.ma:44380`
- **Swagger UI** : `http://localhost:44380/swagger`

## 🔐 Authentification

Toutes les API nécessitent un token JWT valide dans le header Authorization :
```http
Authorization: Bearer <your-jwt-token>
```

## 📚 Endpoints Principaux

### **Health Check**

#### `GET /api/gdpr/health`
Vérifie l'état de santé du service et ses dépendances.

**Réponse :**
```json
{
  "status": "healthy",
  "service": "GdprService",
  "timestamp": "2025-09-08T10:30:00Z",
  "dependencies": {
    "database": "connected",
    "audit_service": "connected"
  }
}
```

### **Demo Endpoints**

#### `GET /api/gdpr/demo/hello`
Endpoint de démonstration retournant un message simple.

**Réponse :**
```json
"Hello World!"
```

#### `GET /api/gdpr/demo/hello-authorized`
Endpoint de démonstration avec authentification requise.

**Headers requis :**
```http
Authorization: Bearer <jwt-token>
```

**Réponse :**
```json
"Hello World (Authorized)!"
```

## 🔒 Gestion des Consentements

### `GET /api/gdpr/consents`
Récupère la liste des consentements d'un utilisateur.

**Paramètres de requête :**
```
userId? : guid  # ID de l'utilisateur
consentType? : string  # Type de consentement
status? : string  # Statut du consentement
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "userId": "guid",
      "userName": "John Doe",
      "consentType": "marketing",
      "status": "granted",
      "grantedAt": "2025-09-08T10:30:00Z",
      "revokedAt": null,
      "expirationDate": "2026-09-08T10:30:00Z",
      "purpose": "Envoi de communications marketing",
      "legalBasis": "consent",
      "dataCategories": ["email", "name", "preferences"]
    }
  ],
  "totalCount": 5,
  "pageSize": 10,
  "currentPage": 1
}
```

### `POST /api/gdpr/consents`
Crée un nouveau consentement.

**Corps de la requête :**
```json
{
  "userId": "guid",
  "consentType": "marketing",
  "purpose": "Envoi de communications marketing",
  "legalBasis": "consent",
  "dataCategories": ["email", "name", "preferences"],
  "expirationDate": "2026-09-08T10:30:00Z"
}
```

### `PUT /api/gdpr/consents/{id}/revoke`
Révoque un consentement.

**Corps de la requête :**
```json
{
  "reason": "L'utilisateur a demandé l'arrêt des communications",
  "revokedBy": "guid"
}
```

## 📤 Portabilité des Données

### `POST /api/gdpr/data-export`
Demande d'export des données personnelles.

**Corps de la requête :**
```json
{
  "userId": "guid",
  "dataCategories": ["personal", "billing", "usage"],
  "format": "json",
  "includeMetadata": true
}
```

**Réponse :**
```json
{
  "exportId": "guid",
  "status": "processing",
  "estimatedCompletionTime": "2025-09-08T11:00:00Z",
  "downloadUrl": null
}
```

### `GET /api/gdpr/data-export/{exportId}`
Récupère le statut d'un export de données.

**Réponse :**
```json
{
  "exportId": "guid",
  "status": "completed",
  "createdAt": "2025-09-08T10:30:00Z",
  "completedAt": "2025-09-08T10:45:00Z",
  "downloadUrl": "/api/gdpr/data-export/guid/download",
  "expiresAt": "2025-09-15T10:45:00Z",
  "fileSize": 2048000,
  "dataCategories": ["personal", "billing", "usage"]
}
```

### `GET /api/gdpr/data-export/{exportId}/download`
Télécharge l'export de données.

**Réponse :**
```http
Content-Type: application/json
Content-Disposition: attachment; filename="personal_data_export.json"
Content-Length: 2048000

{
  "exportInfo": {
    "userId": "guid",
    "exportDate": "2025-09-08T10:45:00Z",
    "dataCategories": ["personal", "billing", "usage"]
  },
  "personalData": {
    "profile": {
      "name": "John Doe",
      "email": "john.doe@example.com",
      "phone": "+212600000000"
    },
    "addresses": [...],
    "preferences": [...]
  },
  "billingData": {
    "transactions": [...],
    "invoices": [...]
  },
  "usageData": {
    "loginHistory": [...],
    "activityLogs": [...]
  }
}
```

## 🗑️ Droit à l'Oubli

### `POST /api/gdpr/data-deletion`
Demande de suppression des données personnelles.

**Corps de la requête :**
```json
{
  "userId": "guid",
  "reason": "L'utilisateur a exercé son droit à l'oubli",
  "dataCategories": ["personal", "billing", "usage"],
  "anonymizeInsteadOfDelete": false
}
```

**Réponse :**
```json
{
  "deletionId": "guid",
  "status": "processing",
  "estimatedCompletionTime": "2025-09-08T11:00:00Z",
  "dataCategories": ["personal", "billing", "usage"],
  "anonymizeInsteadOfDelete": false
}
```

### `GET /api/gdpr/data-deletion/{deletionId}`
Récupère le statut d'une suppression de données.

**Réponse :**
```json
{
  "deletionId": "guid",
  "status": "completed",
  "createdAt": "2025-09-08T10:30:00Z",
  "completedAt": "2025-09-08T10:45:00Z",
  "dataCategories": ["personal", "billing", "usage"],
  "deletedRecords": 150,
  "anonymizedRecords": 25,
  "errors": []
}
```

## 📊 Conformité et Audit

### `GET /api/gdpr/compliance-report`
Génère un rapport de conformité.

**Paramètres :**
```
period? : string  # Période (month, quarter, year)
format? : string  # Format (json, pdf, excel)
```

**Réponse :**
```json
{
  "reportId": "guid",
  "period": "month",
  "generatedAt": "2025-09-08T10:30:00Z",
  "summary": {
    "totalUsers": 1000,
    "activeConsents": 850,
    "dataExports": 25,
    "dataDeletions": 10,
    "complianceScore": 95.5
  },
  "metrics": {
    "consentRate": 85.0,
    "exportResponseTime": 2.5,
    "deletionResponseTime": 1.8,
    "dataAccuracy": 99.2
  },
  "violations": [],
  "recommendations": [
    "Améliorer le taux de consentement pour les communications marketing",
    "Réduire le temps de réponse pour les exports de données"
  ]
}
```

### `GET /api/gdpr/audit-logs`
Récupère les logs d'audit GDPR.

**Paramètres :**
```
userId? : guid  # Filtre par utilisateur
action? : string  # Filtre par action
startDate? : datetime  # Date de début
endDate? : datetime  # Date de fin
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "userId": "guid",
      "userName": "John Doe",
      "action": "consent_granted",
      "description": "Consentement marketing accordé",
      "timestamp": "2025-09-08T10:30:00Z",
      "ipAddress": "192.168.1.100",
      "userAgent": "Mozilla/5.0...",
      "dataCategories": ["email", "preferences"],
      "legalBasis": "consent"
    }
  ],
  "totalCount": 500,
  "pageSize": 20,
  "currentPage": 1
}
```

## ⚠️ Codes d'Erreur

| Code | Message | Description |
|------|---------|-------------|
| 400 | Bad Request | Données invalides |
| 401 | Unauthorized | Token manquant ou invalide |
| 403 | Forbidden | Permissions insuffisantes |
| 404 | Not Found | Ressource non trouvée |
| 409 | Conflict | Conflit de données |
| 422 | Unprocessable Entity | Données non conformes au RGPD |
| 500 | Internal Server Error | Erreur serveur interne |

## 🔄 Pagination

Tous les endpoints de liste supportent la pagination :
```
?page=1&pageSize=20&sortBy=timestamp&sortOrder=desc
```

## 🎯 Exemples d'Utilisation

### **Création d'un consentement**
```bash
curl -X POST http://localhost:44380/api/gdpr/consents \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "guid",
    "consentType": "marketing",
    "purpose": "Envoi de communications marketing",
    "legalBasis": "consent",
    "dataCategories": ["email", "name", "preferences"]
  }'
```

### **Demande d'export de données**
```bash
curl -X POST http://localhost:44380/api/gdpr/data-export \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "guid",
    "dataCategories": ["personal", "billing"],
    "format": "json"
  }'
```

### **Demande de suppression de données**
```bash
curl -X POST http://localhost:44380/api/gdpr/data-deletion \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "guid",
    "reason": "Droit à l'oubli exercé",
    "dataCategories": ["personal", "billing"]
  }'
```

### **Health Check**
```bash
curl -X GET http://localhost:44380/api/gdpr/health
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Couverture API** : 100% des endpoints documentés  
**👥 Public cible** : Développeurs, Intégrateurs, Utilisateurs métier
