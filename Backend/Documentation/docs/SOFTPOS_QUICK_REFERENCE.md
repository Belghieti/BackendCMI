# Soft POS: Quick Reference & Request Flows

Complete request/response flows for Soft POS device binding.

---

## Architecture Overview

```
┌──────────────────────────────────────────────────────────────┐
│                    CMI Bills Backend                         │
├──────────────────────────────────────────────────────────────┤
│                                                              │
│  1. TerminalsAppService                                      │
│     ├─ RegisterSoftPosDeviceAsync()    → Generates token    │
│     └─ VerifySoftPosReferenceAsync()   → Validates binding  │
│                                                              │
│  2. CryptographyService                                      │
│     ├─ GenerateHardwareImprint()       → SHA256 hash        │
│     └─ VerifyRSASignatureAsync()       → Signature check    │
│                                                              │
│  3. Payment & Biller Services                               │
│     ├─ Call VerifySoftPosReferenceAsync()                  │
│     └─ Process payment / return data                        │
│                                                              │
│  4. Database (NO SCHEMA CHANGES)                            │
│     └─ Terminal table:                                      │
│        ├─ SerialNumber = device token                       │
│        ├─ Imprint = fingerprint hash                        │
│        └─ PublicKey = device's public key                   │
│                                                              │
└──────────────────────────────────────────────────────────────┘
```

---

## Flow 1: Device Registration (First Launch)

### Request
```
POST /api/posauthentication/terminals/register-softpos-device
Content-Type: application/json
Authorization: (none - AllowAnonymous)

{
  "username": "merchant@example.com",
  "password": "securepassword",
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "publicKey": "-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA2Z3qX...\n-----END PUBLIC KEY-----",
  "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",
  "deviceModel": "Samsung Galaxy Tab S9",
  "deviceType": "TABLET"
}
```

### Backend Processing

```
1. Authenticate(username, password)
   └─ Verify user exists and password matches

2. GetUserPdv(userId)
   └─ Verify user is associated with PDV

3. CheckTerminalExists(terminalCode)
   └─ If exists + same merchant: generate NEW token (invalidate old device)
   └─ If exists + different merchant: reject

4. GenerateDeviceToken()
   └─ "dev_" + Guid(16 chars) + "_" + UnixTimestamp
   └─ Example: "dev_abc123xyz7890_1705406400"

5. GenerateHardwareImprint(hardwareFingerprint)
   └─ SHA256(hardwareFingerprint)
   └─ Store hash only, not raw fingerprint

6. CreateTerminal(
     ExternalTerminalId = terminalCode,
     SerialNumber = deviceToken,           ← Device token
     PublicKey = input.publicKey,          ← For signature verification
     Imprint = fingerprintHash,            ← Hardware binding
     TerminalTypeId = "SoftPOS",
     PdvId = pdvActorId
   )

7. Return response with deviceToken
```

### Response
```json
HTTP/1.1 200 OK
Content-Type: application/json

{
  "success": true,
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "terminalCode": "SOFTPOS-STORE-001",
  "terminalId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "pdvCode": "PDV-CASABLANCA-01",
  "message": "Device registered successfully"
}
```

### Mobile App Storage (Encrypted)
```
SharedPreferences / Keychain:
├─ device_token: "dev_abc123xyz7890_1705406400"
├─ terminal_code: "SOFTPOS-STORE-001"
├─ terminal_id: "f47ac10b-58cc-4372-a567-0e02b2c3d479"
├─ pdv_code: "PDV-CASABLANCA-01"
├─ public_key: "-----BEGIN PUBLIC KEY-----..."
├─ hardware_fingerprint: "AbCdEfGhIjKlMnOpQrStUvWxYz..."
├─ private_key: <in Secure Enclave, not exposed>
└─ registered: true
```

---

## Flow 2: Verify Reference (Every Subsequent Request)

### Request
```
POST /api/posauthentication/terminals/verify-softpos-reference
Content-Type: application/json

{
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",
  "signature": "UzFw6EV0dTFIoHQ8PnLzxkNCWvgx7A9mB2qK3sN8BvbCg==",
  "timestamp": 1705406400000
}
```

### Signature Calculation (Mobile)
```csharp
// On mobile before sending request:
var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
var signData = $"{deviceToken}|{hardwareFingerprint}|{timestamp}";

// Sign with private key (in Secure Enclave)
var signatureBytes = privateKey.Sign(
    Encoding.UTF8.GetBytes(signData),
    HashAlgorithmName.SHA256,
    RSASignaturePadding.Pkcs1);

var signature = Convert.ToBase64String(signatureBytes);
```

### Backend Validation (7 Phases)

```
Phase 1: Lookup Terminal
├─ Query: WHERE ExternalTerminalId = "SOFTPOS-STORE-001"
└─ If not found → TERMINAL_NOT_FOUND

Phase 2: Verify Terminal Type
├─ Check TerminalTypeId points to "SoftPOS"
└─ If not → INVALID_TERMINAL_TYPE

Phase 3: Verify Device Token (Layer 1: Token Binding)
├─ Terminal.SerialNumber == "dev_abc123xyz7890_1705406400"?
└─ If mismatch → DEVICE_TOKEN_MISMATCH
   (prevents different device from using stolen token)

Phase 4: Verify Hardware Fingerprint (Layer 2: Hardware Binding)
├─ ComputeHash = SHA256(input.hardwareFingerprint)
├─ ComputeHash == Terminal.Imprint?
└─ If mismatch → HARDWARE_FINGERPRINT_MISMATCH
   (detects if device hardware changed)

Phase 5: Verify RSA Signature (Layer 3: Cryptographic Proof)
├─ signData = "{deviceToken}|{hardwareFingerprint}|{timestamp}"
├─ RSA_VERIFY(signData, signature, Terminal.PublicKey)?
└─ If invalid → SIGNATURE_VERIFICATION_FAILED
   (proves request comes from device with correct private key)

Phase 6: Check Timestamp Freshness
├─ Current timestamp - input.timestamp ≤ 300 seconds?
└─ If older → TIMESTAMP_TOO_OLD
   (prevents replay attacks)

Phase 7: Verify PDV Association
├─ GetPdv(pdvCode)
├─ Terminal.PdvId == Pdv.ActorId?
└─ If mismatch → PDV_MISMATCH
```

### Response
```json
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "externalTerminalId": "SOFTPOS-STORE-001",
  "serialNumber": "dev_abc123xyz7890_1705406400",
  "terminalTypeId": "softpos-type-id",
  "pdvId": "pdv-actor-id",
  "lastActivity": "2025-04-27T10:30:45.123Z",
  "publicKey": "-----BEGIN PUBLIC KEY-----...",
  "imprint": "AbCdEfGhIjKlMnOpQrStUvWxYz..."
}
```

---

## Flow 3: GetBillers with Device Verification

### Request
```
POST /api/billers/get-fatourati-billers
Content-Type: application/json

{
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",
  "signature": "UzFw6EV0dTFIoHQ8PnLzxkNCWvgx7A9mB2qK3sN8BvbCg==",
  "timestamp": 1705406400000
}
```

### Backend Processing
```
1. Call VerifySoftPosReferenceAsync(request)
   ├─ Runs 7-phase validation (see Flow 2)
   └─ If fails → Throw BusinessException, return 400/401

2. If verification succeeds:
   └─ Get billers for PDV (existing logic)

3. Return billerslist
```

### Response
```json
HTTP/1.1 200 OK
Content-Type: application/json

{
  "billers": [
    {
      "code": "BILLER-001",
      "name": "Water Company",
      "serviceCode": "EAU",
      "minAmount": 100,
      "maxAmount": 10000
    },
    {
      "code": "BILLER-002",
      "name": "Electricity Company",
      "serviceCode": "ELEC",
      "minAmount": 50,
      "maxAmount": 50000
    }
  ]
}
```

---

## Flow 4: Device Hardware Changes (Theft Detection)

### Scenario
```
Attacker steals device, replaces screen
├─ Hardware fingerprint changes
├─ Private key still in old Secure Enclave
└─ Cannot sign requests with new fingerprint
```

### What Happens
```
Device sends verify-reference with:
├─ deviceToken: correct (stored locally)
├─ hardwareFingerprint: DIFFERENT (new hardware)
└─ signature: valid (old private key)

Backend validation:
├─ Phase 3 ✓ Token matches (Layer 1 OK)
├─ Phase 4 ✗ Fingerprint mismatch (Layer 2 FAILS)
└─ Return: HARDWARE_FINGERPRINT_MISMATCH

Result:
├─ Request rejected
├─ Device marked as compromised
├─ Merchant notified
└─ User must re-register
```

---

## Flow 5: Device Token Theft

### Scenario
```
Attacker intercepts network request (HTTPS broken)
├─ Gets device token: "dev_abc123xyz7890_1705406400"
├─ Gets hardware fingerprint
├─ Gets signature
└─ Tries to replay request on different device
```

### What Happens
```
Attacker device sends:
├─ deviceToken: correct (stolen)
├─ hardwareFingerprint: DIFFERENT (attacker's device)
└─ signature: INVALID (can't sign without private key)

Backend validation:
├─ Phase 3 ✓ Token matches (Layer 1 OK)
├─ Phase 4 ✗ Fingerprint mismatch (Layer 2 FAILS)
└─ Return: HARDWARE_FINGERPRINT_MISMATCH

Even if Phase 4 somehow passed:
├─ Phase 5 ✗ Signature invalid (Layer 3 FAILS)
└─ Private key is in Secure Enclave of ORIGINAL device
```

---

## Layer Summary: Defense in Depth

| Layer | What It Protects | How It Works |
|-------|-------------------|-------------|
| **Layer 1: Token Binding** | Token can't be used on different device | Device token stored in device's secure storage |
| **Layer 2: Hardware Binding** | Detects hardware tampering | SHA256(hardware fingerprint) must match |
| **Layer 3: Cryptographic Proof** | Proves private key is original | RSA signature requires original private key in Secure Enclave |

**Attacker needs ALL THREE to succeed:**
- ❌ Private key (in Secure Enclave, can't extract)
- ❌ Original hardware fingerprint (different device = different)
- ❌ Valid signature (requires private key)

---

## Error Cases & Responses

### 401: Invalid Credentials
```json
{
  "code": "USER_NOT_FOUND",
  "message": "User not found",
  "details": {
    "username": "merchant@example.com"
  }
}
```

### 400: Device Token Mismatch
```json
{
  "code": "DEVICE_TOKEN_MISMATCH",
  "message": "This device is not authorized for this terminal",
  "details": {
    "terminalCode": "SOFTPOS-ABC123"
  }
}
```

### 400: Hardware Tampering Detected
```json
{
  "code": "HARDWARE_FINGERPRINT_MISMATCH",
  "message": "Device hardware has changed. Please re-register.",
  "details": {
    "terminalCode": "SOFTPOS-ABC123"
  }
}
```

### 400: Invalid Signature
```json
{
  "code": "SIGNATURE_VERIFICATION_FAILED",
  "message": "Request signature is invalid",
  "details": {
    "terminalCode": "SOFTPOS-ABC123"
  }
}
```

### 400: Replay Attack (Old Timestamp)
```json
{
  "code": "TIMESTAMP_TOO_OLD",
  "message": "Request timestamp is too old",
  "details": {
    "maxAgeSec": 300
  }
}
```

---

## Configuration & Constants

```csharp
// Device Token Format
const string PREFIX = "dev_";                    // Identifies as device token
const int GUID_LENGTH = 16;                      // Truncate GUID to 16 chars
const long TIMESTAMP_FRESHNESS_SEC = 300;        // 5 minutes
const string SOFTPOS_TYPE = "SoftPOS";           // Terminal type code

// Terminal Code Format (if auto-generated)
const string AUTO_GENERATE_PREFIX = "SOFTPOS-";
const int AUTO_GENERATE_RANDOM_LENGTH = 8;       // "SOFTPOS-" + 8 random chars

// Signature Format
const string SIGNATURE_SEPARATOR = "|";
// Example: "dev_abc123xyz7890_1705406400|AbCdEf...|1705406400000"
```

---

## Database Queries

### Find Terminal by Terminal Code
```sql
SELECT * FROM Terminal
WHERE ExternalTerminalId = 'SOFTPOS-STORE-001'
  AND TerminalTypeId = (
    SELECT Id FROM TerminalType WHERE Code = 'SoftPOS'
  );
```

### Find All Soft POS Devices for Merchant
```sql
SELECT t.* FROM Terminal t
INNER JOIN TerminalType tt ON t.TerminalTypeId = tt.Id
WHERE tt.Code = 'SoftPOS'
  AND t.PdvId = @pdvId
ORDER BY t.LastActivity DESC;
```

### Check Device Activity
```sql
SELECT 
  ExternalTerminalId,
  LastActivity,
  DATEDIFF(minute, LastActivity, GETUTCDATE()) AS MinutesInactive
FROM Terminal
WHERE TerminalTypeId = (SELECT Id FROM TerminalType WHERE Code = 'SoftPOS')
  AND PdvId = @pdvId
ORDER BY LastActivity DESC;
```

---

## Logging & Monitoring

### Success Log
```
[INFO] Soft POS device registered: Token=dev_abc123xyz7890_1705406400, 
       TerminalCode=SOFTPOS-STORE-001, PDV=PDV-CASABLANCA-01
```

### Verification Success
```
[INFO] Soft POS device verified successfully: TerminalCode=SOFTPOS-ABC123, 
       LastActivity=2025-04-27T10:30:45Z
```

### Token Mismatch (Potential Device Theft)
```
[WARN] Soft POS device token mismatch for TerminalCode=SOFTPOS-ABC123: 
       Expected=dev_abc123xyz7890_1705406400, Got=dev_different_token_xyz
```

### Hardware Fingerprint Mismatch (Potential Hardware Tampering)
```
[WARN] Soft POS hardware fingerprint mismatch for TerminalCode=SOFTPOS-ABC123: 
       Expected=AbCdEf..., Got=XyZaBc...
```

### Signature Verification Failure
```
[WARN] Soft POS signature verification failed for TerminalCode=SOFTPOS-ABC123
```

### Replay Attack Detection
```
[WARN] Soft POS timestamp too old for TerminalCode=SOFTPOS-ABC123: 
       500 seconds (max: 300)
```

---

## Mobile App Checklist

```
☐ First Launch Registration
  ☐ Request READ_PHONE_STATE permission
  ☐ Get device hardware properties
  ☐ Generate hardware fingerprint SHA256
  ☐ Generate RSA key pair
  ☐ Store private key in Secure Enclave/Keystore
  ☐ User enters credentials
  ☐ POST register-softpos-device
  ☐ Store response encrypted (token, codes, public key, fingerprint)

☐ Subsequent Requests
  ☐ Load device token from encrypted storage
  ☐ Load private key from Secure Enclave
  ☐ Compute current hardware fingerprint
  ☐ Generate timestamp
  ☐ Create signature: RSA_SIGN(token|fingerprint|timestamp)
  ☐ Include in every API request

☐ Request Headers
  ☐ deviceToken: from storage
  ☐ hardwareFingerprint: computed
  ☐ signature: RSA-signed
  ☐ timestamp: current time in milliseconds
  ☐ terminalCode: from storage
  ☐ pdvCode: from storage
```

---

## Backend Testing Commands

### Register Device (cURL)
```bash
curl -X POST http://localhost:5000/api/posauthentication/terminals/register-softpos-device \
  -H "Content-Type: application/json" \
  -d '{
    "username": "merchant@example.com",
    "password": "password",
    "terminalCode": "SOFTPOS-TEST-001",
    "pdvCode": "PDV-CASABLANCA-01",
    "publicKey": "-----BEGIN PUBLIC KEY-----...",
    "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz...",
    "deviceModel": "Samsung Tab",
    "deviceType": "TABLET"
  }'
```

### Verify Device (cURL)
```bash
curl -X POST http://localhost:5000/api/posauthentication/terminals/verify-softpos-reference \
  -H "Content-Type: application/json" \
  -d '{
    "terminalCode": "SOFTPOS-TEST-001",
    "pdvCode": "PDV-CASABLANCA-01",
    "deviceToken": "dev_abc123xyz7890_1705406400",
    "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz...",
    "signature": "UzFw6EV0dTFIoHQ8PnLzxkNCWvgx7A9mB2qK3sN8BvbCg==",
    "timestamp": 1705406400000
  }'
```
