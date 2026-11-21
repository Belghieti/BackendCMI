# Soft POS Verify Reference Flow (Complete)

## Context: After User Authentication

```
User Opens App
    ↓
User Logs In (username + password)
    ↓
Backend returns: { pdvCode, pdvId, actorId, merchantInfo }
    ↓
User/App gets: { PDVCode, TerminalCode }
    ↓
App generates: Hardware Fingerprint + Device Token
    ↓
NOW: Call Verify Reference
```

---

## Complete Verify Reference Flow

### Step 1: App Prepares Data

```kotlin
// After user authentication

class SoftPosVerifyReferenceFlow {
    
    suspend fun verifyTerminal() {
        // Data from previous auth
        val pdvCode = secureStorage.getPdvCode()           // "PDV-CASABLANCA-01"
        val terminalCode = secureStorage.getTerminalCode() // "SOFTPOS-STORE-001"
        
        // Generate device identifiers (first time)
        val publicKey = generateRSAPublicKey()
        val privateKey = storePrivateKeyInSecureEnclave()  // Secure storage
        val hardwareFingerprint = generateHardwareFingerprint()
        
        // First request: Check if terminal exists
        val deviceToken = secureStorage.getDeviceToken()
        
        if (deviceToken == null) {
            // FIRST TIME REGISTRATION
            verifyAndRegisterDevice(
                terminalCode = terminalCode,
                pdvCode = pdvCode,
                publicKey = publicKey,
                hardwareFingerprint = hardwareFingerprint
            )
        } else {
            // SUBSEQUENT REQUESTS - Device already registered
            verifyExistingDevice(
                terminalCode = terminalCode,
                pdvCode = pdvCode,
                deviceToken = deviceToken,
                hardwareFingerprint = hardwareFingerprint
            )
        }
    }
    
    // FIRST TIME: Register and get device token
    private suspend fun verifyAndRegisterDevice(
        terminalCode: String,
        pdvCode: String,
        publicKey: String,
        hardwareFingerprint: String
    ) {
        val request = TerminalVerificationRequestDto(
            terminalCode = terminalCode,
            pdvCode = pdvCode,
            publicKey = publicKey,
            hardwareFingerprint = hardwareFingerprint,
            isFirstRegistration = true
        )
        
        val response = backend.verifyTerminal(request)
        // Response contains: deviceToken, terminalId, etc
        
        // Store for next time
        secureStorage.saveDeviceToken(response.deviceToken)
        secureStorage.saveTerminalId(response.terminalId)
    }
    
    // SUBSEQUENT: Just verify device is still authorized
    private suspend fun verifyExistingDevice(
        terminalCode: String,
        pdvCode: String,
        deviceToken: String,
        hardwareFingerprint: String
    ) {
        val request = TerminalVerificationRequestDto(
            terminalCode = terminalCode,
            pdvCode = pdvCode,
            deviceToken = deviceToken,
            hardwareFingerprint = hardwareFingerprint,
            isFirstRegistration = false
        )
        
        val response = backend.verifyTerminal(request)
        // Should succeed if everything matches
    }
}
```

---

## Step 2: Mobile Sends Verify Reference Request

### First Time (Registration)

```http
POST /api/posauthentication/terminals/verify-reference

Request Body:
{
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  
  "isFirstRegistration": true,
  
  "publicKey": "-----BEGIN PUBLIC KEY-----
    MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA2Z3qX2BTLS...
    -----END PUBLIC KEY-----",
  
  "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",
  
  "deviceModel": "Samsung Galaxy Tab S9",
  "deviceType": "TABLET"
}
```

### Subsequent Requests (Verify)

```http
POST /api/posauthentication/terminals/verify-reference

Request Body:
{
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  
  "isFirstRegistration": false,
  
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD="
}
```

---

## Step 3: Backend Processes Verify Reference

### Backend Logic (Detailed)

```csharp
[HttpPost]
[Route("verify-reference")]
public async Task<TerminalVerificationResponseDto> VerifyAndUpdateAsync(
    [FromBody] TerminalVerificationRequestDto input)
{
    Logger.LogInformation(
        "Verify Reference: TerminalCode={Code}, PDVCode={PDV}, FirstReg={First}",
        input.TerminalCode, input.PdvCode, input.IsFirstRegistration);

    try
    {
        // ═══════════════════════════════════════════════════════════════
        // PHASE 1: LOOKUP & VALIDATION
        // ═══════════════════════════════════════════════════════════════
        
        Logger.LogInformation("[Phase 1] Looking up Terminal by code: {Code}", 
            input.TerminalCode);
        
        var terminal = await _terminalRepository
            .FirstOrDefaultAsync(t => t.ExternalTerminalId == input.TerminalCode);

        // Check if terminal exists
        if (terminal != null && input.IsFirstRegistration)
        {
            // Terminal already exists - check if same merchant is re-registering
            Logger.LogInformation(
                "[Phase 1] Terminal already exists: {TerminalId}, checking PDV match");
            
            var pdv = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
            if (pdv == null)
                throw new BusinessException("PDV_NOT_FOUND");

            if (terminal.PdvId != pdv.ActorId)
            {
                throw new BusinessException("TERMINAL_CODE_IN_USE")
                    .WithData("message", "Terminal code is already registered to another merchant");
            }

            // Same merchant - allow re-registration with new token
            Logger.LogInformation(
                "[Phase 1] Re-registration of existing terminal for same merchant");
            
            // Continue to regenerate token
        }

        if (terminal == null && input.IsFirstRegistration)
        {
            // NEW REGISTRATION - Terminal doesn't exist yet
            Logger.LogInformation(
                "[Phase 1] Terminal not found - will create new");
            
            // Proceed to create new terminal
        }

        if (terminal == null && !input.IsFirstRegistration)
        {
            // ERROR: Device token sent but terminal not found
            Logger.LogWarning(
                "[Phase 1] Device token provided but terminal not found: {Code}",
                input.TerminalCode);
            
            throw new BusinessException("TERMINAL_NOT_FOUND")
                .WithData("message", "Device is not registered. Please register first.");
        }

        // ═══════════════════════════════════════════════════════════════
        // PHASE 2: PDV & MERCHANT VALIDATION
        // ═══════════════════════════════════════════════════════════════
        
        Logger.LogInformation("[Phase 2] Validating PDV: {PDV}", input.PdvCode);
        
        var pdvInfo = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
        if (pdvInfo == null)
        {
            throw new BusinessException("PDV_NOT_FOUND")
                .WithData("pdvCode", input.PdvCode);
        }

        if (!pdvInfo.ActorIsActive)
        {
            throw new BusinessException("PDV_NOT_ACTIVE")
                .WithData("pdvCode", input.PdvCode);
        }

        Logger.LogInformation(
            "[Phase 2] PDV valid: {ActorId}, Merchant: {MerchantName}",
            pdvInfo.ActorId, pdvInfo.ActorName);

        // ═══════════════════════════════════════════════════════════════
        // PHASE 3: HARDWARE BINDING VALIDATION
        // ═══════════════════════════════════════════════════════════════
        
        Logger.LogInformation(
            "[Phase 3] Validating hardware binding - FirstReg={First}",
            input.IsFirstRegistration);

        if (input.IsFirstRegistration)
        {
            // Validate public key for first registration
            await _cryptographyService.ValidateRSAPublicKeyAsync(input.PublicKey);
            
            Logger.LogInformation(
                "[Phase 3] Public key validated - Size: {KeySize}",
                input.PublicKey?.Length ?? 0);
        }
        else
        {
            // Validate device token & fingerprint for existing device
            if (terminal.SerialNumber != input.DeviceToken)
            {
                Logger.LogWarning(
                    "[Phase 3] Device token mismatch - Expected: {Expected}, Got: {Got}",
                    terminal.SerialNumber.Substring(0, 10) + "...",
                    input.DeviceToken.Substring(0, 10) + "...");
                
                throw new BusinessException("DEVICE_TOKEN_MISMATCH")
                    .WithData("message", "Device token does not match registered device");
            }

            // Validate hardware fingerprint hasn't changed
            var currentFingerprintHash = ComputeSHA256(input.HardwareFingerprint);
            if (terminal.Imprint != currentFingerprintHash)
            {
                Logger.LogWarning(
                    "[Phase 3] Hardware fingerprint mismatch - Device may have been modified");
                
                throw new BusinessException("HARDWARE_FINGERPRINT_MISMATCH")
                    .WithData("message", "Device hardware has changed. Please re-register.");
            }

            Logger.LogInformation("[Phase 3] Hardware binding validated successfully");
        }

        // ═══════════════════════════════════════════════════════════════
        // PHASE 4: CREATE OR UPDATE TERMINAL
        // ═══════════════════════════════════════════════════════════════
        
        Logger.LogInformation(
            "[Phase 4] Creating/Updating Terminal - FirstReg={First}",
            input.IsFirstRegistration);

        if (input.IsFirstRegistration)
        {
            // GENERATE DEVICE TOKEN
            var deviceToken = GenerateDeviceToken();
            
            Logger.LogInformation(
                "[Phase 4] Generated device token (first 10 chars): {Token}",
                deviceToken.Substring(0, 10) + "...");

            // COMPUTE FINGERPRINT HASH
            var fingerprintHash = ComputeSHA256(input.HardwareFingerprint);

            // CREATE NEW TERMINAL
            terminal = new Terminal(
                id: Guid.NewGuid(),
                actorId: pdvInfo.ActorId,
                pdvId: pdvInfo.ActorId,  // Same as actor for Soft POS
                terminalBrandId: Guid.Empty,
                terminalModelId: Guid.Empty,
                terminalOsId: Guid.Empty,
                terminalTypeId: await GetSoftPosTypeIdAsync(),
                terminalCapacityId: Guid.Empty,
                terminalStatusId: Guid.Empty,
                serialNumber: deviceToken,           // ← Device Token
                installationDate: DateTime.UtcNow,
                lastActivity: DateTime.UtcNow,
                batteryLevel: 0,
                signalStrength: 0,
                temperature: 0,
                uptime: 0,
                lastRebootTime: DateTime.UtcNow,
                configurationHash: "",
                imprint: fingerprintHash,            // ← Fingerprint Hash
                publicKey: input.PublicKey,          // ← Public Key
                parentActorId: Guid.Empty,
                externalTerminalId: input.TerminalCode
            );

            await _terminalRepository.InsertAsync(terminal);

            Logger.LogInformation(
                "[Phase 4] Terminal created: Id={Id}, Code={Code}, PDV={PDV}",
                terminal.Id, input.TerminalCode, input.PdvCode);
        }
        else
        {
            // UPDATE EXISTING TERMINAL
            terminal.LastActivity = DateTime.UtcNow;
            await _terminalRepository.UpdateAsync(terminal);

            Logger.LogInformation(
                "[Phase 4] Terminal updated: Id={Id}, LastActivity=now",
                terminal.Id);
        }

        // ═══════════════════════════════════════════════════════════════
        // PHASE 5: PREPARE RESPONSE
        // ═══════════════════════════════════════════════════════════════
        
        Logger.LogInformation("[Phase 5] Preparing response");

        var response = new TerminalVerificationResponseDto
        {
            Success = true,
            TerminalId = terminal.Id.ToString(),
            TerminalCode = terminal.ExternalTerminalId,
            PdvCode = input.PdvCode,
            DeviceToken = terminal.SerialNumber,
            
            // Return terminal config for Soft POS
            IsAuthorized = true,
            TerminalType = "SoftPOS",
            
            Message = input.IsFirstRegistration 
                ? "Device registered successfully" 
                : "Device verified successfully"
        };

        Logger.LogInformation(
            "[Phase 5] Response prepared - TerminalId={Id}, DeviceToken={Token}",
            response.TerminalId, response.DeviceToken.Substring(0, 10) + "...");

        return response;
    }
    catch (BusinessException ex)
    {
        Logger.LogWarning(ex, "[ERROR] Verify reference failed - Code: {Code}, Message: {Message}",
            ex.Code, ex.Message);
        throw;
    }
    catch (Exception ex)
    {
        Logger.LogError(ex, "[ERROR] Unexpected error during verify reference");
        throw new BusinessException("VERIFY_REFERENCE_FAILED")
            .WithData("message", "An unexpected error occurred");
    }
}

private string GenerateDeviceToken()
{
    var prefix = "dev_";
    var guid = Guid.NewGuid().ToString("N").Substring(0, 16);
    var timestamp = DateTime.UtcNow.Ticks.ToString().Substring(0, 10);
    return $"{prefix}{guid}_{timestamp}";
}

private string ComputeSHA256(string input)
{
    using var sha256 = System.Security.Cryptography.SHA256.Create();
    var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
    return Convert.ToBase64String(hashBytes);
}

private async Task<Guid> GetSoftPosTypeIdAsync()
{
    var softPosType = await _terminalTypeRepository
        .FirstOrDefaultAsync(t => t.Code == "SoftPOS");
    
    if (softPosType == null)
    {
        throw new BusinessException("SOFTPOS_TYPE_NOT_FOUND");
    }
    
    return softPosType.Id;
}
```

---

## Step 4: Backend Returns Response

### First Time Response

```json
{
  "success": true,
  "terminalId": "b7a5c8e2-9d3f-4a2b-8c1f-7e6d5c4b3a2f",
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "isAuthorized": true,
  "terminalType": "SoftPOS",
  "message": "Device registered successfully"
}
```

### Subsequent Response

```json
{
  "success": true,
  "terminalId": "b7a5c8e2-9d3f-4a2b-8c1f-7e6d5c4b3a2f",
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "isAuthorized": true,
  "terminalType": "SoftPOS",
  "message": "Device verified successfully"
}
```

---

## Step 5: Mobile App Stores Response

```kotlin
// Store returned values
secureStorage.saveDeviceToken(response.deviceToken)
secureStorage.saveTerminalId(response.terminalId)
secureStorage.saveTerminalCode(response.terminalCode)
secureStorage.savePdvCode(response.pdvCode)

// Ready to use app now
showMainScreen()
```

---

## Complete Sequence Diagram

```
Mobile App                          Backend                      Database
    │                                  │                              │
    ├─ User logs in                    │                              │
    │  (gets PDV)                      │                              │
    │                                  │                              │
    ├─ Generate RSA keys               │                              │
    ├─ Generate fingerprint            │                              │
    │                                  │                              │
    ├─ POST /verify-reference ────────→│                              │
    │  (terminalCode + publicKey +     │                              │
    │   fingerprint + pdvCode)         │                              │
    │                                  ├─ Find PDV in gRPC           │
    │                                  │                             ↓
    │                                  │ (gRPC call to MerchantConfig)
    │                                  │                             ↑
    │                                  ├─ Validate hardware          │
    │                                  │                              │
    │                                  ├─ Generate device token      │
    │                                  │                              │
    │                                  ├─ Create Terminal ──────────→│
    │                                  │                              ├─ INSERT Terminal
    │                                  │                              │  (with token + fingerprint)
    │                                  │                             ↓
    │                                  │                              │
    │  ←────────────────────────────────── Response                  │
    │     (deviceToken +                   (success=true)            │
    │      terminalId)                                               │
    │                                                                 │
    ├─ Store token locally                                           │
    │  (encrypted)                                                   │
    │                                                                 │
    └─ Ready for API calls                                           │
```

---

## What Gets Stored on Device

```kotlin
After successful verify-reference:

SecureStorage:
├─ device_token = "dev_abc123xyz7890_1705406400"
├─ terminal_id = "b7a5c8e2-9d3f-4a2b-8c1f-7e6d5c4b3a2f"
├─ terminal_code = "SOFTPOS-STORE-001"
├─ pdv_code = "PDV-CASABLANCA-01"
├─ public_key = "-----BEGIN PUBLIC KEY-----..."
├─ private_key = (in Secure Enclave)
└─ hardware_fingerprint = "AbCdEfGhIjKlMnOpQrStUv..."
```

---

## What Gets Stored in Database

```sql
INSERT INTO Terminals:
├─ Id: b7a5c8e2-9d3f-4a2b-8c1f-7e6d5c4b3a2f
├─ ExternalTerminalId: "SOFTPOS-STORE-001"
├─ SerialNumber: "dev_abc123xyz7890_1705406400"     ← Device Token
├─ Imprint: "AbCdEfGhIjKlMnOpQrStUv..."             ← Fingerprint Hash
├─ PublicKey: "-----BEGIN PUBLIC KEY-----..."       ← Device's Public Key
├─ PdvId: <merchant-pdv-id>
├─ ActorId: <merchant-actor-id>
├─ TerminalTypeId: <softpos-type-id>
├─ InstallationDate: 2025-01-15T10:30:00Z
└─ LastActivity: 2025-01-15T10:30:00Z
```

---

## Next Step: GetBillers

Now app can call:

```
POST /api/billers/get-fatourati-billers
{
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUv..."
}
```

Backend verifies token + fingerprint + looks up Terminal → Returns bills!
