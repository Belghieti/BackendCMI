# 📋 Documentation API - Créances Service

## 🔗 Base URL
- **Développement** : `http://localhost:44360`
- **Production** : `http://api.cmibills.ma:44360`
- **Swagger UI** : `http://localhost:44360/swagger`

## 🔐 Authentification

Toutes les API nécessitent un token JWT valide dans le header Authorization :
```http
Authorization: Bearer <your-jwt-token>
```

## 📚 Endpoints Principaux

### **Health Check**

#### `GET /api/creances/health`
Vérifie l'état de santé du service et ses dépendances.

**Réponse :**
```json
{
  "status": "healthy",
  "service": "CreancesService",
  "timestamp": "2025-09-08T10:30:00Z",
  "dependencies": {
    "database": "connected",
    "fatourati": "connected"
  }
}
```

### **Demo Endpoints**

#### `GET /api/creances/demo/hello`
Endpoint de démonstration retournant un message simple.

**Réponse :**
```json
"Hello World!"
```

#### `GET /api/creances/demo/hello-authorized`
Endpoint de démonstration avec authentification requise.

**Headers requis :**
```http
Authorization: Bearer <jwt-token>
```

**Réponse :**
```json
"Hello World (Authorized)!"
```

## 💰 Gestion des Créances (Bills)

### `GET /api/creances/bills`
Récupère la liste paginée des créances.

**Paramètres de requête :**
```
page? : int  # Numéro de page (défaut: 1)
pageSize? : int  # Taille de page (défaut: 10)
filterText? : string  # Recherche textuelle
billerId? : guid  # Filtre par créancier
reference? : string  # Filtre par référence
externalReference? : string  # Filtre par référence externe
name? : string  # Filtre par nom
category? : string  # Filtre par catégorie
currency? : string  # Filtre par devise
priority? : string  # Filtre par priorité
status? : string  # Filtre par statut
isActive? : boolean  # Filtre par statut actif
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "billerId": "guid",
      "reference": "CRE-2025-001",
      "externalReference": "EXT-REF-001",
      "name": "Facture Electricité",
      "description": "Facture mensuelle d'électricité",
      "category": "Utilities",
      "currency": "MAD",
      "priority": "Normal",
      "status": "Active",
      "ftouratiId": "FT-001",
      "syncDate": "2025-09-08T10:30:00Z",
      "isActive": true,
      "notes": "Créance mensuelle récurrente"
    }
  ],
  "totalCount": 100,
  "pageSize": 10,
  "currentPage": 1
}
```

### `GET /api/creances/bills/{id}`
Récupère les détails d'une créance spécifique.

**Paramètres :**
```
id : guid  # ID de la créance
```

**Réponse :**
```json
{
  "id": "guid",
  "billerId": "guid",
  "reference": "CRE-2025-001",
  "externalReference": "EXT-REF-001",
  "name": "Facture Electricité",
  "description": "Facture mensuelle d'électricité",
  "category": "Utilities",
  "currency": "MAD",
  "priority": "Normal",
  "status": "Active",
  "ftouratiId": "FT-001",
  "syncDate": "2025-09-08T10:30:00Z",
  "isActive": true,
  "notes": "Créance mensuelle récurrente",
  "creationTime": "2025-09-08T10:30:00Z",
  "lastModificationTime": "2025-09-08T10:30:00Z"
}
```

### `POST /api/creances/bills`
Crée une nouvelle créance.

**Corps de la requête :**
```json
{
  "billerId": "guid",
  "reference": "CRE-2025-001",
  "externalReference": "EXT-REF-001",
  "name": "Facture Electricité",
  "description": "Facture mensuelle d'électricité",
  "category": "Utilities",
  "currency": "MAD",
  "priority": "Normal",
  "status": "Active",
  "ftouratiId": "FT-001",
  "syncDate": "2025-09-08T10:30:00Z",
  "isActive": true,
  "notes": "Créance mensuelle récurrente"
}
```

**Réponse :**
```json
{
  "id": "guid",
  "billerId": "guid",
  "reference": "CRE-2025-001",
  "externalReference": "EXT-REF-001",
  "name": "Facture Electricité",
  "description": "Facture mensuelle d'électricité",
  "category": "Utilities",
  "currency": "MAD",
  "priority": "Normal",
  "status": "Active",
  "ftouratiId": "FT-001",
  "syncDate": "2025-09-08T10:30:00Z",
  "isActive": true,
  "notes": "Créance mensuelle récurrente",
  "creationTime": "2025-09-08T10:30:00Z"
}
```

### `PUT /api/creances/bills/{id}`
Met à jour une créance existante.

**Corps de la requête :**
```json
{
  "billerId": "guid",
  "reference": "CRE-2025-001-UPDATED",
  "externalReference": "EXT-REF-001-UPDATED",
  "name": "Facture Electricité Mise à Jour",
  "description": "Facture mensuelle d'électricité mise à jour",
  "category": "Utilities",
  "currency": "MAD",
  "priority": "High",
  "status": "Active",
  "ftouratiId": "FT-001",
  "syncDate": "2025-09-08T10:30:00Z",
  "isActive": true,
  "notes": "Créance mensuelle récurrente mise à jour"
}
```

### `DELETE /api/creances/bills/{id}`
Supprime une créance.

## 🔧 Paramétrage des Créances

### `GET /api/creances/bills/authorized`
Récupère les créances autorisées pour un créancier.

**Paramètres :**
```
billerId : guid  # ID du créancier
```

**Réponse :**
```json
{
  "billerId": "guid",
  "authorizedBills": [
    {
      "id": "guid",
      "reference": "CRE-2025-001",
      "name": "Facture Electricité",
      "isActive": true,
      "authorizedAt": "2025-09-08T10:30:00Z"
    }
  ],
  "totalCount": 5
}
```

### `POST /api/creances/bills/{id}/authorize`
Autorise une créance pour un créancier.

**Corps de la requête :**
```json
{
  "billerId": "guid",
  "authorized": true,
  "notes": "Créance autorisée pour le créancier"
}
```

### `POST /api/creances/bills/{id}/configure-thresholds`
Configure les seuils de paiement pour une créance.

**Corps de la requête :**
```json
{
  "minAmount": 10.00,
  "maxAmount": 10000.00,
  "currency": "MAD",
  "paymentMethods": ["card", "wallet", "cash"]
}
```

## 🔄 Synchronisation Fatourati

### `POST /api/creances/bills/sync-fatourati`
Synchronise les créances avec Fatourati.

**Corps de la requête :**
```json
{
  "billIds": ["guid1", "guid2", "guid3"],
  "forceSync": false
}
```

**Réponse :**
```json
{
  "syncId": "sync-guid",
  "status": "InProgress",
  "totalBills": 3,
  "syncedBills": 0,
  "failedBills": 0,
  "startTime": "2025-09-08T10:30:00Z"
}
```

### `GET /api/creances/bills/sync-fatourati/{syncId}`
Récupère le statut de synchronisation.

**Réponse :**
```json
{
  "syncId": "sync-guid",
  "status": "Completed",
  "totalBills": 3,
  "syncedBills": 3,
  "failedBills": 0,
  "startTime": "2025-09-08T10:30:00Z",
  "endTime": "2025-09-08T10:32:00Z",
  "errors": []
}
```

## 📊 Statistiques et Rapports

### `GET /api/creances/bills/statistics`
Récupère les statistiques des créances.

**Paramètres :**
```
period? : string  # Période (today, week, month, year)
billerId? : guid  # Filtre par créancier
```

**Réponse :**
```json
{
  "period": "month",
  "totalBills": 1500,
  "activeBills": 1200,
  "inactiveBills": 300,
  "billsByCategory": [
    {"category": "Utilities", "count": 500},
    {"category": "Taxes", "count": 400},
    {"category": "Services", "count": 300}
  ],
  "billsByStatus": [
    {"status": "Active", "count": 1200},
    {"status": "Inactive", "count": 300}
  ],
  "billsByPriority": [
    {"priority": "High", "count": 200},
    {"priority": "Normal", "count": 1000},
    {"priority": "Low", "count": 300}
  ]
}
```

## 📈 Import/Export

### `POST /api/creances/bills/import`
Importe des créances depuis un fichier Excel.

**Corps de la requête :**
```multipart/form-data
file: [Excel file]
billerId: guid
```

**Réponse :**
```json
{
  "importId": "import-guid",
  "status": "Completed",
  "totalRows": 100,
  "importedRows": 95,
  "failedRows": 5,
  "errors": [
    {
      "row": 10,
      "error": "Invalid reference format"
    }
  ]
}
```

### `GET /api/creances/bills/export`
Exporte les créances vers un fichier Excel.

**Paramètres :**
```
format? : string  # Format d'export (excel, csv)
billerId? : guid  # Filtre par créancier
startDate? : datetime  # Date de début
endDate? : datetime  # Date de fin
```

**Réponse :**
```json
{
  "downloadUrl": "/api/creances/bills/export/download/abc123",
  "fileName": "creances-2025-09-08.xlsx",
  "fileSize": 1024000,
  "expiresAt": "2025-09-08T11:30:00Z"
}
```

## ⚠️ Codes d'Erreur

| Code | Message | Description |
|------|---------|-------------|
| 400 | Bad Request | Données invalides |
| 401 | Unauthorized | Token manquant ou invalide |
| 403 | Forbidden | Permissions insuffisantes |
| 404 | Not Found | Créance non trouvée |
| 409 | Conflict | Conflit de données |
| 500 | Internal Server Error | Erreur serveur interne |

## 🔄 Pagination

Tous les endpoints de liste supportent la pagination :
```
?page=1&pageSize=20&sortBy=creationTime&sortOrder=desc
```

## 🎯 Exemples d'Utilisation

### **Création d'une créance**
```bash
curl -X POST http://localhost:44360/api/creances/bills \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "billerId": "guid",
    "reference": "CRE-2025-001",
    "name": "Facture Electricité",
    "description": "Facture mensuelle",
    "category": "Utilities",
    "currency": "MAD",
    "priority": "Normal",
    "status": "Active",
    "isActive": true
  }'
```

### **Liste des créances**
```bash
curl -X GET "http://localhost:44360/api/creances/bills?page=1&pageSize=10&status=Active" \
  -H "Authorization: Bearer <token>"
```

### **Synchronisation avec Fatourati**
```bash
curl -X POST http://localhost:44360/api/creances/bills/sync-fatourati \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "billIds": ["guid1", "guid2"],
    "forceSync": false
  }'
```

### **Health Check**
```bash
curl -X GET http://localhost:44360/api/creances/health
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Couverture API** : 100% des endpoints documentés  
**👥 Public cible** : Développeurs, Intégrateurs, Utilisateurs métier
