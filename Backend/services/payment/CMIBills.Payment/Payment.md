
---

# Livrable : Guide d'Utilisation de l'API - Initiation de Paiement

### Objectif

Ce document fournit un guide complet pour utiliser le point d'API (`endpoint`) d'initiation de paiement. Il détaille le processus d'authentification requis, la structure des requêtes et des réponses, et fournit des exemples concrets pour les scénarios de test.

---

### 1. Authentification (OAuth 2.0)

Toutes les requêtes à l'API doivent être authentifiées à l'aide d'un jeton d'accès (Access Token). Notre API utilise le flux **OAuth 2.0 Client Credentials**. Le processus se déroule en deux étapes :

#### Étape 1 : Obtenir un Jeton d'Accès

Pour obtenir un jeton, vous devez envoyer une requête `POST` au serveur d'authentification avec vos identifiants client.

*   **Méthode HTTP**: `POST`
*   **Endpoint**: `{{authUrl}}/connect/token`
*   **Header**: `Content-Type: application/x-www-form-urlencoded`
*   **Corps (Body)**:
    *   `grant_type`: `client_credentials`
    *   `client_id`: `VOTRE_CLIENT_ID`
    *   `client_secret`: `VOTRE_CLIENT_SECRET`
    *   `scope`: `CmiPayment`

**Réponse Attendue :**
Le serveur répondra avec un jeton d'accès et sa durée de validité.
```json
{
  "access_token": "***REMOVED***",
  "expires_in": 3600,
  "token_type": "Bearer"
}
```
**Vous devez stocker la valeur de `access_token` pour l'utiliser dans les appels API suivants.**

#### Étape 2 : Appeler l'API de Paiement avec le Jeton

Chaque requête à l'API de paiement doit inclure le jeton d'accès dans le header `Authorization`.

---

### 2. Informations Générales sur l'API de Paiement

*   **Méthode HTTP**: `POST`
*   **Endpoint**: `/api/payment/initiate`
*   **Format du corps (Body)**: `JSON`
*   **Headers Requis**:
    | Header | Description | Exemple |
    | :--- | :--- | :--- |
    | `Content-Type` | Spécifie que le corps de la requête est au format JSON. | `application/json` |
    | `Authorization` | Jeton d'accès obtenu à l'étape 1. | `Bearer ***REMOVED***` |

---

### 3. Description de la Requête d'Initiation

Pour initier un paiement, envoyez une requête `POST` avec le corps JSON suivant :

**Structure de la requête :**
```json
{
  "merchantCode": "string",
  "store": "string",
  "pdvCode": "string",
  "terminalId": "string",
  "cashierId": "string",
  "tokenRef": "string",
  "qrCode": "string",
  "totalAmount": 123.45,
  "currency": "string",
  "serialNumber": "string",
  "paymentMethod": "string",
  "paymentMode": "string",
  "orderId": "string",
  "creancierId": "string",
  "creanceId": "string"
}
```

**Détail des champs :**

| Champ | Type | Description |
| :--- | :--- | :--- | :--- |
| `merchantCode` | string | Code du marchand. |
| `store` | string | Magasin/Agence. |
| `pdvCode` | string | Code du point de vente (PDV) du TPE. |
| `terminalId` | string | Identifiant logique du terminal. |
| `cashierId` | string | Identifiant/Numéro de caisse. |
| `tokenRef` | string | Token de paiement. |
| `qrCode` | string | QR code associé au token. |
| `totalAmount` | number | Montant total. |
| `currency` | string | Devise (ISO 4217). |
| `serialNumber` | string | Numéro de série du terminal. |
| `paymentMethod` | string | Méthode de paiement. |
| `paymentMode` | string | Mode de paiement. |
| `orderId` | string | Numéro de commande. |
| `creancierId` | string | Code du créancier. |
| `creanceId` | string | Code de la créance. |

---

### 4. Description de la Réponse

Après une initiation réussie, l'API répondra avec le JSON suivant :

**Structure de la réponse :**
```json
{
  "paymentReference": "string",
  "requiresMethodSelection": boolean
}
```

**Détail des champs :**

| Champ | Type | Description |
| :--- | :--- | :--- |
| `paymentReference` | string | L'identifiant de paiement généré par notre système. |
| `requiresMethodSelection` | boolean | Indique le comportement attendu sur le TPE :<br> - `false`: Le paiement est poussé directement.<br> - `true`: Le TPE doit d'abord afficher un écran de sélection de méthode de paiement. |

---

### 5. Scénarios de Test avec IDs de Terminaux

Pour vos tests, veuillez utiliser les `terminalId` suivants. **N'oubliez pas de remplacer `VOTRE_TOKEN_ICI` par un jeton d'accès valide.**

#### Scénario 1 : Terminal avec une seule méthode de paiement (Paiement direct)

**Exemple de requête `curl`:**
```bash
curl --location --request POST 'http://105.155.254.78:14777/api/payment/initiate' \
--header 'Content-Type: application/json' \
--header 'Authorization: Bearer VOTRE_TOKEN_ICI' \
--data-raw '{
  "merchantCode": "987",
  "store": "820",
  "pdvCode": "",
  "terminalId": "91009108",
  "cashierId": "",
  "tokenRef": "4440030000533",
  "qrCode": "",
  "totalAmount": 5000,
  "currency": "504",
  "serialNumber": "",
  "paymentMethod": "",
  "paymentMode": "TPE_PUSH",
  "orderId": "",
  "creancierId": "9999",
  "creanceId": "06"
}'
```

**Réponse attendue (`requiresMethodSelection: false`):**
```json
{
  "paymentReference": "PRef_aBCdEfGhIjK12345",
  "requiresMethodSelection": false
}
```
**Comportement :** Le TPE recevra directement la notification pour procéder au paiement.

#### Scénario 2 : Terminal avec plusieurs méthodes de paiement (Sélection requise)

**Exemple de requête `curl`:**
```bash
curl --location --request POST 'http://105.155.254.78:14777/api/payment/initiate' \
--header 'Content-Type: application/json' \
--header 'Authorization: Bearer VOTRE_TOKEN_ICI' \
--data-raw '{
  "merchantCode": "987",
  "store": "820",
  "pdvCode": "",
  "terminalId": "91009109",
  "cashierId": "",
  "tokenRef": "4440030000533",
  "qrCode": "",
  "totalAmount": 5000,
  "currency": "504",
  "serialNumber": "",
  "paymentMethod": "",
  "paymentMode": "TPE_PUSH",
  "orderId": "",
  "creancierId": "9999",
  "creanceId": "06"
}'
```

**Réponse attendue (`requiresMethodSelection: true`):**
```json
{
  "paymentReference": "PRef_LmNoPqRsTuV67890",
  "requiresMethodSelection": true
}
```
**Comportement :** Le TPE recevra une notification lui demandant d'afficher l'écran de sélection de la méthode de paiement.

---
