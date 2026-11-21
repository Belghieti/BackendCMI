# Actual Authentication Flows: Hardware Terminal vs Soft POS

## Current Flow (Hardware TPE Terminal)

### Overview
**Challenge-Response Pattern** with RSA 2048-bit cryptography. Terminal stores private key locally, backend stores public key.

```
┌─────────────────────────────────────────────────────────────────────┐
│                    HARDWARE TERMINAL FLOW                            │
└─────────────────────────────────────────────────────────────────────┘

[PHASE 0: VERIFY REFERENCE]
POST /api/posauthentication/terminals/verify-reference

Client sends:
{
  "terminalCode": "TPE-001",        // ExternalTerminalId
  "pdvCode": "PDV-CASABLANCA-01",
  "imprint": "hardware-imprint-hash",
  "publicKey": "-----BEGIN PUBLIC KEY-----\n..."
}

Backend (TerminalsAppService.VerifyTerminalAsync):
├─ Step 1: Lookup Terminal by ExternalTerminalId
│  └─ Query: WHERE ExternalTerminalId = 'TPE-001'
│  └─ Return: Terminal entity
│
├─ Step 2: Verify PDV Association (gRPC call)
│  └─ Call: MerchantConfiguration.GetPdvByCodeAsync('PDV-CASABLANCA-01')
│  └─ Check: terminal.PdvId == pdvInfo.ActorId
│
├─ Step 3: Verify Hardware Imprint
│  └─ Cryptography.VerifyTerminalImprint(
│      serialNumber=terminal.SerialNumber,
│      macAddress=terminal.MacAddress,
│      imprint=input.Imprint)
│  └─ Validates device integrity
│
└─ Step 4: Update Public Key
   └─ terminal.PublicKey = input.PublicKey
   └─ Save terminal

Response:
{
  "id": "terminal-uuid",
  "externalTerminalId": "TPE-001",
  "serialNumber": "device-serial",
  "publicKey": "...updated...",
  "isActive": true
}

───────────────────────────────────────────────────────────────────────

[PHASE 1: INITIATE AUTHENTICATION]
POST /api/posauthentication/terminals/{terminalId}/initiate-auth

Client sends:
{
  "challengeType": "RSA2048",
  "hardwareImprint": "current-device-imprint",
  "publicKey": "-----BEGIN PUBLIC KEY-----\n...",
  "requestTimestamp": "2025-01-15T10:30:00Z"
}

Backend (TPEAuthenticationAppService.InitiateAuthenticationAsync):
├─ Step 1: Validate Terminal & Imprint
│  └─ Get Terminal by terminalId
│  └─ Verify imprint matches
│
├─ Step 2: Validate RSA Public Key
│  └─ Verify key format (RSA 2048-bit minimum)
│  └─ Verify key size
│
├─ Step 3: Generate Cryptographic Challenge
│  └─ CryptographyService.GenerateRandomChallengeAsync(256 bytes)
│  └─ Returns: random 256-byte challenge
│
├─ Step 4: Create AuthChallenge Entity
│  └─ NEW AuthChallenge:
│     ├─ TerminalId = terminalId
│     ├─ ChallengeType = "RSA2048"
│     ├─ ChallengeData = <256 bytes random>
│     ├─ Status = Pending
│     └─ ExpiresAt = NOW + 5 minutes
│  └─ Save to database
│
└─ Step 5: Log Security Event
   └─ Log: "AUTHENTICATION_INITIATED"
   └─ Log challenge ID, fingerprint, expiration

Response:
{
  "challengeId": "auth-challenge-uuid",
  "challengeData": "<base64-256-bytes>",
  "challengeType": "RSA2048",
  "expiresAt": "2025-01-15T10:35:00Z",
  "createdAt": "2025-01-15T10:30:00Z",
  "securityLevel": "HIGH",
  "instructions": "Sign the challenge data with your RSA private key using RSA2048"
}

Timeline: ~100-200ms total

───────────────────────────────────────────────────────────────────────

[PHASE 2: COMPLETE AUTHENTICATION]
POST /api/posauthentication/terminals/{terminalId}/complete-auth

Client (TPE) does locally:
├─ Receives challengeData from Phase 1
├─ Signs challenge with its private key:
│  └─ signature = RSA_SIGN(challengeData, privateKey)
└─ Sends signature back

Client sends:
{
  "challengeId": "auth-challenge-uuid",
  "signature": "<base64-signed-challenge>",
  "responseTimestamp": "2025-01-15T10:31:00Z",
  "protocolVersion": "1.0"
}

Backend (TPEAuthenticationAppService.CompleteAuthenticationAsync):
├─ Step 1: Retrieve & Validate Challenge
│  ├─ Find challenge by challengeId
│  ├─ Verify: challenge.TerminalId == terminalId
│  ├─ Verify: challenge.Status == Pending
│  └─ Verify: challenge.ExpiresAt > NOW (not expired)
│
├─ Step 2: Retrieve Terminal & Public Key
│  ├─ Get Terminal by terminalId
│  └─ Extract: terminal.PublicKey (stored in Phase 0)
│
├─ Step 3: Verify RSA Signature
│  ├─ CryptographyService.VerifyRSASignatureAsync(
│  │   challengeData = challenge.ChallengeData,
│  │   signature = input.Signature,
│  │   publicKey = terminal.PublicKey)
│  │
│  ├─ Algorithm: RSA 2048 with SHA-256
│  ├─ Uses PUBLIC KEY to verify signature
│  └─ Returns: true/false
│
│  IF signature INVALID:
│  └─ Log failure & reject
│  └─ Throw BusinessException("Invalid signature")
│
├─ Step 4: Update Challenge Status
│  ├─ challenge.ResponseData = input.Signature
│  ├─ challenge.Status = Completed
│  └─ Save challenge
│
├─ Step 5: Generate Session Token
│  ├─ SessionTokenService.GenerateSessionTokenAsync(
│  │   terminalId = terminalId,
│  │   expirationHours = 24)
│  │
│  ├─ Creates new SessionToken entity:
│  │  ├─ Token = encrypted JWT
│  │  ├─ TerminalId = terminalId
│  │  ├─ ExpiresAt = NOW + 24 hours
│  │  └─ Status = Active
│  │
│  └─ Save session token
│
├─ Step 6: Determine Permissions
│  ├─ GetTerminalPermissionsAsync(terminal)
│  ├─ Query ACLs/roles for this terminal
│  └─ Return: list of permission codes
│
└─ Step 7: Log Success Event
   └─ Log: "AUTHENTICATION_SUCCESS"
   └─ Log: sessionToken ID, trust level, permissions

Response:
{
  "id": "challenge-uuid",
  "success": true,
  "sessionToken": "***REMOVED***",
  "expiresAt": "2025-01-16T10:31:00Z",
  "permissions": [
    "PAYMENT_INITIATE",
    "PAYMENT_CONFIRM",
    "PAYMENT_CANCEL",
    "BILLS_READ"
  ],
  "trustLevel": "HIGH",
  "authenticatedAt": "2025-01-15T10:31:00Z",
  "sessionId": "session-uuid",
  "nextAction": "READY_FOR_OPERATIONS"
}

Timeline: ~150-300ms total

───────────────────────────────────────────────────────────────────────

[PHASE 3: SUBSEQUENT REQUESTS]

Client sends each request with:
Headers:
  Authorization: Bearer <sessionToken>
  X-Terminal-ID: <terminalId>

Backend (POSAuthenticationHandler):
├─ Extract headers
├─ Call: POSSessionValidationService.ValidateSessionAsync(
│   terminalId, sessionToken)
├─ Remote call to POSAuthClient service
├─ Returns: { Success, SessionId, ExpiresAt, Permissions }
└─ If valid, attach to claims

Used in:
  Payment Service (confirm, cancel)
  Billers Service (GetBillers)
  Bills Service (GetBills)
```

---

## New Flow (Soft POS Mobile)

### Overview
**HMAC-SHA256 Signature Pattern** with timestamp validation. One key per merchant, stored encrypted in backend.

```
┌─────────────────────────────────────────────────────────────────────┐
│                         SOFT POS FLOW                                │
└─────────────────────────────────────────────────────────────────────┘

[PHASE 1: INIT SESSION]
POST /api/softpos-auth/init

Client (Mobile App) sends:
{
  "merchantCode": "72169608982914982—111",    // From CMI
  "terminalSerialNumber": "device-imei-12345",
  "deviceType": "PHONE"
}

Backend (SoftPosAuthenticationService.InitializeAsync):
├─ Step 1: Lookup Terminal by MerchantCode
│  └─ Query: WHERE MerchantCode = '72169608982914982—111' 
│           AND IsSoftPos = true
│  └─ Return: Terminal entity
│
├─ Step 2: Verify Device Serial Matches
│  ├─ Check: terminal.SerialNumber == input.TerminalSerialNumber
│  └─ If mismatch: Reject (device spoofing attempt)
│
├─ Step 3: Verify Device is Authorized
│  ├─ Check: terminal.IsAuthorized == true
│  ├─ Check: terminal.IsDeviceBlocked() == false
│  │  └─ Block after 5 failed auth attempts
│  └─ If not: Reject
│
├─ Step 4: Create PosSession
│  └─ NEW PosSession:
│     ├─ TerminalId = terminal.Id
│     ├─ SessionId = GUID.NewGuid()
│     ├─ ExpiresAt = NOW + 30 minutes
│     ├─ LastActivityAt = NOW
│     └─ Salt = GenerateNonce() // For additional validation
│  └─ Save to database
│
├─ Step 5: Record Success
│  ├─ terminal.LastAuthenticationTime = NOW
│  ├─ terminal.AuthenticationAttempts = 0 (reset counter)
│  └─ Save terminal
│
└─ Step 6: Return Session Info
   └─ Return: sessionId, expiresAt, salt

Response:
{
  "sessionId": "550e8400-e29b-41d4-a716-446655440000",
  "expiresAt": "2025-01-15T11:00:00Z",
  "salt": "rFtAxYNQW7gqDyKKDjNnfgR8HjUpZGaS7VbLm0pL0=",
  "merchantCode": "72169608982914982—111"
}

Timeline: ~50-100ms (database lookup + record)

───────────────────────────────────────────────────────────────────────

[PHASE 2: AUTHENTICATE PAYMENT REQUEST]
POST /api/softpos-auth/validate-payment

Client (Mobile App) does locally:
├─ Get current time: POS_GMT_TIME_MS = System.currentTimeMillis()
├─ Get merchant code: MERCHANT_CODE = "72169608982914982—111"
├─ Retrieve stored private key: KEY = decrypt(stored_key)
│
├─ Build message:
│  message = POS_GMT_TIME_MS + "|" + MERCHANT_CODE + "|0|" + KEY
│  Example: "1705406400000|72169608982914982—111|0|***REMOVED***"
│
├─ Compute SIGN1 (HMAC-SHA256):
│  SIGN1 = HMAC-SHA256(
│    message = message,
│    key = KEY)
│  └─ Result: base64-encoded hash
│
└─ Send to backend

Client sends:
{
  "merchantCode": "72169608982914982—111",
  "posSignKeyAlias": "KEY-QUALIF",
  "sign1": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",
  "posGmtTimeMs": 1705406400000,
  "terminalSerialNumber": "device-imei-12345",
  "sessionId": "550e8400-e29b-41d4-a716-446655440000"
}

Backend (SoftPosAuthenticationService.ValidatePaymentAsync):
├─ Step 1: Lookup Terminal by MerchantCode
│  └─ Find: WHERE MerchantCode = merchant code AND IsSoftPos = true
│
├─ Step 2: Check Device Not Blocked
│  ├─ If terminal.AuthenticationAttempts >= 5:
│  │  └─ Reject with "Device blocked"
│  └─ If device blocked: Reject
│
├─ Step 3: Validate Session
│  ├─ Find: PosSession WHERE SessionId = input.SessionId
│  │                    AND TerminalId = terminal.Id
│  ├─ Check: session.IsExpired() == false
│  └─ If invalid/expired: Reject
│
├─ Step 4: Verify SIGN Key Alias
│  ├─ Check: terminal.PosSignKeyAlias == input.PosSignKeyAlias
│  │  Example: "KEY-QUALIF" must match
│  └─ If mismatch: Reject (tampering attempt)
│
├─ Step 5: Verify Timestamp Freshness
│  ├─ now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
│  ├─ diff = Math.Abs(now - input.PosGmtTimeMs)
│  ├─ Check: diff <= 300000  // 5 minutes in milliseconds
│  └─ If diff > 5 min: Reject (replay attack)
│
├─ Step 6: Decrypt Private Key & Validate Signature
│  ├─ decryptedKey = DataEncryptionService.Decrypt(
│      terminal.EncryptedSignKey)
│  │
│  ├─ Rebuild expected message:
│  │  expectedMessage = input.PosGmtTimeMs + "|" 
│  │                  + input.MerchantCode + "|0|" 
│  │                  + decryptedKey
│  │
│  ├─ Compute expected signature:
│  │  expectedSign1 = HMAC_SHA256(expectedMessage, key=decryptedKey)
│  │
│  ├─ Compare signatures (constant-time):
│  │  CryptographicOperations.FixedTimeEquals(
│  │    input.Sign1,
│  │    expectedSign1)
│  │
│  └─ IF MISMATCH:
│     ├─ Record failure: terminal.AuthenticationAttempts++
│     ├─ terminal.LastAuthenticationAttemptTime = NOW
│     ├─ Save terminal
│     └─ Reject with "Signature mismatch"
│
├─ Step 7: Record Success
│  ├─ terminal.LastAuthenticationTime = NOW
│  ├─ terminal.AuthenticationAttempts = 0 (reset counter)
│  ├─ session.RefreshActivity() // LastActivityAt = NOW
│  └─ Save both terminal and session
│
└─ Step 8: Return Auth Result
   └─ Return: { success=true, terminalId, actorId, merchantCode }

Response:
{
  "success": true,
  "terminalId": "term-uuid",
  "actorId": "merchant-uuid",
  "merchantCode": "72169608982914982—111"
}

Timeline: ~100-200ms total (decryption + HMAC + comparison)

───────────────────────────────────────────────────────────────────────

[PHASE 3: SUBSEQUENT REQUESTS]

Client includes in each payment request:
POST /api/payment/initiate
Headers:
  X-Merchant-Code: "72169608982914982—111"
  X-Device-Serial: "device-imei-12345"
  X-Session-Id: "550e8400-e29b-41d4-a716-446655440000"

Backend extracts from headers and:
├─ Calls: SoftPosAuthenticationService.ValidatePaymentAsync(...)
├─ Same signature validation happens on EACH request
└─ If valid, proceeds with payment

No separate "Bearer token" like hardware terminal
Validation happens per-request with fresh SIGN1 computation
```

---

## Side-by-Side Comparison

| Aspect | Hardware Terminal | Soft POS |
|--------|-------------------|----------|
| **Pattern** | Challenge-Response (RSA) | Signature-based (HMAC) |
| **Crypto** | RSA 2048-bit | HMAC-SHA256 |
| **Key Storage** | Terminal has private key | Backend has encrypted private key |
| **Public Key** | Stored in Terminal table | Not needed (symmetric key) |
| **Phase 0** | `verify-reference` (verify imprint) | None (device IMEI is identifier) |
| **Phase 1** | `initiate-auth` (generate challenge) | `init` (create session) |
| **Phase 2** | `complete-auth` (sign challenge) | `validate-payment` (verify SIGN1) |
| **Lookup Key** | ExternalTerminalId (TerminalCode) | MerchantCode |
| **Device ID** | SerialNumber (implicit) | SerialNumber (explicit IMEI) |
| **Frequency** | Once at startup → get session token | Every request (stateless) |
| **Session Model** | SessionToken (JWT, 24hr TTL) | PosSession (30min TTL) |
| **Per-Request Cost** | Minimal (token validation) | Higher (HMAC computation) |
| **Brute Force Protection** | Session timeout | AuthenticationAttempts counter |
| **Timestamp Validation** | Not required | Required (±5 min) |
| **Replay Protection** | Challenge is random | Timestamp + session nonce |
| **Constant-Time Compare** | No (RSA is safe) | Yes (HMAC requires timing-safe compare) |

---

## Integration Point Differences

### Query Changes

**Hardware Terminal (Current):**
```csharp
// In BillersAppService
var terminal = await _posAuthenticationService.GetTerminalByCodeAsync(
    request.TerminalCode);  // Lookup by code string
var entityId = terminal.Id;
```

**Soft POS (New):**
```csharp
// In BillersAppService
var merchantCode = ExtractFromAuthContext(); // From SIGN1 validation
var terminal = await _terminalRepository.FirstOrDefaultAsync(
    t => t.MerchantCode == merchantCode && t.IsSoftPos);
var entityId = terminal.Id;  // Same: still uses terminal.Id for actor lookup
```

### Session Validation Changes

**Hardware Terminal (Current):**
```csharp
// POSAuthenticationHandler
var (terminalId, sessionToken) = ExtractCredentials(); // Headers
var validationResult = await _posSessionValidationService.ValidateSessionAsync(
    terminalId, sessionToken);  // Remote call to POSAuthClient
```

**Soft POS (New):**
```csharp
// Inline validation
var merchantCode = ExtractFromHeaders();
var sign1 = ExtractSignature();
var result = await _softPosAuthenticationService.ValidatePaymentAsync(
    merchantCode, sign1, posGmtTimeMs, serialNumber, sessionId);
```

### Security Event Logging

**Hardware Terminal:**
- Log: Terminal ID, Challenge ID, signature verification result
- Audit trail: Who signed what challenge

**Soft POS:**
- Log: Merchant code, device serial, timestamp, signature result
- Audit trail: Which device, when, with what signature

---

## Database State Changes

### Terminal Entity After Each Phase

**Hardware Terminal:**
```
PHASE 0 (verify-reference):
├─ terminal.PublicKey = updated with new key
└─ Saved

PHASE 1 (initiate-auth):
├─ No terminal changes
└─ AuthChallenge table: new record created

PHASE 2 (complete-auth):
├─ Challenge marked as "Completed"
├─ SessionToken table: new record created
└─ Terminal unchanged
```

**Soft POS:**
```
PHASE 1 (init):
├─ terminal.LastAuthenticationTime = NOW
├─ terminal.AuthenticationAttempts = 0
├─ PosSession table: new record created
└─ Saved

PHASE 2 (validate-payment):
├─ terminal.LastAuthenticationTime = NOW
├─ terminal.AuthenticationAttempts = 0 (or ++1 if failed)
├─ PosSession.LastActivityAt = NOW
└─ Saved
```

---

## Timeline Comparison

### Hardware Terminal Total Auth Time
```
Verify Reference:     ~100ms (DB query + imprint verify)
Initiate Auth:        ~150ms (challenge generation)
Complete Auth:        ~200ms (RSA signature verify)
─────────────────────────
Total Startup:        ~450ms (one-time)
Per-Request:          ~50ms (token validation only)
```

### Soft POS Total Auth Time
```
Init Phase:           ~80ms (DB query + session creation)
Payment Request:      ~120ms (HMAC computation + verify)
─────────────────────────
Per Payment:          ~120ms (every time)
```

---

## Security Comparison

### Hardware Terminal
✓ RSA signature prevents forgery (mathematically hard to forge without private key)
✓ Each device has unique private key
✓ Session token prevents replay (one-time challenge pattern)
⚠ Challenge expires after 5 minutes
⚠ Public key is stored in database

### Soft POS
✓ HMAC-SHA256 prevents forgery
✓ Timestamp prevents replay (±5 min window)
✓ Session expiration (30 min)
✓ Device serial binding (IMEI tied to merchant)
✓ Brute force blocking (5 attempts → device blocked)
✓ Private key always encrypted at rest
⚠ Requires constant-time comparison (easy to miss)
⚠ Timestamp dependent on device clock accuracy

---

## Migration Impact

### No Changes Needed
- ✅ Bills filtering logic (still by actor)
- ✅ Payment processing (same flow)
- ✅ Permission model (same)
- ✅ PdvCode usage (same)

### Changes Required
- ❌ Terminal lookup (TerminalCode → MerchantCode)
- ❌ Auth validation (SessionToken → SIGN1)
- ❌ Database fields (add Soft POS columns)
- ❌ API endpoints (new /softpos-auth/ endpoints)

---

## Key Takeaways

1. **Different problem, different solution:**
   - Hardware terminal: Needs to prove it's real hardware (RSA challenge)
   - Soft POS: Needs to prove it has merchant's secret (HMAC signature)

2. **Per-request vs startup:**
   - Hardware: Auth once at startup, reuse token
   - Soft POS: Validate signature on each payment request

3. **Trust model differs:**
   - Hardware: Trust that TPE device is secure
   - Soft POS: Trust that merchant has protected private key

4. **Integration is minimal:**
   - Bills/billers filtering stays the same
   - Only auth handler changes
   - Terminal lookup changes from code to merchant code
