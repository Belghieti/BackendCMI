# Soft POS Implementation Guide

Complete step-by-step implementation for Soft POS device verification using device tokens and hardware fingerprinting.

---

## Phase 1: Database Seed Data (NO SCHEMA CHANGES)

### Add SoftPOS TerminalType

```sql
-- If SoftPOS type doesn't exist
INSERT INTO TerminalTypes (Id, Code, Name, CreationTime)
VALUES (NEWID(), 'SoftPOS', 'Soft POS Mobile Device', GETUTCDATE())
WHERE NOT EXISTS (SELECT 1 FROM TerminalTypes WHERE Code = 'SoftPOS');
```

**Terminal table structure** (no changes, use existing fields):
```
Terminal
├─ Id: Guid (PK)
├─ ExternalTerminalId: string ← TerminalCode ("SOFTPOS-ABC123")
├─ SerialNumber: string ← Device token ("dev_abc123xyz7890_1705406400")
├─ PublicKey: string ← Device's public key for signature verification
├─ Imprint: string ← Hardware fingerprint SHA256 hash
├─ PdvId: Guid ← Link to merchant PDV
├─ TerminalTypeId: Guid ← Reference to SoftPOS type
├─ LastActivity: DateTime
└─ ... other existing fields
```

---

## Phase 2: DTOs

### Create Register Soft POS Device Request

**File:** `services/posauthentication/CMIBills.POSAuthentication.Contracts/Services/Dtos/Terminals/RegisterSoftPosDeviceRequestDto.cs`

```csharp
namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    public class RegisterSoftPosDeviceRequestDto
    {
        /// <summary>First-time registration - includes public key and hardware fingerprint</summary>
        public string Username { get; set; }
        public string Password { get; set; }
        
        /// <summary>Optional: User-provided terminal code (e.g., "SOFTPOS-STORE-001")</summary>
        /// If null, backend generates: "SOFTPOS-" + Guid.NewGuid().ToString().Substring(0, 8)
        public string TerminalCode { get; set; }
        
        /// <summary>PDV code from merchant config (e.g., "PDV-CASABLANCA-01")</summary>
        public string PdvCode { get; set; }
        
        /// <summary>Device public key (RSA public key in PEM format)</summary>
        public string PublicKey { get; set; }
        
        /// <summary>Hardware fingerprint: SHA256(device_model|manufacturer|serial|build|android_id)</summary>
        public string HardwareFingerprint { get; set; }
        
        /// <summary>Device model name (e.g., "Samsung Galaxy Tab S9")</summary>
        public string DeviceModel { get; set; }
        
        /// <summary>Device type (e.g., "TABLET", "PHONE")</summary>
        public string DeviceType { get; set; }
    }
}
```

### Create Soft POS Verify Reference Request

**File:** `services/posauthentication/CMIBills.POSAuthentication.Contracts/Services/Dtos/Terminals/SoftPosVerifyReferenceRequestDto.cs`

```csharp
namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    public class SoftPosVerifyReferenceRequestDto
    {
        /// <summary>Merchant terminal code (e.g., "SOFTPOS-STORE-001")</summary>
        public string TerminalCode { get; set; }
        
        /// <summary>PDV code from merchant (e.g., "PDV-CASABLANCA-01")</summary>
        public string PdvCode { get; set; }
        
        /// <summary>Device registration token (from initial registration)</summary>
        public string DeviceToken { get; set; }
        
        /// <summary>Current hardware fingerprint for device binding verification</summary>
        public string HardwareFingerprint { get; set; }
        
        /// <summary>RSA signature of: {DeviceToken}|{HardwareFingerprint}|{Timestamp}</summary>
        public string Signature { get; set; }
        
        /// <summary>Request timestamp (milliseconds) for replay attack prevention</summary>
        public long Timestamp { get; set; }
    }
}
```

### Create Registration Response DTO

**File:** `services/posauthentication/CMIBills.POSAuthentication.Contracts/Services/Dtos/Terminals/RegisterSoftPosDeviceResponseDto.cs`

```csharp
namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    public class RegisterSoftPosDeviceResponseDto
    {
        public bool Success { get; set; }
        
        /// <summary>Backend-generated device token (store encrypted on device)</summary>
        public string DeviceToken { get; set; }
        
        /// <summary>Terminal code (e.g., "SOFTPOS-ABC123")</summary>
        public string TerminalCode { get; set; }
        
        /// <summary>PDV code for reference</summary>
        public string PdvCode { get; set; }
        
        /// <summary>Terminal UUID for storage on device</summary>
        public Guid TerminalId { get; set; }
        
        public string Message { get; set; }
    }
}
```

---

## Phase 3: Service Implementation

### 1. Extend TerminalsAppService with Soft POS Methods

**File:** `services/posauthentication/CMIBills.POSAuthentication/Services/Terminals/TerminalsAppService.Extended.cs`

Add these methods to `TerminalsAppService` class:

```csharp
/// <summary>
/// Register a new Soft POS device
/// Phase 1: Mobile app calls with credentials + public key + hardware fingerprint
/// Response: Backend-generated device token
/// </summary>
[HttpPost]
[Route("register-softpos-device")]
[AllowAnonymous]
public async Task<RegisterSoftPosDeviceResponseDto> RegisterSoftPosDeviceAsync(
    [FromBody] RegisterSoftPosDeviceRequestDto input)
{
    try
    {
        _logger.LogInformation(
            "Registering Soft POS device - TerminalCode={TerminalCode}, PdvCode={PdvCode}",
            input.TerminalCode, input.PdvCode);

        // Step 1: Authenticate user
        var user = await UserManager.FindByNameAsync(input.Username);
        if (user == null)
            throw new BusinessException("USER_NOT_FOUND")
                .WithData("username", input.Username);

        // Verify password
        var passwordHasher = LazyServiceProvider.LazyGetService<IPasswordHasher<User>>();
        var passwordValid = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, input.Password);
        if (passwordValid == PasswordVerificationResult.Failed)
            throw new BusinessException("INVALID_PASSWORD");

        // Step 2: Get user's PDV
        var pdv = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
        if (pdv == null)
            throw new BusinessException("PDV_NOT_FOUND")
                .WithData("PdvCode", input.PdvCode);

        // Verify user is associated with this PDV
        var userPdv = await _merchantConfigService.GetUserPdvAsync(user.Id);
        if (userPdv?.ActorId != pdv.ActorId)
            throw new BusinessException("USER_PDV_MISMATCH");

        // Step 3: Check if TerminalCode already exists
        var existingTerminal = await _terminalRepository
            .FirstOrDefaultAsync(t => t.ExternalTerminalId == input.TerminalCode);

        if (existingTerminal != null)
        {
            // Re-registration: same merchant, generate NEW token to invalidate old device
            if (existingTerminal.PdvId == pdv.ActorId)
            {
                var newToken = GenerateDeviceToken();
                existingTerminal.SerialNumber = newToken;
                existingTerminal.PublicKey = input.PublicKey;
                existingTerminal.Imprint = _cryptographyService
                    .GenerateHardwareImprint(input.HardwareFingerprint, "");
                existingTerminal.LastActivity = DateTime.UtcNow;
                
                await _terminalRepository.UpdateAsync(existingTerminal);

                _logger.LogInformation(
                    "Soft POS device re-registered: TerminalCode={Code}, new token issued",
                    input.TerminalCode);

                return new RegisterSoftPosDeviceResponseDto
                {
                    Success = true,
                    DeviceToken = newToken,
                    TerminalCode = input.TerminalCode,
                    TerminalId = existingTerminal.Id,
                    PdvCode = input.PdvCode,
                    Message = "Device re-registered with new token"
                };
            }

            // Different merchant trying to use same terminal code
            throw new BusinessException("TERMINAL_CODE_IN_USE")
                .WithData("message", "This terminal code is already registered to another merchant");
        }

        // Step 4: Generate device token
        var deviceToken = GenerateDeviceToken();

        // Step 5: Generate terminal code if not provided
        var terminalCode = string.IsNullOrEmpty(input.TerminalCode)
            ? $"SOFTPOS-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}"
            : input.TerminalCode;

        // Step 6: Get SoftPOS TerminalType ID
        var softPosType = await _terminalRepository.GetDbContext().Set<TerminalType>()
            .FirstOrDefaultAsync(t => t.Code == "SoftPOS");

        if (softPosType == null)
            throw new BusinessException("SOFTPOS_TERMINAL_TYPE_NOT_FOUND");

        // Step 7: Create Terminal
        var terminal = new Terminal
        {
            Id = Guid.NewGuid(),
            ActorId = pdv.ActorId,
            PdvId = pdv.ActorId,
            TerminalTypeId = softPosType.Id,
            ExternalTerminalId = terminalCode,
            SerialNumber = deviceToken,        // Store device token, not IMEI
            PublicKey = input.PublicKey,       // Store public key for signature verification
            Imprint = _cryptographyService.GenerateHardwareImprint(
                input.HardwareFingerprint, ""),  // Hash of hardware fingerprint
            InstallationDate = DateTime.UtcNow,
            LastActivity = DateTime.UtcNow,
            BatteryLevel = 0,
            SignalStrength = 0,
            Temperature = 0,
            Uptime = 0,
            LastRebootTime = DateTime.UtcNow,
            ConfigurationHash = "",
            TerminalBrandId = Guid.Empty,
            TerminalModelId = Guid.Empty,
            TerminalOsId = Guid.Empty,
            TerminalCapacityId = Guid.Empty,
            TerminalStatusId = Guid.Empty,
            ParentActorId = Guid.Empty,
            MacAddress = ""
        };

        await _terminalRepository.InsertAsync(terminal);

        _logger.LogInformation(
            "Soft POS device registered: Token={Token}, TerminalCode={Code}, PDV={PDV}",
            deviceToken, terminalCode, input.PdvCode);

        return new RegisterSoftPosDeviceResponseDto
        {
            Success = true,
            DeviceToken = deviceToken,
            TerminalCode = terminalCode,
            TerminalId = terminal.Id,
            PdvCode = input.PdvCode,
            Message = "Device registered successfully"
        };
    }
    catch (BusinessException)
    {
        throw;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Soft POS registration failed");
        throw new BusinessException("REGISTRATION_FAILED")
            .WithData("error", ex.Message);
    }
}

/// <summary>
/// Verify Soft POS device on every request
/// Phase 2: Mobile calls verify-reference with device token + hardware fingerprint + signature
/// Backend validates all three layers of binding
/// </summary>
[HttpPost]
[Route("verify-softpos-reference")]
[AllowAnonymous]
public async Task<TerminalDto> VerifySoftPosReferenceAsync(
    [FromBody] SoftPosVerifyReferenceRequestDto input)
{
    try
    {
        _logger.LogInformation(
            "Verifying Soft POS device - TerminalCode={TerminalCode}, Timestamp={Timestamp}",
            input.TerminalCode, input.Timestamp);

        // Phase 1: Lookup Terminal by TerminalCode
        var terminal = await _terminalRepository
            .FirstOrDefaultAsync(t => t.ExternalTerminalId == input.TerminalCode);

        if (terminal == null)
            throw new BusinessException("TERMINAL_NOT_FOUND")
                .WithData("TerminalCode", input.TerminalCode);

        // Phase 2: Verify Terminal is SoftPOS type
        var terminalType = await _terminalRepository.GetDbContext()
            .Set<TerminalType>()
            .FirstOrDefaultAsync(t => t.Id == terminal.TerminalTypeId);

        if (terminalType?.Code != "SoftPOS")
            throw new BusinessException("INVALID_TERMINAL_TYPE")
                .WithData("message", "Terminal is not a Soft POS device");

        // Phase 3: Verify device token (Layer 1: Token Binding)
        if (terminal.SerialNumber != input.DeviceToken)
        {
            _logger.LogWarning(
                "Soft POS device token mismatch for TerminalCode={Code}: Expected={Expected}, Got={Got}",
                input.TerminalCode, terminal.SerialNumber, input.DeviceToken);

            throw new BusinessException("DEVICE_TOKEN_MISMATCH")
                .WithData("message", "This device is not authorized for this terminal");
        }

        // Phase 4: Verify hardware fingerprint (Layer 2: Hardware Binding)
        var expectedFingerprintHash = _cryptographyService
            .GenerateHardwareImprint(input.HardwareFingerprint, "");

        if (terminal.Imprint != expectedFingerprintHash)
        {
            _logger.LogWarning(
                "Soft POS hardware fingerprint mismatch for TerminalCode={Code}: Expected={Expected}, Got={Got}",
                input.TerminalCode, terminal.Imprint, expectedFingerprintHash);

            throw new BusinessException("HARDWARE_FINGERPRINT_MISMATCH")
                .WithData("message", "Device hardware has changed. Please re-register.");
        }

        // Phase 5: Verify RSA signature (Layer 3: Cryptographic Proof)
        if (!string.IsNullOrEmpty(input.Signature) && !string.IsNullOrEmpty(terminal.PublicKey))
        {
            var signatureData = $"{input.DeviceToken}|{input.HardwareFingerprint}|{input.Timestamp}";
            
            var isValidSignature = await _cryptographyService.VerifyRSASignatureAsync(
                signatureData,
                input.Signature,
                terminal.PublicKey);

            if (!isValidSignature)
            {
                _logger.LogWarning(
                    "Soft POS signature verification failed for TerminalCode={Code}",
                    input.TerminalCode);

                throw new BusinessException("SIGNATURE_VERIFICATION_FAILED")
                    .WithData("message", "Request signature is invalid");
            }
        }

        // Phase 6: Check timestamp freshness (prevent replay attacks)
        var timeDiffSeconds = Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - (input.Timestamp / 1000));
        if (timeDiffSeconds > 300)  // 5 minutes
        {
            _logger.LogWarning(
                "Soft POS timestamp too old for TerminalCode={Code}: {TimeDiff} seconds",
                input.TerminalCode, timeDiffSeconds);

            throw new BusinessException("TIMESTAMP_TOO_OLD");
        }

        // Phase 7: Get PDV info and verify association
        var pdv = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
        if (pdv == null)
            throw new BusinessException("PDV_NOT_FOUND")
                .WithData("PdvCode", input.PdvCode);

        if (terminal.PdvId != pdv.ActorId)
            throw new BusinessException("PDV_MISMATCH")
                .WithData("TerminalCode", input.TerminalCode)
                .WithData("PdvCode", input.PdvCode);

        // Phase 8: Update last activity
        terminal.LastActivity = DateTime.UtcNow;
        var updatedTerminal = await _terminalRepository.UpdateAsync(terminal);

        _logger.LogInformation(
            "Soft POS device verified successfully: TerminalCode={Code}, LastActivity={Activity}",
            input.TerminalCode, updatedTerminal.LastActivity);

        return ObjectMapper.Map<Terminal, TerminalDto>(updatedTerminal);
    }
    catch (BusinessException)
    {
        throw;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Soft POS verification failed");
        throw new BusinessException("VERIFICATION_FAILED")
            .WithData("error", ex.Message);
    }
}

/// <summary>
/// Generate a unique device token: "dev_" + guid + "_" + timestamp
/// Example: "dev_abc123xyz7890_1705406400"
/// </summary>
private string GenerateDeviceToken()
{
    var prefix = "dev_";
    var guid = Guid.NewGuid().ToString("N").Substring(0, 16);
    var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
    
    return $"{prefix}{guid}_{timestamp}";
}
```

---

## Phase 4: Add Signature Verification to CryptographyService

**File:** `services/posauthentication/CMIBills.POSAuthentication/Authentication/CryptographyService.cs`

Add method for RSA signature verification:

```csharp
/// <summary>
/// Verify RSA signature using device's public key
/// Data: "{DeviceToken}|{HardwareFingerprint}|{Timestamp}"
/// </summary>
public async Task<bool> VerifyRSASignatureAsync(
    string data,
    string signature,
    string publicKeyPem)
{
    try
    {
        using var rsa = RSA.Create();
        
        // Import public key from PEM format
        rsa.ImportFromPem(publicKeyPem.ToCharArray());
        
        // Decode signature from Base64
        var signatureBytes = Convert.FromBase64String(signature);
        var dataBytes = Encoding.UTF8.GetBytes(data);
        
        // Verify signature
        var isValid = rsa.VerifyData(
            dataBytes,
            signatureBytes,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        
        _logger.LogDebug(
            "RSA signature verification: Data={DataHash}, Valid={IsValid}",
            Convert.ToBase64String(
                SHA256.Create().ComputeHash(dataBytes)).Substring(0, 20),
            isValid);
        
        return isValid;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "RSA signature verification failed");
        return false;
    }
}
```

---

## Phase 5: Integration with Payment Flow

### Step 1: Add Soft POS Device Verification to Payment Endpoints

**File:** `services/payment/CMIBills.Payment/Controllers/PaymentController.cs`

Before processing payments, verify device:

```csharp
[HttpPost]
[Route("process-softpos")]
public async Task<PaymentResponseDto> ProcessSoftPosPaymentAsync(
    [FromBody] SoftPosPaymentRequestDto input)
{
    // Step 1: Verify Soft POS device
    var deviceVerification = await _terminalsAppService.VerifySoftPosReferenceAsync(
        new SoftPosVerifyReferenceRequestDto
        {
            TerminalCode = input.TerminalCode,
            PdvCode = input.PdvCode,
            DeviceToken = input.DeviceToken,
            HardwareFingerprint = input.HardwareFingerprint,
            Signature = input.Signature,
            Timestamp = input.Timestamp
        });

    if (deviceVerification == null)
        throw new BusinessException("DEVICE_VERIFICATION_FAILED");

    // Step 2: Process payment (existing logic)
    // ... payment processing ...
}
```

### Step 2: Add to GetBillers Flow

**File:** `services/merchantconfiguration/CMIBills.MerchantConfiguration/Services/Billers/BillersAppService.Extended.cs`

```csharp
[HttpPost]
[Route("get-billers")]
public async Task<List<BillerDto>> GetBillersWithDeviceVerificationAsync(
    [FromBody] GetBillersRequestDto input)
{
    // Verify device if request includes Soft POS credentials
    if (!string.IsNullOrEmpty(input.DeviceToken))
    {
        await _terminalsAppService.VerifySoftPosReferenceAsync(
            new SoftPosVerifyReferenceRequestDto
            {
                TerminalCode = input.TerminalCode,
                PdvCode = input.PdvCode,
                DeviceToken = input.DeviceToken,
                HardwareFingerprint = input.HardwareFingerprint,
                Signature = input.Signature,
                Timestamp = input.Timestamp
            });
    }

    // Get billers (existing logic)
    return await GetBillersAsync(input);
}
```

---

## Phase 6: Mobile App Flow

### Device Registration (First Launch)

```
Mobile App:
1. Request permission: READ_PHONE_STATE
2. Get hardware fingerprint:
   - Android: Build.DEVICE, Build.MANUFACTURER, Build.MODEL, Build.SERIAL
   - iOS: UIDevice.identifierForVendor
   - Hash: SHA256(combined_properties)
3. Generate RSA Key Pair:
   - Private key → Secure Enclave/Keystore
   - Public key → Send to backend
4. User enters merchant credentials + terminal code
5. POST /api/posauthentication/terminals/register-softpos-device
   {
     "username": "merchant@example.com",
     "password": "password",
     "terminalCode": "SOFTPOS-STORE-001",
     "pdvCode": "PDV-CASABLANCA-01",
     "publicKey": "-----BEGIN PUBLIC KEY-----...",
     "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",
     "deviceModel": "Samsung Galaxy Tab S9",
     "deviceType": "TABLET"
   }
6. Store response encrypted:
   - deviceToken
   - terminalCode
   - pdvCode
   - terminalId
```

### Subsequent Requests

```
Mobile App:
1. Load stored: deviceToken, terminalCode, pdvCode, privateKey
2. Compute hardware fingerprint
3. Create signature: RSA_SIGN(
     "{deviceToken}|{hardwareFingerprint}|{timestamp}",
     privateKey)
4. POST /api/billers/get-fatourati-billers
   {
     "terminalCode": "SOFTPOS-STORE-001",
     "pdvCode": "PDV-CASABLANCA-01",
     "deviceToken": "dev_abc123xyz7890_1705406400",
     "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz...",
     "signature": "UzFw6...BvbCg==",
     "timestamp": 1705406400000
   }
5. Backend verifies and processes request
```

---

## Testing Checklist

```
☐ Unit Tests:
  ☐ Device token generation uniqueness
  ☐ Hardware fingerprint hashing
  ☐ RSA signature verification
  ☐ Timestamp freshness validation

☐ Integration Tests:
  ☐ Register device with valid credentials
  ☐ Register device with invalid credentials
  ☐ Register device - duplicate terminal code
  ☐ Verify reference - token mismatch
  ☐ Verify reference - hardware mismatch
  ☐ Verify reference - signature invalid
  ☐ Verify reference - timestamp too old
  ☐ Verify reference - PDV mismatch

☐ Security Tests:
  ☐ Cannot register without valid user
  ☐ Cannot verify without device token
  ☐ Cannot verify with modified hardware fingerprint
  ☐ Cannot use old timestamp (replay attack)
  ☐ Cannot forge signature without private key
  ☐ Public key properly stored and used
```

---

## Deployment Notes

1. **Database Migration:**
   - No schema changes needed
   - Only add SoftPOS TerminalType seed data
   - Run before deploying backend

2. **Configuration:**
   - Ensure CryptographyService is registered in DI
   - Ensure TerminalsAppService has access to UserManager
   - Verify MerchantConfigService gRPC calls work

3. **Security:**
   - Device token stored encrypted on mobile (use platform keystore)
   - Private key never leaves Secure Enclave
   - PublicKey stored in Terminal table (not secret)
   - Hardware fingerprint hash stored (not raw fingerprint)

4. **Monitoring:**
   - Log all device registrations
   - Log verification failures (potential device theft/hardware tampering)
   - Alert on repeated verification failures
   - Track device token generation rate
