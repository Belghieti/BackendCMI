# CMIBills Service Dependencies & Package Breakdown

**Document Type:** Technical Reference  
**Last Updated:** 2026-04-29  
**Scope:** All microservices package dependencies

---

## Overview

All CMIBills services are built with:
- **.NET 9.0** (Latest LTS)
- **ABP Framework 9.2.0** (Microservice architecture)
- **Nullable reference types enabled**
- **Latest C# language features**

This document provides a detailed breakdown of all NuGet packages used across services.

---

## Shared Dependency Pattern

All services follow this common dependency structure:

### Common Logging Stack (All Services)

```xml
<PackageReference Include="Serilog.AspNetCore" Version="9.0.0" />
<PackageReference Include="Serilog.Extensions.Logging" Version="9.0.0" />
<PackageReference Include="Serilog.Sinks.Async" Version="2.1.0" />
<PackageReference Include="Serilog.Sinks.File" Version="6.0.0" />
<PackageReference Include="Serilog.Sinks.Console" Version="6.0.0" />
<PackageReference Include="Serilog.Sinks.ElasticSearch" Version="10.0.0" />
```

**Purpose:** Structured logging with output to:
- Console (development)
- Files (persistent)
- Elasticsearch (ELK stack)
- Async pipeline (non-blocking writes)

### Common Monitoring & Observability (All Services)

```xml
<PackageReference Include="prometheus-net.AspNetCore" Version="8.2.1" />
<PackageReference Include="AspNetCore.HealthChecks.UI" Version="9.0.0" />
<PackageReference Include="AspNetCore.HealthChecks.UI.Client" Version="9.0.0" />
<PackageReference Include="AspNetCore.HealthChecks.UI.InMemory.Storage" Version="9.0.0" />
```

**Purpose:**
- Metrics collection & export to Prometheus
- Health check endpoints
- Centralized health dashboard

### Common Caching & Distribution (All Services)

```xml
<PackageReference Include="Microsoft.AspNetCore.DataProtection.StackExchangeRedis" Version="9.0.4" />
<PackageReference Include="Volo.Abp.Caching.StackExchangeRedis" Version="9.2.0" />
<PackageReference Include="DistributedLock.Redis" Version="1.0.3" />
```

**Purpose:**
- Redis for distributed caching
- Data protection key storage
- Distributed locking (mutual exclusion)

### Common Authentication (All Services)

```xml
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.4" />
<PackageReference Include="Volo.Abp.AspNetCore.Authentication.JwtBearer" Version="9.2.0" />
```

**Purpose:** JWT Bearer token validation

### Common ABP Framework Dependencies (All Services)

```xml
<PackageReference Include="Volo.Abp.EntityFrameworkCore.PostgreSql" Version="9.2.0" />
<PackageReference Include="Volo.Abp.EntityFrameworkCore.Oracle" Version="9.2.0" />
<PackageReference Include="Volo.Abp.FeatureManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.PermissionManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.SettingManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.LanguageManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.BlobStoring.Database.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Saas.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AuditLogging.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AspNetCore.Mvc" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Autofac" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AspNetCore.Serilog" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Swashbuckle" Version="9.2.0" />
<PackageReference Include="Volo.Abp.EventBus.RabbitMQ" Version="9.2.0" />
<PackageReference Include="Volo.Abp.BackgroundJobs.RabbitMQ" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AspNetCore.Mvc.UI.MultiTenancy" Version="9.2.0" />
<PackageReference Include="Volo.Abp.DistributedLocking" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Studio.Client.AspNetCore" Version="1.0.1" />
```

**Purpose:**
- Entity Framework Core with PostgreSQL & Oracle support
- Feature flags & permission management
- Multi-language support
- File blob storage
- SaaS multi-tenancy
- Audit logging
- ASP.NET Core integration
- Dependency injection (Autofac)
- Logging integration
- API documentation (Swashbuckle/Swagger)
- Event-driven async communication (RabbitMQ)
- Background job processing
- Distributed locking
- Development tools

### Common Design Tools (All Services)

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4" />
```

**Purpose:** EF Core migrations & database schema management

---

## Service-Specific Dependencies

### 1. Payment Service

**Service:** `services/payment/CMIBills.Payment/`  
**Port:** 44380 (HTTPS), 7002 (gRPC)  
**Database:** PostgreSQL/Oracle

#### Core Dependencies

```xml
<PackageReference Include="B3G.CMIBills.POSAuthClient" Version="1.2.6" />
<PackageReference Include="B3G.CMIBills.Shared.Authorization" Version="0.0.6" />
<PackageReference Include="QRCoder" Version="1.6.0" />
<PackageReference Include="MiniExcel" Version="1.41.1" />
```

**Purpose:**
- `POSAuthClient`: POS terminal authentication integration
- `Shared.Authorization`: Shared authorization policies
- `QRCoder`: QR code generation for payment receipts
- `MiniExcel`: Excel export for payment reports

#### gRPC Communication

```xml
<PackageReference Include="Google.Protobuf" Version="3.19.3" />
<PackageReference Include="Grpc.Core" Version="2.42.0" />
<PackageReference Include="Grpc.Tools" Version="2.42.0" />
<PackageReference Include="Grpc.Net.ClientFactory" Version="2.42.0" />
<PackageReference Include="Grpc.AspNetCore.Server" Version="2.42.0" />
```

**gRPC Client Calls:**
- `merchantconfig.proto` → Calls Merchant Configuration Service
- `posauthentication.proto` → Calls POS Authentication Service

#### System Services References

```xml
<PackageReference Include="System.ServiceModel.Duplex" Version="6.0.*" />
<PackageReference Include="System.ServiceModel.Federation" Version="6.0.*" />
<PackageReference Include="System.ServiceModel.Http" Version="6.0.*" />
<PackageReference Include="System.ServiceModel.NetTcp" Version="6.0.*" />
<PackageReference Include="System.ServiceModel.Security" Version="6.0.*" />
```

**Purpose:** WCF compatibility for legacy integrations

---

### 2. Notification Service

**Service:** `services/notification/CMIBills.Notification/`  
**Port:** 44336 (HTTPS), 7008 (gRPC)  
**Database:** PostgreSQL/Oracle

#### Core Dependencies

```xml
<PackageReference Include="B3G.CMIBills.Shared" Version="0.0.1" />
<PackageReference Include="MiniExcel" Version="1.36.0" />
```

**Purpose:**
- `Shared`: Common utilities & models
- `MiniExcel`: Notification log export

#### gRPC Service

```xml
<Protobuf Include="Grpc\OutBound\Protos\notification.proto" GrpcServices="Server" />
```

**Role:** Runs as a gRPC server for notification consumption by other services

---

### 3. Administration Service

**Service:** `services/administration/CMIBills.AdministrationService/`  
**Port:** 44354 (HTTPS)  
**Database:** PostgreSQL/Oracle

#### Additional ABP Modules

```xml
<PackageReference Include="Volo.Abp.TextTemplateManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.TextTemplateManagement.Application" Version="9.2.0" />
<PackageReference Include="Volo.Abp.TextTemplateManagement.HttpApi" Version="9.2.0" />
<PackageReference Include="Volo.Abp.OpenIddict.Pro.Domain.Shared" Version="9.2.0" />
<PackageReference Include="Volo.Abp.LeptonXTheme.Management.Application" Version="4.2.0" />
<PackageReference Include="Volo.Abp.LeptonXTheme.Management.HttpApi" Version="4.2.0" />
<PackageReference Include="Volo.Abp.PermissionManagement.Domain.OpenIddict" Version="9.2.0" />
<PackageReference Include="Volo.Abp.PermissionManagement.Domain.Identity" Version="9.2.0" />
```

**Purpose:**
- Text template management (email templates, notifications)
- OpenID Connect integration
- LeptonX theme management
- UI multi-tenancy

---

### 4. Identity Service

**Service:** `services/identity/CMIBills.IdentityService/`  
**Port:** 44368 (HTTPS), 7011 (gRPC)  
**Database:** PostgreSQL/Oracle

#### Identity-Specific Dependencies

```xml
<PackageReference Include="Volo.Abp.Identity.Pro.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.OpenIddict.Pro.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.OpenIddict.Pro.HttpApi" Version="9.2.0" />
<PackageReference Include="Volo.Abp.OpenIddict.Pro.Application" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Identity.Pro.HttpApi" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Identity.Pro.Application" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AspNetCore.MultiTenancy" Version="9.2.0" />
```

**Purpose:**
- User & role management (Identity)
- OpenID Connect server (OpenIddict)
- Multi-tenant user isolation

---

### 5. Reconciliation Service

**Service:** `services/reconciliation/CMIBills.Reconciliation/`  
**Port:** 44360 (HTTPS), 7007 (gRPC)  
**Database:** PostgreSQL/Oracle

#### Business Logic Dependencies

```xml
<PackageReference Include="B3G.CMIBills.Integration" Version="0.0.4" />
<PackageReference Include="MiniExcel" Version="1.36.0" />
```

**Purpose:**
- `Integration`: External payment gateway integrations
- `MiniExcel`: Reconciliation report export

---

### 6. Other Core Services

The following services follow the standard dependency pattern with no service-specific packages:

| Service | Purpose | Key Features |
|---------|---------|--------------|
| **Audit Logging** | Audit trail storage | Volo.Abp.AuditLogging |
| **GDPR Service** | Data privacy compliance | Standard EntityFrameworkCore |
| **Language Service** | Multi-language support | Volo.Abp.LanguageManagement |
| **File Management** | File storage & retrieval | Volo.Abp.BlobStoring |
| **SaaS Service** | Multi-tenancy management | Volo.Saas |
| **POSAuthentication** | POS device auth | Standard ABP |
| **Merchant Configuration** | Merchant settings | Standard ABP |
| **Web Gateway** | API aggregation/routing | Volo.Abp.AspNetCore |
| **Auth Server** | OpenID Connect server | Volo.Abp.AspNetCore |

---

## Shared Libraries (NuGet)

These packages are published to Nexus and shared across services:

### Internal B3G Packages

| Package | Version | Services Using | Purpose |
|---------|---------|-----------------|---------|
| `B3G.CMIBills.Shared` | 0.0.1 | Notification, others | Common utilities & models |
| `B3G.CMIBills.Shared.Authorization` | 0.0.6 | Payment | Shared authorization policies |
| `B3G.CMIBills.POSAuthClient` | 1.2.6 | Payment | POS device client SDK |
| `B3G.CMIBills.Integration` | 0.0.4 | Reconciliation | External integrations |

### ABP Professional Edition Packages

| Package | Version | Purpose |
|---------|---------|---------|
| `Volo.Abp.Identity.Pro.*` | 9.2.0 | Advanced identity management |
| `Volo.Abp.OpenIddict.Pro.*` | 9.2.0 | OpenID Connect server |
| `Volo.Abp.LeptonXTheme.Management.*` | 4.2.0 | UI theme management |

---

## Database & ORM

### Entity Framework Core Providers

| Provider | Version | Used By | Config |
|----------|---------|---------|--------|
| **PostgreSQL** | Via EF 9.0.4 | All services | `Volo.Abp.EntityFrameworkCore.PostgreSql` |
| **Oracle** | Via EF 9.0.4 | All services | `Volo.Abp.EntityFrameworkCore.Oracle` |

### Design Tools

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4">
  <PrivateAssets>all</PrivateAssets>
  <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
</PackageReference>
```

**Usage:** `dotnet ef migrations add` / `dotnet ef database update`

---

## Communication Protocols

### gRPC Services

**Protocol Buffer Version:** 3.19.3

**gRPC Versions:**
- Core: 2.42.0
- Tools: 2.42.0
- Net.ClientFactory: 2.42.0
- AspNetCore.Server: 2.42.0

**Service Interfaces (`.proto` files):**

```
Payment Service:
├── InBound/
│   ├── merchantconfig.proto  (client to MerchantConfiguration)
│   └── posauthentication.proto (client to POSAuthentication)

Notification Service:
└── OutBound/
    └── notification.proto  (server for consumers)
```

### HTTP/REST

- Swagger/OpenAPI via `Volo.Abp.Swashbuckle`
- All services expose REST endpoints on standard HTTPS ports

---

## Monitoring & Observability Packages

### Metrics & Health Checks

| Package | Version | Purpose |
|---------|---------|---------|
| `prometheus-net.AspNetCore` | 8.2.1 | Prometheus metrics export |
| `AspNetCore.HealthChecks.UI` | 9.0.0 | Health check aggregation |
| `AspNetCore.HealthChecks.UI.Client` | 9.0.0 | Health check client |
| `AspNetCore.HealthChecks.UI.InMemory.Storage` | 9.0.0 | In-memory health storage |

### Logging & Aggregation

| Package | Version | Output |
|---------|---------|--------|
| `Serilog.AspNetCore` | 9.0.0 | Structured logging middleware |
| `Serilog.Extensions.Logging` | 9.0.0 | Microsoft.Extensions.Logging adapter |
| `Serilog.Sinks.Console` | 6.0.0 | Console output |
| `Serilog.Sinks.File` | 6.0.0 | File storage |
| `Serilog.Sinks.Async` | 2.1.0 | Async pipeline |
| `Serilog.Sinks.ElasticSearch` | 10.0.0 | ELK Stack integration |

---

## Dependency Injection & DI Container

### Autofac

```xml
<PackageReference Include="Volo.Abp.Autofac" Version="9.2.0" />
```

**Purpose:** Advanced dependency injection container replacing default ASP.NET Core DI

---

## Development & Tools

### ABP Studio Integration

```xml
<PackageReference Include="Volo.Abp.Studio.Client.AspNetCore" Version="1.0.1" />
```

**Purpose:** ABP Studio IDE integration for visual development

---

## Version Management Strategy

### Lock File

All services use `CopyLocalLockFileAssemblies=True` for:
- Reproducible builds
- Deterministic dependencies
- Offline deployment capability

### Property Group

```xml
<TargetFramework>net9.0</TargetFramework>
<GenerateDocumentationFile>true</GenerateDocumentationFile>
<CopyLocalLockFileAssemblies>True</CopyLocalLockFileAssemblies>
<Nullable>enable</Nullable>
```

---

## Dependency Graph

```
CMIBills Service
├── Volo.Abp.AspNetCore.Mvc (9.2.0)
│   ├── Volo.Abp (9.2.0)
│   ├── Volo.Abp.Ddd.Application (9.2.0)
│   └── Volo.Abp.AspNetCore (9.2.0)
├── Volo.Abp.EntityFrameworkCore.PostgreSql (9.2.0)
│   ├── Volo.Abp.EntityFrameworkCore (9.2.0)
│   └── EntityFrameworkCore (9.0.4)
├── Volo.Abp.EventBus.RabbitMQ (9.2.0)
│   ├── Volo.Abp (9.2.0)
│   └── RabbitMQ.Client (implicit)
├── Serilog.AspNetCore (9.0.0)
│   ├── Serilog (implied)
│   └── Serilog.Sinks.* (various)
└── [Other packages...]
```

---

## Security & Compliance

### Authentication

- **JWT Bearer:** `Microsoft.AspNetCore.Authentication.JwtBearer` (9.0.4)
- **OpenID Connect:** `Volo.Abp.OpenIddict.Pro.*` (9.2.0)

### Data Protection

- **Redis-based keys:** `Microsoft.AspNetCore.DataProtection.StackExchangeRedis` (9.0.4)
- **Key storage:** Distributed across Redis

### GDPR Compliance

- **Data privacy:** `CMIBills.GdprService` (standard ABP)
- **Audit trail:** `Volo.Abp.AuditLogging.EntityFrameworkCore` (9.2.0)

---

## Updating Dependencies

### Process

1. Update version in `services/[service]/common.props`
2. Run `dotnet restore`
3. Test service startup
4. Run integration tests
5. Rebuild Docker image
6. Push to Nexus registry

### Known Compatibility

All packages are tested for .NET 9.0 compatibility. ABP Framework 9.2.0 is the enterprise-grade version with:
- Full .NET 9 support
- Security patches applied
- Enterprise features included

---

## External Service Dependencies

| External Service | Used By | Integration Type |
|------------------|---------|------------------|
| **Keycloak** | Identity Service | Adapter in `services/keycloakadapter/` |
| **POS Terminal APIs** | Payment Service | gRPC via `POSAuthClient` |
| **Merchant Bank APIs** | Reconciliation | HTTP client (`Volo.Abp.Http.Client`) |

---

