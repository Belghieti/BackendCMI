# What is Imprint in POSAuthentication?

## Definition

**Imprint** = Hardware fingerprint (SHA-256 hash) that proves device integrity.

```csharp
public string GenerateHardwareImprint(string serialNumber, string macAddress)
{
    var version = _imprintOptions.Version;      // Config value
    var salt = _imprintOptions.Salt;            // Config value
    var macPart = macAddress ?? "";             // Device MAC address
    
    // Combine all parts
    var composite = string.Join("|", 
        version,                    // "1.0"
        serialNumber.Trim(),        // "357657123456789" (IMEI)
        macPart.Trim(),             // "AA:BB:CC:DD:EE:FF"
        salt.Trim()                 // "random-salt"
    );
    
    // Example: "1.0|357657123456789|AA:BB:CC:DD:EE:FF|salt123"
    
    // Hash with SHA-256
    using var sha = SHA256.Create();
    var hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(composite));
    return Convert.ToBase64String(hashBytes);
    // Result: "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD="
}
```

## What Goes Into Imprint

| Component | Example | Purpose |
|-----------|---------|---------|
| **Version** | `"1.0"` | Config value for versioning |
| **SerialNumber** | `"357657123456789"` | Device IMEI (or MAC for iOS) |
| **MacAddress** | `"AA:BB:CC:DD:EE:FF"` | Network card MAC (optional) |
| **Salt** | `"random-salt-xyz"` | Config value (global salt) |

## Example Imprint Generation

```
Input:
  version: "1.0"
  serialNumber: "357657123456789"
  macAddress: "AA:BB:CC:DD:EE:FF"
  salt: "hardcoded-salt-from-config"

Composite String:
  "1.0|357657123456789|AA:BB:CC:DD:EE:FF|hardcoded-salt-from-config"

SHA-256 Hash:
  AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=

Output:
  Imprint = "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD="
```

## Why Imprint?

### Device Integrity Verification
```
Scenario: Someone steals a device
├─ Device IMEI changes (if they replace screen/hardware)
├─ MAC address might change
└─ Imprint will NOT match
    └─ System detects tampering!
```

### Prevent Device Spoofing
```
Scenario: Someone tries to register fake device
├─ They provide fake IMEI
├─ Backend computes imprint from IMEI + MAC
├─ They provide different IMEI in header
└─ Verification FAILS!
```

## How Imprint is Used in POSAuthentication

### 1. Terminal Registration (Create/Update)

```csharp
// In TerminalsAppService.CreateWithActorAsync()
var imprint = _cryptographyService.GenerateHardwareImprint(
    input.SerialNumber,     // IMEI from device
    input.MacAddress        // MAC from device
);

terminal.Imprint = imprint;
await _terminalRepository.InsertAsync(terminal);
```

### 2. Terminal Verification (verify-reference)

```csharp
// In TerminalsAppService.VerifyTerminalAsync()
var isImprintValid = _cryptographyService.VerifyTerminalImprint(
    terminal.SerialNumber,      // From DB
    terminal.MacAddress,        // From DB
    input.Imprint               // From device
);

if (!isImprintValid)
{
    throw new BusinessException("INVALID_TERMINAL_IMPRINT");
}
```

### 3. Auth Initiation (initiate-auth)

```csharp
// In TPEAuthenticationAppService.ValidateTerminalAndImprintAsync()
var expectedImprint = _cryptographyService.GenerateHardwareImprint(
    terminal.SerialNumber,
    terminal.MacAddress
);

Logger.LogDebug(
    "Terminal imprint verification - Expected: {Expected}, Provided: {Provided}",
    expectedImprint,
    input.HardwareImprint
);

if (expectedImprint != input.HardwareImprint)
{
    throw new BusinessException("DEVICE_IMPRINT_MISMATCH");
}
```

## For Soft POS

### Same Approach!

```csharp
// Mobile app computes:
var imprint = Cryptography.GenerateImprint(
    serialNumber: "357657123456789",    // Device IMEI
    macAddress: "AA:BB:CC:DD:EE:FF"     // Device MAC (if available)
);

// Send in request:
POST /api/posauthentication/terminals/verify-reference
{
  "terminalCode": "SOFTPOS-ABC123",
  "pdvCode": "PDV-CASABLANCA-01",
  "serialNumber": "357657123456789",
  "imprint": "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD=",  // ← Computed imprint
  "macAddress": "AA:BB:CC:DD:EE:FF"
}

// Backend verifies:
var expectedImprint = _cryptographyService.GenerateHardwareImprint(
    "357657123456789",
    "AA:BB:CC:DD:EE:FF"
);

if (expectedImprint != input.Imprint)
{
    throw new BusinessException("DEVICE_IMPRINT_MISMATCH");
}
```

## Where is Imprint Stored?

```sql
Terminal Table
├─ SerialNumber: "357657123456789"      -- IMEI
├─ MacAddress: "AA:BB:CC:DD:EE:FF"      -- Network MAC
└─ Imprint: "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789ABCD="  -- SHA-256 hash
```

## Config for Imprint

```json
// appsettings.json
{
  "HardwareImprint": {
    "Version": "1.0",
    "Salt": "your-global-salt-value-here"
  }
}

// Usage in CryptographyService
var version = _imprintOptions.Version;  // "1.0"
var salt = _imprintOptions.Salt;        // "your-global-salt-value-here"
```

## Summary for Soft POS

✅ **Use same imprint logic**
- Device IMEI as SerialNumber
- Optional: Device MAC address
- Generate SHA-256 hash
- Store in Terminal.Imprint
- Verify on every request

**This proves:**
1. Device is the one registered
2. Hardware hasn't been tampered with
3. Device is legitimate (not spoofed)

No additional database changes needed!
