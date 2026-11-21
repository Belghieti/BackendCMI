# 📋 Documentation API - Merchant Configuration Service

## 🔗 Base URL
- **Développement** : `http://localhost:44390`
- **Production** : `http://api.cmibills.ma:44390`
- **Swagger UI** : `http://localhost:44390/swagger`

## 🔐 Authentification

Toutes les API nécessitent un token JWT valide dans le header Authorization :
```http
Authorization: Bearer <your-jwt-token>
```

## 📚 Endpoints Principaux

### **Health Check**

#### `GET /api/merchant-configuration/health`
Vérifie l'état de santé du service et ses dépendances.

**Réponse :**
```json
{
  "status": "healthy",
  "service": "MerchantConfigurationService",
  "timestamp": "2025-09-08T10:30:00Z",
  "dependencies": {
    "database": "connected",
    "grpc_services": "connected"
  }
}
```

### **Demo Endpoints**

#### `GET /api/merchant-configuration/demo/hello`
Endpoint de démonstration retournant un message simple.

**Réponse :**
```json
"Hello World!"
```

#### `GET /api/merchant-configuration/demo/hello-authorized`
Endpoint de démonstration avec authentification requise.

**Headers requis :**
```http
Authorization: Bearer <jwt-token>
```

**Réponse :**
```json
"Hello World (Authorized)!"
```

## 🏪 Gestion des Acteurs

### `GET /api/merchant-configuration/actors`
Récupère la liste paginée des acteurs.

**Paramètres de requête :**
```
page? : int  # Numéro de page (défaut: 1)
pageSize? : int  # Taille de page (défaut: 10)
filterText? : string  # Recherche textuelle
name? : string  # Filtre par nom
actorTypeId? : guid  # Filtre par type d'acteur
isActive? : boolean  # Filtre par statut actif
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "name": "Merchant ABC",
      "code": "MERCHANT_ABC",
      "description": "Description du marchand",
      "actorTypeId": "guid",
      "actorTypeName": "Merchant",
      "isActive": true,
      "creationTime": "2025-09-08T10:30:00Z",
      "lastModificationTime": "2025-09-08T10:30:00Z"
    }
  ],
  "totalCount": 100,
  "pageSize": 10,
  "currentPage": 1
}
```

### `GET /api/merchant-configuration/actors/{id}`
Récupère les détails d'un acteur spécifique.

**Paramètres :**
```
id : guid  # ID de l'acteur
```

**Réponse :**
```json
{
  "id": "guid",
  "name": "Merchant ABC",
  "code": "MERCHANT_ABC",
  "description": "Description du marchand",
  "actorTypeId": "guid",
  "actorTypeName": "Merchant",
  "isActive": true,
  "creationTime": "2025-09-08T10:30:00Z",
  "lastModificationTime": "2025-09-08T10:30:00Z"
}
```

### `POST /api/merchant-configuration/actors`
Crée un nouvel acteur.

**Corps de la requête :**
```json
{
  "name": "Nouveau Marchand",
  "code": "NEW_MERCHANT",
  "description": "Description du nouveau marchand",
  "actorTypeId": "guid",
  "isActive": true
}
```

### `PUT /api/merchant-configuration/actors/{id}`
Met à jour un acteur existant.

**Corps de la requête :**
```json
{
  "name": "Marchand Modifié",
  "description": "Description mise à jour",
  "isActive": true
}
```

### `DELETE /api/merchant-configuration/actors/{id}`
Supprime un acteur.

## 🏢 Gestion des Billers (Créanciers)

### `GET /api/merchant-configuration/billers`
Récupère la liste des créanciers.

**Paramètres de requête :**
```
page? : int  # Numéro de page
pageSize? : int  # Taille de page
filterText? : string  # Recherche textuelle
actorId? : guid  # Filtre par acteur
businessType? : string  # Filtre par type de business
isActive? : boolean  # Filtre par statut actif
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "actorId": "guid",
      "actorName": "Merchant ABC",
      "businessType": "Retail",
      "vatNumber": "123456789",
      "bankAccountNumber": "1234567890",
      "bankName": "Bank ABC",
      "iban": "MA123456789012345678901234",
      "swift": "ABCAMAMC",
      "creditLimit": 100000.00,
      "currentBalance": 50000.00,
      "paymentTerms": 30,
      "contractStartDate": "2025-01-01T00:00:00Z",
      "contractEndDate": "2025-12-31T23:59:59Z",
      "commissionRate": 2.5,
      "riskLevel": "Medium",
      "kycStatus": "Verified",
      "fatouratiId": "FAT123456",
      "lastSyncDate": "2025-09-08T10:30:00Z"
    }
  ],
  "totalCount": 50,
  "pageSize": 10,
  "currentPage": 1
}
```

### `POST /api/merchant-configuration/billers`
Crée un nouveau créancier.

**Corps de la requête :**
```json
{
  "actorId": "guid",
  "businessType": "Retail",
  "vatNumber": "123456789",
  "bankAccountNumber": "1234567890",
  "bankName": "Bank ABC",
  "iban": "MA123456789012345678901234",
  "swift": "ABCAMAMC",
  "creditLimit": 100000.00,
  "paymentTerms": 30,
  "contractStartDate": "2025-01-01T00:00:00Z",
  "contractEndDate": "2025-12-31T23:59:59Z",
  "commissionRate": 2.5,
  "riskLevel": "Medium",
  "kycStatus": "Verified"
}
```

## 🏪 Gestion des Terminaux

### `GET /api/merchant-configuration/terminal-brands`
Récupère la liste des marques de terminaux.

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "name": "Ingenico",
      "manufacturer": "Ingenico Group",
      "country": "France",
      "supportEmail": "support@ingenico.com",
      "supportPhone": "+33123456789",
      "certificationLevel": "PCI-DSS",
      "warrantyPeriod": 24
    }
  ],
  "totalCount": 10,
  "pageSize": 10,
  "currentPage": 1
}
```

### `GET /api/merchant-configuration/terminal-models`
Récupère la liste des modèles de terminaux.

**Paramètres de requête :**
```
terminalBrandId? : guid  # Filtre par marque
category? : string  # Filtre par catégorie
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "terminalBrandId": "guid",
      "brandName": "Ingenico",
      "modelName": "iCT250",
      "modelNumber": "ICT250-001",
      "releaseDate": "2023-01-01T00:00:00Z",
      "endOfLifeDate": "2028-12-31T23:59:59Z",
      "dimensions": "200x100x50mm",
      "weight": 1.5,
      "displaySize": "5.5 inch",
      "displayType": "Touch",
      "keypadType": "Physical",
      "connectivityOptions": ["WiFi", "Ethernet", "4G"],
      "powerConsumption": "15W",
      "operatingTemperature": "-10°C to +50°C",
      "storageTemperature": "-20°C to +70°C",
      "humidity": "10% to 90%",
      "certifications": ["PCI-DSS", "EMV", "CE"]
    }
  ],
  "totalCount": 25,
  "pageSize": 10,
  "currentPage": 1
}
```

## 🏪 Gestion des Points de Vente

### `GET /api/merchant-configuration/points-of-services`
Récupère la liste des points de vente.

**Paramètres de requête :**
```
page? : int  # Numéro de page
pageSize? : int  # Taille de page
filterText? : string  # Recherche textuelle
pdvTypeId? : guid  # Filtre par type de PDV
operatorId? : guid  # Filtre par opérateur
isActive? : boolean  # Filtre par statut actif
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "name": "PDV Centre Ville",
      "code": "PDV_CENTRE_001",
      "description": "Point de vente centre ville",
      "pdvTypeId": "guid",
      "pdvTypeName": "Boutique",
      "operatorId": "guid",
      "operatorName": "Operator ABC",
      "operatingHours": "09:00-18:00",
      "timezone": "Africa/Casablanca",
      "maxDailyLimit": 50000.00,
      "maxMonthlyLimit": 1000000.00,
      "currentDailyVolume": 25000.00,
      "currentMonthlyVolume": 500000.00,
      "latitude": 33.5731,
      "longitude": -7.5898,
      "geofenceRadius": 100,
      "maintenanceSchedule": "Monthly",
      "lastMaintenanceDate": "2025-08-01T00:00:00Z",
      "nextMaintenanceDate": "2025-09-01T00:00:00Z",
      "isActive": true
    }
  ],
  "totalCount": 200,
  "pageSize": 10,
  "currentPage": 1
}
```

## ⚙️ Configuration TPE

### `GET /api/merchant-configuration/demo/tpe-config`
Récupère la configuration TPE complète.

**Réponse :**
```json
{
  "tpeConfiguration": {
    "version": "1.0.0",
    "lastUpdated": "2025-09-08T10:30:00Z",
    "terminals": [
      {
        "id": "TERMINAL_001",
        "model": "iCT250",
        "brand": "Ingenico",
        "status": "active",
        "configuration": {
          "merchantId": "MERCHANT_ABC",
          "terminalId": "TERMINAL_001",
          "currency": "MAD",
          "language": "fr",
          "timeout": 30,
          "maxAmount": 50000.00,
          "minAmount": 1.00
        }
      }
    ],
    "paymentMethods": [
      {
        "type": "card",
        "enabled": true,
        "configuration": {
          "chipEnabled": true,
          "contactlessEnabled": true,
          "nfcEnabled": true
        }
      },
      {
        "type": "qr_code",
        "enabled": true,
        "configuration": {
          "provider": "fatourati",
          "timeout": 60
        }
      }
    ]
  }
}
```

### `PUT /api/merchant-configuration/demo/tpe-config`
Met à jour la configuration TPE.

**Corps de la requête :**
```json
{
  "tpeConfiguration": {
    "version": "1.0.1",
    "terminals": [
      {
        "id": "TERMINAL_001",
        "model": "iCT250",
        "brand": "Ingenico",
        "status": "active",
        "configuration": {
          "merchantId": "MERCHANT_ABC",
          "terminalId": "TERMINAL_001",
          "currency": "MAD",
          "language": "fr",
          "timeout": 30,
          "maxAmount": 75000.00,
          "minAmount": 1.00
        }
      }
    ]
  }
}
```

### `GET /api/merchant-configuration/demo/diagnostic`
Diagnostic du système TPE.

**Réponse :**
```json
{
  "status": "operational",
  "resourcePath": "/app/Resources/tpe_payment_config_mock.json",
  "fileExists": true,
  "serverTime": "2025-09-08T10:30:00Z",
  "machineName": "merchant-config-server",
  "fileSize": 2048,
  "message": "🔍 Diagnostic du système TPE Configuration"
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

### **Création d'un acteur**
```bash
curl -X POST http://localhost:44390/api/merchant-configuration/actors \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Nouveau Marchand",
    "code": "NEW_MERCHANT",
    "description": "Description du nouveau marchand",
    "actorTypeId": "guid",
    "isActive": true
  }'
```

### **Récupération de la configuration TPE**
```bash
curl -X GET http://localhost:44390/api/merchant-configuration/demo/tpe-config
```

### **Diagnostic du système**
```bash
curl -X GET http://localhost:44390/api/merchant-configuration/demo/diagnostic
```

### **Health Check**
```bash
curl -X GET http://localhost:44390/api/merchant-configuration/health
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Couverture API** : 100% des endpoints documentés  
**👥 Public cible** : Développeurs, Intégrateurs, Utilisateurs métier
