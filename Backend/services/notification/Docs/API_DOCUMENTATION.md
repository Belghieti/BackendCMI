# 📋 Documentation API - Notification Service

## 🔗 Base URL
- **Développement** : `http://localhost:44400`
- **Production** : `http://api.cmibills.ma:44400`
- **Swagger UI** : `http://localhost:44400/swagger`

## 🔐 Authentification

Toutes les API nécessitent un token JWT valide dans le header Authorization :
```http
Authorization: Bearer <your-jwt-token>
```

## 📚 Endpoints Principaux

### **Health Check**

#### `GET /api/notification/health`
Vérifie l'état de santé du service et ses dépendances.

**Réponse :**
```json
{
  "status": "healthy",
  "service": "NotificationService",
  "timestamp": "2025-09-08T10:30:00Z",
  "dependencies": {
    "database": "connected",
    "notification_providers": "connected"
  }
}
```

### **Demo Endpoints**

#### `GET /api/notification/demo/hello`
Endpoint de démonstration retournant un message simple.

**Réponse :**
```json
"Hello World!"
```

#### `GET /api/notification/demo/hello-authorized`
Endpoint de démonstration avec authentification requise.

**Headers requis :**
```http
Authorization: Bearer <jwt-token>
```

**Réponse :**
```json
"Hello World (Authorized)!"
```

## 📧 Gestion des Notifications

### `GET /api/notification/notifications`
Récupère la liste paginée des notifications.

**Paramètres de requête :**
```
page? : int  # Numéro de page (défaut: 1)
pageSize? : int  # Taille de page (défaut: 10)
filterText? : string  # Recherche textuelle
userId? : guid  # Filtre par utilisateur
type? : string  # Filtre par type de notification
status? : string  # Filtre par statut
channel? : string  # Filtre par canal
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
      "type": "payment_confirmation",
      "title": "Paiement confirmé",
      "message": "Votre paiement de 100.00 MAD a été confirmé",
      "channel": "email",
      "status": "sent",
      "priority": "normal",
      "scheduledAt": "2025-09-08T10:30:00Z",
      "sentAt": "2025-09-08T10:30:05Z",
      "readAt": null,
      "metadata": {
        "paymentId": "PAY_123456",
        "amount": 100.00,
        "currency": "MAD"
      }
    }
  ],
  "totalCount": 1000,
  "pageSize": 10,
  "currentPage": 1
}
```

### `GET /api/notification/notifications/{id}`
Récupère les détails d'une notification spécifique.

**Paramètres :**
```
id : guid  # ID de la notification
```

**Réponse :**
```json
{
  "id": "guid",
  "userId": "guid",
  "userName": "John Doe",
  "type": "payment_confirmation",
  "title": "Paiement confirmé",
  "message": "Votre paiement de 100.00 MAD a été confirmé",
  "channel": "email",
  "status": "sent",
  "priority": "normal",
  "scheduledAt": "2025-09-08T10:30:00Z",
  "sentAt": "2025-09-08T10:30:05Z",
  "readAt": null,
  "metadata": {
    "paymentId": "PAY_123456",
    "amount": 100.00,
    "currency": "MAD"
  },
  "attachments": [],
  "retryCount": 0,
  "errorMessage": null
}
```

### `POST /api/notification/notifications`
Envoie une nouvelle notification.

**Corps de la requête :**
```json
{
  "userId": "guid",
  "type": "payment_confirmation",
  "title": "Paiement confirmé",
  "message": "Votre paiement de 100.00 MAD a été confirmé",
  "channel": "email",
  "priority": "normal",
  "scheduledAt": "2025-09-08T10:30:00Z",
  "metadata": {
    "paymentId": "PAY_123456",
    "amount": 100.00,
    "currency": "MAD"
  },
  "attachments": []
}
```

**Réponse :**
```json
{
  "id": "guid",
  "status": "queued",
  "scheduledAt": "2025-09-08T10:30:00Z",
  "estimatedDelivery": "2025-09-08T10:30:05Z"
}
```

### `POST /api/notification/notifications/bulk`
Envoie plusieurs notifications en lot.

**Corps de la requête :**
```json
{
  "notifications": [
    {
      "userId": "guid1",
      "type": "payment_confirmation",
      "title": "Paiement confirmé",
      "message": "Votre paiement a été confirmé",
      "channel": "email"
    },
    {
      "userId": "guid2",
      "type": "payment_confirmation",
      "title": "Paiement confirmé",
      "message": "Votre paiement a été confirmé",
      "channel": "sms"
    }
  ]
}
```

## 📋 Gestion des Templates

### `GET /api/notification/templates`
Récupère la liste des templates de notifications.

**Paramètres de requête :**
```
page? : int  # Numéro de page
pageSize? : int  # Taille de page
type? : string  # Filtre par type
channel? : string  # Filtre par canal
isActive? : boolean  # Filtre par statut actif
```

**Réponse :**
```json
{
  "items": [
    {
      "id": "guid",
      "name": "Payment Confirmation Email",
      "type": "payment_confirmation",
      "channel": "email",
      "subject": "Paiement confirmé - {{amount}} {{currency}}",
      "body": "Bonjour {{userName}},\n\nVotre paiement de {{amount}} {{currency}} a été confirmé.\n\nDétails du paiement:\n- ID: {{paymentId}}\n- Date: {{paymentDate}}\n\nCordialement,\nL'équipe CMI Bills",
      "variables": ["userName", "amount", "currency", "paymentId", "paymentDate"],
      "isActive": true,
      "createdAt": "2025-09-08T10:30:00Z",
      "updatedAt": "2025-09-08T10:30:00Z"
    }
  ],
  "totalCount": 50,
  "pageSize": 10,
  "currentPage": 1
}
```

### `POST /api/notification/templates`
Crée un nouveau template.

**Corps de la requête :**
```json
{
  "name": "Nouveau Template",
  "type": "payment_confirmation",
  "channel": "email",
  "subject": "Sujet du template",
  "body": "Corps du template avec {{variables}}",
  "variables": ["variable1", "variable2"],
  "isActive": true
}
```

### `PUT /api/notification/templates/{id}`
Met à jour un template existant.

**Corps de la requête :**
```json
{
  "name": "Template Modifié",
  "subject": "Nouveau sujet",
  "body": "Nouveau corps avec {{variables}}",
  "isActive": true
}
```

## 👤 Gestion des Préférences Utilisateur

### `GET /api/notification/preferences/{userId}`
Récupère les préférences de notification d'un utilisateur.

**Paramètres :**
```
userId : guid  # ID de l'utilisateur
```

**Réponse :**
```json
{
  "userId": "guid",
  "userName": "John Doe",
  "preferences": {
    "email": {
      "enabled": true,
      "types": ["payment_confirmation", "system_alerts"],
      "frequency": "immediate"
    },
    "sms": {
      "enabled": true,
      "types": ["payment_confirmation", "security_alerts"],
      "frequency": "immediate"
    },
    "push": {
      "enabled": false,
      "types": [],
      "frequency": "daily"
    },
    "inApp": {
      "enabled": true,
      "types": ["all"],
      "frequency": "immediate"
    }
  },
  "quietHours": {
    "enabled": true,
    "startTime": "22:00",
    "endTime": "08:00",
    "timezone": "Africa/Casablanca"
  },
  "language": "fr",
  "updatedAt": "2025-09-08T10:30:00Z"
}
```

### `PUT /api/notification/preferences/{userId}`
Met à jour les préférences de notification d'un utilisateur.

**Corps de la requête :**
```json
{
  "preferences": {
    "email": {
      "enabled": true,
      "types": ["payment_confirmation", "system_alerts"],
      "frequency": "immediate"
    },
    "sms": {
      "enabled": false,
      "types": [],
      "frequency": "daily"
    }
  },
  "quietHours": {
    "enabled": true,
    "startTime": "22:00",
    "endTime": "08:00",
    "timezone": "Africa/Casablanca"
  },
  "language": "fr"
}
```

## 📊 Statistiques et Rapports

### `GET /api/notification/statistics`
Récupère les statistiques des notifications.

**Paramètres :**
```
period? : string  # Période (today, week, month, year)
userId? : guid  # Filtre par utilisateur
type? : string  # Filtre par type
channel? : string  # Filtre par canal
```

**Réponse :**
```json
{
  "period": "month",
  "totalSent": 15000,
  "totalDelivered": 14850,
  "totalFailed": 150,
  "deliveryRate": 99.0,
  "byType": [
    {"type": "payment_confirmation", "count": 8000, "deliveryRate": 99.5},
    {"type": "system_alerts", "count": 2000, "deliveryRate": 98.0},
    {"type": "marketing", "count": 5000, "deliveryRate": 99.2}
  ],
  "byChannel": [
    {"channel": "email", "count": 10000, "deliveryRate": 99.1},
    {"channel": "sms", "count": 3000, "deliveryRate": 98.5},
    {"channel": "push", "count": 2000, "deliveryRate": 99.8}
  ],
  "byHour": [
    {"hour": 9, "count": 1200},
    {"hour": 10, "count": 1500},
    {"hour": 11, "count": 1800}
  ]
}
```

### `GET /api/notification/reports/delivery`
Génère un rapport de livraison.

**Paramètres :**
```
startDate? : datetime  # Date de début
endDate? : datetime  # Date de fin
format? : string  # Format (json, csv, pdf)
```

**Réponse :**
```json
{
  "reportId": "guid",
  "period": {
    "startDate": "2025-09-01T00:00:00Z",
    "endDate": "2025-09-30T23:59:59Z"
  },
  "summary": {
    "totalSent": 50000,
    "totalDelivered": 49500,
    "totalFailed": 500,
    "deliveryRate": 99.0,
    "averageDeliveryTime": 2.5
  },
  "details": [
    {
      "date": "2025-09-01",
      "sent": 1500,
      "delivered": 1485,
      "failed": 15,
      "deliveryRate": 99.0
    }
  ]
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
| 422 | Unprocessable Entity | Données non conformes |
| 500 | Internal Server Error | Erreur serveur interne |

## 🔄 Pagination

Tous les endpoints de liste supportent la pagination :
```
?page=1&pageSize=20&sortBy=createdAt&sortOrder=desc
```

## 🎯 Exemples d'Utilisation

### **Envoi d'une notification**
```bash
curl -X POST http://localhost:44400/api/notification/notifications \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "guid",
    "type": "payment_confirmation",
    "title": "Paiement confirmé",
    "message": "Votre paiement de 100.00 MAD a été confirmé",
    "channel": "email",
    "priority": "normal"
  }'
```

### **Envoi en lot**
```bash
curl -X POST http://localhost:44400/api/notification/notifications/bulk \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" \
  -d '{
    "notifications": [
      {
        "userId": "guid1",
        "type": "payment_confirmation",
        "title": "Paiement confirmé",
        "message": "Votre paiement a été confirmé",
        "channel": "email"
      }
    ]
  }'
```

### **Récupération des préférences**
```bash
curl -X GET http://localhost:44400/api/notification/preferences/{userId} \
  -H "Authorization: Bearer <token>"
```

### **Health Check**
```bash
curl -X GET http://localhost:44400/api/notification/health
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**✅ Couverture API** : 100% des endpoints documentés  
**👥 Public cible** : Développeurs, Intégrateurs, Utilisateurs métier
