# Soft POS: Verify Reference Endpoint Changes

Extend the existing **verify-reference endpoint** to validate Soft POS devices while keeping hardware terminal validation intact.

---

## The Challenge

Current `VerifyTerminalAsync`:
- Takes: TerminalCode, PdvCode, Imprint, PublicKey
- Validates: Hardware terminal (IMEI-based) imprint + public key
- Returns: TerminalDto

New requirement:
- **ALSO** validate Soft POS devices (device token + hardware fingerprint + signature)
- **KEEP** existing hardware terminal validation
- **Same endpoint**, different logic based on terminal type

---

## Step 1: Extend TerminalVerificationRequestDto

**File:** `services/posauthentication/CMIBills.POSAuthentication.Contracts/Services/Dtos/Terminals/TerminalVerificationRequestDto.cs`

```csharp
using System;
using System.ComponentModel.DataAnnotations;

namespace CMIBills.POSAuthentication.Terminals
{
    /// <summary>
    /// DTO for verifying terminal (hardware TPE OR Soft POS device)
    /// 
    /// Hardware Terminal Flow:
    ///   - Imprint (IMEI-based) + PublicKey → existing validation
    /// 
    /// Soft POS Device Flow:
    ///   - DeviceToken + HardwareFingerprint + Signature + Timestamp → new validation
    /// </summary>
    public class TerminalVerificationRequestDto
    {
        /// <summary>Terminal code (external ID) - used to lookup terminal</summary>
        [Required]
        [StringLength(100)]
        public string TerminalCode { get; set; } = null!;

        /// <summary>PDV code to verify terminal association</summary>
        [Required]
        [StringLength(100)]
        public string PdvCode { get; set; } = null!;

        // === Hardware Terminal Fields (Optional - for TPE devices) ===
        
        /// <summary>Hardware imprint (IMEI-based) - for hardware terminals</summary>
        [StringLength(1024)]
        public string Imprint { get; set; }

        /// <summary>Public key - for hardware terminals or Soft POS</summary>
        [StringLength(2048)]
        public string PublicKey { get; set; }

        // === Soft POS Device Fields (Optional - for mobile devices) ===

        /// <summary>
        /// Device registration token (Soft POS only)
        /// Example: "dev_abc123xyz7890_1705406400"
        /// Stored in Terminal.SerialNumber for Soft POS terminals
        /// </summary>
        [StringLength(100)]
        public string DeviceToken { get; set; }

        /// <summary>
        /// Current hardware fingerprint (Soft POS only)
        /// SHA256(device_model|manufacturer|serial|build|etc)
        /// Used to detect hardware tampering
        /// </summary>
        [StringLength(256)]
        public string HardwareFingerprint { get; set; }

        /// <summary>
        /// RSA signature of: "{DeviceToken}|{HardwareFingerprint}|{Timestamp}"
        /// Proves request comes from device with correct private key (Soft POS only)
        /// </summary>
        [StringLength(512)]
        public string Signature { get; set; }

        /// <summary>
        /// Request timestamp in milliseconds (Soft POS only)
        /// Used for timestamp freshness check (prevent replay attacks)
        /// Must be within 300 seconds of server time
        /// </summary>
        public long Timestamp { get; set; }
    }
}
```

---

## Step 2: Modify VerifyTerminalAsync to Handle Both Terminal Types

**File:** `services/posauthentication/CMIBills.POSAuthentication/Services/Terminals/TerminalsAppService.Extended.cs`

Replace the existing `VerifyTerminalAsync` method:

```csharp
[RemoteService(false)]
public async Task<TerminalDto> VerifyTerminalAsync(TerminalVerificationRequestDto input)
{
    try
    {
        _logger.LogInformation(
            "Verifying terminal: TerminalCode={TerminalCode}, PdvCode={PdvCode}",
            input.TerminalCode, input.PdvCode);

        // ========================================
        // PHASE 1: Lookup Terminal
        // ========================================
        var terminal = await _terminalRepository
            .FirstOrDefaultAsync(t => t.ExternalTerminalId == input.TerminalCode);

        if (terminal == null)
            throw new BusinessException("TERMINAL_NOT_FOUND")
                .WithData("TerminalCode", input.TerminalCode);

        // Get PDV info
        PdvCompleteInfo pdvInfo;
        try
        {
            pdvInfo = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
            if (pdvInfo == null)
                throw new BusinessException("PDV_NOT_FOUND")
                    .WithData("PdvCode", input.PdvCode);
            
            if (!pdvInfo.ActorIsActive)
                throw new BusinessException("PDV_NOT_ACTIVE")
                    .WithData("PdvCode", input.PdvCode);
        }
        catch (Exception ex) when (ex is not BusinessException)
        {
            throw new BusinessException("PDV_RESOLUTION_ERROR")
                .WithData("PdvCode", input.PdvCode)
                .WithData("Error", ex.Message);
        }

        // Verify PDV association
        if (terminal.PdvId != pdvInfo.ActorId)
            throw new BusinessException("INVALID_PDV_ASSOCIATION")
                .WithData("TerminalCode", input.TerminalCode)
                .WithData("PdvCode", input.PdvCode);

        // ========================================
        // PHASE 2: Route by Terminal Type
        // ========================================
        var terminalType = await _terminalRepository.GetDbContext()
            .Set<TerminalType>()
            .FirstOrDefaultAsync(t => t.Id == terminal.TerminalTypeId);

        if (terminalType?.Code == "SoftPOS")
        {
            // === SOFT POS VALIDATION ===
            return await VerifySoftPosDeviceAsync(terminal, input);
        }
        else
        {
            // === HARDWARE TERMINAL VALIDATION (existing) ===
            return await VerifyHardwareTerminalAsync(terminal, input);
        }
    }
    catch (BusinessException)
    {
        throw;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Terminal verification failed");
        throw new BusinessException("UNEXPECTED_ERROR")
            .WithData("Message", ex.Message);
    }
}

/// <summary>
/// Verify Soft POS device - 5 phase validation
/// Layer 1: Token Binding (DeviceToken)
/// Layer 2: Hardware Binding (HardwareFingerprint)
/// Layer 3: Cryptographic Proof (Signature)
/// Layer 4: Replay Prevention (Timestamp)
/// </summary>
private async Task<TerminalDto> VerifySoftPosDeviceAsync(
    Terminal terminal,
    TerminalVerificationRequestDto input)
{
    _logger.LogInformation(
        "Verifying Soft POS device: TerminalCode={Code}",
        input.TerminalCode);

    // Phase 1: Verify Device Token (Layer 1 - Token Binding)
    if (string.IsNullOrEmpty(input.DeviceToken))
        throw new BusinessException("DEVICE_TOKEN_REQUIRED")
            .WithData("message", "Device token is required for Soft POS");

    if (terminal.SerialNumber != input.DeviceToken)
    {
        _logger.LogWarning(
            "Soft POS token mismatch - TerminalCode={Code}: expected={Expected}, got={Got}",
            input.TerminalCode, terminal.SerialNumber, input.DeviceToken);

        throw new BusinessException("DEVICE_TOKEN_MISMATCH")
            .WithData("message", "Device token does not match registered device");
    }

    // Phase 2: Verify Hardware Fingerprint (Layer 2 - Hardware Binding)
    if (string.IsNullOrEmpty(input.HardwareFingerprint))
        throw new BusinessException("HARDWARE_FINGERPRINT_REQUIRED")
            .WithData("message", "Hardware fingerprint is required for Soft POS");

    var expectedFingerprintHash = _cryptographyService
        .GenerateHardwareImprint(input.HardwareFingerprint, "");

    if (terminal.Imprint != expectedFingerprintHash)
    {
        _logger.LogWarning(
            "Soft POS fingerprint mismatch - TerminalCode={Code}",
            input.TerminalCode);

        throw new BusinessException("HARDWARE_FINGERPRINT_MISMATCH")
            .WithData("message", "Device hardware has changed. Please re-register.");
    }

    // Phase 3: Verify RSA Signature (Layer 3 - Cryptographic Proof)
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
                "Soft POS signature invalid - TerminalCode={Code}",
                input.TerminalCode);

            throw new BusinessException("SIGNATURE_VERIFICATION_FAILED")
                .WithData("message", "Request signature is invalid");
        }
    }

    // Phase 4: Check Timestamp Freshness (Layer 4 - Replay Prevention)
    if (input.Timestamp > 0)
    {
        var timeDiffSeconds = Math.Abs(
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() - (input.Timestamp / 1000));

        if (timeDiffSeconds > 300) // 5 minutes
        {
            _logger.LogWarning(
                "Soft POS timestamp too old - TerminalCode={Code}: {DiffSec}s",
                input.TerminalCode, timeDiffSeconds);

            throw new BusinessException("TIMESTAMP_TOO_OLD")
                .WithData("maxAgeSec", 300);
        }
    }

    // Phase 5: Update activity and return
    terminal.LastActivity = DateTime.UtcNow;
    var updatedTerminal = await _terminalRepository.UpdateAsync(terminal);

    _logger.LogInformation(
        "Soft POS device verified - TerminalCode={Code}",
        input.TerminalCode);

    return ObjectMapper.Map<Terminal, TerminalDto>(updatedTerminal);
}

/// <summary>
/// Verify Hardware Terminal - existing IMEI-based validation
/// </summary>
private async Task<TerminalDto> VerifyHardwareTerminalAsync(
    Terminal terminal,
    TerminalVerificationRequestDto input)
{
    _logger.LogInformation(
        "Verifying hardware terminal: TerminalCode={Code}",
        input.TerminalCode);

    // Existing hardware terminal validation
    if (string.IsNullOrEmpty(input.Imprint))
        throw new BusinessException("IMPRINT_REQUIRED")
            .WithData("message", "Hardware imprint is required");

    var isImprintValid = _cryptographyService.VerifyTerminalImprint(
        terminal.SerialNumber,
        terminal.MacAddress,
        input.Imprint);

    _logger.LogDebug(
        "Hardware terminal imprint verification - TerminalCode={Code}, Result={Result}",
        input.TerminalCode, isImprintValid);

    if (!isImprintValid)
        throw new BusinessException("INVALID_TERMINAL_IMPRINT")
            .WithData("TerminalCode", input.TerminalCode);

    // Update public key if provided
    if (!string.IsNullOrEmpty(input.PublicKey))
        terminal.PublicKey = input.PublicKey;

    terminal.LastActivity = DateTime.UtcNow;
    var updatedTerminal = await _terminalRepository.UpdateAsync(terminal);

    _logger.LogInformation(
        "Hardware terminal verified - TerminalCode={Code}",
        input.TerminalCode);

    return ObjectMapper.Map<Terminal, TerminalDto>(updatedTerminal);
}
```

---

## Step 3: Add RSA Signature Verification to CryptographyService

**File:** `services/posauthentication/CMIBills.POSAuthentication/Authentication/CryptographyService.cs`

Add this method (if not already present):

```csharp
/// <summary>Verify RSA signature using device's public key</summary>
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
        
        // Verify signature using SHA256
        var isValid = rsa.VerifyData(
            dataBytes,
            signatureBytes,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        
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

## Step 4: What's NOT Needed

✅ **Device Registration Endpoint** - Soft POS devices are **PRE-CONFIGURED in backoffice**
- Terminal code, PDV, device token, hardware fingerprint are all set up beforehand
- No registration flow needed in this flow

✅ **Database Schema Changes** - Still ZERO changes
- Use existing Terminal fields:
  - `SerialNumber` = device token
  - `Imprint` = fingerprint hash
  - `PublicKey` = device public key
  - `TerminalTypeId` = "SoftPOS" type

---

## Request Flow Through verify-reference

### Hardware Terminal (Existing)
```
Mobile sends:
{
  "terminalCode": "TPE-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "imprint": "<IMEI-based-hash>",
  "publicKey": "-----BEGIN PUBLIC KEY-----..."
}

Backend:
1. Lookup terminal by code
2. Check TerminalType ≠ "SoftPOS"
3. Call VerifyHardwareTerminalAsync()
4. Validate IMEI imprint (existing logic)
5. Update public key
6. Return TerminalDto
```

### Soft POS Device (New)
```
Mobile sends:
{
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "deviceToken": "dev_abc123xyz7890_1705406400",
  "hardwareFingerprint": "AbCdEf...",
  "signature": "UzFw6EV...",
  "timestamp": 1705406400000
}

Backend:
1. Lookup terminal by code
2. Check TerminalType = "SoftPOS"
3. Call VerifySoftPosDeviceAsync()
4. Phase 1: Validate device token (Layer 1)
5. Phase 2: Validate hardware fingerprint (Layer 2)
6. Phase 3: Verify RSA signature (Layer 3)
7. Phase 4: Check timestamp freshness (Layer 4)
8. Return TerminalDto
```

---

## Mobile App Integration

### First App Install (Pre-configured)
```
1. Backoffice creates:
   - Terminal with terminalCode
   - Assigns to PDV
   - Sets device token: "dev_abc123xyz7890_1705406400"
   - Sets public key
   - Sets hardware fingerprint hash

2. Mobile app on first launch:
   - User logs in → gets user token with access tree
   - Access tree contains: terminalCode, pdvCode, permissions
   - App generates hardware fingerprint locally
   - App gets device token from backoffice config OR prompts user
   - Stores both encrypted locally
```

### Every Request (via dual auth)
```
Mobile calls API:
1. Include user token (from login)
2. Include in verify-reference:
   - terminalCode (from user token)
   - pdvCode (from user token)
   - deviceToken (from local storage)
   - hardwareFingerprint (computed)
   - signature (RSA-signed)
   - timestamp (current)

Backend:
1. DualAuth validates user token ✓
2. VerifyTerminalAsync validates device ✓
3. Process request (payment, getbillers, etc.)
```

---

## Deployment Checklist

```
☐ Code Changes:
  ☐ Update TerminalVerificationRequestDto (add optional Soft POS fields)
  ☐ Split VerifyTerminalAsync into 3 methods:
    - Main VerifyTerminalAsync (route by type)
    - VerifySoftPosDeviceAsync (5-phase validation)
    - VerifyHardwareTerminalAsync (existing logic)
  ☐ Add VerifyRSASignatureAsync to CryptographyService

☐ Database:
  ☐ Ensure SoftPOS TerminalType exists (seed data)
  ☐ Verify existing terminals have TerminalTypeId set (hardware type)

☐ Testing:
  ☐ Test hardware terminal (existing flow unaffected)
  ☐ Test Soft POS device token validation
  ☐ Test Soft POS fingerprint mismatch detection
  ☐ Test Soft POS signature verification
  ☐ Test Soft POS timestamp validation
  ☐ Test mixed requests (both types in same session)

☐ Monitoring:
  ☐ Log all Soft POS verification successes/failures
  ☐ Alert on repeated verification failures (potential theft)
  ☐ Track token vs fingerprint mismatch separately
```

---

## Summary

**What Changed:**
1. TerminalVerificationRequestDto - added optional Soft POS fields
2. VerifyTerminalAsync - now routes by terminal type
3. New VerifySoftPosDeviceAsync - 5-phase validation
4. New VerifyHardwareTerminalAsync - refactored existing logic
5. New VerifyRSASignatureAsync in CryptographyService

**What Stayed Same:**
- Same endpoint URL: `/verify-reference`
- Same dual auth (user + device)
- Zero database schema changes
- Backward compatible with hardware terminals
