# Soft POS Using Terminal Code Approach (CORRECT)

## The Insight: Reuse Existing Terminal Model

Instead of adding MerchantCode, use the SAME Terminal registration that hardware TPE uses:
- `TerminalCode` (unique per Soft POS instance)
- `PDVCode` (links to merchant/actor)
- `SerialNumber` (device IMEI)

**Same verify-reference flow, just adapted for Soft POS!**

---

## Architecture

### Terminal Entity (No Breaking Changes)

Terminal already has everything needed:
```csharp
public class Terminal : TerminalBase
{
    // Existing fields (used for both TPE and Soft POS)
    public string ExternalTerminalId { get; set; }    // Terminal Code
    public Guid PdvId { get; set; }                    // Links to merchant/PDV
    public string SerialNumber { get; set; }           // Device IMEI
    
    // NEW: Just add Soft POS flag + config
    public bool IsSoftPos { get; set; }                // Flag: true for Soft POS
    public string? CMIMerchantCode { get; set; }       // From CMI: "72169608982914982—111"
    public string? PosSignKeyAlias { get; set; }       // From CMI: "KEY-QUALIF"
    public string? EncryptedSignKey { get; set; }      // Private key (encrypted)
    public int? CurrencyCode { get; set; }             // ISO 4217: 504
    public string? CurrencyAlpha { get; set; }         // "MAD"
    public int? CurrencyFraction { get; set; }         // Decimal places
    public string? DeviceType { get; set; }            // "PHONE" | "TABLET"
    
    // Security tracking
    public bool IsAuthorized { get; set; }
    public DateTime? LastAuthenticationTime { get; set; }
    public int AuthenticationAttempts { get; set; }
}
```

---

## Complete Soft POS Flow

### Phase 0: User Authentication & Terminal Registration

```
┌────────────────────────────────────┐
│ Soft POS Mobile App                │
│ (CMI Bills or standalone app)      │
└────────────────────────────────────┘

Step 1: User Logs In
├─ User enters credentials
├─ Backend authenticates user
└─ Returns: { userPdvCode, userMerchantInfo }

Step 2: App Gets Device Info
├─ getDeviceIMEI() → "device-imei-12345"
├─ getDeviceModel() → "Samsung Galaxy Tab S9"
└─ getDeviceType() → "TABLET"

Step 3: Generate/Retrieve Terminal Code
├─ TerminalCode = Generate unique code for this app instance
│  └─ Example: "SOFTPOS-USER-" + hash(IMEI + PDV)
│  └─ Or provided by backend during setup
└─ Store locally (encrypted)

Step 4: Call Verify Reference (ADAPTED FOR SOFT POS)

POST /api/posauthentication/terminals/verify-reference
{
  "terminalCode": "SOFTPOS-USER-ABC123",  // Unique Soft POS ID
  "pdvCode": "PDV-CASABLANCA-01",         // User's PDV
  "serialNumber": "device-imei-12345",    // Device IMEI
  "imprint": "hardware-fingerprint",      // Device integrity
  "publicKey": null,                      // Soft POS doesn't use RSA
  "isSoftPos": true,                      // 🆕 Flag
  "posSignKeyAlias": "KEY-QUALIF",        // 🆕 From CMI
  "signKey": "***REMOVED***"     // 🆕 From CMI (will be encrypted)
}

Backend (TerminalsAppService.VerifyTerminalAsync):
├─ Step 1: Lookup Terminal
│  └─ Query: WHERE ExternalTerminalId = 'SOFTPOS-USER-ABC123'
│
├─ Step 2: If NOT found → CREATE
│  ├─ Create Terminal:
│  │  ├─ ExternalTerminalId = "SOFTPOS-USER-ABC123"
│  │  ├─ PdvId = pdvInfo.ActorId
│  │  ├─ SerialNumber = "device-imei-12345"
│  │  ├─ IsSoftPos = true
│  │  ├─ CMIMerchantCode = "72169608982914982—111"
│  │  ├─ PosSignKeyAlias = "KEY-QUALIF"
│  │  ├─ EncryptedSignKey = Encrypt("***REMOVED***")
│  │  ├─ CurrencyCode = 504
│  │  ├─ CurrencyAlpha = "MAD"
│  │  ├─ CurrencyFraction = 2
│  │  ├─ DeviceType = "TABLET"
│  │  ├─ IsAuthorized = true
│  │  └─ ... other required fields
│  │
│  └─ Save as NEW Terminal
│
├─ Step 3: If FOUND → VERIFY & UPDATE
│  ├─ Check: terminal.SerialNumber == "device-imei-12345"
│  │  └─ If mismatch: REJECT (someone trying different device)
│  │
│  ├─ Check: terminal.PdvId == pdvInfo.ActorId
│  │  └─ If mismatch: REJECT (PDV changed?)
│  │
│  ├─ Verify imprint: VerifyTerminalImprint(...)
│  │  └─ Device integrity check
│  │
│  └─ If all valid: UPDATE
│     ├─ terminal.PublicKey = null (Soft POS doesn't use this)
│     ├─ terminal.IsAuthorized = true
│     ├─ terminal.LastAuthenticationTime = NOW
│     └─ Save Terminal
│
└─ Response:
   {
     "id": "terminal-uuid",
     "externalTerminalId": "SOFTPOS-USER-ABC123",
     "pdvCode": "PDV-CASABLANCA-01",
     "serialNumber": "device-imei-12345",
     "isSoftPos": true,
     "cmiMerchantCode": "72169608982914982—111",
     "posSignKeyAlias": "KEY-QUALIF",
     "currencyCode": 504,
     "currencyAlpha": "MAD",
     "deviceType": "TABLET",
     "isAuthorized": true,
     "isActive": true
   }
```

### Phase 1: Initiate Auth (Soft POS Adapted)

```
POST /api/posauthentication/terminals/{terminalId}/initiate-auth

Client sends:
{
  "challengeType": "SOFT_POS_HMAC",         // Changed from RSA
  "hardwareImprint": "device-imprint",
  "publicKey": null,                        // Not used for Soft POS
  "requestTimestamp": "2025-01-15T10:30:00Z"
}

Backend (TPEAuthenticationAppService - adapted):
├─ Step 1: Validate Terminal
│  └─ Get Terminal by terminalId
│  └─ Check: terminal.IsSoftPos == true
│  └─ Check: terminal.IsAuthorized == true
│
├─ Step 2: Generate Session Salt (not RSA challenge)
│  └─ salt = GenerateNonce() // 32 bytes
│
├─ Step 3: Create AuthChallenge
│  ├─ NEW AuthChallenge:
│  │  ├─ TerminalId = terminalId
│  │  ├─ ChallengeType = "SOFT_POS_HMAC"
│  │  ├─ ChallengeData = salt // Just the nonce
│  │  ├─ Status = Pending
│  │  └─ ExpiresAt = NOW + 30 minutes
│  └─ Save to database
│
└─ Response:
   {
     "challengeId": "challenge-uuid",
     "challengeData": "<base64-salt>",
     "challengeType": "SOFT_POS_HMAC",
     "expiresAt": "2025-01-15T11:00:00Z",
     "instructions": "Compute SIGN1 with the following steps: ..."
   }
```

### Phase 2: Complete Auth (SIGN1 Validation)

```
POST /api/posauthentication/terminals/{terminalId}/complete-auth

Client (Mobile App) does:
├─ Retrieve stored config from verify-reference response:
│  ├─ CMIMerchantCode = "72169608982914982—111"
│  ├─ PosSignKeyAlias = "KEY-QUALIF"
│  ├─ EncryptedSignKey = <from-response>
│  └─ Salt = <from-initiate-auth>
│
├─ Compute SIGN1:
│  ├─ posGmtTimeMs = System.currentTimeMillis()
│  ├─ message = "{posGmtTimeMs}|{CMIMerchantCode}|0|{EncryptedSignKey}"
│  ├─ SIGN1 = HMAC-SHA256(message, key=EncryptedSignKey)
│  └─ Example: "1705406400000|72169608982914982—111|0|***REMOVED***"
│
└─ Send to backend:
   {
     "challengeId": "challenge-uuid",
     "signature": "<base64-SIGN1>",      // HMAC result
     "sign1Timestamp": 1705406400000,    // posGmtTimeMs
     "responseTimestamp": "2025-01-15T10:31:00Z",
     "protocolVersion": "2.0"
   }

Backend (TPEAuthenticationAppService - adapted):
├─ Step 1: Retrieve & validate challenge
│  ├─ Find challenge by challengeId
│  ├─ Check: challenge.Status == Pending
│  ├─ Check: challenge.ExpiresAt > NOW
│  └─ Check: challenge.ChallengeType == "SOFT_POS_HMAC"
│
├─ Step 2: Retrieve Terminal & decrypt key
│  ├─ Get Terminal by terminalId
│  ├─ Check: terminal.IsSoftPos == true
│  └─ decryptedKey = DataEncryptionService.Decrypt(
│      terminal.EncryptedSignKey)
│
├─ Step 3: Verify SIGN1 signature
│  ├─ message = input.Sign1Timestamp + "|" 
│  │           + terminal.CMIMerchantCode + "|0|"
│  │           + decryptedKey
│  │
│  ├─ expectedSign1 = HMAC_SHA256(message, key=decryptedKey)
│  │
│  ├─ Compare using constant-time:
│  │  CryptographicOperations.FixedTimeEquals(
│  │    input.Signature, expectedSign1)
│  │
│  └─ IF MISMATCH: REJECT
│
├─ Step 4: Verify timestamp freshness
│  ├─ now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
│  ├─ diff = Math.Abs(now - input.Sign1Timestamp)
│  ├─ Check: diff <= 300000 // ±5 minutes
│  └─ IF TOO OLD: REJECT
│
├─ Step 5: Update challenge & create session
│  ├─ challenge.ResponseData = input.Signature
│  ├─ challenge.Status = Completed
│  │
│  ├─ Create SessionToken:
│  │  ├─ TerminalId = terminalId
│  │  ├─ Token = JWT(terminalId, isSoftPos=true)
│  │  ├─ ExpiresAt = NOW + 24 hours
│  │  └─ Status = Active
│  │
│  └─ Save both
│
├─ Step 6: Get permissions
│  └─ GetTerminalPermissionsAsync(terminal)
│
└─ Response:
   {
     "id": "challenge-uuid",
     "success": true,
     "sessionToken": "eyJ...",
     "expiresAt": "2025-01-16T10:31:00Z",
     "permissions": ["PAYMENT_INITIATE", "BILLS_READ", ...],
     "trustLevel": "HIGH",
     "isSoftPos": true,
     "nextAction": "READY_FOR_OPERATIONS"
   }
```

### Phase 3: Subsequent Requests (Same as Hardware TPE)

```
Client sends each request with:
Headers:
  Authorization: Bearer <sessionToken>
  X-Terminal-ID: <terminalId>

Backend:
├─ Extract headers
├─ Call: POSSessionValidationService.ValidateSessionAsync(...)
├─ If valid: Attach to claims
└─ Proceed with request (GetBillers, Payment, etc)
```

---

## Data Flow Summary

```
┌─────────────────────────────────────────────┐
│ User Authentication                         │
│ (Credentials → gets PDV info)               │
└─────────────────────────────────────────────┘
         │
         ├─ TerminalCode (generated or assigned)
         ├─ PDVCode (from user's merchant)
         └─ SerialNumber (device IMEI)
         │
         ↓
┌─────────────────────────────────────────────┐
│ POST /terminals/verify-reference            │
├─────────────────────────────────────────────┤
│ ✓ Lookup Terminal by TerminalCode           │
│ ✓ Verify PDVCode matches                    │
│ ✓ Verify SerialNumber matches (device IMEI) │
│ ✓ Create/Update Terminal (IsSoftPos=true)   │
│                                             │
│ Returns:                                    │
│ ├─ Terminal config                          │
│ ├─ CMIMerchantCode                          │
│ ├─ PosSignKeyAlias                          │
│ ├─ EncryptedSignKey                         │
│ └─ Currency info                            │
└─────────────────────────────────────────────┘
         │
         ├─ TerminalId (from verified terminal)
         │
         ↓
┌─────────────────────────────────────────────┐
│ POST /terminals/{terminalId}/initiate-auth  │
├─────────────────────────────────────────────┤
│ ✓ Validate terminal (IsSoftPos=true)        │
│ ✓ Generate salt nonce                       │
│ ✓ Create AuthChallenge (SOFT_POS_HMAC)      │
│                                             │
│ Returns:                                    │
│ ├─ ChallengeId                              │
│ └─ Salt                                     │
└─────────────────────────────────────────────┘
         │
         ├─ Compute SIGN1 = HMAC(timestamp|merchantCode|0|key)
         │
         ↓
┌─────────────────────────────────────────────┐
│ POST /terminals/{terminalId}/complete-auth  │
├─────────────────────────────────────────────┤
│ ✓ Validate challenge (SOFT_POS_HMAC)        │
│ ✓ Decrypt private key                       │
│ ✓ Verify SIGN1 signature                    │
│ ✓ Verify timestamp freshness (±5 min)       │
│ ✓ Create SessionToken                       │
│                                             │
│ Returns:                                    │
│ ├─ SessionToken (24hr TTL)                  │
│ ├─ Permissions                              │
│ └─ TrustLevel: HIGH                         │
└─────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────┐
│ App Ready for Operations                    │
│                                             │
│ - GetBillers (using sessionToken)           │
│ - GetBills (using sessionToken)             │
│ - InitiatePayment (using sessionToken)      │
│ - ConfirmPayment (using sessionToken)       │
└─────────────────────────────────────────────┘
```

---

## Mapping to GetBillers (Same as Before!)

```csharp
[RemoteService(false)]
public async Task<List<ListeCreancier>> GetFatouratiBillersAsync(
    GetBillersWithPaginationRequest request)
{
    // Extract TerminalCode from request (same as hardware TPE)
    var terminal = await _posAuthenticationService.GetTerminalByCodeAsync(
        request.TerminalCode);
    
    if (terminal == null)
        return new List<ListeCreancier>();
    
    // Check if Soft POS
    if (terminal.IsSoftPos)
    {
        // Use Soft POS merchant code for Fatourati
        var fatouratiRequest = new GetBillersRequest
        {
            CodeCreancier = null,  // Not used for Soft POS
            // ... other fields
        };
    }
    else
    {
        // Hardware TPE flow
        // ... existing code
    }
    
    // Rest is IDENTICAL
    var entityId = terminal.Id;
    var accessibleBills = await _billsAppService.GetBillsByActorAsync(
        entityId, null, ...);
    
    // ... filtering logic same as before
}
```

---

## Benefits of This Approach

✅ **Reuses existing Terminal model**
- No new lookup keys (TerminalCode already exists)
- No breaking changes to database

✅ **Reuses existing verify-reference flow**
- Same endpoint, just adapted for Soft POS
- Same TerminalCode + PDVCode + SerialNumber validation

✅ **Reuses existing auth handler**
- SessionToken validation works the same
- POSAuthenticationHandler unchanged

✅ **Clean separation**
- `IsSoftPos` flag distinguishes the two
- Each type has its own configuration fields
- No mixing of concerns

✅ **Matches user authentication flow**
- User logs in → gets PDVCode
- Device provides IMEI (SerialNumber)
- TerminalCode generated for this app instance
- Lookup Terminal with all three
- Get back all necessary config

✅ **Secure**
- SIGN1 validated on every use
- Private key encrypted at rest
- Timestamp prevents replay
- Device serial binding

---

## Database Changes (Minimal)

### Add to Terminal table:
```sql
ALTER TABLE Terminals ADD
    IsSoftPos BIT DEFAULT 0,
    CMIMerchantCode NVARCHAR(50),
    PosSignKeyAlias NVARCHAR(100),
    EncryptedSignKey NVARCHAR(MAX),
    CurrencyCode INT,
    CurrencyAlpha NVARCHAR(3),
    CurrencyFraction INT,
    DeviceType NVARCHAR(50),
    IsAuthorized BIT DEFAULT 0,
    LastAuthenticationTime DATETIME2,
    AuthenticationAttempts INT DEFAULT 0;

-- Index for fast lookup (existing)
CREATE INDEX idx_terminals_external_id 
    ON Terminals(ExternalTerminalId);
```

That's it! No new tables needed.

---

## Implementation Checklist

- [ ] Add fields to Terminal entity
- [ ] Add migration for database schema
- [ ] Adapt TerminalsAppService.VerifyTerminalAsync()
  - [ ] Handle `isSoftPos` flag in request
  - [ ] Encrypt private key
  - [ ] Create/update Terminal with Soft POS config
- [ ] Adapt TPEAuthenticationAppService
  - [ ] Support `SOFT_POS_HMAC` challenge type
  - [ ] Implement SIGN1 verification
  - [ ] Timestamp validation
  - [ ] Constant-time comparison
- [ ] Add helper method: `ComputeAndVerifyHMAC(...)`
- [ ] Update DTOs to include Soft POS fields
- [ ] Test both TPE and Soft POS flows
- [ ] Document API changes
