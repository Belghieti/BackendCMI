# Get Payment History API

**Endpoint:**
`GET /api/payment/history`

**Authorization:**
Requires POS authorization.

---

## Request

Query parameters (all optional except for pagination):

| Name            | Type         | Description                                 |
|-----------------|--------------|---------------------------------------------|
| `StartDate`     | `DateTime?`  | Filter payments from this date              |
| `EndDate`       | `DateTime?`  | Filter payments up to this date             |
| `Status`        | `string?`    | Filter by payment status (enum value)       |
| `PaymentMethod` | `string?`    | Filter by payment method                    |
| `SkipCount`     | `int`        | Number of records to skip (pagination)      |
| `MaxResultCount`| `int`        | Maximum number of records to return         |
| `Sorting`       | `string`     | Sorting field, e.g. `"CreationTime desc"`  |

Example:
```http
GET /api/payment/history?StartDate=2025-09-01&EndDate=2025-09-22&Status=Completed&PaymentMethod=paymentCard&SkipCount=0&MaxResultCount=10
```

---

## Response

Returns a paginated result:

```json
{
  "totalCount": 100,
  "items": [
    {
      "id": "b1a2c3d4-e5f6-7890-abcd-1234567890ab",
      "reference": "PAY123456",
      "externalRef": "EXT987654",
      "totalAmount": 250.00,
      "currency": "MAD",
      "paymentStatus": "Completed",
      "paymentMethod": "paymentCard",
      "paymentMode": "Online",
      "paymentChannel": "POS",
      "failureReason": null,
      "transactionRef": "TXN123456",
      "terminalRef": "TERM001",
      "terminalId": "e1b2c3d4-5678-90ab-cdef-1234567890ab",
      "store": "StoreA",
      "pdvCode": "PDV001",
      "cashierId": "CASH123",
      "orderId": "ORD789",
      "creancierId": "CREAN001",
      "creanceId": "CREA123",
      "refReglement": "REG456",
      "codeReconciliation": "REC789",
      "isTotal": true,
      "creationTime": "2025-09-21T14:30:00Z",
      "lastModificationTime": "2025-09-21T15:00:00Z",
      "articles": [
        {
          // ImpayeParam fields (see backend for details)
        }
      ]
    }
    // ...more items
  ]
}
```

---

## TypeScript Example (Frontend)

```typescript
interface GetPaymentHistoryInput {
  StartDate?: string;
  EndDate?: string;
  Status?: string;
  PaymentMethod?: string;
  SkipCount?: number;
  MaxResultCount?: number;
  Sorting?: string;
}

interface PaymentHistoryDto {
  id: string;
  reference: string;
  externalRef: string;
  totalAmount: number;
  currency: string;
  paymentStatus?: string;
  paymentMethod: string;
  paymentMode: string;
  paymentChannel: string;
  failureReason: string;
  transactionRef: string;
  terminalRef: string;
  terminalId?: string;
  store: string;
  pdvCode: string;
  cashierId: string;
  orderId: string;
  creancierId: string;
  creanceId: string;
  refReglement: string;
  codeReconciliation: string;
  isTotal?: boolean;
  creationTime: string;
  lastModificationTime?: string;
  articles: any[]; // Use correct type for ImpayeParam
}

interface PagedResultDto<T> {
  totalCount: number;
  items: T[];
}

// Example fetch
const params: GetPaymentHistoryInput = {
  StartDate: '2025-09-01',
  EndDate: '2025-09-22',
  Status: 'Completed',
  PaymentMethod: 'paymentCard',
  SkipCount: 0,
  MaxResultCount: 10,
  Sorting: 'CreationTime desc'
};


---
