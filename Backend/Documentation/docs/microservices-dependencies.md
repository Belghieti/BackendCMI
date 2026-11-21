# CMIBills Microservices Dependencies & Proto Analysis

**Last Updated:** 2026-04-30  
**Project:** CMIBills Backend (ABP Commercial v9.2.0, .NET 9)  
**Purpose:** Map all microservices, their dependencies, custom NuGet packages, versions, gRPC communication graph, and identify version mismatches/proto drift.

---

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Custom NuGet Packages (B3G.*)](#custom-nuget-packages-b3g)
3. [Microservice Catalog](#microservice-catalog)
4. [gRPC Communication Graph](#grpc-communication-graph)
5. [Proto Files Analysis](#proto-files-analysis)
6. [Issues & Recommendations](#issues--recommendations)

---

## Architecture Overview

### Tech Stack
- **Framework:** ABP Commercial v9.2.0
- **Language & Runtime:** .NET 9 (net9.0 target)
- **Database:** PostgreSQL (primary) + Oracle (alternate)  
  - Primary: `192.168.88.131:5432` DB: `CMIBills`
  - Oracle: `192.168.88.131:1521/XEPDB1` user: `cmibills`
- **Caching:** Redis on `192.168.88.132:6379`
- **Message Broker:** RabbitMQ on `192.168.88.132` (exchange: `CMIBills`)
- **Logging & Monitoring:** Elasticsearch (`192.168.88.132:9200`), Serilog, Prometheus

### Deployment Infrastructure
- **Service Hosts:** `192.168.88.132` (HTTP, gRPC, Redis, RabbitMQ, Elasticsearch)
- **Database Host:** `192.168.88.131` (PostgreSQL, Oracle)
- **Internal NuGet Feed:** `http://192.168.88.132:8081/repository/cmibills-nuget/`

### Project Structure
```
apps/                           # Hosting/Frontend applications
  auth-server/
  backoffice/
  public/
  web/

gateways/                       # API Gateways
  public/
  web/

services/                       # Microservices (each with main, .Contracts, .Tests)
  administration/
  audit-logging/
  creances/
  file-management/
  gdpr/
  identity/
  integration/
  keycloakadapter/
  language/
  merchantconfiguration/
  notification/
  payment/
  posauthclient/               # ← Library, not a standalone service
  posauthentication/
  reconciliation/
  saas/
  shared/
  shared-authorization/
  theme-management/
  tpe-configuration/

Total: 62 .csproj files
```

---

## Custom NuGet Packages (B3G.*)

All custom packages are sourced from the internal Nexus repository at `http://192.168.88.132:8081/repository/cmibills-nuget/`.

### Package Registry

| Package ID | Version | Source Project | Purpose | Consumers |
|---|---|---|---|---|
| **B3G.CMIBills.Shared** | 0.0.1 | `services/shared/CMIBills.Shared` | Shared DTOs and utilities | MerchantConfiguration, Notification, POSAuthentication |
| **B3G.CMIBills.Shared.Contracts** | 0.0.1 | `services/shared/CMIBills.Shared.Contracts` | Contracts for Shared (ABP transitive) | Shared lib (internal) |
| **B3G.CMIBills.Shared.Authorization** | 0.0.7 | `services/shared-authorization/CMIBills.Shared.Authorization` | Shared authorization handlers & policies | **MerchantConfiguration** (0.0.7) |
| **B3G.CMIBills.Shared.Authorization** | 0.0.6 | (same source) | — | **Payment** (0.0.6) ⚠️ **VERSION MISMATCH** |
| **B3G.CMIBills.Shared.Authorization.Contracts** | 0.0.7 | `services/shared-authorization/CMIBills.Shared.Authorization.Contracts` | Contracts (ABP transitive) | Shared auth lib (internal) |
| **B3G.CMIBills.POSAuthClient** | 1.3.2 | `services/posauthclient/POSAuthClient` | POS terminal authentication middleware | MerchantConfiguration, Payment |
| **B3G.CMIBills.POSAuthClient.Contracts** | 1.3.2 | `services/posauthclient/POSAuthClient.Contracts` | Contracts (ABP transitive) | POSAuthClient lib (internal) |
| **B3G.CMIBills.KeycloakAdapter** | 1.0.4 | `services/keycloakadapter/KeycloakAdapter` | Keycloak integration adapter | Creances |
| **B3G.CMIBills.KeycloakAdapter.Contracts** | 1.0.4 | `services/keycloakadapter/KeycloakAdapter.Contracts` | Contracts (ABP transitive) | KeycloakAdapter lib (internal) |
| **B3G.CMIBills.Integration** | 0.0.4 | `services/integration/CMIBills.Integration` | Integration service base library (Consul support) | Reconciliation |
| **B3G.CMIBills.Integration.Contracts** | 0.0.4 | `services/integration/CMIBills.Integration.Contracts` | Contracts (ABP transitive) | Integration lib (internal) |

---

## Microservice Catalog

### Legend
- **HTTP Port:** Port where service listens for HTTP (REST + gRPC protocol detection)
- **gRPC Server Port:** Dedicated gRPC port (if different from HTTP)
- **gRPC Clients:** Services this microservice calls via gRPC
- **Custom NuGets:** Internal B3G.* packages consumed (with version)
- **External Deps:** PostgreSQL DB key, Redis, RabbitMQ, external HTTP services

---

### 🔐 Auth Server

**File:** `apps/auth-server/CMIBills.AuthServer/CMIBillsAuthServerModule.cs`  
**HTTP Port:** 44306 (HTTPS)  
**gRPC Mode:** Client only (calls other services)

#### Custom NuGets Consumed
- None (uses ABP + gRPC generated stubs)

#### gRPC Clients
- `MerchantConfigPublic.MerchantConfigPublicClient` → `http://192.168.88.132:7005`
- `POSAuthenticationPublic.POSAuthenticationPublicClient` → `http://192.168.88.132:7004`

#### External Dependencies
- **PostgreSQL:** `IdentityService`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService` databases
- **Oracle:** Or_* variants of above
- **Redis:** `192.168.88.132:6379`
- **RabbitMQ:** Exchange `CMIBills`, client `CMIBills_AuthServer`
- **Elasticsearch:** `http://192.168.88.132:9200`

#### Key Modules
OpenIddict OAuth/OIDC server, Account management (Admin + Public), Permission/Feature/Setting management, Language management, Audit logging, Saas (multi-tenancy).

---

### 🛡️ POSAuthClient (Library, not a Service)

**File:** `services/posauthclient/POSAuthClient/POSAuthClientModule.cs`  
**Type:** Reusable module, published as NuGet `B3G.CMIBills.POSAuthClient@1.3.2`  
**Consumed By:** MerchantConfiguration, Payment

#### What It Provides
- `POSAuthenticationHandler` — Custom auth scheme `"POSAuth"` for validating POS terminal credentials via header `X-Terminal-ID` + `X-Session-Token`
- `DualAuthenticationHandler` — Combined scheme `"DualAuth"` validating both user JWT + POS terminal auth simultaneously
- `DualAuthHandler` — Authorization handler for `DualAuthRequirement`
- `POSSessionValidationService` — HTTP calls to `RemoteServices:POSAuthenticationService:BaseUrl` to validate POS sessions
- Authorization policies: `DualAuth`, `POSOnly`, `UserOnly`

#### Custom NuGets Consumed
- None (pure ABP module)

#### gRPC Clients
- ⚠️ **OUTDATED:** Calls to POSAuthentication (via gRPC stubs compiled from **outdated** proto — see Issues)

#### External Dependencies
- `RemoteServices:POSAuthenticationService:BaseUrl` — HTTP endpoint for session validation (also via gRPC)

---

### 🏪 MerchantConfiguration

**Port:** 44301 (HTTP) / 7005 (gRPC)  
**File:** `services/merchantconfiguration/CMIBills.MerchantConfiguration/CMIBills.MerchantConfigurationModule.cs`  
**Role:** POS terminal & merchant configuration, terminal types, merchant validation

#### Custom NuGets Consumed
- `B3G.CMIBills.POSAuthClient` @ 1.3.2
- `B3G.CMIBills.Shared` @ 0.0.1
- `B3G.CMIBills.Shared.Authorization` @ **0.0.7**

#### gRPC
- **Server:** `tpeconfig` port `:7005` exposing `MerchantConfigPublic` service
  - Methods: `GetMerchant`, `GetTerminal`, `VerifyMerchantBelongsToTenant`, `VerifyTerminalBelongsToMerchant`, `GetTerminalType` (plus others)
  - **⚠️ Plus 2 extra:** `GetTerminalTypeById`, `GetTerminalTypeByName` (not exposed to any consumer — see Issues)
- **Clients:** Calls `POSAuthenticationPublic` on `:7004`

#### External Dependencies
- **PostgreSQL:** `MerchantConfiguration`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** Or_* variants
- **Redis, RabbitMQ, Elasticsearch:** Standard
- **HTTP:** Fatourati service (`test.fatourati.ma`), POSAuthenticationService

---

### 💳 Payment

**Port:** 44380 (HTTP) / 7002 (gRPC)  
**File:** `services/payment/CMIBills.Payment/CMIBills.PaymentModule.cs`  
**Role:** Payment processing, QR codes, bill payments, integration with Fatourati payment gateway

#### Custom NuGets Consumed
- `B3G.CMIBills.POSAuthClient` @ 1.3.2
- `B3G.CMIBills.Shared.Authorization` @ **0.0.6** ⚠️ (differs from MerchantConfiguration's 0.0.7)

#### gRPC
- **Server:** gRPC server listening on `:7002` (for potential clients, but no direct consumers in this solution)
- **Clients:** 
  - `MerchantConfigPublic` on `:7005`
  - `POSAuthenticationPublic` on `:7004`

#### External Dependencies
- **PostgreSQL:** `Payment`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** Or_* variants
- **Redis, RabbitMQ, Elasticsearch:** Standard
- **HTTP:** 
  - NotificationService
  - Fatourati gateway (`cmi.co.ma`)
  - Fatourati aggregators (`FatouratiAggregator`, `FatouratiMerchantAggregator`)

#### Notable Packages
- QRCoder 1.6.0 (QR code generation)
- System.ServiceModel.* (WCF for legacy payment endpoints)
- MiniExcel 1.41.1

---

### 🔐 POSAuthentication

**Port:** 44347 (HTTP) / 7004 (gRPC)  
**File:** `services/posauthentication/CMIBills.POSAuthentication/CMIBills.POSAuthenticationModule.cs`  
**Role:** Terminal session validation, terminal authorization

#### Custom NuGets Consumed
- `B3G.CMIBills.Shared` @ 0.0.1

#### gRPC
- **Server:** `POSAuthenticationPublic` service on `:7004`
  - Methods: `GetTerminalByCode`, `ValidateSession`, `GetTerminalById`, **`UpdateTerminal`**, **`RevokeAllSessions`**, **`GetTerminalsByPdvId`** 
  - ⚠️ Last 3 methods are NOT present in POSAuthClient's proto (see Issues)
- **Clients:**
  - `MerchantConfigPublic` on `:7005`
  - `NotificationPublic` on `:7008`

#### External Dependencies
- **PostgreSQL:** `POSAuthentication`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** Or_* variants
- **Redis, RabbitMQ, Elasticsearch:** Standard

---

### 🔔 Notification

**Port:** 44336 (HTTP) / 7008 (gRPC)  
**File:** `services/notification/CMIBills.Notification/CMIBills.NotificationModule.cs`  
**Role:** User notification settings, sending notifications

#### Custom NuGets Consumed
- `B3G.CMIBills.Shared` @ 0.0.1

#### gRPC
- **Server:** `NotificationPublic` service on `:7008`
  - Methods: `CreateUserNotificationSettings`, `UpdateUserNotificationSettings`, `DeleteUserNotificationSettings`, `GetUserNotificationSettings`, `GetUserNotificationSettingsList`, `SendNotification`
- **Clients:** None

#### External Dependencies
- **PostgreSQL:** `Notification`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** Or_* variants
- **Redis, RabbitMQ, Elasticsearch:** Standard
- **HTTP:** NtfyServer (`192.168.88.131:8066`)

---

### 🏗️ TpeConfiguration

**Port:** 44337 (HTTP) / 7006 (gRPC)  
**File:** `services/tpe-configuration/CMIBills.TpeConfiguration/CMIBills.TpeConfigurationModule.cs`  
**Role:** TPE (Terminal Point of Entry) configuration

#### Custom NuGets Consumed
- None

#### gRPC
- **Server:** `TpeConfigService` on `:7006` with 2 methods: `GetConfiguration`, `UpdateConfiguration`
  - ⚠️ Proto missing `csharp_namespace` option (see Issues)
- **Clients:** None declared

#### External Dependencies
- **PostgreSQL:** `TpeConfiguration`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** None (not configured)
- **Redis, RabbitMQ, Elasticsearch:** Standard
- **HTTP:** Fatourati service

---

### ♻️ Reconciliation

**Port:** 44360 (HTTP) / 7007 (gRPC)  
**File:** `services/reconciliation/CMIBills.Reconciliation/CMIBills.ReconciliationModule.cs`  
**Role:** Payment/transaction reconciliation, audit trail

#### Custom NuGets Consumed
- `B3G.CMIBills.Integration` @ 0.0.4

#### gRPC
- **Server:** None (HTTP only)
- **Clients:** None

#### External Dependencies
- **PostgreSQL:** `Reconciliation`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** None
- **Redis, RabbitMQ, Elasticsearch:** Standard
- **HTTP:** Consul (`localhost:8500`) for service discovery

---

### 🔗 Integration

**Port:** 44300 (HTTP) / 7010 (gRPC)  
**File:** `services/integration/CMIBills.Integration/CMIBills.IntegrationModule.cs`  
**Role:** Third-party service integration base library with Consul support

#### Custom NuGets Consumed
- None (this is a library)

#### gRPC
- **Server:** None (library)
- **Clients:** None

#### External Dependencies
- **PostgreSQL:** `Integration`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** None
- **Redis, RabbitMQ, Elasticsearch:** Standard
- **HTTP:** Consul (`localhost:8500`)

**Packaged as:** `B3G.CMIBills.Integration` @ 0.0.4 (consumed by Reconciliation)

---

### 🔑 Creances

**Port:** 44314 (HTTP)  
**File:** `services/creances/CMIBills.Creances/CMIBills.CreancesModule.cs`  
**Role:** Debt/receivables management (French: creances = debts)

#### Custom NuGets Consumed
- `B3G.CMIBills.KeycloakAdapter` @ 1.0.4

#### gRPC
- **Server:** None
- **Clients:** None

#### External Dependencies
- **PostgreSQL:** `Creances`, `AdministrationService`, `AuditLoggingService`, `SaasService`, `LanguageService`
- **Oracle:** None
- **Redis, RabbitMQ, Elasticsearch:** Standard
- **HTTP:** Keycloak (`localhost:8080/realms/cmibills`)

---

### 🧩 Shared

**File:** `services/shared/CMIBills.Shared/CMIBills.SharedModule.cs`  
**Type:** Library (packaged as `B3G.CMIBills.Shared` @ 0.0.1)  
**Role:** Shared DTOs, common utilities, reusable components

#### Consumed By
- MerchantConfiguration
- Notification
- POSAuthentication

---

### 🔐 Shared.Authorization

**File:** `services/shared-authorization/CMIBills.Shared.Authorization/CMIBills.SharedAuthorizationModule.cs`  
**Type:** Library (packaged as `B3G.CMIBills.Shared.Authorization` @ 0.0.7)  
**Role:** Shared authorization handlers, policies, permission checking

#### Consumed By
- **MerchantConfiguration** @ 0.0.7 ✅
- **Payment** @ 0.0.6 ⚠️ **OUTDATED**

---

### 🗝️ KeycloakAdapter

**File:** `services/keycloakadapter/KeycloakAdapter/KeycloakAdapterModule.cs`  
**Type:** Library (packaged as `B3G.CMIBills.KeycloakAdapter` @ 1.0.4)  
**Role:** Keycloak identity provider integration

#### Consumed By
- Creances

---

### 📚 Other Services

The following services exist but are standard ABP modules without custom inter-service dependencies or special proto files:

| Service | Port | Purpose |
|---|---|---|
| **Administration** | 44342 | Permission, Feature, Setting management |
| **Audit-Logging** | 44326 | Audit trail storage and querying |
| **File-Management** | 44380 | File storage and management |
| **GDPR** | 44315 | Data privacy/erasure operations |
| **Identity** | 44368 | User identity and role management |
| **Language** | 44327 | Multi-language support |
| **Saas** | 44304 | SaaS tenancy and subscription management |
| **Theme-Management** | 44335 | UI theme configuration |

---

## gRPC Communication Graph

### Service-to-Service Calls (via gRPC)

```
AuthServer
  ├─→ POSAuthentication (:7004)
  └─→ MerchantConfiguration (:7005)

Payment
  ├─→ POSAuthentication (:7004)
  └─→ MerchantConfiguration (:7005)

MerchantConfiguration
  └─→ POSAuthentication (:7004)

POSAuthentication
  ├─→ MerchantConfiguration (:7005)
  └─→ Notification (:7008)

All other services: No gRPC calls (HTTP only)
```

### gRPC Port Mapping

| Service | Port | Protocol | Role |
|---|---|---|---|
| POSAuthentication | 7004 | gRPC | Server: POSAuthenticationPublic |
| MerchantConfiguration | 7005 | gRPC | Server: MerchantConfigPublic |
| TpeConfiguration | 7006 | gRPC | Server: TpeConfigService |
| Reconciliation | 7007 | gRPC | (for potential clients) |
| Notification | 7008 | gRPC | Server: NotificationPublic |
| Integration | 7010 | gRPC | (for potential clients) |
| Payment | 7002 | gRPC | (for potential clients) |

---

## Proto Files Analysis

### Complete Inventory

12 `.proto` files across 4 distinct proto contracts:

| Proto Name | Server (Authoritative) | Client Copies | Total | Status |
|---|---|---|---|---|
| **posauthentication.proto** | POSAuthentication/OutBound | MerchantConfig, Payment, AuthServer, POSAuthClient | 5 | ⚠️ **DRIFT** |
| **merchantconfig.proto** | MerchantConfiguration/OutBound | Payment, POSAuthentication, AuthServer | 4 | ⚠️ **INCOMPLETE CLIENTS** |
| **notification.proto** | Notification/OutBound | POSAuthentication | 2 | ✅ Identical |
| **tpeconfig.proto** | TpeConfiguration/OutBound | — | 1 | ⚠️ **Missing option** |

### Detailed Proto Analysis

#### 1. posauthentication.proto (5 copies)

**Locations:**
| # | Path | Role | Status |
|---|---|---|---|
| A1 | `services/posauthclient/POSAuthClient/Protos/posauthentication.proto` | **Client copy in library** | ❌ **OUTDATED** |
| A2 | `services/merchantconfiguration/CMIBills.MerchantConfiguration/Grpc/InBound/Protos/posauthentication.proto` | Client copy | ✅ Current |
| A3 | `services/payment/CMIBills.Payment/Grpc/InBound/Protos/posauthentication.proto` | Client copy | ✅ Current |
| A4 | `services/posauthentication/CMIBills.POSAuthentication/Grpc/OutBound/Protos/posauthentication.proto` | **Server (authoritative)** | ✅ Current |
| A5 | `apps/auth-server/CMIBills.AuthServer/Grpc/InBound/Protos/posauthentication.proto` | Client copy | ✅ Current |

**Service:** `POSAuthenticationPublic`  
**Package:** `posauthenticationgrpc`  
**csharp_namespace:** `CMIBills.POSAuthentication`

**Comparison:**

| Aspect | A1 (POSAuthClient) - OLD | A2-A5 (Others) - CURRENT |
|---|---|---|
| **RPC Count** | 3 | 6 |
| **GetTerminalByCode** | ✅ | ✅ |
| **ValidateSession** | ✅ | ✅ |
| **GetTerminalById** | ✅ | ✅ |
| **UpdateTerminal** | ❌ Missing | ✅ |
| **RevokeAllSessions** | ❌ Missing | ✅ |
| **GetTerminalsByPdvId** | ❌ Missing | ✅ |
| **GetTerminalByCodeResponse fields** | 24 (no `bill_group_id`) | 25 (has `bill_group_id` at field 25) |
| **UpdateTerminalRequest** | ❌ Absent | ✅ 25 fields |
| **RevokeAllSessionsRequest/Response** | ❌ Absent | ✅ Present |
| **GetTerminalsByPdvIdRequest** | ❌ Absent | ✅ Present |
| **GetTerminalsListResponse** | ❌ Absent | ✅ Present |

**Impact:** Services using the `B3G.CMIBills.POSAuthClient` NuGet package (v1.3.2) cannot call `UpdateTerminal`, `RevokeAllSessions`, or `GetTerminalsByPdvId` because their generated gRPC client stubs are compiled from the outdated proto. Additionally, the `GetTerminalByCodeResponse` DTO will not include the `bill_group_id` field.

---

#### 2. merchantconfig.proto (4 copies)

**Locations:**
| # | Path | Role | Status |
|---|---|---|---|
| B1 | `apps/auth-server/CMIBills.AuthServer/Grpc/InBound/Protos/merchantconfig.proto` | Client copy | ❌ **Incomplete** |
| B2 | `services/payment/CMIBills.Payment/Grpc/InBound/Protos/merchantconfig.proto` | Client copy | ❌ **Incomplete** |
| B3 | `services/posauthentication/CMIBills.POSAuthentication/Grpc/InBound/Protos/merchantconfig.proto` | Client copy | ❌ **Incomplete** |
| B4 | `services/merchantconfiguration/CMIBills.MerchantConfiguration/Grpc/OutBound/Protos/merchantconfig.proto` | **Server (authoritative)** | ✅ Complete |

**Service:** `MerchantConfigPublic`  
**Package:** `merchantconfigurationgrpc`  
**csharp_namespace:** `CMIBills.MerchantConfiguration`

**RPC Count Comparison:**
- **Client copies (B1/B2/B3):** 17 RPCs (up to `VerifyTerminalBelongsToAllPdvs`)
- **Server copy (B4):** 19 RPCs (above + 2 additional)

**Extra RPCs in Server Only:**
```protobuf
rpc GetTerminalTypeById(GetTerminalTypeByIdRequest) returns (GetTerminalTypeByIdResponse);
rpc GetTerminalTypeByName(GetTerminalTypeByNameRequest) returns (GetTerminalTypeByIdResponse);
```

**Extra Message Types in Server Only:**
- `GetTerminalTypeByIdRequest` (with field: `terminal_type_id`)
- `GetTerminalTypeByNameRequest` (with field: `terminal_type_name`)
- `GetTerminalTypeByIdResponse` (12-field terminal type descriptor)

**Impact:** AuthServer, Payment, and POSAuthentication services cannot generate client stubs for `GetTerminalTypeById` and `GetTerminalTypeByName` methods, even though the MerchantConfiguration server implements them. Calls to these methods will fail with "unknown method" errors.

---

#### 3. notification.proto (2 copies)

**Locations:**
| # | Path | Role | Status |
|---|---|---|---|
| C1 | `services/notification/CMIBills.Notification/Grpc/OutBound/Protos/notification.proto` | **Server (authoritative)** | ✅ Identical |
| C2 | `services/posauthentication/CMIBills.POSAuthentication/Grpc/InBound/Protos/notification.proto` | Client copy | ✅ Identical |

**Service:** `NotificationPublic`  
**Package:** `notificationgrpc`  
**csharp_namespace:** `CMIBills.Notification.Grpc`

**RPCs:** 6 methods
- `CreateUserNotificationSettings`
- `UpdateUserNotificationSettings`
- `DeleteUserNotificationSettings`
- `GetUserNotificationSettings`
- `GetUserNotificationSettingsList`
- `SendNotification`

**Enum:** `NotificationTypeProto` (TEXT=0, IMAGE=1, LINK=2, DEFERRED=3)

**Status:** ✅ Both copies are identical.

---

#### 4. tpeconfig.proto (1 copy, unique)

**Location:**
| # | Path | Role | Status |
|---|---|---|---|
| D1 | `services/tpe-configuration/CMIBills.TpeConfiguration/Grpc/OutBound/Protos/tpeconfig.proto` | **Server (only)** | ⚠️ **Missing option** |

**Service:** `TpeConfigService`  
**Package:** `tpeconfig`  
**csharp_namespace:** ❌ **MISSING** (only proto without this option)

**RPCs:** 2 methods
- `GetConfiguration(GetConfigurationRequest) → GetConfigurationResponse`
- `UpdateConfiguration(UpdateConfigurationRequest) → UpdateConfigurationResponse`

**Messages:** Simple key-value with tenant_id and generic configuration string field.

**Issue:** Without `option csharp_namespace = "CMIBills.TpeConfiguration";`, the generated C# classes will be placed in the root/default namespace derived from the package name (`Tpeconfig`) instead of following the `CMIBills.*` convention used by all other services. This breaks consistency.

---

### gRPC Toolchain Versions

| Service | Grpc.Tools | Google.Protobuf | Grpc.Net.ClientFactory | Grpc.AspNetCore.Server | Status |
|---|---|---|---|---|---|
| AuthServer | 2.69.0 | 3.29.3 | 2.67.0 | 2.67.0 | ✅ Latest |
| TpeConfiguration | 2.69.0 | 3.29.3 | 2.67.0 | 2.67.0 | ✅ Latest |
| MerchantConfiguration | 2.69.0 | 3.29.3 | 2.67.0 | 2.67.0 | ✅ Latest |
| Payment | 2.42.0 | 3.19.3 | 2.42.0 | 2.42.0 | ⚠️ Older gen |
| Notification | 2.42.0 | 3.19.3 | 2.42.0 | 2.42.0 | ⚠️ Older gen |
| POSAuthentication | 2.42.0 | 3.19.3 | 2.42.0 | 2.42.0 | ⚠️ Older gen |
| POSAuthClient (NuGet) | 2.42.0 | 3.19.3 | 2.42.0 | - (Grpc.Core) | ⚠️ Older gen |

**Issue:** Two-generation split exists. Newer services use `Grpc.Tools 2.69.0` / `Google.Protobuf 3.29.3` / `gRPC 2.67.0`, while older services and the POSAuthClient library use `2.42.0` / `3.19.3` / `2.42.0`. Wire protocol should remain compatible, but API surface differences may accumulate.

---

## Issues & Recommendations

### 🔴 CRITICAL Issues

#### 1. posauthentication.proto — POSAuthClient NuGet is Out of Date

**Severity:** CRITICAL  
**File:** `services/posauthclient/POSAuthClient/Protos/posauthentication.proto`  
**Problem:**
- The proto file in POSAuthClient is compiled/published with only **3 RPCs**, while the actual server (POSAuthentication) implements **6 RPCs**
- Missing RPCs: `UpdateTerminal`, `RevokeAllSessions`, `GetTerminalsByPdvId`
- Missing field 25 (`bill_group_id`) in `GetTerminalByCodeResponse` message
- This means the generated NuGet package (v1.3.2) contains stale gRPC stubs

**Consumers Affected:**
- Any service using `B3G.CMIBills.POSAuthClient` NuGet (MerchantConfiguration, Payment)

**Impact:** Attempts to call the 3 missing RPCs will fail with "unknown method" errors at runtime. The `GetTerminalByCodeResponse` DTO will be missing the `bill_group_id` field.

**Recommendation:**
1. Update `services/posauthclient/POSAuthClient/Protos/posauthentication.proto` to match `services/posauthentication/CMIBills.POSAuthentication/Grpc/OutBound/Protos/posauthentication.proto`
2. Increment POSAuthClient version (e.g., 1.3.3 → 1.4.0)
3. Rebuild and republish the NuGet package to the Nexus feed
4. Update all consumers (MerchantConfiguration, Payment) to reference the new version
5. Test that the 3 new RPCs are callable and `GetTerminalByCodeResponse` includes `bill_group_id`

---

### 🟠 SIGNIFICANT Issues

#### 2. merchantconfig.proto — Server Exposes 2 Unreachable RPCs

**Severity:** SIGNIFICANT  
**File:** `services/merchantconfiguration/CMIBills.MerchantConfiguration/Grpc/OutBound/Protos/merchantconfig.proto`  
**Problem:**
- The MerchantConfiguration server implements 2 additional RPCs: `GetTerminalTypeById` and `GetTerminalTypeByName`
- None of the 3 client-side proto copies (AuthServer, Payment, POSAuthentication) know about these methods
- This means any service that tries to call these RPCs will fail with "unknown method"

**Consumers Affected:**
- AuthServer, Payment, POSAuthentication (their client stubs are incomplete)

**Impact:** The 2 RPCs are effectively unreachable from all current services in the solution.

**Recommendation:**
1. Update all client-side proto copies:
   - `apps/auth-server/CMIBills.AuthServer/Grpc/InBound/Protos/merchantconfig.proto`
   - `services/payment/CMIBills.Payment/Grpc/InBound/Protos/merchantconfig.proto`
   - `services/posauthentication/CMIBills.POSAuthentication/Grpc/InBound/Protos/merchantconfig.proto`
2. Add the 2 missing RPC definitions and 3 missing message types
3. Rebuild all affected services
4. Test that the new RPCs are callable

**Alternative:** If these RPCs are not actually needed by any service, remove them from the server proto to reduce confusion.

---

### 🟡 WARNING Issues

#### 3. B3G.CMIBills.Shared.Authorization — Version Mismatch

**Severity:** WARNING  
**Problem:**
- MerchantConfiguration uses `B3G.CMIBills.Shared.Authorization` @ **0.0.7**
- Payment uses `B3G.CMIBills.Shared.Authorization` @ **0.0.6**
- Current source project version is **0.0.7**

**Impact:** If version 0.0.7 introduced breaking changes (new required policies, different authorization behavior), the Payment service will use outdated authorization logic, potentially creating permission inconsistencies between services.

**Recommendation:**
1. Review changelog between 0.0.6 and 0.0.7 to identify breaking changes
2. Update Payment to consume 0.0.7
3. Test authorization behavior in Payment to ensure no regressions
4. Document any changes in service release notes

---

#### 4. Broken ProjectReference — services/authentication/CMIBills.Authentication.Contracts

**Severity:** WARNING  
**Files:**
- `apps/backoffice/CMIBills.Backoffice/CMIBills.Backoffice.csproj`
- `apps/public/CMIBills.Web.Public/CMIBills.Web.Public.csproj`

**Problem:**
- Both apps reference `services/authentication/CMIBills.Authentication.Contracts/CMIBills.Authentication.Contracts.csproj`
- The `services/authentication/` folder does not exist in the repo
- This causes build errors or dependency resolution failures

**Impact:** These two frontend apps cannot build unless this reference is resolved or removed.

**Recommendation:**
1. Determine: Does this service still exist? If so, restore it.
2. Or: Remove the ProjectReference from both apps if the service was deleted.
3. If the service functionality was merged elsewhere, update the reference to point to the replacement.

---

### 🔵 MINOR Issues

#### 5. gRPC Toolchain Version Split

**Severity:** MINOR  
**Problem:**
- **3 newer services** (AuthServer, MerchantConfiguration, TpeConfiguration) use:
  - Grpc.Tools 2.69.0
  - Google.Protobuf 3.29.3
  - gRPC 2.67.0

- **4 older services** (Payment, Notification, POSAuthentication) and **POSAuthClient NuGet** use:
  - Grpc.Tools 2.42.0
  - Google.Protobuf 3.19.3
  - gRPC 2.42.0

**Impact:** While the wire protocol should remain compatible, maintaining two versions increases operational complexity. Potential for subtle API surface incompatibilities in the future.

**Recommendation:**
1. Plan a staged upgrade: Bring Payment, Notification, POSAuthentication, and POSAuthClient up to the newer gRPC versions
2. Test thoroughly after each service upgrade
3. Monitor for any wire-format or interop issues
4. Document the upgrade path and rationale

---

#### 6. tpeconfig.proto — Missing csharp_namespace Option

**Severity:** MINOR  
**File:** `services/tpe-configuration/CMIBills.TpeConfiguration/Grpc/OutBound/Protos/tpeconfig.proto`

**Problem:**
- This is the only `.proto` file without `option csharp_namespace = "CMIBills.*";`
- Generated C# classes will be in the `Tpeconfig` namespace (default from package) instead of `CMIBills.TpeConfiguration`

**Impact:** Inconsistency with naming convention; generated classes are harder to discover and import.

**Recommendation:**
```protobuf
syntax = "proto3";

option csharp_namespace = "CMIBills.TpeConfiguration";
package tpeconfig;
```

---

## Summary Table: Change Impact Analysis

Use this table when deciding whether a change could have ripple effects:

| Component | Consumed By | Impact If Changed |
|---|---|---|
| **B3G.CMIBills.Shared** 0.0.1 | MerchantConfiguration, Notification, POSAuthentication | 3 services affected |
| **B3G.CMIBills.Shared.Authorization** 0.0.7 | MerchantConfiguration | 1 service (Payment on 0.0.6 separate) |
| **B3G.CMIBills.Shared.Authorization** 0.0.6 | Payment | 1 service (version mismatch exists) |
| **B3G.CMIBills.POSAuthClient** 1.3.2 | MerchantConfiguration, Payment | 2 services; also external dependency if NuGet is consumed elsewhere |
| **B3G.CMIBills.KeycloakAdapter** 1.0.4 | Creances | 1 service |
| **B3G.CMIBills.Integration** 0.0.4 | Reconciliation | 1 service |
| **posauthentication.proto** (server) | 4 consumers (Auth, Payment, MerchantConfig, POSAuthClient) + POSAuthentication service | Wide impact; updating RPC signatures affects all 4 clients |
| **merchantconfig.proto** (server) | 3 consumers (Auth, Payment, POSAuthentication) + MerchantConfiguration service | Wide impact; similar as above |
| **notification.proto** (server) | 1 consumer (POSAuthentication) + Notification service | Narrow; only POSAuthentication affected |
| **PostgreSQL schema** | All services | All 10+ services affected; requires migration planning |
| **RabbitMQ exchange `CMIBills`** | All services via event bus | All services affected |
| **Redis cluster** | All services via caching | All services affected |

---

## Implementation Roadmap

### Phase 1: Fix Critical Issues
1. Update and rebuild POSAuthClient proto (posauthentication.proto)
2. Republish B3G.CMIBills.POSAuthClient @ 1.4.0
3. Update MerchantConfiguration and Payment to consume v1.4.0
4. Run integration tests

### Phase 2: Fix Significant Issues
1. Update merchant config proto in all 3 consumers
2. Rebuild all 4 services
3. Test new GetTerminalTypeById / GetTerminalTypeByName calls
4. Remove from server if unused

### Phase 3: Align Versions
1. Update Payment to B3G.CMIBills.Shared.Authorization @ 0.0.7
2. Review and test authorization behavior
3. Upgrade gRPC toolchain versions (phase by phase)

### Phase 4: Fix Broken References
1. Investigate services/authentication/ deletion
2. Remove or restore ProjectReferences as appropriate
3. Ensure Backoffice and Web.Public build cleanly

---

## Appendix: Service Port Reference

| Service | HTTP | gRPC | Purpose |
|---|---|---|---|
| AuthServer | 44306 | - | OAuth/OIDC, identity |
| IdentityService | 44368 | - | User, roles, permissions |
| Backoffice | (frontend) | - | Admin UI |
| Web.Public | (frontend) | - | Public portal |
| Web | (frontend) | - | Main web app |
| PublicGateway | (API gateway) | - | Public API gateway |
| WebGateway | (API gateway) | - | Web app gateway |
| Administration | 44342 | - | Permissions, features, settings |
| Audit-Logging | 44326 | - | Audit trail |
| File-Management | 44380 | - | File storage |
| GDPR | 44315 | - | Data privacy |
| Language | 44327 | - | Multi-language |
| Saas | 44304 | - | Tenancy |
| Theme-Management | 44335 | - | Theme config |
| **MerchantConfiguration** | **44301** | **7005** | Terminal & merchant config |
| **Payment** | **44380** | **7002** | Payment processing |
| **POSAuthentication** | **44347** | **7004** | Terminal session validation |
| **Notification** | **44336** | **7008** | User notifications |
| **TpeConfiguration** | **44337** | **7006** | TPE configuration |
| **Reconciliation** | **44360** | **7007** | Transaction reconciliation |
| **Integration** | **44300** | **7010** | Third-party integration |
| **Creances** | **44314** | - | Debt management |

---

**End of Document**

---

**How to Use This Document:**
1. **Planning a change?** Check the "Summary Table" to see who is affected
2. **Debugging a proto issue?** See the "Proto Files Analysis" section for exact file locations and mismatches
3. **Understanding a service?** Jump to "Microservice Catalog" for its dependencies, ports, and external integrations
4. **Investigating a version conflict?** See "Issues & Recommendations" for known mismatches
5. **Deploying a new service?** Use "gRPC Communication Graph" to understand where it fits in the call hierarchy
