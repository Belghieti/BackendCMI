# Microservices Changes Summary

## 🎯 Three Microservices Modified

```
┌─────────────────────────────────────────────────────────────┐
│                    SOFTPOS IMPLEMENTATION                   │
│                    3 Microservices Changed                  │
└─────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│ 1️⃣  AUTH SERVER (CMIBills.AuthServer)                       │
│     Port: 44306                                              │
│     Role: User authentication + JWT generation              │
└──────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│ 2️⃣  POSAUTH SERVICE (CMIBills.POSAuthentication)            │
│     Port: 7004 (gRPC)                                       │
│     Role: Terminal management + Device binding              │
└──────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│ 3️⃣  MERCHANT CONFIG (CMIBills.MerchantConfiguration)        │
│     Port: 44301 / 7005 (gRPC)                               │
│     Role: Configuration management + Caching                │
└──────────────────────────────────────────────────────────────┘
```

---

## 📝 Detailed Changes

### 1️⃣ **AUTH SERVER** (CMIBills.AuthServer)

#### New Files Created:
```
✅ Services/Dtos/SoftPosLoginRequestDto.cs
   └─ Request DTO: userName, password, deviceToken, hardwareFingerprint

✅ Services/ISoftPosLoginAppService.cs
   └─ Interface for SoftPOS login service

✅ Services/SoftPosLoginAppService.cs
   └─ Login logic: validate → OpenIddict → device binding

✅ Controllers/SoftPosLoginController.cs
   └─ Endpoint: POST /api/auth/softpos/login

✅ Grpc/InBound/Protos/posauthentication.proto
   └─ gRPC proto: GetTerminalByCode, UpdateTerminal

✅ Grpc/InBound/Services/POSAuthenticationService.cs
   └─ gRPC client wrapper for POSAuth
```

#### Modified Files:
```
📝 CMIBillsAuthServerModule.cs
   ├─ Added: using CMIBills.POSAuthentication;
   ├─ Added: POSAuthentication gRPC client registration
   └─ Added: POSAuthenticationService scoped dependency

📝 CMIBills.AuthServer.csproj
   └─ Added: posauthentication.proto to Protobuf ItemGroup

📝 appsettings.json
   └─ Added: RemoteServices.POSAuthenticationService.GrpcUrl

📝 Factories/TerminalUserClaimsPrincipalFactory.cs
   └─ Fixed: user_terminal_codes claim (was using PdvCodes → now TerminalCodes)
```

#### Summary:
| Item | Count |
|------|-------|
| New Files | 6 |
| Modified Files | 4 |
| New Endpoints | 1 |
| gRPC Integrations | 1 |
| Bug Fixes | 1 |

---

### 2️⃣ **POSAUTH SERVICE** (CMIBills.POSAuthentication)

#### Modified Files:
```
📝 Contracts/Services/Dtos/Terminals/CreateTerminalWithActorDto.cs
   ├─ Added: TerminalTypeCode? (for SoftPOS detection)
   └─ Changed: SerialNumber from required to nullable

📝 Services/Terminals/TerminalsAppService.Extended.cs
   └─ Modified: CreateWithActorAsync()
      ├─ Check if TerminalTypeCode == "SoftPOS"
      ├─ For SoftPOS: skip SN validation, leave SN empty
      └─ For TPE: require SN, generate imprint (existing behavior)
```

#### Summary:
| Item | Count |
|------|-------|
| Modified Files | 2 |
| New Features | 1 (SoftPOS terminal creation) |
| Conditional Logic | 1 (SoftPOS vs TPE) |

---

### 3️⃣ **MERCHANT CONFIG** (CMIBills.MerchantConfiguration)

#### New Files Created:
```
✅ Services/TpeConfiguration/CachedTerminalConfigurationService.cs
   └─ ABP distributed cache wrapper using IDistributedCache<T>

✅ Data/TerminalConfigurationSeedData.cs
   └─ Seed data for TPE + SoftPOS terminals
```

#### Modified Files:
```
📝 Services/TpeConfiguration/TerminalConfigurationAppService.cs
   ├─ Added: CachedTerminalConfigurationService dependency
   ├─ Modified: GetTpeConfigurationAsync() → use cache
   └─ Modified: GetSoftPosConfigurationAsync() → use cache

📝 Contracts/Services/TpeConfiguration/ITerminalConfigurationAppService.cs
   └─ Already had: GetSoftPosConfigurationAsync() method signature

📝 Controllers/TerminalConfigurationController.cs
   ├─ Changed: [POSAuthorize] → [Authorize] on config endpoint
   └─ Already had: /softpos-configuration endpoint

📝 Data/MerchantConfigurationDataSeeder.cs
   ├─ Added: ITerminalConfigurationRepository injection
   ├─ Added: SeedTerminalConfigurationsAsync() method call
   └─ Added: TerminalConfigurationSeedData.SeedAsync() invocation

📝 CMIBillsMerchantConfigurationModule.cs
   └─ Added: CachedTerminalConfigurationService scoped registration
```

#### Summary:
| Item | Count |
|------|-------|
| New Files | 2 |
| Modified Files | 5 |
| New Services | 1 (Caching) |
| Seed Data | 2 terminals (TPE + SoftPOS) |

---

## 🔄 Microservice Communication Flow

```
┌────────────────────────────────────────────────────────────────────┐
│                                                                    │
│  Mobile Client                                                    │
│      │                                                            │
│      ├─────────────────────────────────────────────────────────┐ │
│      │ POST /api/auth/softpos/login                           │ │
│      │ (userName, password, deviceToken, fingerprint)          │ │
│      │                                                         │ │
│      ▼                                                         │ │
│  ┌───────────────────────────────┐                            │ │
│  │  AUTH SERVER (Port 44306)     │◄──────────────────────────┘ │
│  │  SoftPosLoginAppService       │                            │ │
│  │  ├─ Validate credentials      │                            │ │
│  │  ├─ Call OpenIddict           │                            │ │
│  │  ├─ Get JWT                   │                            │ │
│  │  │  ↓                          │                            │
│  │  │  ┌──────────────────────┐  │                            │
│  │  │  │ gRPC Call to        │  │                            │
│  │  │  │ POSAuthentication    │  │                            │
│  │  │  │ GetTerminalByCode()  │  │                            │
│  │  │  └──────────────────────┘  │                            │
│  │  │  ↓                          │                            │
│  │  └┬─────────────────────────────┘                           │
│  │   │  ┌─────────────────────────────────┐                    │
│  │   └─►│  POSAUTH SERVICE (Port 7004)   │                    │
│  │      │  gRPC Server                    │                    │
│  │      │  ├─ GetTerminalByCode()         │                    │
│  │      │  ├─ UpdateTerminal()            │                    │
│  │      │  └─ (Device binding happens)    │                    │
│  │      └─────────────────────────────────┘                    │
│  │                                                              │
│  └──────┬───────────────────────────────────────────────────┐  │
│         │ Returns: JWT Token                               │  │
│         │                                                   │  │
│         ▼                                                   │  │
│  ┌──────────────────────────────────────────────────────┐  │  │
│  │ Mobile Client Stores Token                           │  │  │
│  │ (accessToken, expiresIn, tokenType)                  │  │  │
│  └──────────┬─────────────────────────────────────────────┘  │
│             │                                                 │
│             │ GET /api/merchantconfiguration/{id}/softpos    │
│             │ Header: Authorization: Bearer {token}          │
│             │                                                 │
│             ▼                                                 │
│         ┌──────────────────────────────────────────────────┐ │
│         │ MERCHANT CONFIG (Port 44301)                    │ │
│         │ TerminalConfigurationAppService                 │ │
│         │ ├─ Parse JWT claims                             │ │
│         │ ├─ CachedTerminalConfigurationService           │ │
│         │ │  ├─ Check Redis (ABP distributed cache)       │ │
│         │ │  ├─ Cache HIT? Return (10ms)                  │ │
│         │ │  └─ Cache MISS? Query DB + cache (150ms)      │ │
│         │ ├─ Build access hierarchy                       │ │
│         │ └─ Return SoftPosConfigurationDto               │ │
│         └──────┬───────────────────────────────────────────┘ │
│                │                                             │
│                │ Response: Configuration                    │
│                │ {access_hierarchy, operators, pdvs,        │
│                │  terminals with payment methods}           │
│                │                                             │
│                ▼                                             │
│         Mobile Client Ready to Process Payments             │
│                                                             │
└────────────────────────────────────────────────────────────────────┘
```

---

## 📊 Change Statistics

### By Microservice:

```
AUTH SERVER (CMIBills.AuthServer)
├─ New Files:       6
├─ Modified Files:  4
├─ New Endpoints:   1
├─ gRPC Clients:    1
└─ Bug Fixes:       1

POSAUTH SERVICE (CMIBills.POSAuthentication)
├─ New Files:       0
├─ Modified Files:  2
├─ New DTOs:        0
└─ Conditional Logic: 1

MERCHANT CONFIG (CMIBills.MerchantConfiguration)
├─ New Files:       2
├─ Modified Files:  5
├─ New Services:    1
├─ Seed Data:       2 (TPE + SoftPOS)
└─ Cache Impl:      1

────────────────────
TOTAL
├─ New Files:       8
├─ Modified Files:  11
├─ Total Changes:   19
```

---

## 🔗 Dependencies Between Services

```
Auth Server
    ├─ Depends on: POSAuthentication (gRPC client)
    │             MerchantConfiguration (for claims mapping)
    │
POSAuthentication
    ├─ Called by: Auth Server (device binding)
    │
MerchantConfiguration
    ├─ Depends on: MerchantConfiguration Cache (ABP)
    ├─ Uses: Auth Server claims (from JWT)
    └─ Hydrates: Actor data via internal gRPC
```

---

## 🚀 Deployment Order

When deploying, build and deploy in this order:

1. **POSAuthentication** (dependency for Auth Server)
   ```bash
   dotnet build services/posauthentication/CMIBills.POSAuthentication/
   dotnet publish -o ./publish/posauthentication
   ```

2. **Auth Server** (depends on POSAuthentication)
   ```bash
   dotnet build apps/auth-server/CMIBills.AuthServer/
   dotnet publish -o ./publish/authserver
   ```

3. **MerchantConfiguration** (standalone, uses cache)
   ```bash
   dotnet build services/merchantconfiguration/CMIBills.MerchantConfiguration/
   dotnet publish -o ./publish/merchantconfig
   ```

---

## ✅ Verification Checklist

- [ ] Auth Server builds successfully
- [ ] POSAuthentication builds successfully
- [ ] MerchantConfiguration builds successfully
- [ ] All gRPC protos compiled
- [ ] All dependencies injected properly
- [ ] Database seeding runs on startup
- [ ] Redis distributed cache available
- [ ] POST /api/auth/softpos/login works
- [ ] GET /api/merchantconfiguration/{id}/softpos-configuration works
- [ ] Cache hits/misses logged correctly
