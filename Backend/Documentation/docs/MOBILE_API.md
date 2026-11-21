# SoftPOS Mobile API

## Login

```json
POST http://auth-server:44306/api/auth/softpos/login

{
  "userName": "john.doe",
  "password": "password123",
  "deviceToken": "device-uuid",
  "hardwareFingerprint": "sha256-hash"
}

Response:
{
  "accessToken": "jwt-token",
  "expiresIn": 900,
  "tokenType": "Bearer",
  "hasAccess": true
}
```

## Get Config

```json
GET http://merchant-config:44301/api/merchantconfiguration/{terminalId}/softpos-config
Header: Authorization: Bearer {accessToken}

Response:
{
  "access_hierarchy": {
    "operators": [
      { "id": "...", "name": "...", "code": "...", "is_active": true }
    ],
    "pdvs": [
      {
        "id": "...",
        "name": "...",
        "code": "...",
        "is_active": true,
        "printing": {
          "mode": "receipt_only",
          "receipt_types": "normal,duplicate",
          "logo_enabled": true,
          "qr_code_enabled": true
        }
      }
    ],
    "terminals": [
      {
        "id": "...",
        "name": "...",
        "code": "...",
        "is_active": true,
        "payment_methods": [
          {
            "id": "...",
            "code": "CARD",
            "name": "Credit Card"
          }
        ],
        "payment_modes": [
          {
            "id": "...",
            "code": "CONTACTLESS",
            "name": "Contactless",
            "max_amount": 50000
          }
        ]
      }
    ]
  }
}
```

## Errors

- 400: Invalid request
- 401: Invalid token
- 403: No access
- 404: Terminal not found

## Notes

- Token TTL: 15 min
- Use secure storage for token
- HTTPS required
