# Soft POS Authentication Architecture (Extended Terminal Model)

## Overview
Moving from **Hardware Terminals** to **Soft POS** (mobile app-based). Soft POS terminals are mobile devices (phone/tablet) running CMI Bills app. Each device is identified by its serial number (IMEI), and authentication is based on cryptographic signature validation.

---

## 1. Database Schema Changes

### Extend Terminal Entity
Add Soft POS-specific fields to the existing `Terminals` table:

```sql
-- Add Soft POS columns to existing Terminals table
ALTER TABLE Terminals ADD
    IsSoftPos BIT NOT NULL DEFAULT 0,
    MerchantCode NVARCHAR(50),                      -- CMI merchant code: "72169608982914982—111"
    PosSignKeyAlias NVARCHAR(100),                  -- CMI Bills app alias: "KEY-QUALIF"  
    EncryptedSignKey NVARCHAR(MAX),                 -- Private key (encrypted at rest)
    CurrencyCode INT,                                -- ISO 4217: 504 for MAD
    CurrencyAlpha NVARCHAR(3),                      -- ISO: "MAD"
    CurrencyFraction INT,                           -- Decimal places: 2
    DeviceType NVARCHAR(50),                        -- "PHONE" | "TABLET"
    IsAuthorized BIT NOT NULL DEFAULT 0,            -- Device is whitelisted for merchant
    LastAuthenticationTime DATETIME2,               -- Track last successful auth
    AuthenticationAttempts INT DEFAULT 0,           -- Failed auth counter
    LastAuthenticationAttemptTime DATETIME2;

-- Ensure SerialNumber is indexed (already IMEI/device serial for Soft POS)
CREATE INDEX idx_terminals_serial_number ON Terminals(SerialNumber);

-- Unique merchant code per terminal
CREATE UNIQUE INDEX idx_terminals_merchant_code ON Terminals(MerchantCode) 
    WHERE IsSoftPos = 1;
```

---

## 2. C# Domain Model

### Terminal Entity Extended

```csharp
// In Terminal.cs
public class Terminal : TerminalBase
{
    // Existing fields...
    public string ExternalTerminalId { get; set; }
    public string BillGroupId { get; set; }
    public bool PushModeActive { get; set; } = false;
    public bool ExtractiveModeActive { get; set; } = false;
    public bool DeclarativeModeActive { get; set; } = false;

    // NEW: Soft POS fields
    public bool IsSoftPos { get; set; } = false;
    public string MerchantCode { get; set; }            // CMI merchant identifier
    public string PosSignKeyAlias { get; set; }         // App-level alias (same for all merchants)
    public string EncryptedSignKey { get; set; }        // Private key (encrypted)
    public int? CurrencyCode { get; set; }              // ISO 4217 (504 for MAD)
    public string CurrencyAlpha { get; set; }           // ISO alpha code (MAD)
    public int? CurrencyFraction { get; set; }          // Decimal places (2)
    public string DeviceType { get; set; }              // PHONE | TABLET
    public bool IsAuthorized { get; set; } = false;     // Device is whitelisted
    public DateTime? LastAuthenticationTime { get; set; }
    public int AuthenticationAttempts { get; set; } = 0;
    public DateTime? LastAuthenticationAttemptTime { get; set; }

    protected Terminal() { }

    public Terminal(Guid id, Guid actorId, Guid pdvId, ..., string externalTerminalId)
        : base(id, actorId, pdvId, ...)
    {
        ExternalTerminalId = externalTerminalId;
    }

    // Methods for Soft POS
    public void ConfigureSoftPos(
        string merchantCode,
        string posSignKeyAlias,
        string encryptedSignKey,
        int currencyCode,
        string currencyAlpha,
        int currencyFraction,
        string deviceType)
    {
        IsSoftPos = true;
        MerchantCode = merchantCode;
        PosSignKeyAlias = posSignKeyAlias;
        EncryptedSignKey = encryptedSignKey;
        CurrencyCode = currencyCode;
        CurrencyAlpha = currencyAlpha;
        CurrencyFraction = currencyFraction;
        DeviceType = deviceType;
    }

    public void AuthorizeDevice() => IsAuthorized = true;

    public void RecordAuthenticationSuccess()
    {
        LastAuthenticationTime = DateTime.UtcNow;
        AuthenticationAttempts = 0;
        LastActivity = DateTime.UtcNow;
    }

    public void RecordAuthenticationFailure()
    {
        AuthenticationAttempts++;
        LastAuthenticationAttemptTime = DateTime.UtcNow;
    }

    public bool IsDeviceBlocked() => AuthenticationAttempts >= 5; // After 5 failed attempts
}
```

---

## 3. Authentication Flow

### Phase 1: Init (Device Startup)
**When:** CMI Bills app opens on device
**Goal:** Verify device is authorized + get session

```
Client Request:
POST /api/softpos-auth/init
{
  "merchantCode": "72169608982914982—111",
  "terminalSerialNumber": "device-imei-12345",
  "deviceType": "PHONE"
}

Backend Logic:
1. Find Terminal by MerchantCode (must be unique for Soft POS)
2. Verify:
   - Terminal.IsSoftPos == true
   - Terminal.SerialNumber == terminalSerialNumber
   - Terminal.IsAuthorized == true
   - Terminal.IsDeviceBlocked() == false
   - Terminal.IsActive (inherited)
3. If valid:
   - Create PosSession (expires in 30 min)
   - Record success
   - Return sessionId + salt for next phase

Response:
{
  "success": true,
  "sessionId": "uuid",
  "expiresAt": "2025-01-16T12:00:00Z",
  "salt": "random-nonce"
}
```

### Phase 2: Auth (Payment Request)
**When:** CMI Bills initiates payment to Soft POS
**Goal:** Validate SIGN1 signature

```
Client Computation:
1. Get current time in milliseconds: POS_GMT_TIME_MS
2. Build message: "{POS_GMT_TIME_MS}|{MERCHANT_CODE}|0|{KEY}"
3. Compute SIGN1 = HMAC-SHA256(message)
4. Send request

Client Request:
POST /api/softpos-auth/validate-payment
{
  "merchantCode": "72169608982914982—111",
  "posSignKeyAlias": "KEY-QUALIF",
  "sign1": "base64-encoded-hash",
  "posGmtTimeMs": 1705406400000,
  "terminalSerialNumber": "device-imei-12345",
  "sessionId": "uuid-from-init"
}

Backend Logic:
1. Find Terminal by MerchantCode
2. Verify terminal is authorized & not blocked
3. Verify sessionId is valid & not expired
4. Decrypt EncryptedSignKey using ABP's encryption service
5. Recompute expected SIGN1:
   - message = "{posGmtTimeMs}|{merchantCode}|0|{key}"
   - expectedSign1 = HMAC-SHA256(message)
6. Compare with provided sign1 (constant-time comparison)
7. Verify timestamp freshness (±5 minutes)
8. If valid:
   - Record success
   - Update Terminal.LastAuthenticationTime
   - Return authorization token

Response:
{
  "success": true,
  "authToken": "jwt-token-for-softpos-service",
  "merchantId": "uuid",
  "terminalId": "uuid"
}
```

### Phase 3: Session Management

```csharp
public class PosSession : AuditedAggregateRoot<Guid>
{
    public Guid TerminalId { get; set; }            // Reference to Terminal
    public string SessionId { get; set; }           // Unique session identifier
    public DateTime ExpiresAt { get; set; }         // Session timeout (30 min default)
    public DateTime LastActivityAt { get; set; }    // For activity-based refresh
    public string Salt { get; set; }                // Nonce for additional validation

    public bool IsExpired() => DateTime.UtcNow > ExpiresAt;

    public void RefreshActivity() => LastActivityAt = DateTime.UtcNow;
}
```

---

## 4. Database Context Configuration

### Update POSAuthenticationDbContext

```csharp
protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);
    
    builder.Entity<Terminal>(b =>
    {
        // Existing configuration...
        
        // NEW: Soft POS fields
        b.Property(x => x.IsSoftPos)
            .HasColumnName(nameof(Terminal.IsSoftPos))
            .HasDefaultValue(false)
            .IsRequired();
        
        b.Property(x => x.MerchantCode)
            .HasColumnName(nameof(Terminal.MerchantCode))
            .HasMaxLength(50);
        
        b.Property(x => x.PosSignKeyAlias)
            .HasColumnName(nameof(Terminal.PosSignKeyAlias))
            .HasMaxLength(100);
        
        b.Property(x => x.EncryptedSignKey)
            .HasColumnName(nameof(Terminal.EncryptedSignKey));
        
        b.Property(x => x.CurrencyCode)
            .HasColumnName(nameof(Terminal.CurrencyCode));
        
        b.Property(x => x.CurrencyAlpha)
            .HasColumnName(nameof(Terminal.CurrencyAlpha))
            .HasMaxLength(3);
        
        b.Property(x => x.CurrencyFraction)
            .HasColumnName(nameof(Terminal.CurrencyFraction));
        
        b.Property(x => x.DeviceType)
            .HasColumnName(nameof(Terminal.DeviceType))
            .HasMaxLength(50);
        
        b.Property(x => x.IsAuthorized)
            .HasColumnName(nameof(Terminal.IsAuthorized))
            .HasDefaultValue(false)
            .IsRequired();
        
        b.Property(x => x.LastAuthenticationTime)
            .HasColumnName(nameof(Terminal.LastAuthenticationTime));
        
        b.Property(x => x.AuthenticationAttempts)
            .HasColumnName(nameof(Terminal.AuthenticationAttempts))
            .HasDefaultValue(0)
            .IsRequired();
        
        b.Property(x => x.LastAuthenticationAttemptTime)
            .HasColumnName(nameof(Terminal.LastAuthenticationAttemptTime));
        
        // Index for merchant code lookup
        b.HasIndex(x => x.MerchantCode)
            .IsUnique()
            .HasFilter("[IsSoftPos] = 1");
        
        // Index for serial number (device identification)
        b.HasIndex(x => x.SerialNumber);
    });
    
    // PosSession entity
    builder.Entity<PosSession>(b =>
    {
        b.ToTable("PosSession");
        b.ConfigureByConvention();
        b.Property(x => x.TerminalId).IsRequired();
        b.Property(x => x.SessionId).IsRequired().HasMaxLength(50);
        b.Property(x => x.ExpiresAt).IsRequired();
        b.Property(x => x.LastActivityAt).IsRequired();
        b.Property(x => x.Salt).IsRequired().HasMaxLength(100);
        
        b.HasIndex(x => x.TerminalId);
        b.HasIndex(x => new { x.SessionId, x.ExpiresAt });
    });
}
```

---

## 5. Service Implementation

### SoftPosAuthenticationService

```csharp
public class SoftPosAuthenticationService : ApplicationService
{
    private readonly IRepository<Terminal, Guid> _terminalRepository;
    private readonly IRepository<PosSession, Guid> _sessionRepository;
    private readonly IDataEncryptionService _encryptionService;
    private readonly ILogger<SoftPosAuthenticationService> _logger;

    // Phase 1: Initialize
    public async Task<SoftPosInitResponse> InitializeAsync(
        string merchantCode,
        string terminalSerialNumber,
        string deviceType)
    {
        _logger.LogInformation("Soft POS Init: merchant={MerchantCode}, device={Serial}", 
            merchantCode, terminalSerialNumber);

        // Find terminal by merchant code
        var terminal = await _terminalRepository.FirstOrDefaultAsync(
            t => t.MerchantCode == merchantCode && t.IsSoftPos);

        if (terminal == null)
            throw new BusinessException("Merchant not found or not Soft POS enabled");

        // Validate device
        if (!ValidateDevice(terminal, terminalSerialNumber, deviceType))
            throw new BusinessException("Device not authorized");

        // Check if blocked
        if (terminal.IsDeviceBlocked())
            throw new BusinessException("Device blocked due to multiple auth failures");

        // Create session
        var session = new PosSession(
            terminalId: terminal.Id,
            sessionId: Guid.NewGuid().ToString("N"),
            expiresAt: DateTime.UtcNow.AddMinutes(30),
            salt: GenerateNonce()
        );

        await _sessionRepository.InsertAsync(session);
        terminal.RecordAuthenticationSuccess();
        await _terminalRepository.UpdateAsync(terminal);

        return new SoftPosInitResponse
        {
            SessionId = session.SessionId,
            ExpiresAt = session.ExpiresAt,
            Salt = session.Salt
        };
    }

    // Phase 2: Validate signature
    public async Task<SoftPosAuthResponse> ValidatePaymentAsync(
        string merchantCode,
        string posSignKeyAlias,
        string sign1,
        long posGmtTimeMs,
        string terminalSerialNumber,
        string sessionId)
    {
        _logger.LogInformation("Soft POS Auth: merchant={MerchantCode}", merchantCode);

        // Find terminal
        var terminal = await _terminalRepository.FirstOrDefaultAsync(
            t => t.MerchantCode == merchantCode && t.IsSoftPos);

        if (terminal == null || terminal.IsDeviceBlocked())
        {
            terminal?.RecordAuthenticationFailure();
            if (terminal != null)
                await _terminalRepository.UpdateAsync(terminal);
            throw new BusinessException("Authorization failed");
        }

        // Validate session
        var session = await _sessionRepository.FirstOrDefaultAsync(
            s => s.SessionId == sessionId && 
                 s.TerminalId == terminal.Id && 
                 !s.IsExpired());

        if (session == null)
            throw new BusinessException("Session invalid or expired");

        // Validate alias
        if (terminal.PosSignKeyAlias != posSignKeyAlias)
        {
            terminal.RecordAuthenticationFailure();
            await _terminalRepository.UpdateAsync(terminal);
            throw new BusinessException("Invalid key alias");
        }

        // Validate timestamp (±5 min)
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (Math.Abs(now - posGmtTimeMs) > 300000)
        {
            terminal.RecordAuthenticationFailure();
            await _terminalRepository.UpdateAsync(terminal);
            throw new BusinessException("Timestamp too old");
        }

        // Decrypt key & validate signature
        var decryptedKey = _encryptionService.Decrypt(terminal.EncryptedSignKey);
        var expectedSign1 = ComputeSign1Hmac(posGmtTimeMs, merchantCode, decryptedKey);

        // Constant-time comparison
        if (!CryptographicEquals(sign1, expectedSign1))
        {
            terminal.RecordAuthenticationFailure();
            await _terminalRepository.UpdateAsync(terminal);
            throw new BusinessException("Signature mismatch");
        }

        // Success
        terminal.RecordAuthenticationSuccess();
        session.RefreshActivity();

        await _terminalRepository.UpdateAsync(terminal);
        await _sessionRepository.UpdateAsync(session);

        return new SoftPosAuthResponse
        {
            Success = true,
            TerminalId = terminal.Id,
            ActorId = terminal.ActorId,
            MerchantCode = terminal.MerchantCode
        };
    }

    private bool ValidateDevice(Terminal terminal, string serialNumber, string deviceType)
    {
        return terminal.IsAuthorized &&
               terminal.SerialNumber == serialNumber &&
               !terminal.IsDeviceBlocked() &&
               terminal.IsActive == true;
    }

    private string ComputeSign1Hmac(long posGmtTimeMs, string merchantCode, string key)
    {
        var message = $"{posGmtTimeMs}|{merchantCode}|0|{key}";
        var keyBytes = Encoding.UTF8.GetBytes(key);
        var messageBytes = Encoding.UTF8.GetBytes(message);

        using var hmac = new System.Security.Cryptography.HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(messageBytes);
        return Convert.ToBase64String(hashBytes);
    }

    private bool CryptographicEquals(string a, string b)
    {
        // Constant-time comparison to prevent timing attacks
        if (a == null || b == null)
            return a == b;
        
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(a),
            Encoding.UTF8.GetBytes(b)
        );
    }

    private string GenerateNonce()
    {
        var buffer = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(buffer);
        return Convert.ToBase64String(buffer);
    }
}
```

---

## 6. API Endpoints

### POSAuthClient Service (New endpoints)

```csharp
[ApiController]
[Route("api/softpos-auth")]
public class SoftPosAuthController : ControllerBase
{
    private readonly SoftPosAuthenticationService _authService;
    private readonly ILogger<SoftPosAuthController> _logger;

    [HttpPost("init")]
    [AllowAnonymous]
    public async Task<SoftPosInitResponse> InitAsync(
        [FromBody] SoftPosInitRequest request)
    {
        return await _authService.InitializeAsync(
            request.MerchantCode,
            request.TerminalSerialNumber,
            request.DeviceType ?? "PHONE");
    }

    [HttpPost("validate-payment")]
    [AllowAnonymous]
    public async Task<SoftPosAuthResponse> ValidateAsync(
        [FromBody] ValidatePaymentSignatureRequest request)
    {
        return await _authService.ValidatePaymentAsync(
            request.MerchantCode,
            request.PosSignKeyAlias,
            request.Sign1,
            request.PosGmtTimeMs,
            request.TerminalSerialNumber,
            request.SessionId);
    }
}
```

### DTOs

```csharp
public class SoftPosInitRequest
{
    public string MerchantCode { get; set; }
    public string TerminalSerialNumber { get; set; }
    public string DeviceType { get; set; } // PHONE | TABLET
}

public class SoftPosInitResponse
{
    public string SessionId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string Salt { get; set; }
}

public class ValidatePaymentSignatureRequest
{
    public string MerchantCode { get; set; }
    public string PosSignKeyAlias { get; set; }
    public string Sign1 { get; set; }
    public long PosGmtTimeMs { get; set; }
    public string TerminalSerialNumber { get; set; }
    public string SessionId { get; set; }
}

public class SoftPosAuthResponse
{
    public bool Success { get; set; }
    public Guid TerminalId { get; set; }
    public Guid ActorId { get; set; }
    public string MerchantCode { get; set; }
}
```

---

## 7. Migration Path

### Step 1: Extend Terminal Entity
- Add new properties to Terminal.cs
- Update Terminal.Extended.cs if needed

### Step 2: Create Migration
```
dotnet ef migrations add AddSoftPosFields
dotnet ef database update
```

### Step 3: Create PosSession Entity
- Add PosSession entity to POSAuthentication service

### Step 4: Implement Services
- Create `SoftPosAuthenticationService`
- Add endpoints to `POSAuthClient` service

### Step 5: Update Auth Handler
- Extend `POSAuthenticationHandler` to support Soft POS signature validation
- Keep backward compatibility with existing hardware terminal flow

---

## 8. Security Checklist

✓ **Key Storage:** Private keys encrypted at rest using ABP's encryption service
✓ **Signature Validation:** HMAC-SHA256 prevents tampering
✓ **Replay Protection:** Timestamp validation (±5 min window)
✓ **Device Binding:** Serial number ties request to specific device
✓ **Brute Force:** Device blocked after 5 failed auth attempts
✓ **Session Timeout:** Short expiration (30 min default)
✓ **Constant-Time Comparison:** Signature comparison resistant to timing attacks
✓ **Audit Trail:** All auth attempts logged (success/failure)

---

## 9. Backward Compatibility

- Existing hardware terminal flows unaffected
- Use `IsSoftPos` flag to differentiate
- Sessions for hardware terminals can coexist with Soft POS sessions
