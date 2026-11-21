# Transaction Cancellation API - Frontend Integration Guide

## Endpoints

### 1. Cancel from TPE History

```
POST /api/payment/cancel-from-tpe
Authorization: POSAuthorize (terminal token)
```

**Request Body** (`TpeCancelRequestDto`):
```json
{
  "paymentRef": "REF_xxxx-xxxx-xxxx",
  "cancellationReason": "Annulation demandee par le caissier"
}
```

**Response** (`PaymentConfirmationResultDto`):
```json
{
  "isSuccess": false,
  "code": "REQUIRES_MONETIQUE_CANCELLATION",
  "message": "La transaction necessite une annulation monetique.",
  "paymentRef": "REF_xxxx-xxxx-xxxx",
  "requiresTpeAction": true,
  "tpeAction": "CANCEL_MONETIQUE",
  "paymentStatus": "Void"
}
```

**TPE Flow**:
1. TPE sends cancellation request
2. Backend calls Fatourati annulation
3. **If CARD** and `tpeAction == "CANCEL_MONETIQUE"`: TPE must perform app2app monetique cancellation, then call `POST /api/payment/confirm-a2a-cancellation`
4. **If non-CARD**: cancellation is complete (`paymentStatus: "Canceled"`)
5. **If `code == "PENDING"`**: async processing, poll `GET /api/payment/{reference}/status`

---

### 2. Cancel from Backoffice

```
POST /api/payment/cancel-from-backoffice
Authorization: Bearer token (backoffice user)
```

**Request Body** (`BackofficeCancelRequestDto`):
```json
{
  "paymentRef": "REF_xxxx-xxxx-xxxx",
  "cancellationReason": "Client request"
}
```

**Response** (`PaymentConfirmationResultDto`):
```json
{
  "isSuccess": false,
  "code": "REQUIRES_MONETIQUE_CANCELLATION",
  "message": "La transaction necessite une annulation monetique.",
  "paymentRef": "REF_xxxx-xxxx-xxxx",
  "requiresTpeAction": true,
  "tpeAction": "CANCEL_MONETIQUE",
  "paymentStatus": "Void"
}
```

**Backoffice Flow**:
1. Backoffice sends cancellation request with just the payment reference
2. Backend calls Fatourati annulation
3. **If CARD**: backend pushes cancellation notification to TPE automatically. TPE receives push and performs monetique cancellation.
4. **If non-CARD**: cancellation is complete
5. Frontend should poll `GET /api/payment/{reference}/status` until final state

---

### 3. Cancel from Gateway Aggregator (Push)

```
POST /api/payment/cancel
Authorization: CmiPayment
```

**Request Body** (`PushCancelRequestDto`) - **unchanged schema**.
Payment lookup uses `tokenRef + terminalId + pdvCode + creancierId` for precise matching (includes Completed/Autorized statuses):
```json
{
  "merchantCode": "MERCH001",
  "store": "STORE001",
  "pdvCode": "PDV001",
  "terminalId": "TERM001",
  "cashierId": "CASH001",
  "tokenRef": "TOKEN_xxxx",
  "qrCode": null,
  "serialNumber": "SN001",
  "orderId": "ORD001",
  "creancierId": "CRED001",
  "creanceId": "CREANCE001"
}
```

**Response** (`PaymentOperationResultDto`) - **unchanged schema**:
```json
{
  "code": "200",
  "message": "Payment cancelled successfully",
  "timestamp": "2026-03-29T10:30:00Z"
}
```

---

### 4. Confirm Monetique Cancellation (TPE Callback)

```
POST /api/payment/confirm-a2a-cancellation
Authorization: POSAuthorize (terminal token)
```

**Request Body** (`ConfirmA2ACancellationRequest`):
```json
{
  "paymentRef": "REF_xxxx-xxxx-xxxx",
  "cancellationSuccess": true,
  "cancellationMessage": "Monetique void completed",
  "cancellationType": "Void"
}
```

`cancellationType` values: `"Void"` or `"Reversal"`

---

## Push Notification Payloads (TPE receives)

### CancellationRequest (new)
Sent to TPE when backoffice or gateway cancels a CARD payment:

```json
{
  "payloadType": "CancellationRequest",
  "paymentReference": "REF_xxxx-xxxx-xxxx",
  "paymentStatus": "Void",
  "cancellationType": "Void",
  "message": "Annulation demandee"
}
```

When the TPE receives `payloadType: "CancellationRequest"`:
1. Perform app2app monetique cancellation with the payment terminal
2. Call `POST /api/payment/confirm-a2a-cancellation` with the result

---

## Cancellable Statuses

Only payments in these statuses can be cancelled:
- `Completed` - payment confirmed and settled
- `Autorized` - card authorized but not yet confirmed

Attempting to cancel a payment in any other status will return error `PAYMENT_INVALID_STATE_FOR_CANCELLATION`.

**Exception**: Gateway push (`POST /api/payment/cancel`) can also cancel pre-confirmation payments (Initiated, MethodSelected, PushedWaitingApp2App, etc.) - these are cancelled directly without Fatourati annulation.

---

## Final Payment Statuses After Cancellation

| Scenario | CARD | Non-CARD |
|----------|------|----------|
| Annulation success | `Void` (waiting monetique) | `Canceled` (final) |
| Monetique void success | `Canceled` (final) | N/A |
| Monetique reversal success | `Reversal` (final) | N/A |
| Monetique void failure | `Void` (still waiting) | N/A |
| Annulation failure | `Pending` (async check) | `Pending` (async check) |

---

## 5. Get Receipts (Ticket Replicas)

```
GET /api/payment/{reference}/receipts?type=Porteur
Authorization: POSAuthorize (terminal token)
```

**Query Parameters**:
- `type` (optional): `"Porteur"` or `"Commercant"`. If omitted, returns all receipts for the payment.

**Response** (`List<ReceiptDto>`):
```json
[
  {
    "id": "guid",
    "transactionId": "payment-guid",
    "receiptNumber": "REF_xxxx-Porteur",
    "template": "Porteur",
    "data": "--- TICKET PORTEUR --- ...",
    "format": "TEXT",
    "printedAt": "2026-03-29T10:30:00Z",
    "isPrinted": false,
    "reprintCount": 0
  }
]
```

`template` field identifies the receipt type: `"Porteur"` (customer) or `"Commercant"` (merchant).
Receipts are saved automatically during payment confirmation when the TPE provides ticket data.
