### Payment API (Minimal)

Base path: `/api/payment`

### Initiate Payment

- **Route**: `POST /api/payment/initiate`
- **Purpose**: Start a payment.
- **Request**:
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
- **Response**:
```json
{
  "paymentReference": "string",
  "requiresMethodSelection": false
}
```
- **Behavior**:
  - If the terminal has a single enabled method (currently only method code "1" supported):
    - Calls Fatourati `getImpayes`.
    - Pushes a payment payload to the TPE (see Data Push).
    - Marks payment as "pushed, waiting app2app".
  - If multiple methods are enabled:
    - Marks payment as "waiting method selection".
    - Pushes a method selection payload to the TPE (see Data Push).

### Get Payment Details (after method selection)

- **Route**: `GET /api/payment/{reference}/details/{methodCode}`
- **Purpose**: After the TPE selects a method in a multi-method scenario, fetch details to proceed.
- **Response** (Fatourati `getImpayes` passthrough, simplified):
```json
{
  "codeRetour": "000",
  "msg": "string",
  "montantTotalTTC": 123.45,
  "codeDevise": "504",
  "nbreCreances": 2,
  "impayesParams": [
    { "idArticle": "string", "description": "string", "dateFacture": "YYYYMMDD", "prixTTC": 100.00, "typeArticle": 0 }
  ],
  "globalParams": [
    { "libelle": "string", "nomChamp": "string", "valeurChamp": "string" }
  ],
  "refTxFatourati": "string",
  "dateServeur": "YYYYMMDDhhmmss",
  "mac": "string"
}
```
- **Behavior**:
  - Validates `methodCode` (only "1" is currently supported).
  - Transitions payment to processing; calls Fatourati `getImpayes`.
  - Returns details to the TPE; if method is "1", marks as "pushed, waiting app2app".

### Confirm Payment

- **Route**: `POST /api/payment/confirm`
- **Purpose**: The TPE posts the final result after processing.
- **Request**:
```json
{
  "paymentRef": "string",
  "isSuccess": true,
  "failureReason": "string"
}
```
- **Response**:
```json
{
  "isSuccess": true,
  "code": "000",
  "message": "string",
  "paymentRef": "string"
}
```
- **Behavior**:
  - Finds local payment by `paymentRef`.
  - Calls Fatourati `setConfirmation` with the system reference.
  - Interprets `codeRetour` to mark local payment completed/failed.

### Data Push (Server → TPE)

- **Transport**: Notification service; target is the `terminalId` as `userId`.
- **When**:
  - On `initiate` with a single method: push payment payload.
  - On `initiate` with multiple methods: push method selection request.
- **Payment push payload** (`PushPaymentAsync`):
```json
{
  "payloadType": "PaymentPush",
  "payload": { /* Fatourati GetImpayesResponse */ }
}
```
- **Method selection payload** (`RequestPaymentMethodSelectionAsync`):
```json
{
  "payloadType": "MethodSelection",
  "payload": {
    "orderId": "string",
    "totalAmount": 123.45,
    "currency": "MAD"
  }
}
```

### Fatourati Communication

- **getImpayes**
  - Called during `initiate` (single-method) and `details` (multi-method).
  - Request (key fields we set): `ModeID` = `methodCode`, `RefTxSysPmt` = orderId.
  - Service adds: `AquereurID`, `TypeCanal`, `DateServeur`, `MAC` (per spec).
  - Response: returned to TPE (see response shape above).

- **setConfirmation**
  - Called during `confirm`.
  - Request (key fields we set): `RefTxSysPmt` = orderId.
  - Service adds: `AquereurID`, `TypeCanal`, `DateServeur`, `MAC`.
  - Response (simplified):
```json
{
  "codeRetour": "000",
  "msg": "string",
  "refTxSysPmt": "string",
  "montantTotalTTC": 123.45,
  "codeReconciliation": "string",
  "codeAutorisation": "string",
  "refReglement": "string",
  "codeDevise": "504",
  "params": [],
  "mac": "string",
  "dateServeur": "YYYYMMDDhhmmss"
}
```

### Notes

- Only method code "1" is supported today; others return a validation error.
- Per request, the "get status" flow/endpoint is intentionally omitted.


