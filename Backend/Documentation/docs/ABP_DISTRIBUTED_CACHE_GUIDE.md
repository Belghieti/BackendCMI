# ABP Distributed Cache Implementation Guide

## 🎯 Overview

Using **ABP's built-in distributed caching** (`IDistributedCache<T>`) with Redis backend:
- ✅ Automatic serialization/deserialization
- ✅ Type-safe cache operations
- ✅ Consistent naming conventions
- ✅ Redis integration via `AbpCachingStackExchangeRedisModule`
- ✅ Automatic cleanup with TTL

---

## 🏗️ Architecture

```
┌──────────────────────────────────────┐
│  Application Code                    │
│  (TerminalConfigurationAppService)   │
└──────────────────┬───────────────────┘
                   │
                   ▼
┌──────────────────────────────────────┐
│  CachedTerminalConfigurationService  │
│  (uses IDistributedCache<T>)         │
└──────────────────┬───────────────────┘
                   │
        ┌──────────┴──────────┐
        ▼                     ▼
    ┌────────┐          ┌──────────┐
    │  Redis │          │ Database │
    │ Cache  │          │  (Repo)  │
    └────────┘          └──────────┘
```

---

## 📝 Implementation

### 1. Register in Module

ABP automatically registers when you add this to dependencies:

```csharp
// In CMIBillsMerchantConfigurationModule.cs
[DependsOn(
    typeof(AbpCachingStackExchangeRedisModule)  // ✓ Already included
)]
public class CMIBillsMerchantConfigurationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Cache service is automatically registered
        context.Services.AddScoped<CachedTerminalConfigurationService>();
    }
}
```

### 2. Use IDistributedCache<T>

```csharp
public class CachedTerminalConfigurationService : ApplicationService
{
    // 🔹 Use typed version - ABP handles serialization automatically
    private readonly IDistributedCache<TerminalConfigurationView> _cache;
    
    public async Task<TerminalConfigurationView> GetByTerminalIdAsync(Guid terminalId)
    {
        var cacheKey = $"{nameof(TerminalConfigurationView)}:{terminalId}";
        
        // 1️⃣ Try cache (returns null if not found)
        var cached = await _cache.GetAsync(cacheKey);
        if (cached != null)
        {
            Logger.LogDebug("Cache HIT for {TerminalId}", terminalId);
            return cached;  // ✓ Automatically deserialized
        }
        
        // 2️⃣ Cache miss - fetch from DB
        var terminal = await _repository.GetByTerminalIdAsync(terminalId);
        
        if (terminal != null)
        {
            // 3️⃣ Store in cache (60 min default)
            await _cache.SetAsync(cacheKey, terminal);  // ✓ Automatically serialized
        }
        
        return terminal;
    }
    
    // 4️⃣ Invalidate on update
    public async Task InvalidateCacheAsync(Guid terminalId)
    {
        var cacheKey = $"{nameof(TerminalConfigurationView)}:{terminalId}";
        await _cache.RemoveAsync(cacheKey);
    }
}
```

---

## ⚙️ Configuration

### Redis Configuration (appsettings.json)

```json
{
  "Redis": {
    "Configuration": "192.168.88.132:6379"  // Already configured
  }
}
```

### Cache Options (Optional - uses ABP defaults)

```csharp
Configure<AbpDistributedCacheOptions>(options =>
{
    options.KeyPrefix = "CMIBills:";  // Already set in module
    options.HideErrors = false;  // Log cache errors
});
```

---

## 🔄 Cache Lifecycle

### SetAsync - Store in Cache

```csharp
// Store with default TTL (60 minutes in ABP)
await _cache.SetAsync(cacheKey, terminalConfig);

// Store with custom TTL
var options = new DistributedCacheEntryOptions
{
    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(120)
};
await _cache.SetAsync(cacheKey, terminalConfig, options);
```

### GetAsync - Retrieve from Cache

```csharp
// Returns null if not found (no exception)
var cached = await _cache.GetAsync(cacheKey);

if (cached != null)
{
    return cached;  // Already deserialized
}
```

### RemoveAsync - Invalidate

```csharp
// Remove single entry
await _cache.RemoveAsync(cacheKey);

// Remove by pattern (not directly supported, use on update)
await _cache.RemoveAsync($"{nameof(TerminalConfigurationView)}:{terminalId}");
```

---

## 🔐 Cache Invalidation Strategy

### When to Invalidate

| Operation | Method | Cache Key |
|-----------|--------|-----------|
| Terminal Created | *Next access* | `TerminalConfigurationView:{id}` |
| Terminal Updated | `InvalidateCacheAsync()` | `TerminalConfigurationView:{id}` |
| Terminal Deleted | `InvalidateCacheAsync()` | `TerminalConfigurationView:{id}` |
| Device Binding | `InvalidateCacheAsync()` | `TerminalConfigurationView:{id}` |

### Implementation in Repository

```csharp
// Extend repository to invalidate cache on update
public class TerminalConfigurationRepository : EfCoreRepository<...>
{
    private readonly IDistributedCache<TerminalConfigurationView> _cache;
    
    public override async Task<TerminalConfigurationView> UpdateAsync(
        TerminalConfigurationView entity, 
        bool autoSave = false)
    {
        var result = await base.UpdateAsync(entity, autoSave);
        
        // 🔹 Invalidate cache after successful update
        await _cache.RemoveAsync(
            $"{nameof(TerminalConfigurationView)}:{entity.Id}"
        );
        
        return result;
    }
    
    public override async Task DeleteAsync(
        TerminalConfigurationView entity,
        bool autoSave = false)
    {
        // 🔹 Invalidate before delete
        await _cache.RemoveAsync(
            $"{nameof(TerminalConfigurationView)}:{entity.Id}"
        );
        
        await base.DeleteAsync(entity, autoSave);
    }
}
```

---

## 📊 Flow Diagram

```
Request to GetByTerminalIdAsync(terminalId)
    │
    ▼
Generate cache key: "TerminalConfigurationView:{terminalId}"
    │
    ├─────────────────────────────────────────────┐
    │                                             │
    ▼                                             ▼
Try _cache.GetAsync(key)               CACHE MISS
    │
    ├─ Returns object? ─────> CACHE HIT ✓
    │  (Deserialized)         Response time: 10-20ms
    │
    └─ Returns null? ───> Fetch from Database
                          await _repository.GetByTerminalIdAsync()
                                │
                                ▼
                         Store in cache
                         await _cache.SetAsync(key, terminal)
                                │
                                ▼
                         Return to caller
                         Response time: 150-200ms
```

---

## 🛠️ Best Practices

### ✅ DO:

```csharp
// 1. Use typed cache - automatic serialization
IDistributedCache<TerminalConfigurationView> _cache;

// 2. Consistent key naming
$"{typeof(T).Name}:{id}"

// 3. Check for null (no exception on miss)
var cached = await _cache.GetAsync(key);
if (cached != null) { ... }

// 4. Invalidate on updates
await _cache.RemoveAsync(key);  // On Update/Delete

// 5. Log cache operations
Logger.LogDebug("Cache HIT for terminal {TerminalId}", terminalId);
```

### ❌ DON'T:

```csharp
// 1. Don't use string-based cache
IDistributedCache _cache;  // Wrong - loses type info

// 2. Don't hardcode TTL in code
await _cache.SetAsync(key, value);  // Use defaults

// 3. Don't forget to invalidate
// Updating DB without clearing cache = stale data

// 4. Don't expect exception on cache miss
// GetAsync returns null, not throws

// 5. Don't use wildcard patterns in GetAsync
// Redis doesn't support it - maintain keys manually
```

---

## 🔍 Monitoring & Debugging

### Logging Cache Operations

```csharp
public class CachedTerminalConfigurationService : ApplicationService
{
    private readonly ILogger<CachedTerminalConfigurationService> _logger;
    
    public async Task<TerminalConfigurationView> GetByTerminalIdAsync(Guid terminalId)
    {
        var cacheKey = $"{nameof(TerminalConfigurationView)}:{terminalId}";
        
        var cached = await _cache.GetAsync(cacheKey);
        if (cached != null)
        {
            // 🔹 Log cache hit
            _logger.LogDebug(
                "Cache HIT - Returning cached {Type} from Redis for key {Key}",
                nameof(TerminalConfigurationView),
                cacheKey
            );
            return cached;
        }
        
        // 🔹 Log cache miss
        _logger.LogDebug(
            "Cache MISS - Fetching {Type} from database for key {Key}",
            nameof(TerminalConfigurationView),
            cacheKey
        );
        
        var terminal = await _repository.GetByTerminalIdAsync(terminalId);
        
        if (terminal != null)
        {
            await _cache.SetAsync(cacheKey, terminal);
            _logger.LogDebug(
                "Stored {Type} in cache with key {Key}",
                nameof(TerminalConfigurationView),
                cacheKey
            );
        }
        
        return terminal;
    }
}
```

### Redis CLI Commands (for debugging)

```bash
# Connect to Redis
redis-cli -h 192.168.88.132 -p 6379

# View all keys with pattern
KEYS "CMIBills:TerminalConfigurationView:*"

# Get a specific key
GET "CMIBills:TerminalConfigurationView:12345678-1234-1234-1234-123456789030"

# Check TTL
TTL "CMIBills:TerminalConfigurationView:12345678-1234-1234-1234-123456789030"

# Delete a key (simulate invalidation)
DEL "CMIBills:TerminalConfigurationView:12345678-1234-1234-1234-123456789030"

# Flush all (careful!)
FLUSHDB
```

---

## 📈 Performance Metrics

### Expected Performance

| Operation | Time | Notes |
|-----------|------|-------|
| Cache HIT | 5-20ms | Redis read + deserialization |
| Cache MISS | 150-300ms | DB query + serialization + cache store |
| Cache MISS (no store) | 150-300ms | DB query only |
| Invalidate | 1-5ms | Redis delete |

### Improvement Example

```
Scenario: Get terminal config 10 times per minute

Without Cache:
└─ 10 requests × 200ms = 2000ms total per minute

With Cache (first request = miss, next 9 = hits):
└─ 1 × 200ms (miss) + 9 × 15ms (hits) = 335ms total per minute
└─ Improvement: ~6x faster

Over 8 hours (1,280 requests):
└─ Without: 256 seconds = 4.3 minutes wait
└─ With:    43 seconds = 40 seconds saved per shift
```

---

## ✅ Checklist

- [x] Using `IDistributedCache<T>` (typed version)
- [x] Cache key format: `{TypeName}:{id}`
- [x] Using `GetAsync()` (returns null on miss)
- [x] Using `SetAsync()` for storage
- [x] Using `RemoveAsync()` for invalidation
- [x] Redis configured in appsettings.json
- [x] Logging cache hits/misses
- [x] Invalidation called on Update/Delete
- [x] No manual TTL in code (use ABP defaults)
- [x] No try-catch for GetAsync (no exceptions)

---

## 📚 ABP Documentation

- [Distributed Caching](https://docs.abp.io/en/abp/latest/Caching#distributed-cache)
- [Redis Integration](https://docs.abp.io/en/abp/latest/Redis)
- [Cache Configuration](https://docs.abp.io/en/abp/latest/Caching#configuration)
