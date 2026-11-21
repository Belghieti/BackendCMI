# Device Registration: IMEI as SerialNumber

## Getting Device IMEI

### Android
```kotlin
// AndroidManifest.xml permissions
<uses-permission android:name="android.permission.READ_PHONE_STATE" />
<uses-permission android:name="android.permission.READ_PRIVILEGED_PHONE_STATE" />

// Get IMEI
fun getDeviceIMEI(context: Context): String? {
    val telephonyManager = context.getSystemService(Context.TELEPHONY_SERVICE) as TelephonyManager
    
    return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
        // Android 10+: Use Build.getSerial() as fallback (more restricted)
        // Or request permission and use getImei()
        if (hasPermission(android.Manifest.permission.READ_PHONE_STATE)) {
            telephonyManager.imei  // Returns: "357657......" (15 digits)
        } else {
            Build.getSerial()  // Fallback: device serial
        }
    } else {
        telephonyManager.deviceId  // Pre-Android 10
    }
}
```

### iOS
```swift
import NetworkExtension

// iOS 16+
func getDeviceUDID() -> String {
    return UIDevice.current.identifierForVendor?.uuidString ?? ""
}

// Alternative: MAC Address (if IMEI not available)
func getMACAddress() -> String? {
    var ifaddr: UnsafeMutablePointer<ifaddrs>?
    guard getifaddrs(&ifaddr) == 0 else { return nil }
    
    var address: String?
    var ptr = ifaddr
    
    while ptr != nil {
        let interface = ptr!.pointee
        let family = UInt8(interface.ifa_addr.pointee.sa_family)
        
        if family == AF_LINK {
            let sdl = UnsafeMutableRawPointer(interface.ifa_addr)
                .assumingMemoryBound(to: sockaddr_dl.self)
            let data = Data(bytes: sdl.pointee.sdl_data + sdl.pointee.sdl_nlen, 
                          count: Int(sdl.pointee.sdl_alen))
            address = data.map { String(format: "%02x", $0) }.joined(separator: ":")
            break
        }
        ptr = ptr!.pointee.ifa_next
    }
    
    freeifaddrs(ifaddr)
    return address
}
```

---

## Is IMEI Unique?

### Yes! ✅

| Property | Value |
|----------|-------|
| **Format** | 15 digits (IMEI) or 14 digits (IMEISV) |
| **Uniqueness** | Globally unique per physical device |
| **Persistence** | Doesn't change (hardware-bound) |
| **Example** | `357657123456789` |
| **As SerialNumber** | Perfect fit! |

```
IMEI Structure:
3 5 7 6 5 7 1 2 3 4 5 6 7 8 9
├─┬─┤ TAC (Type Approval Code) = "357657"
├─┬─┬─┬─┤ Serial Number = "123456789"
        └─ Check digit
```

---

## Device Registration Flow

### Step 1: First-Time App Launch

```
┌─────────────────────────────────┐
│ CMI Bills Mobile App            │
│ First Launch                    │
└─────────────────────────────────┘
         │
         ├─ Check if device registered
         │  └─ SharedPreferences.get("registered") == null
         │
         └─ If NOT registered → Show Setup Screen
```

### Step 2: User Provides Credentials

```
┌─────────────────────────────────┐
│ Setup Screen                    │
├─────────────────────────────────┤
│ 1. Request device permissions   │
│    └─ READ_PHONE_STATE          │
│                                 │
│ 2. Get device IMEI              │
│    └─ TelephonyManager.imei     │
│                                 │
│ 3. User enters merchant login   │
│    ├─ Username/Email            │
│    └─ Password                  │
│                                 │
│ 4. Optional: Generate TerminalCode
│    └─ Or get from backend       │
└─────────────────────────────────┘
         │
         │ User clicks "Register Device"
         ↓
```

### Step 3: Register with Backend

```
POST /api/posauthentication/terminals/register-softpos-device

Client sends:
{
  "username": "merchant@example.com",
  "password": "password",
  "deviceIMEI": "357657123456789",
  "deviceModel": "Samsung Galaxy Tab S9",
  "deviceType": "TABLET",
  "appVersion": "1.0.0"
}

Backend (TerminalsAppService):
├─ Step 1: Authenticate user
│  └─ Verify username/password via Identity Service
│  └─ Get user's associated PDV/Merchant
│
├─ Step 2: Check device not already registered
│  └─ Query: WHERE SerialNumber = '357657123456789'
│  └─ If exists: Check if same merchant
│     ├─ If same: Return existing terminal (re-registration)
│     └─ If different: REJECT (device already used)
│
├─ Step 3: Generate TerminalCode
│  ├─ Option A: Client generated
│  │  └─ "SOFTPOS-" + hash(IMEI + PDV)
│  │
│  └─ Option B: Backend generated
│     └─ "SOFTPOS-" + Guid.NewGuid()
│
├─ Step 4: Create Terminal
│  └─ NEW Terminal:
│     ├─ ExternalTerminalId = TerminalCode
│     ├─ SerialNumber = "357657123456789"  ← IMEI!
│     ├─ PdvId = userPDV.Id
│     ├─ TerminalTypeId = SoftPOSTypeId
│     ├─ InstallationDate = NOW
│     ├─ LastActivity = NOW
│     ├─ ActorId = PDV Actor ID
│     └─ ... other required fields
│
├─ Step 5: Save Terminal
│  └─ _terminalRepository.InsertAsync(terminal)
│
└─ Response:
   {
     "success": true,
     "terminalId": "term-uuid",
     "terminalCode": "SOFTPOS-ABC123",
     "deviceIMEI": "357657123456789",
     "pdvCode": "PDV-CASABLANCA-01",
     "message": "Device registered successfully"
   }
```

### Step 4: Store Locally (App)

```kotlin
// Save to secure storage
val securePrefs = EncryptedSharedPreferences(...)
securePrefs.edit().apply {
    putString("terminalCode", response.terminalCode)
    putString("deviceIMEI", response.deviceIMEI)
    putString("pdvCode", response.pdvCode)
    putBoolean("registered", true)
    apply()
}

// On app restart: Just load from storage
// No need to re-register
```

---

## Database Impact (ZERO CHANGES!)

### Existing Terminal Table Already Has:

```sql
CREATE TABLE Terminals (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    ...
    SerialNumber NVARCHAR(50),           ← Use IMEI here!
    TerminalTypeId GUID,                 ← Use "SoftPOS" type
    TerminalBrandId GUID,
    TerminalModelId GUID,
    ...
)

-- Just create a TerminalType record:
INSERT INTO TerminalTypes (Id, Code, Name)
VALUES (NEWID(), 'SoftPOS', 'Soft POS Mobile Device')
```

**No new columns needed!**
**No migration needed!**

---

## Verify Reference (Now with IMEI)

```csharp
[HttpPost]
[Route("verify-reference")]
public async Task<TerminalDto> VerifyAndUpdateAsync(
    [FromBody] TerminalVerificationRequestDto input)
{
    // input now has:
    // {
    //   "terminalCode": "SOFTPOS-ABC123",
    //   "pdvCode": "PDV-CASABLANCA-01",
    //   "imei": "357657123456789",        ← Device IMEI
    //   "serialNumber": "357657123456789" ← Same thing
    // }

    var terminal = await _terminalRepository
        .FirstOrDefaultAsync(t => 
            t.ExternalTerminalId == input.TerminalCode &&
            t.TerminalType.Code == "SoftPOS");
    
    if (terminal == null)
    {
        throw new BusinessException("TERMINAL_NOT_FOUND");
    }

    // Verify IMEI matches
    if (terminal.SerialNumber != input.Imei)
    {
        throw new BusinessException("IMEI_MISMATCH")
            .WithData("stored", terminal.SerialNumber)
            .WithData("provided", input.Imei);
    }

    // Verify PDV matches
    var pdv = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
    if (terminal.PdvId != pdv.ActorId)
    {
        throw new BusinessException("PDV_MISMATCH");
    }

    // Valid! Return terminal
    return ObjectMapper.Map<Terminal, TerminalDto>(terminal);
}
```

---

## Device Registration Options

### Option 1: User Self-Registers (Recommended)

**Flow:**
```
User opens app
    ↓
System prompts to register device
    ↓
User enters merchant credentials
    ↓
App sends IMEI + credentials to backend
    ↓
Backend creates Terminal with SerialNumber = IMEI
    ↓
Done! App is ready to use
```

**Pros:**
- ✅ User controls registration
- ✅ Works for multiple merchants (one app, different logins)
- ✅ Simple UX

**Cons:**
- ⚠️ Requires user password transmission (though secure over HTTPS)

### Option 2: QR Code Registration (More Secure)

**Flow:**
```
Merchant admin generates QR code (backend)
    └─ Contains: { terminalCode, encryptedToken }
    
User scans QR with app
    ↓
App extracts data
    ↓
App sends IMEI + token to backend
    ↓
Backend validates token
    ↓
Backend creates Terminal
    ↓
Done!
```

**Pros:**
- ✅ No password needed
- ✅ Merchant controls registration
- ✅ More secure (token instead of password)

**Cons:**
- ⚠️ Requires QR code generation endpoint

### Option 3: Pre-Registration (Most Secure)

**Flow:**
```
Merchant admin registers device in backoffice
    └─ Provides: IMEI, Device Model
    
Backend creates Terminal with SerialNumber = IMEI
    └─ Status: PENDING_ACTIVATION
    
User opens app
    ↓
App reads IMEI
    ↓
App checks if device is in system
    ↓
App activates (no password needed)
    ↓
Done!
```

**Pros:**
- ✅ Secure (no password in app)
- ✅ Merchant controls devices
- ✅ Can block devices from backoffice

**Cons:**
- ⚠️ Requires backoffice endpoint
- ⚠️ Two-step process

---

## Recommended Flow

**Combine Option 1 + Pre-Registration:**

```
Phase 1: Pre-Registration (Backoffice)
├─ Merchant admin inputs device IMEI
├─ System creates Terminal record with status=INACTIVE
└─ Generates activation code

Phase 2: App Activation (First Launch)
├─ User opens app
├─ App reads device IMEI
├─ User enters activation code (or merchant login)
├─ App validates against pre-registered IMEI
├─ Backend activates Terminal
└─ Ready to use

Phase 3: Subsequent Launches
├─ App reads IMEI
├─ App looks up Terminal by TerminalCode (stored locally)
├─ If match: Load config
└─ If mismatch: Prompt re-registration (device theft?)
```

---

## Code Example: Complete Registration

```csharp
[HttpPost]
[Route("register-device")]
[AllowAnonymous]
public async Task<RegisterDeviceResponseDto> RegisterDeviceAsync(
    [FromBody] RegisterSoftPosDeviceRequest input)
{
    // Input:
    // {
    //   "imei": "357657123456789",
    //   "deviceModel": "Samsung Galaxy Tab S9",
    //   "deviceType": "TABLET",
    //   "activationCode": "ABC123XYZ", // From backoffice
    //   "username": "merchant@example.com",
    //   "password": "password"
    // }

    try
    {
        // Step 1: Authenticate user (if not using activation code)
        var user = await _userManager.FindByNameAsync(input.Username);
        if (user == null)
        {
            throw new BusinessException("USER_NOT_FOUND");
        }

        // Step 2: Get user's PDV
        var pdv = await _merchantConfigService.GetUserPdvAsync(user.Id);
        if (pdv == null)
        {
            throw new BusinessException("PDV_NOT_FOUND");
        }

        // Step 3: Check if device already registered
        var existingTerminal = await _terminalRepository
            .FirstOrDefaultAsync(t => t.SerialNumber == input.Imei);

        if (existingTerminal != null)
        {
            if (existingTerminal.PdvId != pdv.ActorId)
            {
                throw new BusinessException("DEVICE_ALREADY_REGISTERED")
                    .WithData("message", "This device is registered to another merchant");
            }
            // Same merchant: return existing terminal
            return new RegisterDeviceResponseDto
            {
                Success = true,
                TerminalId = existingTerminal.Id,
                TerminalCode = existingTerminal.ExternalTerminalId,
                DeviceIMEI = input.Imei,
                Message = "Device was already registered for you"
            };
        }

        // Step 4: Generate TerminalCode
        var terminalCode = $"SOFTPOS-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";

        // Step 5: Create Terminal
        var softPosTypeId = await _terminalTypeRepository
            .FirstOrDefaultAsync(t => t.Code == "SoftPOS")
            .Select(t => t.Id);

        var terminal = new Terminal(
            id: Guid.NewGuid(),
            actorId: pdv.ActorId,
            pdvId: pdv.Id,
            terminalBrandId: Guid.Empty, // Default for Soft POS
            terminalModelId: Guid.Empty, // Default for Soft POS
            terminalOsId: Guid.Empty,    // Default for Soft POS
            terminalTypeId: softPosTypeId, // SoftPOS type
            terminalCapacityId: Guid.Empty,
            terminalStatusId: Guid.Empty,
            serialNumber: input.Imei,    // ← IMEI as SerialNumber!
            installationDate: DateTime.UtcNow,
            lastActivity: DateTime.UtcNow,
            batteryLevel: 0,
            signalStrength: 0,
            temperature: 0,
            uptime: 0,
            lastRebootTime: DateTime.UtcNow,
            configurationHash: "",
            imprint: $"{input.DeviceModel}_{input.Imei}",
            publicKey: "", // Not used for Soft POS
            parentActorId: Guid.Empty,
            externalTerminalId: terminalCode
        );

        await _terminalRepository.InsertAsync(terminal);

        Logger.LogInformation(
            "Device registered: IMEI={IMEI}, TerminalCode={Code}, PDV={PDV}",
            input.Imei, terminalCode, pdv.Code);

        return new RegisterDeviceResponseDto
        {
            Success = true,
            TerminalId = terminal.Id,
            TerminalCode = terminalCode,
            DeviceIMEI = input.Imei,
            PdvCode = pdv.Code,
            Message = "Device registered successfully"
        };
    }
    catch (Exception ex)
    {
        Logger.LogError(ex, "Device registration failed: {Error}", ex.Message);
        throw;
    }
}
```

---

## Key Points

1. **IMEI is Perfect for SerialNumber**
   - Globally unique
   - Hardware-bound
   - Never changes
   - 15 digits (standardized)

2. **No Database Changes**
   - Terminal table already has SerialNumber
   - TerminalType already exists
   - Just use them!

3. **Registration is Simple**
   - User (or admin) provides IMEI
   - App reads IMEI
   - Verify they match
   - Done!

4. **Multiple Devices Per Merchant**
   - Allowed! One merchant can register multiple tablets
   - Each gets unique TerminalCode
   - All use same PDVCode

5. **Device Theft Protection**
   - If IMEI changes (replaced screen, different phone):
     - Verification fails
     - App prompts re-registration
   - Clear audit trail in logs
