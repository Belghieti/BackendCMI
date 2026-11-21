---

# Guide d'Utilisation de l'API - Web Service Payment (Annulation, Mise à jour du statut, Dernière créance en attente)

Ce document présente les endpoints exposés par le service Payment (Annulation, Mise à jour du statut, Dernière créance en attente) pour intégration avec le Gateway Agrégateur. Chaque endpoint est documenté avec une description professionnelle, la structure des requêtes/réponses, et les champs détaillés.

---

## 1. Annulation d'un Paiement via push TPE

### Endpoint
*   **Méthode HTTP**: `POST`
*   **Endpoint**: `/api/payment/cancel`
*   **Format du corps (Body)**: `JSON`
*   **Headers Requis**:

    | Header | Description | Exemple |
    | :--- | :--- | :--- |
    | `Content-Type` | Spécifie que le corps de la requête est au format JSON. | `application/json` |
    | `Authorization` | Jeton d'accès obtenu à l'étape 1. | `Bearer ***REMOVED***` |
### Description
Permet à un partenaire agrégateur d'annuler une transaction de paiement en cours, identifiée par ses références. Cette opération est utilisée pour interrompre un paiement avant sa finalisation.

### Corps de la requête
```json
{
  "merchantCode": "string",
  "store": "string",
  "pdvCode": "string",
  "terminalId": "string",
  "cashierId": "string",
  "tokenRef": "string",
  "qrCode": "string",
  "serialNumber": "string",
  "orderId": "string",
  "creancierId": "string",
  "creanceId": "string"
}
```

| Champ         | Type   | Description                                 |
|-------------- |--------|---------------------------------------------|
| merchantCode  | string | Code du marchand                            |
| store         | string | Magasin/Agence                              |
| pdvCode       | string | Code du point de vente (PDV)                |
| terminalId    | string | Identifiant logique du terminal             |
| cashierId     | string | Identifiant de caisse                |
| tokenRef      | string | Token de paiement                           |
| qrCode        | string | QR code associé au token                    |
| serialNumber  | string | Numéro de série du terminal                 |
| orderId       | string | Numéro de commande                          |
| creancierId   | string | Code du créancier                           |
| creanceId     | string | Code de la créance                          |

### Réponse
```json
{
  "code": "string",
  "message": "string",
  "timestamp": "2025-09-10T12:00:00Z"
}
```

| Champ     | Type     | Description                                 |
|-----------|----------|---------------------------------------------|
| code      | string   | Code de résultat de l'opération             |
| message   | string   | Message associé à l'opération               |
| timestamp | datetime | Date et heure de traitement (UTC)           |

---

## 2. Notification du Statut d'un Paiement

### Endpoint
*   **Méthode HTTP**: `POST`
*   **Endpoint**: `/api/payment/notify-status`
*   **Format du corps (Body)**: `JSON`
*   **Headers Requis**:

    | Header | Description | Exemple |
    | :--- | :--- | :--- |
    | `Content-Type` | Spécifie que le corps de la requête est au format JSON. | `application/json` |
    | `Authorization` | Jeton d'accès obtenu à l'étape 1. | `Bearer ***REMOVED***` |

### Description
Elle permet de notifier le TPE sur le changement de statut de la transaction initié par ce dernier et payé par Multicanal.

### Corps de la requête
```json
{
  "paymentSystemLabel": "string",
  "fatouratiTransactionNumber": "string",
  "pdvCode": "string",
  "terminalId": "string",
  "serialNumber": "string",
  "tokenRef": "string",
  "totalAmount": 0,
  "clientFeesAmount": 0,
  "currency": "string",
  "transactionStatus": "string",
  "transactionDate": "string",
  "orderId": "string"
}
```

| Champ                      | Type     | Description                                      |
|----------------------------|----------|--------------------------------------------------|
| paymentSystemLabel         | string   | Libellé du système de paiement                   |
| fatouratiTransactionNumber | string   | Numéro de transaction Fatourati                  |
| pdvCode                    | string   | Code du point de vente (PDV)                     |
| terminalId                 | string   | Identifiant logique du terminal                  |
| serialNumber               | string   | Numéro de série du terminal                      |
| tokenRef                   | string   | Token de paiement                                |
| totalAmount                | decimal  | Montant total                                    |
| clientFeesAmount           | decimal? | Montant des frais client (optionnel)             |
| currency                   | string   | Devise (ISO 4217)                                |
| transactionStatus          | string   | Statut de la transaction                         |
| transactionDate            | string   | Date de la transaction (format ISO 8601)         |
| orderId                    | string   | Numéro de commande                               |

### Réponse
```json
{
  "code": "string",
  "message": "string",
  "timestamp": "2025-09-10T12:00:00Z"
}
```

| Champ     | Type     | Description                                 |
|-----------|----------|---------------------------------------------|
| code      | string   | Code de résultat de l'opération             |
| message   | string   | Message associé à l'opération               |
| timestamp | datetime | Date et heure de traitement (UTC)           |

---

## 3. Récupération de la Dernière Créance en Attente 

### Endpoint
*   **Endpoint**: `/api/payment/last-bill`
*   **Format du corps (Body)**: `JSON`
*   **Headers Requis**:

    | Header | Description | Exemple |
    | :--- | :--- | :--- |
    | `Content-Type` | Spécifie que le corps de la requête est au format JSON. | `application/json` |
    | `Authorization` | Jeton d'accès obtenu à l'étape 1. | `Bearer ***REMOVED***` |


### Description
Permet à l'agrégateur de récupérer la dernière créance disponible en attente de paiement  généré avec le mode TPE_PUSH pour un terminal donné.

### Corps de la requête
```json
{
  "pdvCode": "string",
  "terminalId": "string",
  "serialNumber": "string"
}
```

| Champ        | Type   | Description                         |
|--------------|--------|-------------------------------------|
| pdvCode      | string | Code du point de vente (PDV)        |
| terminalId   | string | Identifiant logique du terminal     |
| serialNumber | string | Numéro de série du terminal         |

### Réponse
```json
{
  "merchantLabel": "string",
  "merchantCode": "string",
  "store": "string",
  "pdvCode": "string",
  "terminalId": "string",
  "cashierId": "string",
  "tokenRef": "string",
  "qrCode": "string",
  "totalAmount": 0,
  "currency": "string",
  "serialNumber": "string",
  "paymentMethod": "string",
  "paymentMode": "string",
  "orderId": "string",
  "creancierId": "string",
  "creanceId": "string"
}
```

| Champ         | Type   | Description                                 |
|---------------|--------|---------------------------------------------|
| merchantLabel | string | Libellé du marchand (optionnel)             |
| merchantCode  | string | Code du marchand                            |
| store         | string | Magasin/Agence                              |
| pdvCode       | string | Code du point de vente (PDV)                |
| terminalId    | string | Identifiant logique du terminal             |
| cashierId     | string | Identifiant/Numéro de caisse (optionnel)    |
| tokenRef      | string | Token de paiement                           |
| qrCode        | string | QR code associé au token (optionnel)        |
| totalAmount   | number | Montant total                               |
| currency      | string | Devise (ISO 4217)                           |
| serialNumber  | string | Numéro de série du terminal (optionnel)     |
| paymentMethod | string | Méthode de paiement (optionnel)             |
| paymentMode   | string | Mode de paiement (optionnel)                |
| orderId       | string | Numéro de commande                          |
| creancierId   | string | Code du créancier                           |
| creanceId     | string | Code de la créance                          |

---
