# Mobile Integration Guide - SoftPOS Services

**Version:** 1.0  
**Last Updated:** 2026-04-28  
**Audience:** Mobile App Development Team

---

## 📱 Overview

This guide covers the two new microservices integrated for SoftPOS (Software Point of Sale) functionality:

1. **Auth Server** - SoftPOS Login Endpoint
2. **Merchant Configuration** - SoftPOS Configuration & TerminalType Lookup

---

## 🔐 Service 1: SoftPOS Login

### Endpoint
```
POST /api/auth/softpos/login
```

### Host
```
http://auth-server:44306
```

### Request Format

```json
{
  "userName": "john.doe",
  "password": "secure_password_123",
  "deviceToken": "550e8400-e29b-41d4-a716-446655440000",
  "hardwareFingerprint": "DEVICE_FINGERPRINT_SHA256_HASH"
}
```

### Request Fields

| Field | Type | Required | Description | Example |
|-------|------|----------|-------------|---------|
| `userName` | string | ✅ | User login name | `"john.doe"` |
| `password` | string | ✅ | User password | `"secure_pass"` |
| `deviceToken` | string | ✅ | Device unique ID (hardware-derived) | UUID format |
| `hardwareFingerprint` | string | ✅ | Device fingerprint (SHA256) | Hex string, 64 chars |

### How to Get Device Info

```javascript
// Mobile App (Pseudo-code)
const deviceToken = await Device.getUniqueId(); // e.g., UUID from device

// Generate hardware fingerprint (SHA256 of device info)
const deviceInfo = {
  manufacturer: await Device.getManufacturer(),
  model: await Device.getModel(),
  osVersion: await Device.getOSVersion(),
  imei: await Device.getIMEI()
};
const hardwareFingerprint = SHA256(JSON.stringify(deviceInfo));
```

### Response Format (Success)

```json
{
  "accessToken": "***REMOVED***",
  "expiresIn": 900,
  "tokenType": "Bearer",
  "hasAccess": true,
  "isFirstLogin": false
}
```

### Response Fields

| Field | Type | Description |
|-------|------|-------------|
| `accessToken` | string | JWT token for authenticated requests (15 min TTL) |
| `expiresIn` | number | Token expiration in seconds (900 = 15 minutes) |
| `tokenType` | string | Always "Bearer" |
| `hasAccess` | boolean | User has SoftPOS access |
| `isFirstLogin` | boolean | First login, may need password reset |

### cURL Example

```bash
curl -X POST http://auth-server:44306/api/auth/softpos/login \
  -H "Content-Type: application/json" \
  -d '{
    "userName": "john.doe",
    "password": "password123",
    "deviceToken": "550e8400-e29b-41d4-a716-446655440000",
    "hardwareFingerprint": "a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3"
  }'
```

### Response Example

```json
{
  "accessToken": "***REMOVED***",
  "expiresIn": 900,
  "tokenType": "Bearer",
  "hasAccess": true,
  "isFirstLogin": false
}
```

### Error Responses

#### 400 - Invalid Request
```json
{
  "error": "invalid_request",
  "error_description": "userName is required"
}
```

#### 401 - Authentication Failed
```json
{
  "error": "invalid_grant",
  "error_description": "Invalid username or password"
}
```

#### 403 - Device Mismatch
```json
{
  "error": "SOFTPOS_DEVICE_MISMATCH",
  "error_description": "Device token does not match bound device"
}
```

#### 429 - Too Many Attempts
```json
{
  "error": "too_many_requests",
  "error_description": "Too many login attempts. Try again in 5 minutes."
}
```

---

## 🎯 Service 2: SoftPOS Configuration

### Endpoint
```
GET /api/merchantconfiguration/{terminalId}/softpos-config
```

### Host
```
http://merchant-config:44301
```

### Prerequisites
- Must be authenticated with JWT from SoftPOS Login
- JWT token must be in `Authorization` header

### Request Headers

```http
GET /api/merchantconfiguration/{terminalId}/softpos-config HTTP/1.1
Host: merchant-config:44301
Authorization: Bearer {accessToken}
Content-Type: application/json
```

### Path Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| `terminalId` | UUID | Terminal ID (from user's assigned terminals) |

### Response Format

```json
{
  "status": "success",
  "message": "Configuration loaded",
  "deviceConfig": {
    "terminalId": "550e8400-e29b-41d4-a716-446655440000",
    "terminalCode": "TERMINAL_001",
    "terminalName": "Register 1",
    "paymentMethods": [
      {
        "methodId": "550e8400-e29b-41d4-a716-446655440001",
        "methodCode": "CARD",
        "methodName": "Credit Card",
        "isActive": true,
        "modes": [
          {
            "modeId": "550e8400-e29b-41d4-a716-446655440002",
            "modeCode": "CONTACTLESS",
            "modeName": "Contactless",
            "isActive": true,
            "config": {
              "maxAmount": 50000,
              "requiresSignature": false
            }
          },
          {
            "modeId": "550e8400-e29b-41d4-a716-446655440003",
            "modeCode": "CHIP",
            "modeName": "Chip Reader",
            "isActive": true,
            "config": {
              "maxAmount": 100000,
              "requiresSignature": true
            }
          }
        ]
      }
    ]
  },
  "accessHierarchy": {
    "operators": [
      {
        "id": "550e8400-e29b-41d4-a716-446655440010",
        "name": "Main Operator",
        "code": "OPERATOR_001",
        "isActive": true
      }
    ],
    "pdvs": [
      {
        "id": "550e8400-e29b-41d4-a716-446655440020",
        "name": "Store Location 1",
        "code": "PDV_001",
        "isActive": true
      }
    ],
    "terminals": [
      {
        "id": "550e8400-e29b-41d4-a716-446655440000",
        "name": "Register 1",
        "code": "TERMINAL_001",
        "isActive": true,
        "terminalTypeCode": "SoftPOS"
      }
    ]
  },
  "metadata": {
    "cacheStatus": "HIT",
    "cacheAge": 45,
    "lastRefresh": "2026-04-28T10:30:00Z"
  }
}
```

### Response Fields

| Field | Type | Description |
|-------|------|-------------|
| `status` | string | "success" or "error" |
| `message` | string | Human-readable status message |
| `deviceConfig` | object | Terminal configuration with payment methods |
| `deviceConfig.paymentMethods[]` | array | List of payment methods available on terminal |
| `deviceConfig.paymentMethods[].modes[]` | array | Payment modes (contactless, chip, etc.) |
| `accessHierarchy` | object | User's access tree (operators, PDVs, terminals) |
| `metadata.cacheStatus` | string | "HIT" (cached) or "MISS" (from database) |
| `metadata.cacheAge` | number | Seconds since cache was populated (HIT only) |
| `metadata.lastRefresh` | string | ISO timestamp of last database refresh |

### cURL Example

```bash
curl -X GET "http://merchant-config:44301/api/merchantconfiguration/550e8400-e29b-41d4-a716-446655440000/softpos-config" \
  -H "Authorization: Bearer ***REMOVED***" \
  -H "Content-Type: application/json"
```

### Error Responses

#### 401 - Unauthorized
```json
{
  "error": "unauthorized",
  "error_description": "Authentication token is missing or invalid"
}
```

#### 403 - Forbidden (No Access)
```json
{
  "error": "forbidden",
  "error_description": "User does not have access to this terminal"
}
```

#### 404 - Terminal Not Found
```json
{
  "error": "not_found",
  "error_description": "Terminal with ID {terminalId} not found"
}
```

---

## 🔄 Complete Flow: Login → Configuration

```
Mobile App                          Backend Services
    │                                      │
    │ 1. POST /api/auth/softpos/login     │
    │ (userName, password, device info)   │
    ├─────────────────────────────────────>│
    │                                      │ Validate credentials
    │                                      │ Bind device (first login)
    │                                      │ Generate JWT
    │<─────────────────────────────────────┤
    │ 2. Response: {accessToken}          │
    │                                      │
    │ 3. Store token in secure storage    │
    │                                      │
    │ 4. GET /api/merchantconfiguration   │
    │    /{terminalId}/softpos-config     │
    │ Header: Authorization: Bearer {JWT}  │
    ├─────────────────────────────────────>│
    │                                      │ Validate JWT
    │                                      │ Check Redis cache
    │                                      │ Query DB if needed
    │<─────────────────────────────────────┤
    │ 5. Response: {deviceConfig, hierarchy}
    │                                      │
    │ 6. Display UI with available        │
    │    payment methods & modes           │
```

---

## 💾 Token Management

### Token Storage (Secure)
```javascript
// iOS
try {
  let dict = [kSecClassGenericPassword as String: kSecAttrService as String: "CMIBills.SoftPOS"]
  dict[kSecAttrAccount as String] = "accessToken"
  dict[kSecValueData as String] = accessToken.data(using: .utf8)
  SecItemAdd(dict as CFDictionary, nil)
} catch { }

// Android
val encryptedSharedPrefs = EncryptedSharedPreferences.create(
  context,
  "CMIBills.SoftPOS",
  masterKey,
  EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
  EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM
)
encryptedSharedPrefs.edit().putString("accessToken", token).apply()
```

### Token Refresh
- **TTL:** 15 minutes (900 seconds)
- **Refresh:** Call login endpoint again when expired
- **Detection:** If response is 401, token is expired - login again

### Token Expiration Handling
```javascript
// Pseudo-code
async function makeAuthenticatedRequest(endpoint) {
  let token = getStoredToken();
  
  if (isTokenExpired(token)) {
    // Token expired - re-login
    const loginResult = await login(userName, password, deviceToken, fingerprint);
    token = loginResult.accessToken;
    storeToken(token);
  }
  
  return fetch(endpoint, {
    headers: {
      'Authorization': `Bearer ${token}`
    }
  });
}
```

---

## 🎨 UI/UX Recommendations

### 1. Login Screen
- Display company logo
- Fields: Username, Password
- Device info: Show device model + fingerprint (masked)
- "Confirm" button to proceed
- Error messages for failed login

### 2. Configuration Loading
- Show spinner while fetching config
- Display: "Loading configuration..."
- Show "Cache Status: HIT" (faster) vs "MISS" (slower) for debugging

### 3. Payment Methods Display
```
Operator: Main Operator
  └─ Store: Location 1
    └─ Terminal: Register 1
      └─ Payment Methods:
        ├─ Credit Card
        │  ├─ Contactless (Max: $50)
        │  └─ Chip (Max: $100)
        └─ Mobile Wallet
           └─ QR Code (Max: $25)
```

---

## 🔒 Security Checklist

- ✅ Always use HTTPS (TLS 1.3+)
- ✅ Store JWT in encrypted secure storage (not SharedPreferences/UserDefaults)
- ✅ Never log JWT tokens (even redacted)
- ✅ Validate server certificates (pinning recommended)
- ✅ Clear storage on logout
- ✅ Implement timeout after 15 minutes of inactivity
- ✅ Use strong device fingerprinting
- ✅ Implement rate limiting on login attempts (max 5 per minute)

---

## 📊 Caching Behavior

### TerminalType Lookup (Internal)
The backend caches terminal type information (TPE vs SoftPOS):

```
Request 1: Cache MISS (5ms) → DB query (150ms) = 155ms total
Request 2-10: Cache HIT (10ms) each = 90ms total for 9 requests
```

**What this means for you:**
- First configuration load: ~150-300ms
- Subsequent loads: ~10-20ms (10-15x faster)
- Cache automatically invalidates on server updates

### Metadata Response
The `metadata` field tells you cache status:
```json
"metadata": {
  "cacheStatus": "HIT",      // Data came from cache
  "cacheAge": 45,             // 45 seconds old
  "lastRefresh": "2026-04-28T10:30:00Z"
}
```

---

## 🧪 Testing Checklist

- [ ] Test login with valid credentials
- [ ] Test login with invalid password (should fail)
- [ ] Test login with different device tokens
- [ ] Test first login (device binding)
- [ ] Test second login with same device (no binding)
- [ ] Test configuration fetch with valid token
- [ ] Test configuration fetch without token (401)
- [ ] Test configuration fetch with expired token (re-login)
- [ ] Test offline mode (cache configuration locally)
- [ ] Test network timeout (show user-friendly error)
- [ ] Test server error responses (500, 503)
- [ ] Test token expiration after 15 minutes
- [ ] Test payment method display (all modes)
- [ ] Test access hierarchy (operators → PDVs → terminals)

---

## 📞 Support & Documentation

### Backend Endpoints Documentation
- **Auth Server Swagger:** `http://auth-server:44306/swagger`
- **Merchant Config Swagger:** `http://merchant-config:44301/swagger`

### Team Contacts
- **Backend Lead:** [Backend Team]
- **API Design:** Ibrahim LAMRABET (i.lamrabet@b3gtech.com)
- **DevOps/Deployment:** [DevOps Team]

### Common Issues & Solutions

| Issue | Solution |
|-------|----------|
| 401 Unauthorized | Token expired - re-login |
| 403 Forbidden | User not assigned to terminal |
| 404 Not Found | Check terminal ID format (UUID) |
| Network timeout | Increase timeout to 30s, implement retry |
| Slow first load | Normal - config loads from DB (150-300ms) |
| Cache mismatch | Server cache auto-invalidates after 60min |

---

## 📋 Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-04-28 | Initial release - SoftPOS login + configuration |

---

## 🚀 Next Steps

1. Integrate login endpoint into mobile app
2. Test device token + fingerprint generation
3. Implement token secure storage
4. Integrate configuration endpoint
5. Build payment method UI based on returned data
6. Implement error handling & user feedback
7. Test complete flow: login → config → display
8. Load test with multiple concurrent users

---

**Last Updated:** 2026-04-28  
**Status:** Ready for Mobile Team Integration  
**Approval:** Backend Development Team
