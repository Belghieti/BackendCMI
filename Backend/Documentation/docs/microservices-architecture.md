# CMIBills Microservices Architecture

**Project Type:** Backend Microservices  
**Framework:** ABP Framework 9.2.0  
**Language:** C# (.NET 9.0)  
**Architecture Pattern:** Distributed microservices with API Gateway  
**Date Generated:** 2026-04-29

---

## Executive Summary

CMIBills is a comprehensive microservices-based billing and payment processing platform built on the ABP framework. The system is organized into **two main domains**:

1. **Core Services** (9 services) - Foundation infrastructure and multi-tenancy support
2. **Business Services** (6 services) - Payment processing, notifications, and reconciliation

The platform uses a **shared infrastructure** layer with:
- **Message Bus:** RabbitMQ for asynchronous communication
- **Caching:** Redis for distributed caching
- **Databases:** PostgreSQL (primary), Oracle (alternative)
- **Logging:** ELK Stack (Elasticsearch, Kibana, Logstash)
- **Monitoring:** Prometheus & Grafana
- **Service Discovery:** Consul
- **API Gateway:** Web Gateway service for API aggregation
- **Authentication:** Custom Auth Server + JWT Bearer

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                       API Gateway                               │
│                  (cmibills_webgateway)                          │
└──────────────────────────┬──────────────────────────────────────┘
                           │
        ┌──────────────────┼──────────────────┐
        │                  │                  │
        │                  │                  │
   ┌────▼────┐        ┌────▼────┐      ┌─────▼────┐
   │  Core   │        │ Business │      │ Shared   │
   │Services │        │Services  │      │ Services │
   └────┬────┘        └────┬─────┘      └─────┬────┘
        │                  │                  │
        └──────────────────┼──────────────────┘
                           │
     ┌─────────────────────┼─────────────────────┐
     │                     │                     │
┌────▼──────┐      ┌──────▼────────┐      ┌─────▼─────┐
│ RabbitMQ  │      │ Redis Cache   │      │ PostgreSQL│
│(Events)   │      │ (Distributed) │      │(Primary)  │
└───────────┘      └───────────────┘      └───────────┘
     │                     │                     │
     │             ┌───────┴─────────┐           │
     │             │                 │           │
┌────▼──────┐ ┌────▼────┐      ┌─────▼─────┐   │
│Elasticsearch│ │Consul  │      │  Consul   │   │
│ (Logging) │ │(Service│      │ (ServiceDiscovery)
└───────────┘ │Discovery│     └───────────┘
              └────────┘
```

---

## Microservices Catalog

### Core Services (docker-compose.core.yml)

| Service | Port | Purpose | Key Dependencies |
|---------|------|---------|------------------|
| **Auth Server** | 44306 | OpenID Connect + JWT auth | Volo.Abp, EntityFrameworkCore |
| **Web Gateway** | 44396 | API Gateway & routing | Volo.Abp.AspNetCore |
| **Administration** | 44354 | System administration | Volo.Abp.FeatureManagement |
| **Identity Service** | 44368, 7011 | User/role management | Volo.Abp.Identity, gRPC |
| **Audit Logging** | 44303 | Audit trail storage | Volo.Abp.AuditLogging |
| **GDPR Service** | 44369 | Data privacy compliance | EntityFrameworkCore |
| **Language Service** | 44393 | Multi-language support | Volo.Abp.LanguageManagement |
| **File Management** | 44381 | File storage & retrieval | Volo.Abp.BlobStoring |
| **SaaS Service** | 44345 | Multi-tenancy management | Volo.Saas |

### Business Services (docker-compose.business.yml)

| Service | Port | Purpose | Key Dependencies |
|---------|------|---------|------------------|
| **Payment** | 44380, 7002 | Payment processing | gRPC, QRCoder, B3G.CMIBills.POSAuthClient |
| **Notification** | 44336, 7008 | Event notifications | gRPC, Serilog |
| **POSAuthentication** | 44347, 7004 | POS device authentication | Volo.Abp |
| **Merchant Configuration** | 44301, 7005 | Merchant settings | Volo.Abp |
| **Reconciliation** | 44360, 7007 | Payment reconciliation | Volo.Abp.EventBus.RabbitMQ |

---

## Shared Components

### Shared Services
- **CMIBills.Shared** - Common utilities & models
- **CMIBills.Shared.Authorization** - Authorization layer
- **CMIBills.Shared.Contracts** - Service contracts
- **POSAuthClient** - POS device client library
- **KeycloakAdapter** - Keycloak integration adapter

### Infrastructure Services

#### Database Tier
- **PostgreSQL 17** (Primary database)
- **Oracle** (Alternative database support)

#### Message Bus
- **RabbitMQ 3.12.7** - Event bus, background jobs

#### Caching & State
- **Redis 7.2.2** - Distributed cache, data protection, session state

#### Logging & Monitoring
- **Elasticsearch 8.10.4** - Log storage
- **Kibana 8.10.4** - Log visualization
- **Prometheus 2.47.2** - Metrics collection
- **Grafana 10.2.0** - Metrics visualization

#### Service Infrastructure
- **Consul 1.18.1** - Service discovery & configuration
- **Ntfy 1.x** - Push notification service

#### CI/CD & Code Quality
- **Jenkins** - CI/CD pipeline
- **SonarQube** - Code quality analysis
- **Nexus 3.68.1** - Package repository (Docker registry on port 5001)

---

## Communication Patterns

### 1. Synchronous Communication (gRPC)

Services communicate via gRPC for low-latency, typed communication:

```protobuf
// Payment Service
Grpc/InBound/Protos/
├── merchantconfig.proto     // Merchant config service calls
└── posauthentication.proto  // POS auth service calls

// Notification Service  
Grpc/OutBound/Protos/
└── notification.proto       // Notification consumer
```

**Services using gRPC:**
- Payment (7002) ↔ Merchant Configuration (7005), POSAuthentication (7004)
- Notification (7008)
- Identity Service (7011)

### 2. Asynchronous Communication (RabbitMQ Event Bus)

Services publish/subscribe to events via RabbitMQ:
- `Volo.Abp.EventBus.RabbitMQ`
- `Volo.Abp.BackgroundJobs.RabbitMQ`

**Common Event Flows:**
- Payment Service → Event → Notification Service
- Reconciliation Service → Event → Payment Service
- Audit Logging Service → Listens to all events

### 3. HTTP REST API

All services expose REST APIs through:
- **Web Gateway** (port 44396) - Single entry point
- Individual service ports for direct access (development/testing)

---

## Technology Stack

### Core Framework & Dependencies

| Component | Version | Purpose |
|-----------|---------|---------|
| **.NET SDK** | 9.0 | Runtime & compilation |
| **ABP Framework** | 9.2.0 | Microservice foundation |
| **EntityFrameworkCore** | 9.0.4 | ORM for data access |
| **AutoMapper** | Via ABP | Object mapping |
| **Serilog** | 9.0.0 | Structured logging |
| **Serilog.Sinks.ElasticSearch** | 10.0.0 | ELK integration |
| **Prometheus.Net** | 8.2.1 | Metrics export |
| **gRPC** | 2.42.0 | Service-to-service RPC |
| **JWT Bearer Auth** | 9.0.4 | Token-based authentication |
| **Redis StackExchange** | Via MS packages | Distributed cache client |

### Database & Caching

| Component | Version | Purpose |
|-----------|---------|---------|
| **Volo.Abp.EntityFrameworkCore.PostgreSql** | 9.2.0 | PostgreSQL support |
| **Volo.Abp.EntityFrameworkCore.Oracle** | 9.2.0 | Oracle support |
| **Volo.Abp.Caching.StackExchangeRedis** | 9.2.0 | Redis caching |
| **DistributedLock.Redis** | 1.0.3 | Distributed locking |

### Message Queue & Events

| Component | Version | Purpose |
|-----------|---------|---------|
| **Volo.Abp.EventBus.RabbitMQ** | 9.2.0 | Event distribution |
| **Volo.Abp.BackgroundJobs.RabbitMQ** | 9.2.0 | Background job execution |

### Multi-Tenancy & Features

| Component | Version | Purpose |
|-----------|---------|---------|
| **Volo.Saas.EntityFrameworkCore** | 9.2.0 | Multi-tenant support |
| **Volo.Abp.AspNetCore.Mvc.UI.MultiTenancy** | 9.2.0 | Tenant middleware |
| **Volo.Abp.FeatureManagement.EntityFrameworkCore** | 9.2.0 | Feature flags |
| **Volo.Abp.PermissionManagement.EntityFrameworkCore** | 9.2.0 | RBAC/ABAC |

### Utilities & Tools

| Component | Version | Purpose |
|-----------|---------|---------|
| **QRCoder** | 1.6.0 | QR code generation (Payment) |
| **MiniExcel** | 1.36.0-1.41.1 | Excel export/import |
| **Google.Protobuf** | 3.19.3 | Protocol Buffers serialization |

### Health Checks & Monitoring

| Component | Version | Purpose |
|-----------|---------|---------|
| **AspNetCore.HealthChecks.UI** | 9.0.0 | Health endpoint dashboard |
| **AspNetCore.HealthChecks.UI.Client** | 9.0.0 | Health check client |

---

## Deployment Architecture

### Container Orchestration

Each service is containerized and deployed as:
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
# Multi-stage build with Release configuration
```

### Service Registry

All services register with **Consul** for:
- Service discovery
- Health checking
- Configuration management

### Network Architecture

**Docker Network:** `cmibills` (external, shared across all compose files)

```
Compose Files:
├── docker-compose.core.yml          (Core services + Auth)
├── docker-compose.business.yml      (Business domain services)
├── docker-compose.infrastructure.yml (Support infrastructure)
└── docker-compose.jenkins.yml       (CI/CD)
```

### Port Mapping Strategy

| Range | Usage |
|-------|-------|
| 44xxx | HTTPS ports for web services |
| 7xxx | gRPC ports for service-to-service communication |
| 3001 | Grafana UI |
| 5601 | Kibana UI |
| 9090 | Prometheus UI |
| 9001 | SonarQube UI |
| 8500 | Consul UI |
| 8080 | Jenkins UI |
| 8081 | Nexus UI |
| 6379 | Redis |
| 5672 | RabbitMQ AMQP |
| 15672 | RabbitMQ Management UI |

---

## Data Flow Patterns

### Payment Processing Flow

```
1. Client → Web Gateway (44396)
   ↓
2. Web Gateway → Payment Service (44380)
   ↓
3. Payment Service → gRPC → Merchant Config (7005)
   ↓
4. Validate Config → gRPC → POS Auth (7004)
   ↓
5. Payment Service → RabbitMQ Event: PaymentProcessed
   ↓
6. Notification Service (subscribes) → Send notification
   ↓
7. Reconciliation Service (subscribes) → Record transaction
   ↓
8. Audit Logging Service (subscribes) → Log event
```

### Multi-Service Query Example

```
Client Request → Web Gateway
    ↓
    ├─→ Identity Service: Get user info
    ├─→ Administration Service: Get tenant settings
    └─→ Permission Service: Check RBAC
    
All results aggregated & returned
```

---

## Security Architecture

### Authentication Flow

1. **User Login** → Auth Server (44306)
2. **Token Generation** → JWT Bearer token
3. **Token Validation** → All services validate via Auth Server
4. **API Authorization** → Per-service authorization policies

### Multi-Tenancy Isolation

- **Database Level:** Separate data per tenant (via `TenantId`)
- **Application Level:** `Volo.Abp.AspNetCore.Mvc.UI.MultiTenancy`
- **Cache Level:** Tenant-keyed Redis entries
- **Event Level:** Tenant context in event payload

### Data Protection

- **Redis DataProtection:** Encryption keys stored in Redis
- **Distributed Locking:** `DistributedLock.Redis` for critical sections
- **GDPR Support:** `CMIBills.GdprService` for right-to-be-forgotten

---

## Observability Stack

### Logging Pipeline

```
Service → Serilog → Elasticsearch
                      ↓
                    Kibana (UI)
```

**Serilog Sinks Used:**
- `Serilog.Sinks.Console` - Development
- `Serilog.Sinks.File` - Persistent storage
- `Serilog.Sinks.Async` - Non-blocking writes
- `Serilog.Sinks.ElasticSearch` - ELK integration

### Metrics Pipeline

```
Service → Prometheus.Net → Prometheus
                              ↓
                           Grafana (Dashboards)
```

### Health Checks

```
Health Checks UI (9.0.0) → Individual service health endpoints
                              ↓
                           Health status dashboard
```

---

## Next Steps for Implementation

1. **Configure environment variables** in `docker-environnement/` folders
2. **Set up Consul** for service discovery
3. **Configure RabbitMQ** connection strings per service
4. **Initialize databases** (PostgreSQL/Oracle migrations)
5. **Set up TLS certificates** for HTTPS (port 44xxx)
6. **Configure Elasticsearch** indexing strategy
7. **Create Grafana dashboards** for service metrics
8. **Set up Jenkins pipelines** for CI/CD

---

## Service Dependencies Summary

See [service-dependencies.md](./service-dependencies.md) for detailed package breakdown per service.

See [docker-compose-analysis.md](./docker-compose-analysis.md) for infrastructure configuration details.

