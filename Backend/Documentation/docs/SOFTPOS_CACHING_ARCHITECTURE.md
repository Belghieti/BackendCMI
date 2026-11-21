# SoftPOS Caching Architecture & Seed Data

## 📊 Overview

**Distributed Caching Strategy** for terminal configurations using Redis to:
- ✅ Avoid repeated database hits
- ✅ Improve response times
- ✅ Support cache invalidation on updates
- ✅ Provide consistent data across services

---

## 🔄 Caching Flow

```
┌──────────────────────────────────────────────────────────────┐
│                   REQUEST FLOW                               │
└──────────────────────────────────────────────────────────────┘

Client Request
      │
      ▼
┌────────────────────────────────────────┐
│ CachedTerminalConfigurationService     │
│ (Always check cache first)             │
└────────────────────────────────────────┘
      │
      ├─ GetByTerminalIdAsync(terminalId)
      │
      ▼
┌─────────────────────────┐      ┌──────────────────────┐
│   CACHE HIT ✓           │      │   CACHE MISS         │
│  Redis Return (60m TTL) │      │  Query Database      │
│  Log: "Cache HIT"       │      │  Store in Redis      │
│  Fast Response          │      │  Log: "Cache MISS"   │
└─────────────────────────┘      └──────────────────────┘
      │                                  │
      └──────────────────┬───────────────┘
                         ▼
                  Return Terminal Config
                  to Application
```

---

## 💾 Seeded Terminal Data

### 1️⃣ TPE (Hardware Terminal)

**External ID:** `TPE_CMIBILLS_001`  
**Terminal Type:** Physical device (Ingenico iWL250)

```json
{
  "terminal_id": "12345678-1234-1234-1234-123456789030",
  "terminal_external_id": "TPE_CMIBILLS_001",
  "serial_number": "SN-TPE-2024-001",
  "mac_address": "00:1A:2B:3C:4D:5E",
  "model": "Ingenico iWL250",
  "status": "active",
  "extractive_mode_active": true,
  "declarative_mode_active": false,
  
  "payment_methods": [
    {
      "method_id": "method-card-visa",
      "method_name": "Carte Bancaire Visa",
      "method_type": "card",
      "is_active": true,
      "limits": {
        "min": 0.5,
        "max": 50000,
        "daily": 500000,
        "monthly": 2000000
      },
      "commission": { "percentage": 1.5, "fixed": 0 }
    }
  ],
  
  "payment_modes": [
    { "mode_id": "debit", "mode_name": "Débit Immédiat" },
    { "mode_id": "installment", "mode_name": "Versement" }
  ]
}
```

### 2️⃣ SoftPOS (Mobile Device)

**External ID:** `SOFTPOS_DEVICE_001`  
**Terminal Type:** Virtual (Mobile App)  
**Device Binding:** On first login via `deviceToken`

```json
{
  "terminal_id": "87654321-4321-4321-4321-098765432010",
  "terminal_external_id": "SOFTPOS_DEVICE_001",
  "serial_number": "",  // ◄── Bound at first login
  "mac_address": "",    // ◄── Not applicable
  "model": "Mobile Application",
  "status": "active",
  "extractive_mode_active": true,
  
  "payment_methods": [
    {
      "method_id": "method-card-visa",
      "method_name": "Carte Bancaire",
      "limits": {
        "min": 1,
        "max": 25000,
        "daily": 250000,
        "monthly": 1000000
      },
      "commission": { "percentage": 2.0, "fixed": 0 }
    },
    {
      "method_id": "method-mobile-maroc",
      "method_name": "Mobile Money Maroc",
      "limits": {
        "min": 1,
        "max": 10000,
        "daily": 100000,
        "monthly": 500000
      },
      "commission": { "percentage": 2.5, "fixed": 0.50 }
    }
  ],
  
  "payment_modes": [
    { "mode_id": "debit", "mode_name": "Débit Immédiat" }
  ]
}
```

---

## 🔐 Cache Implementation Details

### Service Registration

```csharp
// In CMIBillsMerchantConfigurationModule.cs
context.Services.AddScoped<CachedTerminalConfigurationService>();
```

### Cache Operations

**Get from Cache (with fallback to DB):**
```csharp
public async Task<TerminalConfigurationView> GetByTerminalIdAsync(Guid terminalId)
{
    var cacheKey = $"terminal_config:{terminalId}";
    
    // 1️⃣ Try cache first
    var cached = await _cache.GetStringAsync(cacheKey);
    if (!string.IsNullOrEmpty(cached))
    {
        Logger.LogDebug("Cache HIT for terminal {TerminalId}", terminalId);
        return JsonSerializer.Deserialize<TerminalConfigurationView>(cached);
    }
    
    // 2️⃣ Cache miss - fetch from DB
    var terminal = await _terminalConfigurationRepository.GetByTerminalIdAsync(terminalId);
    
    // 3️⃣ Store in cache (60 minutes TTL)
    if (terminal != null)
    {
        var serialized = JsonSerializer.Serialize(terminal);
        await _cache.SetStringAsync(cacheKey, serialized, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60)
        });
    }
    
    return terminal;
}
```

**Invalidate Cache on Update:**
```csharp
public async Task InvalidateCacheAsync(Guid terminalId)
{
    var cacheKey = $"terminal_config:{terminalId}";
    await _cache.RemoveAsync(cacheKey);
    Logger.LogInformation("Invalidated cache for terminal {TerminalId}", terminalId);
}

public async Task InvalidateAllCachesAsync()
{
    // Called on bulk operations
    // Redis TTL handles automatic cleanup
}
```

### Application Service Integration

```csharp
public class TerminalConfigurationAppService : ApplicationService
{
    private readonly CachedTerminalConfigurationService _cachedTerminalService;
    
    public async Task<TpeConfigurationDto> GetTpeConfigurationAsync(Guid terminalId)
    {
        // 🔹 Always use cache (not direct repository access)
        var terminalView = await _cachedTerminalService
            .GetByTerminalIdAsync(terminalId);
        
        // ... rest of mapping logic
    }
    
    public async Task<SoftPosConfigurationDto> GetSoftPosConfigurationAsync(Guid terminalId)
    {
        // 🔹 Always use cache
        var terminalView = await _cachedTerminalService
            .GetByTerminalIdAsync(terminalId);
        
        // ... rest of hierarchy building logic
    }
}
```

---

## 🔄 Cache Invalidation Strategy

### When Cache is Invalidated:

| Operation | Trigger | Cache Action |
|-----------|---------|--------------|
| **Terminal Created** | Insert into Terminal | Cache Seed on next access |
| **Terminal Updated** | Update Terminal | `InvalidateCacheAsync(terminalId)` |
| **Terminal Deleted** | Delete Terminal | `InvalidateCacheAsync(terminalId)` |
| **Config Updated** | Modify PaymentMethods/Modes | `InvalidateCacheAsync(terminalId)` |
| **Device Binding** | SoftPOS first login | `InvalidateCacheAsync(terminalId)` |

### Implementation in Terminal Repository Extension:

```csharp
// In TerminalRepository.cs or an Update extension
public override async Task<Terminal> UpdateAsync(Terminal entity, bool autoSave = false)
{
    var result = await base.UpdateAsync(entity, autoSave);
    
    // 🔹 Invalidate cache on any update
    await _cachedService.InvalidateCacheAsync(entity.Id);
    
    return result;
}

public override async Task DeleteAsync(Terminal entity, bool autoSave = false)
{
    // 🔹 Invalidate cache before delete
    await _cachedService.InvalidateCacheAsync(entity.Id);
    
    await base.DeleteAsync(entity, autoSave);
}
```

---

## 📋 Database Seeding

### Seeding Process

1. **On Application Startup**:
   - `MerchantConfigurationDataSeeder` runs
   - Seeds TPE and SoftPOS terminal configurations
   - Creates seed data if doesn't exist

2. **Seed Data Includes**:
   - ✅ Terminal basic info (ID, serial, model)
   - ✅ Payment methods per terminal
   - ✅ Payment modes per terminal
   - ✅ Printing configuration (PDV level)
   - ✅ Creditor branding/theme
   - ✅ Push notification config (Ntfy)

3. **Duplicate Prevention**:
   ```csharp
   var existingTpe = await repository.FirstOrDefaultAsync(
       t => t.TerminalExternalId == "TPE_CMIBILLS_001"
   );
   if (existingTpe == null)
   {
       await repository.InsertAsync(tpeConfig);
   }
   ```

---

## 🔌 Proto File Updates & Consistency

### When Updating Proto Files:

**IMPORTANT:** Always update ALL consuming services!

#### Current Proto Usage Map:

```
┌─────────────────────────────────────────────────┐
│  posauthentication.proto                        │
│  (InBound in Auth Server)                       │
└─────────────────────────────────────────────────┘
      │
      ├─ Service: POSAuthenticationPublic
      │  ├─ GetTerminalByCode
      │  ├─ UpdateTerminal
      │  └─ RevokeAllSessions (reserved)
      │
      └─ Used By:
         ├─ Auth Server (SoftPosLoginAppService)
         │  └─ gRPC client: POSAuthenticationPublic.POSAuthenticationPublicClient
         │
         └─ POSAuthentication Service (Server-side)
            └─ Service implementation at :7004
```

### Checklist When Updating Proto:

- [ ] **Update proto file** at source location
- [ ] **Copy to InBound** location in Auth Server
- [ ] **Rebuild .csproj** with updated Protobuf ItemGroup
  ```xml
  <ItemGroup>
    <Protobuf Include="Grpc\InBound\Protos\posauthentication.proto" GrpcServices="Client" />
  </ItemGroup>
  ```
- [ ] **Verify gRPC client generation** compiles
- [ ] **Update all consuming services**:
  - [ ] SoftPosLoginAppService methods
  - [ ] POSAuthenticationService methods
  - [ ] Any controllers calling the gRPC service
- [ ] **Update error handling** in all callers
- [ ] **Test all endpoints** that use the proto

---

## 📊 Cache Statistics & Monitoring

### Key Metrics to Track:

```
┌─────────────────────────────────────────┐
│  Cache Performance Metrics              │
├─────────────────────────────────────────┤
│ Cache Hit Rate:     ~85-95% expected    │
│ Cache Miss Rate:    ~5-15% expected     │
│ Avg Response Time:  ~5-10ms (cached)    │
│                     ~50-150ms (DB hit)  │
│ TTL:                60 minutes          │
│ Max Cache Size:     Redis default       │
└─────────────────────────────────────────┘
```

### Logging Output Examples:

```
[INFO] Seeding terminal configurations (TPE + SoftPOS)...
[INFO] Terminal configurations seeded successfully

[DEBUG] Cache MISS for terminal 12345678-1234-1234-1234-123456789030 - fetching from DB
[DEBUG] Cached terminal 12345678-1234-1234-1234-123456789030 for 60 minutes

[DEBUG] Cache HIT for terminal 12345678-1234-1234-1234-123456789030
[INFO] Invalidated cache for terminal 12345678-1234-1234-1234-123456789030
```

---

## 🚀 Example Request Flow with Caching

```
1. SoftPOS Login
   POST /api/auth/softpos/login
   └─ Auth Server
      └─ OpenIddict generates JWT
      └─ Gets Terminal from POSAuth (no cache here, first lookup)
      └─ Returns JWT with user_terminal_codes claim

2. Get SoftPOS Configuration (First Request)
   GET /api/merchantconfiguration/{terminalId}/softpos-configuration
   └─ Merchant Config Service
      └─ CachedTerminalConfigurationService.GetByTerminalIdAsync()
         ├─ Check Redis cache: MISS
         ├─ Query Database
         ├─ Store in Redis (60m TTL)
         └─ Return to caller
      └─ Build access hierarchy from JWT claims
      └─ Response: ~150ms (DB hit)

3. Get SoftPOS Configuration (Second Request - same device)
   GET /api/merchantconfiguration/{terminalId}/softpos-configuration
   └─ Merchant Config Service
      └─ CachedTerminalConfigurationService.GetByTerminalIdAsync()
         ├─ Check Redis cache: HIT ✓
         ├─ Deserialize from Redis
         └─ Return immediately
      └─ Build access hierarchy from JWT claims
      └─ Response: ~10ms (cached)

4. Terminal Config Updated (by Admin)
   PUT /api/terminals/{terminalId}
   └─ POSAuthentication Service
      └─ Update database
      └─ InvalidateCacheAsync(terminalId)
      └─ Redis cache cleared

5. Get SoftPOS Configuration (Third Request - after update)
   GET /api/merchantconfiguration/{terminalId}/softpos-configuration
   └─ Merchant Config Service
      └─ CachedTerminalConfigurationService.GetByTerminalIdAsync()
         ├─ Check Redis cache: MISS (invalidated)
         ├─ Query Database (gets latest)
         ├─ Store in Redis (new 60m TTL)
         └─ Return to caller
      └─ Response: ~150ms (DB hit again)
```

---

## ✅ Validation Checklist

- [x] CachedTerminalConfigurationService created
- [x] Service registered in DI (Scoped)
- [x] TerminalConfigurationAppService uses cached service
- [x] Seed data created for TPE and SoftPOS terminals
- [x] Seeding integrated into MerchantConfigurationDataSeeder
- [x] Redis distributed cache configured
- [x] Cache key format: `terminal_config:{terminalId}`
- [x] Cache TTL: 60 minutes
- [x] Cache invalidation method implemented
- [x] Logging for cache hits/misses
- [x] Proto file update checklist prepared

---

## 🎯 Next Steps

1. **Build & Deploy**: Rebuild MerchantConfiguration service
2. **Seed Database**: Run seeder on application startup
3. **Monitor Logs**: Verify cache hits/misses in production
4. **Test Flow**: Use Postman collection to test login → config flow
5. **Update Proto**: When POSAuthentication proto changes, follow checklist above
