# 📋 Documentation API - File Management Service

## 🔗 Base URL
- **Développement** : `http://localhost:44370`
- **Production** : `http://api.cmibills.ma:44370`
- **Swagger UI** : `http://localhost:44370/swagger`

## 🔐 Authentification

Toutes les API nécessitent un token JWT valide dans le header Authorization :
```http
Authorization: Bearer <your-jwt-token>
```

## 📚 Endpoints Principaux

### **Health Check**

#### `GET /api/file-management/health`
Vérifie l'état de santé du service et ses dépendances.

**Réponse :**
```json
{
  "status": "healthy",
  "service": "FileManagementService",
  "timestamp": "2025-09-08T10:30:00Z",
  "dependencies": {
    "database": "connected",
    "blob_storage": "connected"
  }
}
```

### **Demo Endpoints**

#### `GET /api/file-management/demo/hello`
Endpoint de démonstration retournant un message simple.

**Réponse :**
```json
"Hello World!"
```

#### `GET /api/file-management/demo/hello-authorized`
Endpoint de démonstration avec authentification requise.

**Headers requis :**
```http
Authorization: Bearer <jwt-token>
```

**Réponse :**
```json
"Hello World (Authorized)!"
```

## 📁 Gestion des Fichiers

### `GET /api/file-management/files`
Récupère la liste paginée des fichiers.

**Paramètres de requête :**
```
page? : int  # Numéro de page (défaut: 1)
pageSize? : int  # Taille de page (défaut: 10)
filterText? : string  # Recherche textuelle
fileName? : string  # Filtre par nom de fichier
fileType? : string  # Filtre par type de fichier
ownerId? : guid  # Filtre par propriétaire
isPublic? : boolean  # Filtre par visibilité
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "fileName": "document.pdf",
      "originalFileName": "Facture_2025.pdf",
      "fileType": "application/pdf",
      "fileSize": 1024000,
      "ownerId": "guid",
      "ownerName": "John Doe",
      "isPublic": false,
      "downloadCount": 5,
      "creationTime": "2025-09-08T10:30:00Z",
      "lastModificationTime": "2025-09-08T10:30:00Z",
      "metadata": {
        "description": "Facture mensuelle",
        "tags": ["facture", "2025"],
        "category": "billing"
      }
    }
  ],
  "totalCount": 100,
  "pageSize": 10,
  "currentPage": 1
}
```

### `GET /api/file-management/files/{id}`
Récupère les détails d'un fichier spécifique.

**Paramètres :**
```
id : guid  # ID du fichier
```

**Réponse :**
```json
{
  "id": "guid",
  "fileName": "document.pdf",
  "originalFileName": "Facture_2025.pdf",
  "fileType": "application/pdf",
  "fileSize": 1024000,
  "ownerId": "guid",
  "ownerName": "John Doe",
  "isPublic": false,
  "downloadCount": 5,
  "creationTime": "2025-09-08T10:30:00Z",
  "lastModificationTime": "2025-09-08T10:30:00Z",
  "metadata": {
    "description": "Facture mensuelle",
    "tags": ["facture", "2025"],
    "category": "billing"
  },
  "permissions": {
    "canRead": true,
    "canWrite": false,
    "canDelete": false,
    "canShare": true
  }
}
```

### `POST /api/file-management/files/upload`
Upload un nouveau fichier.

**Corps de la requête :**
```multipart/form-data
file: [File]  # Fichier à uploader
description?: string  # Description du fichier
tags?: string[]  # Tags associés
category?: string  # Catégorie du fichier
isPublic?: boolean  # Visibilité du fichier
```

**Réponse :**
```json
{
  "id": "guid",
  "fileName": "document.pdf",
  "originalFileName": "Facture_2025.pdf",
  "fileType": "application/pdf",
  "fileSize": 1024000,
  "uploadUrl": "/api/file-management/files/guid/download",
  "creationTime": "2025-09-08T10:30:00Z"
}
```

### `GET /api/file-management/files/{id}/download`
Télécharge un fichier.

**Paramètres :**
```
id : guid  # ID du fichier
```

**Réponse :**
```http
Content-Type: application/pdf
Content-Disposition: attachment; filename="Facture_2025.pdf"
Content-Length: 1024000

[Binary file content]
```

### `PUT /api/file-management/files/{id}`
Met à jour les métadonnées d'un fichier.

**Corps de la requête :**
```json
{
  "description": "Facture mensuelle mise à jour",
  "tags": ["facture", "2025", "mise-a-jour"],
  "category": "billing",
  "isPublic": false
}
```

### `DELETE /api/file-management/files/{id}`
Supprime un fichier.

## 🔗 Partage et Permissions

### `POST /api/file-management/files/{id}/share`
Partage un fichier avec d'autres utilisateurs.

**Corps de la requête :**
```json
{
  "userIds": ["guid1", "guid2"],
  "permissions": {
    "canRead": true,
    "canWrite": false,
    "canDelete": false
  },
  "expirationDate": "2025-12-31T23:59:59Z"
}
```

### `GET /api/file-management/files/{id}/permissions`
Récupère les permissions d'un fichier.

**Réponse :**
```json
{
  "fileId": "guid",
  "ownerId": "guid",
  "sharedWith": [
    {
      "userId": "guid",
      "userName": "Jane Doe",
      "permissions": {
        "canRead": true,
        "canWrite": false,
        "canDelete": false
      },
      "sharedAt": "2025-09-08T10:30:00Z",
      "expirationDate": "2025-12-31T23:59:59Z"
    }
  ]
}
```

## 📊 Statistiques et Rapports

### `GET /api/file-management/files/statistics`
Récupère les statistiques des fichiers.

**Paramètres :**
```
period? : string  # Période (today, week, month, year)
ownerId? : guid  # Filtre par propriétaire
```

**Réponse :**
```json
{
  "period": "month",
  "totalFiles": 1500,
  "totalSize": 1073741824,
  "filesByType": [
    {"type": "application/pdf", "count": 500},
    {"type": "image/jpeg", "count": 300},
    {"type": "text/plain", "count": 200}
  ],
  "filesByCategory": [
    {"category": "billing", "count": 400},
    {"category": "documents", "count": 300},
    {"category": "images", "count": 200}
  ],
  "topOwners": [
    {"ownerId": "guid", "ownerName": "John Doe", "fileCount": 100},
    {"ownerId": "guid2", "ownerName": "Jane Doe", "fileCount": 80}
  ]
}
```

## 🔍 Recherche et Filtrage

### `POST /api/file-management/files/search`
Recherche avancée dans les fichiers.

**Corps de la requête :**
```json
{
  "query": "facture 2025",
  "filters": {
    "fileTypes": ["application/pdf", "image/jpeg"],
    "categories": ["billing", "documents"],
    "dateRange": {
      "startDate": "2025-01-01T00:00:00Z",
      "endDate": "2025-12-31T23:59:59Z"
    },
    "fileSizeRange": {
      "minSize": 1024,
      "maxSize": 10485760
    }
  },
  "page": 1,
  "pageSize": 20,
  "sortBy": "creationTime",
  "sortOrder": "desc"
}
```

**Réponse :**
```json
{
  "items": [...],
  "totalCount": 50,
  "pageSize": 20,
  "currentPage": 1,
  "facets": {
    "fileTypes": [
      {"type": "application/pdf", "count": 30},
      {"type": "image/jpeg", "count": 20}
    ],
    "categories": [
      {"category": "billing", "count": 35},
      {"category": "documents", "count": 15}
    ]
  }
}
```

## ⚠️ Codes d'Erreur

| Code | Message | Description |
|------|---------|-------------|
| 400 | Bad Request | Données invalides |
| 401 | Unauthorized | Token manquant ou invalide |
| 403 | Forbidden | Permissions insuffisantes |
| 404 | Not Found | Fichier non trouvé |
| 409 | Conflict | Conflit de données |
| 413 | Payload Too Large | Fichier trop volumineux |
| 415 | Unsupported Media Type | Type de fichier non supporté |
| 500 | Internal Server Error | Erreur serveur interne |

## 🔄 Pagination

Tous les endpoints de liste supportent la pagination :
```
?page=1&pageSize=20&sortBy=creationTime&sortOrder=desc
```

## 🎯 Exemples d'Utilisation

### **Upload d'un fichier**
```bash
curl -X POST http://localhost:44370/api/file-management/files/upload \
  -H "Authorization: Bearer <token>" \
  -F "file=@document.pdf" \
  -F "description=Facture mensuelle" \
  -F "category=billing" \
  -F "isPublic=false"
```

### **Téléchargement d'un fichier**
```bash
curl -X GET "http://localhost:44370/api/file-management/files/{id}/download" \
  -H "Authorization: Bearer <token>" \
  -o "downloaded_file.pdf"
```

### **Recherche de fichiers**
```bash
curl -X POST http://localhost:44370/api/file-management/files/search \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "query": "facture",
    "filters": {
      "fileTypes": ["application/pdf"],
      "categories": ["billing"]
    }
  }'
```

### **Health Check**
```bash
curl -X GET http://localhost:44370/api/file-management/health
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Couverture API** : 100% des endpoints documentés  
**👥 Public cible** : Développeurs, Intégrateurs, Utilisateurs métier
