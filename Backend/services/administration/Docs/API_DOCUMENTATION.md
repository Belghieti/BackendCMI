# 📋 Documentation API - Administration Service

## 🔗 Base URL
- **Développement** : `http://localhost:44340`
- **Production** : `http://api.cmibills.ma:44340`
- **Swagger UI** : `http://localhost:44340/swagger`

## 🔐 Authentification

Toutes les API nécessitent un token JWT valide dans le header Authorization :
```http
Authorization: Bearer <your-jwt-token>
```

## 📚 Endpoints Principaux

### **Health Check**

#### `GET /api/administration/health`
Vérifie l'état de santé du service et ses dépendances.

**Réponse :**
```json
{
  "status": "healthy",
  "service": "AdministrationService",
  "timestamp": "2025-09-08T10:30:00Z",
  "dependencies": {
    "database": "connected",
    "keycloak": "connected",
    "elasticsearch": "connected"
  }
}
```

### **Demo Endpoints**

#### `GET /api/administration/demo/hello`
Endpoint de démonstration retournant un message simple.

**Réponse :**
```json
"Hello World!"
```

## 👥 Gestion des Utilisateurs

### `GET /api/administration/users`
Récupère la liste paginée des utilisateurs.

**Paramètres de requête :**
```
page? : int  # Numéro de page (défaut: 1)
pageSize? : int  # Taille de page (défaut: 10)
search? : string  # Recherche textuelle
role? : string  # Filtre par rôle
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "username": "john.doe",
      "email": "john.doe@cmibills.ma",
      "firstName": "John",
      "lastName": "Doe",
      "roles": ["admin", "user"],
      "isActive": true,
      "createdAt": "2025-09-08T10:30:00Z"
    }
  ],
  "totalCount": 100,
  "pageSize": 10,
  "currentPage": 1
}
```

### `POST /api/administration/users`
Crée un nouvel utilisateur.

**Corps de la requête :**
```json
{
  "username": "john.doe",
  "email": "john.doe@cmibills.ma",
  "firstName": "John",
  "lastName": "Doe",
  "password": "SecurePassword123!",
  "roles": ["admin"],
  "isActive": true
}
```

**Réponse :**
```json
{
  "id": "guid",
  "username": "john.doe",
  "email": "john.doe@cmibills.ma",
  "firstName": "John",
  "lastName": "Doe",
  "roles": ["admin"],
  "isActive": true,
  "createdAt": "2025-09-08T10:30:00Z"
}
```

### `PUT /api/administration/users/{id}`
Met à jour un utilisateur existant.

**Corps de la requête :**
```json
{
  "firstName": "John Updated",
  "lastName": "Doe Updated",
  "email": "john.updated@cmibills.ma",
  "roles": ["admin", "supervisor"],
  "isActive": true
}
```

### `DELETE /api/administration/users/{id}`
Supprime un utilisateur.

## 🔐 Gestion des Permissions

### `GET /api/administration/permissions`
Récupère toutes les permissions disponibles.

**Réponse :**
```json
{
  "permissions": [
    {
      "name": "AdministrationService.Users.Create",
      "displayName": "Créer des utilisateurs",
      "description": "Permission pour créer de nouveaux utilisateurs"
    },
    {
      "name": "AdministrationService.Users.Read",
      "displayName": "Lire les utilisateurs",
      "description": "Permission pour consulter les utilisateurs"
    }
  ]
}
```

### `GET /api/administration/roles`
Récupère tous les rôles avec leurs permissions.

**Réponse :**
```json
{
  "roles": [
    {
      "name": "admin",
      "displayName": "Administrateur",
      "permissions": [
        "AdministrationService.Users.Create",
        "AdministrationService.Users.Read",
        "AdministrationService.Users.Update",
        "AdministrationService.Users.Delete"
      ]
    }
  ]
}
```

## 🏢 Gestion des Référentiels

### **TPE (Terminaux de Paiement Électronique)**

#### `GET /api/administration/tpe`
Liste tous les TPE avec filtrage.

**Paramètres :**
```
serialNumber? : string  # Filtre par numéro de série
status? : string  # Filtre par statut (active, inactive)
creancierId? : string  # Filtre par créancier
```

#### `POST /api/administration/tpe`
Ajoute un nouveau TPE.

**Corps :**
```json
{
  "serialNumber": "TPE123456789",
  "model": "Ingenico iWL250",
  "creancierId": "guid",
  "pdvId": "guid",
  "isActive": true,
  "configuration": {
    "paymentMethods": ["card", "wallet"],
    "maxAmount": 10000
  }
}
```

### **PDV (Points de Vente)**

#### `GET /api/administration/pdv`
Liste les points de vente.

#### `POST /api/administration/pdv`
Crée un nouveau PDV.

**Corps :**
```json
{
  "code": "PDV001",
  "name": "Agence Principale Casablanca",
  "address": "123 Avenue Hassan II, Casablanca",
  "creancierId": "guid",
  "contactEmail": "agence@creancier.ma",
  "contactPhone": "+212522123456"
}
```

### **Créanciers**

#### `GET /api/administration/creanciers`
Liste tous les créanciers.

#### `POST /api/administration/creanciers`
Ajoute un nouveau créancier.

**Corps :**
```json
{
  "code": "CR001",
  "name": "Direction Générale des Impôts",
  "type": "government",
  "contactEmail": "contact@dgi.gov.ma",
  "contactPhone": "+212537123456",
  "isActive": true,
  "paymentMethods": ["card", "cash", "wallet"]
}
```

## 📊 Monitoring et Métriques

### `GET /metrics`
Endpoint Prometheus pour les métriques.

**Métriques disponibles :**
- `cmibills_hello_counter` : Compteur d'appels demo
- `http_requests_total` : Total des requêtes HTTP
- `http_request_duration_seconds` : Durée des requêtes
- `database_connections` : Connexions base de données

### `GET /api/administration/metrics`
Métriques customisées du service.

**Réponse :**
```json
{
  "helloCounter": 150,
  "activeUsers": 25,
  "tpeCount": 100,
  "pdvCount": 50,
  "creanciersCount": 20,
  "uptime": "5d 12h 30m"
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
| 500 | Internal Server Error | Erreur serveur interne |

## 🔄 Pagination

Tous les endpoints de liste supportent la pagination :
```
?page=1&pageSize=20&sortBy=name&sortOrder=asc
```

## 🎯 Exemples d'Utilisation

### **Création d'un utilisateur**
```bash
curl -X POST http://localhost:44340/api/administration/users \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "new.user",
    "email": "new.user@cmibills.ma",
    "firstName": "New",
    "lastName": "User",
    "password": "TempPassword123!",
    "roles": ["user"]
  }'
```

### **Liste des TPE**
```bash
curl -X GET "http://localhost:44340/api/administration/tpe?page=1&pageSize=10&status=active" \
  -H "Authorization: Bearer <token>"
```

### **Health Check**
```bash
curl -X GET http://localhost:44340/api/administration/health
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Couverture API** : 100% des endpoints documentés  
**👥 Public cible** : Développeurs, Intégrateurs
