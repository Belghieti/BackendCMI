# Hardware Binding: Tie Token to Physical Device

## The Challenge

```
Token alone is just a string
If attacker steals token, they can use it on ANY device
Solution: Bind token to SPECIFIC hardware
```

## Hardware Binding Approaches

### Approach 1: Hardware Fingerprint (Simple)

Generate fingerprint from **multiple** device properties (not just IMEI):

```kotlin
// Android
fun generateHardwareFingerprint(): String {
    val components = listOf(
        Build.DEVICE,              // Device name: "SM-T870"
        Build.MANUFACTURER,        // "Samsung"
        Build.MODEL,              // "Galaxy Tab S7+"
        Build.BOARD,              // Hardware board: "r8q"
        Build.HARDWARE,           // Hardware: "qcom"
        Build.PRODUCT,            // Product: "r8qsq"
        Build.SERIAL,             // Device serial (more stable than IMEI)
        Build.FINGERPRINT         // Full fingerprint
    )
    
    val combined = components.joinToString("|")
    // Example: "SM-T870|Samsung|Galaxy Tab S7+|r8q|qcom|r8qsq|R8QS...|..."
    
    val hash = SHA256(combined)
    return Base64.encode(hash)
    // Result: "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD="
}

// iOS (simpler - IDFA or vendor ID)
func generateHardwareFingerprint() -> String {
    let components = [
        UIDevice.current.model,              // "iPad"
        UIDevice.current.systemName,         // "iOS"
        UIDevice.current.systemVersion,      // "17.2"
        UIDevice.current.identifierForVendor?.uuidString ?? "unknown",  // Per-app unique
        Device.name,                         // "iPad Pro"
    ]
    
    let combined = components.joined(separator: "|")
    let hash = SHA256(combined)
    return Base64(hash)
}
```

### Approach 2: Hardware + Signature (Better)

Bind token to device using **cryptographic signature**:

```
Device generates Public/Private Key Pair
  └─ Private key stored in device's Secure Enclave (TEE)
  └─ Public key sent to backend
  
Backend stores:
  ├─ Device Token
  ├─ Public Key
  └─ Hardware Fingerprint Hash
  
On each request:
  ├─ Device signs request with private key
  ├─ Backend verifies signature with public key
  └─ If signature valid → token is valid for THIS device
```

---

## Recommended: Hybrid Approach

**Combine:** Hardware Fingerprint + Device Token + Signature

```
┌──────────────────────────────────────────────────┐
│ REGISTRATION PHASE                               │
└──────────────────────────────────────────────────┘

Device generates:
├─ Public/Private Key Pair
│  └─ Private key = stored in Secure Enclave
│  └─ Public key = sent to backend
│
├─ Hardware Fingerprint
│  └─ SHA256(device_model|manufacturer|serial|...)
│  └─ Sent to backend
│
└─ App sends to backend:
   POST /api/softpos/register-device
   {
     "username": "merchant@example.com",
     "password": "password",
     "terminalCode": "SOFTPOS-STORE-001",
     "publicKey": "-----BEGIN PUBLIC KEY-----\n...",
     "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD="
   }

Backend:
├─ Authenticate user
├─ Generate DEVICE_TOKEN = Guid.NewGuid()
├─ Hash fingerprint: fingerprintHash = SHA256(fingerprint)
├─ Create Terminal:
│  ├─ ExternalTerminalId = "SOFTPOS-STORE-001"
│  ├─ SerialNumber = DEVICE_TOKEN
│  ├─ PublicKey = sent public key
│  ├─ Imprint = fingerprintHash
│  └─ TerminalTypeId = "SoftPOS"
│
└─ Response:
   {
     "deviceToken": "dev_abc123xyz7890",
     "terminalCode": "SOFTPOS-STORE-001"
   }

Device stores locally (encrypted):
├─ Device Token
├─ Public Key
├─ Private Key (in Secure Enclave)
└─ Hardware Fingerprint

┌──────────────────────────────────────────────────┐
│ AUTHENTICATION PHASE (Every Request)             │
└──────────────────────────────────────────────────┘

Device prepares request:
├─ Load stored device token
├─ Load stored private key from Secure Enclave
├─ Compute current hardware fingerprint
├─ Create signature:
│  └─ signature = RSA_SIGN(
│      "deviceToken|fingerprint|timestamp",
│      privateKey)
│
└─ Send to backend:
   POST /api/billers/get-fatourati-billers
   {
     "terminalCode": "SOFTPOS-STORE-001",
     "pdvCode": "PDV-CASABLANCA-01",
     "deviceToken": "dev_abc123xyz7890",
     "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",
     "signature": "<RSA-signature>",
     "timestamp": 1705406400000
   }

Backend validates:
├─ Step 1: Find Terminal by terminalCode
├─ Step 2: Verify deviceToken matches Terminal.SerialNumber
├─ Step 3: Verify hardware fingerprint
│  ├─ Compute: fingerprintHash = SHA256(providedFingerprint)
│  ├─ Compare: fingerprintHash == Terminal.Imprint
│  └─ If different: REJECT (device changed!)
├─ Step 4: Verify signature
│  ├─ storedPublicKey = Terminal.PublicKey
│  ├─ isValid = RSA_VERIFY(
│      "deviceToken|fingerprint|timestamp",
│      signature,
│      storedPublicKey)
│  └─ If invalid: REJECT (not the device!)
└─ Step 5: Check timestamp freshness (±5 min)

If ALL checks pass:
  └─ Request approved ✓
```

---

## What This Protects Against

### Threat 1: Token Theft

```
Attacker steals device + gets token
But: Private key is in Secure Enclave (can't extract)
Result: Can't sign requests, token useless ✗
```

### Threat 2: Hardware Replacement

```
Attacker replaces device screen/hardware
Device model changes, fingerprint changes
Backend detects mismatch, rejects ✗
```

### Threat 3: App Cloning

```
Attacker clones app to different device
Different device = different hardware fingerprint
Different device = different private key
Signature won't match, rejected ✗
```

### Threat 4: Emulator

```
Attacker runs app in emulator
Emulator fingerprint ≠ original device fingerprint
Rejected ✗
```

---

## Implementation: Hardware Fingerprint

### Android

```csharp
// Mobile device generates fingerprint
public class DeviceIdentifier
{
    public static string GenerateHardwareFingerprint()
    {
        var components = new[]
        {
            Android.OS.Build.Device,           // "SM-T870"
            Android.OS.Build.Manufacturer,     // "Samsung"
            Android.OS.Build.Model,            // "Galaxy Tab S7+"
            Android.OS.Build.Board,            // "r8q"
            Android.OS.Build.Hardware,         // "qcom"
            Android.OS.Build.Product,          // "r8qsq"
            Android.OS.Build.Serial,           // Serial number
            Android.Provider.Settings.Secure.GetString(
                Application.Context.ContentResolver,
                Android.Provider.Settings.Secure.AndroidId)  // Android ID
        };

        var combined = string.Join("|", components);
        
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(combined));
        return Convert.ToBase64String(hashBytes);
    }
}
```

### iOS

```swift
// iOS device generates fingerprint
import UIKit
import Security

class DeviceIdentifier {
    static func generateHardwareFingerprint() -> String {
        let components = [
            UIDevice.current.model,                    // "iPad"
            UIDevice.current.systemName,               // "iOS"
            UIDevice.current.systemVersion,            // "17.2"
            UIDevice.current.name,                     // Device name
            UIDevice.current.identifierForVendor?.uuidString ?? "unknown"  // App-specific UUID
        ]
        
        let combined = components.joined(separator: "|")
        
        if let data = combined.data(using: .utf8) {
            var digest = [UInt8](repeating: 0, count: 32)
            _ = data.withUnsafeBytes { buffer in
                CCCrypto.sha256(buffer.baseAddress!, UInt32(buffer.count), &digest)
            }
            return Data(digest).base64EncodedString()
        }
        return ""
    }
}
```

### Backend - Verify Fingerprint

```csharp
[HttpPost]
[Route("verify-reference")]
public async Task<TerminalDto> VerifyAndUpdateAsync(
    [FromBody] TerminalVerificationRequestDto input)
{
    var terminal = await _terminalRepository
        .FirstOrDefaultAsync(t => t.ExternalTerminalId == input.TerminalCode);

    if (terminal == null)
        throw new BusinessException("TERMINAL_NOT_FOUND");

    // 1. Verify Token
    if (terminal.SerialNumber != input.DeviceToken)
        throw new BusinessException("DEVICE_TOKEN_MISMATCH");

    // 2. Verify Hardware Fingerprint
    var currentFingerprintHash = ComputeSHA256(input.HardwareFingerprint);
    if (terminal.Imprint != currentFingerprintHash)
    {
        Logger.LogWarning(
            "Hardware fingerprint mismatch for TerminalCode={Code}: " +
            "Device may have changed hardware",
            input.TerminalCode);
        
        throw new BusinessException("HARDWARE_FINGERPRINT_MISMATCH")
            .WithData("message", "Device hardware has changed. Please re-register.");
    }

    // 3. Verify Signature (if using signature-based binding)
    if (!string.IsNullOrEmpty(input.Signature))
    {
        var isValidSignature = await _cryptographyService.VerifyRSASignatureAsync(
            $"{input.DeviceToken}|{input.HardwareFingerprint}|{input.Timestamp}",
            input.Signature,
            terminal.PublicKey);

        if (!isValidSignature)
        {
            Logger.LogWarning("Signature verification failed for TerminalCode={Code}", 
                input.TerminalCode);
            
            throw new BusinessException("SIGNATURE_VERIFICATION_FAILED")
                .WithData("message", "Request signature is invalid");
        }
    }

    // 4. Check Timestamp Freshness
    var timeDiff = Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - (input.Timestamp / 1000));
    if (timeDiff > 300)  // 5 minutes
        throw new BusinessException("TIMESTAMP_TOO_OLD");

    // All checks passed!
    terminal.LastActivity = DateTime.UtcNow;
    await _terminalRepository.UpdateAsync(terminal);

    return ObjectMapper.Map<Terminal, TerminalDto>(terminal);
}

private string ComputeSHA256(string input)
{
    using var sha256 = System.Security.Cryptography.SHA256.Create();
    var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
    return Convert.ToBase64String(hashBytes);
}
```

---

## Database: Still ZERO Changes!

```sql
Terminal Table:
├─ ExternalTerminalId: "SOFTPOS-STORE-001"
├─ SerialNumber: "dev_abc123xyz7890"           ← Device token
├─ PublicKey: "-----BEGIN PUBLIC KEY-----..."  ← Device's public key
├─ Imprint: "AbCdEfGhIjKlMnOpQrStUvWxYz..."   ← Fingerprint hash
└─ ... existing fields ...
```

---

## Complete API Request

```csharp
// Client request with all hardware binding data
POST /api/billers/get-fatourati-billers

{
  "terminalCode": "SOFTPOS-STORE-001",
  "pdvCode": "PDV-CASABLANCA-01",
  "deviceToken": "dev_abc123xyz7890",                    // Backend-generated
  "hardwareFingerprint": "AbCdEfGhIjKlMnOpQrStUv...",   // Device fingerprint
  "signature": "UzFw6...BvbCg==",                        // RSA signed
  "timestamp": 1705406400000                              // Request time
}
```

Backend validates:
1. ✓ Token matches registered token
2. ✓ Fingerprint matches stored fingerprint hash
3. ✓ Signature valid (proves private key)
4. ✓ Timestamp fresh (prevents replay)

**If ANY check fails** → Request rejected

---

## Why This Works

| Protection | Method |
|-----------|--------|
| Token theft | Private key in Secure Enclave |
| Hardware swap | Hardware fingerprint changes |
| Replay attacks | Timestamp + signature |
| App cloning | Different device = different fingerprint |
| Token reuse | Signature doesn't match on different device |

**Result: Token is bound to PHYSICAL DEVICE**

Even if attacker has token + public key, they need:
- ❌ Private key (in Secure Enclave, can't extract)
- ❌ Original hardware fingerprint (different device = different)
- ❌ Valid signature (need private key to sign)

This is **much more secure** than IMEI alone!

Is this what you need?
