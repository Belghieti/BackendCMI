# Flow Comparison: Hardware Terminal vs Soft POS

## Current Architecture (Hardware Terminal / TPE)

```
CMI Bills Mobile App (TPE Client)
         ↓
    Uses: TerminalCode
         ↓
[POSAuthClient] ← Validates session with sessionToken
         ↓
    Gets Terminal by code
         ↓
[MerchantConfiguration] GetBillers
    ├─ Fetch terminal (by code)
    ├─ Get actor ID from terminal
    ├─ Filter bills by actor permissions
    └─ Return filtered Fatourati billers
         ↓
[Payment Service] Initiate Payment
    ├─ Uses PdvCode (not terminal code)
    ├─ Gets PDV details via gRPC
    └─ Creates payment record
         ↓
[Payment Service] Confirm Payment
    ├─ Hardware terminal processes card
    ├─ Terminal sends confirmation back
    ├─ Backend confirms via Fatourati
    └─ Updates payment status
         ↓
Hardware Terminal (Separate Device)
    └─ Displays UI
    └─ Card reader
    └─ Sends confirmation
```

### Current Database Lookups

**From `BillersAppService.cs` line 96:**
```csharp
// Step 1: Get Terminal by Code (from TerminalCode in request)
var terminal = await _posAuthenticationService.GetTerminalByCodeAsync(request.TerminalCode);

// Step 2: Use terminal.ActorId to determine merchant
entityId = terminal.Id; // Use as actor reference

// Step 3: Filter bills by this actor
var accessibleBills = await _billsAppService.GetBillsByActorAsync(entityId);

// Step 4: Return only billers merchant has access to
```

### Current Fields Used:
- **TerminalCode** (string) - Mobile app identifies itself with code
- **Terminal.Id** (Guid) - Links to actor permissions
- **Terminal.ActorId** (Guid) - Merchant reference
- **Terminal.SerialNumber** (string) - Device IMEI (currently unused for Soft POS)
- **Terminal.ExternalTerminalId** (string) - External system reference

### Session Validation (Current)
```
[POSAuthenticationHandler]
    ├─ Extract headers:
    │  ├─ X-Terminal-ID (terminal code)
    │  └─ X-Session-Token (session token from init)
    │
    └─ ValidateSessionAsync()
        ├─ Call POSAuthClient /validate-session endpoint
        ├─ Return: { SessionId, ExpiresAt, Permissions }
        └─ Create claims with terminal identity
```

---

## New Architecture (Soft POS)

```
CMI Bills Mobile App (Acts as TPE itself!)
    ├─ No longer needs TerminalCode
    ├─ Retrieves own device IMEI (SerialNumber)
    └─ Retrieves MerchantCode from configuration
         ↓
[POSAuthClient] Phase 1: INIT
    ├─ Endpoint: POST /api/softpos-auth/init
    ├─ Sends:
    │  ├─ merchantCode: "72169608982914982—111"
    │  ├─ terminalSerialNumber: "device-imei-12345"
    │  └─ deviceType: "PHONE" | "TABLET"
    │
    └─ Returns:
       ├─ sessionId: "uuid"
       ├─ expiresAt: DateTime
       └─ salt: "nonce-for-signing"
         ↓
Backend validates:
    ├─ Lookup Terminal.MerchantCode
    ├─ Verify Terminal.SerialNumber matches device IMEI
    ├─ Verify Terminal.IsAuthorized == true
    └─ Verify Terminal.IsDeviceBlocked() == false
         ↓
[MerchantConfiguration] GetBillers
    ├─ No longer needs TerminalCode
    ├─ Fetch terminal by: MerchantCode
    ├─ Get actor ID from terminal (same as before)
    ├─ Filter bills by actor permissions (same as before)
    └─ Return filtered Fatourati billers
         ↓
[POSAuthClient] Phase 2: AUTH (on each payment)
    ├─ Endpoint: POST /api/softpos-auth/validate-payment
    ├─ Client computes SIGN1:
    │  ├─ message = "{posGmtTimeMs}|{merchantCode}|0|{key}"
    │  ├─ SIGN1 = HMAC-SHA256(message)
    │  └─ key = private key from CMI
    │
    ├─ Sends:
    │  ├─ merchantCode: "72169608982914982—111"
    │  ├─ posSignKeyAlias: "KEY-QUALIF"
    │  ├─ sign1: "base64-encoded-hash"
    │  ├─ posGmtTimeMs: 1705406400000
    │  ├─ terminalSerialNumber: "device-imei-12345"
    │  └─ sessionId: "uuid-from-init"
    │
    └─ Returns:
       ├─ success: true
       ├─ authToken: "jwt-for-softpos"
       └─ terminalId: "uuid"
         ↓
Backend validates signature:
    ├─ Find Terminal by MerchantCode
    ├─ Decrypt EncryptedSignKey
    ├─ Recompute expected SIGN1
    ├─ Compare signatures (constant-time)
    ├─ Verify timestamp freshness (±5 min)
    ├─ Update Terminal.LastAuthenticationTime
    └─ Track Terminal.AuthenticationAttempts
         ↓
[Payment Service] Initiate Payment
    ├─ Receives auth token from Soft POS
    ├─ Uses MerchantCode to identify merchant
    ├─ Gets actor ID from terminal
    ├─ Creates payment record (same as before)
    └─ Requests app-to-app call to Soft POS
         ↓
Soft POS App (CMI Tap to Mobile)
    ├─ Receives payment request from CMI Bills
    ├─ Displays UI (no separate hardware)
    ├─ Card reader built into phone
    ├─ User taps card
    └─ Returns confirmation
         ↓
[Payment Service] Confirm Payment
    ├─ Soft POS confirms via callback
    ├─ Backend confirms via Fatourati (same as before)
    └─ Updates payment status (same as before)
```

### New Database Lookups

**Changes to `BillersAppService.cs`:**
```csharp
// OLD: Step 1 - Get Terminal by Code
var terminal = await _posAuthenticationService.GetTerminalByCodeAsync(request.TerminalCode);

// NEW: Step 1 - Get Terminal by MerchantCode (from auth context)
var terminal = await _terminalRepository.FirstOrDefaultAsync(
    t => t.MerchantCode == merchantCode && t.IsSoftPos);

// Rest is SAME:
// Step 2-4: Filter bills by actor, return filtered billers
```

### New Fields Used:
- **Terminal.MerchantCode** (string) - CMI identifier: "72169608982914982—111"
- **Terminal.SerialNumber** (string) - Device IMEI: matches device
- **Terminal.IsSoftPos** (bool) - Flag: true for Soft POS
- **Terminal.EncryptedSignKey** (string) - Private key (encrypted at rest)
- **Terminal.PosSignKeyAlias** (string) - App alias: "KEY-QUALIF"
- **Terminal.CurrencyCode** (int) - ISO 4217: 504
- **Terminal.CurrencyAlpha** (string) - ISO: "MAD"
- **Terminal.CurrencyFraction** (int) - Decimal places: 2
- **Terminal.IsAuthorized** (bool) - Device whitelisted for merchant
- **Terminal.LastAuthenticationTime** (DateTime) - Last successful auth
- **Terminal.AuthenticationAttempts** (int) - Failed attempt counter

---

## Side-by-Side Comparison

| Aspect | Hardware Terminal | Soft POS |
|--------|-------------------|----------|
| **Device Type** | Separate TPE hardware | Mobile phone/tablet |
| **Identification** | TerminalCode (string) | MerchantCode + SerialNumber (IMEI) |
| **Authentication** | Session token | Cryptographic signature (SIGN1) |
| **Session Init** | Uses X-Terminal-ID header | POST /softpos-auth/init |
| **Payment Auth** | Implicit in session | POST /softpos-auth/validate-payment + SIGN1 |
| **Signature Key** | Not used | HMAC-SHA256 (private key) |
| **Card Reader** | Hardware reader on terminal | Mobile device NFC/tap reader |
| **UI Display** | Terminal screen | Mobile app screen |
| **App-to-App** | No | Yes (CMI Bills ↔ Soft POS) |
| **Timestamp Validation** | Not required | Required (±5 min) |
| **Brute Force Protection** | Session timeout | AuthenticationAttempts + device block |
| **Database Lookup** | Terminal.Code | Terminal.MerchantCode |
| **Bills Filter** | By terminal.ActorId | By terminal.ActorId (same) |

---

## Key Integration Points That Change

### 1. Auth Handler (POSAuthenticationHandler)

**Current:**
```csharp
// ExtractCredentials() gets terminal ID from headers
var terminalId = Request.Headers["X-Terminal-ID"];
var sessionToken = Request.Headers["X-Session-Token"];

// Validates via remote service
var validationResult = await _posSessionValidationService.ValidateSessionAsync(
    terminalId, sessionToken);
```

**New (Soft POS):**
```csharp
// Still gets terminal ID but from MerchantCode + IMEI
// Can extract from auth context or custom headers
var merchantCode = Request.Headers["X-Merchant-Code"];
var deviceSerial = Request.Headers["X-Device-Serial"];

// Signature validation on each request
var authResult = await _softPosAuthenticationService.ValidatePaymentAsync(
    merchantCode, sign1, posGmtTimeMs, deviceSerial, sessionId);
```

### 2. Billers Service (GetBillers)

**Current:**
```csharp
var terminal = await _posAuthenticationService.GetTerminalByCodeAsync(
    request.TerminalCode);  // ← Request has TerminalCode
```

**New (Soft POS):**
```csharp
// Extract from auth context or request
var merchantCode = "72169608982914982—111";
var terminal = await _terminalRepository.FirstOrDefaultAsync(
    t => t.MerchantCode == merchantCode && t.IsSoftPos);  // ← Use MerchantCode
```

### 3. Payment Service

**Current:**
```csharp
// Payment uses PdvCode, Terminal is separate concern
public async Task<InitiatePaymentResultDto> InitiatePaymentAsync(
    InitiatePaymentDto input)
{
    // input.PdvCode is used, not terminal
    var pdv = await _merchantConfigService.GetPdvByCodeAsync(
        input.PdvCode);
}
```

**New (Soft POS):**
```csharp
// Payment still uses PdvCode, but now validated via MerchantCode
public async Task<InitiatePaymentResultDto> InitiatePaymentAsync(
    InitiatePaymentDto input)
{
    // Verify merchant is authorized via soft POS auth
    var terminal = await _terminalRepository.FirstOrDefaultAsync(
        t => t.MerchantCode == input.MerchantCode && t.IsSoftPos);
    
    // Rest is same
    var pdv = await _merchantConfigService.GetPdvByCodeAsync(
        input.PdvCode);
}
```

---

## Data Flow Changes Summary

### Current: Request → Terminal → Actor → Bills → Billers
```
TerminalCode (client)
    ↓
Terminal.Id (lookup)
    ↓
Terminal.ActorId (reference)
    ↓
Bills filtered by ActorId
    ↓
Return billers merchant has access to
```

### New: Request → MerchantCode + IMEI → Terminal → Actor → Bills → Billers
```
MerchantCode + SerialNumber (client)
    ↓
Terminal.MerchantCode (lookup)
    ↓
Verify Terminal.SerialNumber matches device
    ↓
Validate SIGN1 signature (new auth layer)
    ↓
Terminal.ActorId (reference, same)
    ↓
Bills filtered by ActorId (same)
    ↓
Return billers merchant has access to (same)
```

---

## Session Management Changes

### Current: Session-based
```
Init: Create session with TTL
Per-request: Validate session (implicit in token)
Expire: After TTL or logout

Storage: In-memory or Redis
```

### New: Signature-based with Session validation
```
Init: Create session with TTL + salt
Per-request: 
    ├─ Validate session (not expired)
    ├─ Validate SIGN1 signature
    └─ Verify timestamp freshness
Expire: After TTL or after 5 failed attempts

Storage: Database (PosSession table)
Security: Cryptographic + timestamp
```

---

## Configuration Changes Needed

### In appsettings.json

**New section for Soft POS:**
```json
{
  "SoftPos": {
    "Enabled": true,
    "SessionTimeoutMinutes": 30,
    "TimestampToleranceMinutes": 5,
    "MaxAuthenticationAttempts": 5,
    "BlockDurationMinutes": 15
  }
}
```

---

## What Stays the Same

1. ✓ **PdvCode** - Still used for payment processing
2. ✓ **Actor hierarchy** - Still used for permissions
3. ✓ **Bill filtering** - Same logic (by actor)
4. ✓ **Payment flow** - Confirmation/Annulation same
5. ✓ **Fatourati integration** - No changes
6. ✓ **Payment methods** - All still supported

---

## What Changes

1. ✗ **Authentication method** - From session token to SIGN1 signature
2. ✗ **Terminal lookup** - From TerminalCode to MerchantCode
3. ✗ **Device identification** - From implicit to explicit (IMEI)
4. ✗ **Session model** - From implicit to explicit (PosSession entity)
5. ✗ **Signature validation** - New crypto layer required
6. ✗ **Hardware dependency** - Removed (mobile is the terminal)

---

## Migration Strategy

### Phase 1: Extend Terminal Entity
- Add Soft POS fields to Terminal table
- Add IsSoftPos discriminator flag
- Create migration

### Phase 2: Implement Soft POS Service
- Create SoftPosAuthenticationService
- Add signature validation logic
- Create PosSession entity + repository

### Phase 3: Add API Endpoints
- POST /api/softpos-auth/init
- POST /api/softpos-auth/validate-payment

### Phase 4: Update Billers Service
- Support both TerminalCode (old) and MerchantCode (new)
- Use IsSoftPos flag to route logic

### Phase 5: Update Auth Handler
- Support both session token (old) and SIGN1 (new)
- Route based on request headers

### Phase 6: Test & Rollout
- Integration tests for both flows
- Feature flag to switch between modes
- Gradual rollout to merchants
