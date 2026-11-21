# CMIBills Docker Compose Configuration Analysis

**Document Type:** Infrastructure Reference  
**Last Updated:** 2026-04-29  
**Scope:** Complete Docker Compose orchestration strategy

---

## Overview

CMIBills uses a **multi-compose** orchestration strategy split across 4 Docker Compose files for clear separation of concerns:

1. **Core Services** - Foundation and authentication (9 services)
2. **Business Services** - Domain logic (5 services)
3. **Infrastructure** - Support systems (11 containers)
4. **CI/CD** - Jenkins pipeline automation

---

## Architecture: Three-Compose Pattern

```
┌─────────────────────────────────────────────────────────┐
│        Shared Docker Network: "cmibills"                │
│        (external: true - created separately)            │
└─────────────────────────────────────────────────────────┘
         │                  │                   │
    ┌────▼────┐        ┌────▼────┐        ┌─────▼────┐
    │  Core   │        │Business │        │ Infra   │
    │Services │        │Services │        │Services │
    └────┬────┘        └────┬─────┘        └─────┬────┘
         │                  │                   │
    [9 services]      [5 services]        [11 services]
    [Auth, API]       [Payment, etc]      [DB, MQ, etc]
```

---

## Deployment Prerequisites

### Create Network

```bash
docker network create cmibills
```

**Network Configuration:**
- **Name:** cmibills
- **Type:** Bridge network
- **Scope:** External (reused across all compose files)

### Environment Configuration

All services use environment files:
```
./docker-environnement/
├── core-env/
│   ├── CMIBills.Administration.env
│   ├── CMIBills.AuditLogging.env
│   ├── CMIBills.GdprService.env
│   ├── CMIBills.IdentityService.env
│   ├── CMIBills.LanguageService.env
│   ├── CMIBills.FileManagementService.env
│   ├── CMIBills.SaasService.env
│   ├── CMIBills.WebGateway.env
│   └── CMIBills.AuthServer.env
└── business-env/
    ├── CMIBills.Payment.env
    ├── CMIBills.Notification.env
    ├── CMIBills.POSAuthentication.env
    ├── CMIBills.MerchantConfiguration.env
    └── CMIBills.Reconciliation.env
```

---

## File 1: docker-compose.core.yml

**Location:** `etc/docker/docker-compose.core.yml`  
**Services:** 9 (Core infrastructure)  
**Volume Count:** 9  
**Startup Order:** 1 (Core services must start first)

### Services Breakdown

#### 1. Auth Server
```yaml
service: cmibills_authserver
container_name: cmibills_authserver
image: 192.168.88.132:5001/cmibills.authserver
ports: 44306
environment: CMIBills.AuthServer.env
volume: cmibills_authserver
```

**Purpose:** OpenID Connect + JWT token generation  
**Dependencies:** PostgreSQL, Redis  
**Responsibilities:**
- User authentication
- Token generation & validation
- OpenID Connect endpoints
- Integration with Identity Service

**Health Check:** `http://localhost:44306/health`

#### 2. Web Gateway
```yaml
service: cmibills_webgateway
container_name: cmibills_webgateway
image: 192.168.88.132:5001/cmibills.webgateway
ports: 44396
environment: CMIBills.WebGateway.env
volume: cmibills_webgateway
```

**Purpose:** API Gateway - single entry point  
**Key Responsibilities:**
- Request routing to backend services
- Rate limiting
- Cross-cutting concerns (logging, metrics)
- Authentication validation

**Routing Examples:**
```
/api/admin/* → Administration Service
/api/auth/* → Auth Server
/api/users/* → Identity Service
```

#### 3. Administration Service
```yaml
service: cmibills_administrationservice
container_name: cmibills_administrationservice
image: 192.168.88.132:5001/cmibills.administrationservice
ports: 44354
environment: CMIBills.Administration.env
volume: cmibills_administrationservice
```

**Purpose:** System administration console  
**Responsibilities:**
- System configuration
- User & tenant management
- Feature flags
- Text template management
- Theme management

#### 4. Identity Service
```yaml
service: cmibills_identityservice
container_name: cmibills_identityservice
image: 192.168.88.132:5001/cmibills.identityservice
ports: 
  - 44368  (HTTPS)
  - 7011   (gRPC)
environment: CMIBills.IdentityService.env
volume: cmibills_identityservice
```

**Purpose:** User & role management  
**Responsibilities:**
- User CRUD operations
- Role definition & assignment
- Permission validation
- gRPC service for identity checks

**gRPC Service:** Listens on port 7011  
**Consumers:** Other services via gRPC client

#### 5. Audit Logging Service
```yaml
service: cmibills_auditloggingservice
container_name: cmibills_auditloggingservice
image: 192.168.88.132:5001/cmibills.auditloggingservice
ports: 44303
environment: CMIBills.AuditLogging.env
volume: cmibills_auditloggingservice
```

**Purpose:** Audit trail storage & retrieval  
**Responsibilities:**
- Store all audit events from services
- Query audit logs (who, what, when)
- Compliance reporting
- Event subscriber pattern

**Event Listening:** Subscribes to all service events via RabbitMQ

#### 6. GDPR Service
```yaml
service: cmibills_gdprservice
container_name: cmibills_gdprservice
image: 192.168.88.132:5001/cmibills.gdprservice
ports: 44369
environment: CMIBills.GdprService.env
volume: cmibills_gdprservice
```

**Purpose:** Data privacy & right-to-be-forgotten  
**Responsibilities:**
- Data subject export
- Data deletion (right to be forgotten)
- Privacy consent management
- GDPR compliance tracking

#### 7. Language Service
```yaml
service: cmibills_languageservice
container_name: cmibills_languagesservice
image: 192.168.88.132:5001/cmibills.languageservice
ports: 44393
environment: CMIBills.LanguageService.env
volume: cmibills_languageservice
```

**Purpose:** Multi-language support  
**Responsibilities:**
- Language code management
- Translation storage
- Multi-language API responses
- i18n/l10n support

#### 8. File Management Service
```yaml
service: cmibills_filemanagementservice
container_name: cmibills_filemanagementservice
image: 192.168.88.132:5001/cmibills.filemanagementservice
ports: 44381
environment: CMIBills.FileManagementService.env
volume: cmibills_filemanagementservice
```

**Purpose:** File storage & retrieval  
**Responsibilities:**
- Document upload/download
- Blob storage management
- File versioning
- Access control

#### 9. SaaS Service
```yaml
service: cmibills_saasservice
container_name: cmibills_saasservice
image: 192.168.88.132:5001/cmibills.saasservice
ports: 44345
environment: CMIBills.SaasService.env
volume: cmibills_saasservice
```

**Purpose:** Multi-tenancy management  
**Responsibilities:**
- Tenant CRUD
- Tenant database assignment
- Feature access per tenant
- Billing & subscription management

### Shared Infrastructure for Core Services

```yaml
volumes:
  cmibills_administrationservice:
  cmibills_auditloggingservice:
  cmibills_gdprservice:
  cmibills_identityservice:
  cmibills_languageservice:
  cmibills_filemanagementservice:
  cmibills_saasservice:
  cmibills_webgateway:
  cmibills_authserver:
```

**Purpose:** Persistent storage for service logs and temporary data

---

## File 2: docker-compose.business.yml

**Location:** `etc/docker/docker-compose.business.yml`  
**Services:** 5 (Business domain services)  
**Volume Count:** 5  
**Startup Order:** 2 (After core services)

### Services Breakdown

#### 1. Payment Service
```yaml
service: cmibills_payment
container_name: cmibills_payment
image: 192.168.88.132:5001/cmibills.payment
ports:
  - 44380  (HTTPS)
  - 7002   (gRPC)
environment: CMIBills.Payment.env
volume: cmibills_payment
```

**Purpose:** Payment processing & transactions  
**Responsibilities:**
- Payment processing & validation
- Transaction recording
- QR code generation
- Receipt generation
- POS terminal communication

**gRPC Clients (Outbound):**
- Merchant Configuration Service (7005)
- POS Authentication Service (7004)

**Event Publishing:**
- `PaymentProcessed` → Notification Service
- `PaymentProcessed` → Reconciliation Service
- `PaymentProcessed` → Audit Logging Service

#### 2. Notification Service
```yaml
service: cmibills_notification
container_name: cmibills_notification
image: 192.168.88.132:5001/cmibills.notification
ports:
  - 44336  (HTTPS)
  - 7008   (gRPC)
environment: CMIBills.Notification.env
volume: cmibills_notification
```

**Purpose:** Event-driven notifications  
**Responsibilities:**
- Email notifications
- SMS notifications
- Push notifications
- Notification templating
- Event subscription & handling

**gRPC Server:** Listens on port 7008  
**Event Subscriptions:**
- `PaymentProcessed`
- `OrderShipped`
- `UserRegistered`
- Other domain events

#### 3. POSAuthentication Service
```yaml
service: cmibills_posauthentication
container_name: cmibills_posauthentication
image: 192.168.88.132:5001/cmibills.posauthentication
ports:
  - 44347  (HTTPS)
  - 7004   (gRPC)
environment: CMIBills.POSAuthentication.env
volume: cmibills_posauthentication
```

**Purpose:** POS terminal authentication & authorization  
**Responsibilities:**
- Terminal device authentication
- Terminal registration
- Terminal capability validation
- Device certificate management

**gRPC Server:** Listens on port 7004  
**Clients:** Payment Service

#### 4. Merchant Configuration Service
```yaml
service: cmibills_merchantconfiguration
container_name: cmibills_merchantconfiguration
image: 192.168.88.132:5001/cmibills.merchantconfiguration
ports:
  - 44301  (HTTPS)
  - 7005   (gRPC)
environment: CMIBills.MerchantConfiguration.env
volume: cmibills_merchantconfiguration
```

**Purpose:** Merchant account & settings management  
**Responsibilities:**
- Merchant CRUD operations
- Merchant settings & preferences
- Terminal assignment to merchants
- Billing configuration
- SoftPOS configuration (new)

**gRPC Server:** Listens on port 7005  
**Clients:** Payment Service

#### 5. Reconciliation Service
```yaml
service: cmibills_reconciliation
container_name: cmibills_reconciliation
image: 192.168.88.132:5001/cmibills.reconciliation
ports:
  - 44360  (HTTPS)
  - 7007   (gRPC)
environment: CMIBills.Reconciliation.env
volume: cmibills_reconciliation
```

**Purpose:** Payment reconciliation & settlement  
**Responsibilities:**
- Transaction reconciliation
- Bank settlement processing
- Discrepancy detection & reporting
- Integration with bank APIs
- Reconciliation report generation

**Event Subscriptions:**
- `PaymentProcessed` → Record transaction
- `RefundProcessed` → Update reconciliation

---

## File 3: docker-compose.infrastructure.yml

**Location:** `etc/docker/docker-compose.infrastructure.yml`  
**Services:** 11 (Support infrastructure)  
**Volume Count:** 14  
**Startup Order:** 1 or parallel with core services

### Database & Persistence

#### PostgreSQL
```yaml
service: sonarqube-db
container_name: sonarqube-db
image: postgres:17-alpine
environment:
  POSTGRES_USER: sonar
  POSTGRES_PASSWORD: sonar
  POSTGRES_DB: sonar
volumes:
  - cmibills_postgresql_data:/var/lib/postgresql/data
```

**Purpose:** Primary database for all CMIBills services  
**Versions Supported:**
- PostgreSQL 17 (latest)
- Oracle (via EF Core provider)

**Databases:**
```
cmibills_core        # Auth, Administration, Identity
cmibills_business    # Payment, Notification, Reconciliation
cmibills_merchant    # Merchant Configuration
```

#### Redis
```yaml
service: redis
container_name: redis
image: redis:7.2.2-alpine
ports: 6379
networks: cmibills
```

**Purpose:** Distributed cache & session state  
**Uses:**
- Session storage
- Cache layer
- Data protection keys
- Distributed locking

**Configuration:**
- No persistence by default
- AOF/RDB could be enabled in production

### Message Bus

#### RabbitMQ
```yaml
service: rabbitmq
container_name: rabbitmq
image: rabbitmq:3.12.7-management-alpine
ports:
  - 5672   (AMQP)
  - 15672  (Management UI)
volumes:
  - cmibills_rabbitmq:/var/lib/rabbitmq
```

**Purpose:** Asynchronous event-driven communication  
**Exchanges:**
- `cmibills.eventbus` (topic exchange)

**Queues (Auto-created by services):**
- `cmibills_notification_service`
- `cmibills_auditing_service`
- `cmibills_payment_service`
- `cmibills_reconciliation_service`

**Message Broker Reliability:**
- Message persistence enabled
- Durable exchanges & queues

### Logging & Monitoring

#### Elasticsearch
```yaml
service: elasticsearch
container_name: elasticsearch
image: docker.elastic.co/elasticsearch/elasticsearch:8.10.4
ports: 9200
volumes:
  - cmibills_elasticdata:/usr/share/elasticsearch/data
environment:
  - xpack.watcher.enabled=false
  - "ES_JAVA_OPTS=-Xms512m -Xmx512m"
  - discovery.type=single-node
  - xpack.security.enabled=false
```

**Purpose:** Centralized log aggregation  
**Index Pattern:** `logstash-YYYY.MM.DD`  
**Retention:** Configurable (default 30 days recommended)

#### Kibana
```yaml
service: kibana
container_name: kibana
image: docker.elastic.co/kibana/kibana:8.10.4
ports: 5601
environment:
  - ELASTICSEARCH_HOSTS=http://elasticsearch:9200
depends_on:
  - elasticsearch
```

**Purpose:** Log visualization & analysis  
**URL:** `http://localhost:5601`

#### Prometheus
```yaml
service: prometheus
container_name: prometheus
image: prom/prometheus:v2.47.2
ports: 9090
volumes:
  - cmibills_prometheus_storage:/prometheus
  - cmibills_prometheus_config:/etc/prometheus
```

**Purpose:** Metrics collection & time-series database  
**Configuration:** `prometheus.yml` (mounted from config volume)

#### Grafana
```yaml
service: grafana
container_name: grafana
image: grafana/grafana:10.2.0
ports: 3001
volumes:
  - cmibills_grafana_storage:/var/lib/grafana
environment:
  - GF_SECURITY_ADMIN_USER=admin
  - GF_SECURITY_ADMIN_PASSWORD=***REMOVED***
```

**Purpose:** Metrics visualization & dashboarding  
**URL:** `http://localhost:3001` (user: admin/admin)

### Code Quality & Artifact Management

#### SonarQube
```yaml
service: sonarqube
container_name: sonarqube
image: sonarqube:community
ports: 9001
environment:
  - SONAR_JDBC_URL=jdbc:postgresql://sonarqube-db:5432/sonar
depends_on:
  - sonarqube-db
volumes:
  - cmibills_sonarqube_data:/opt/sonarqube/data
  - cmibills_sonarqube_extensions:/opt/sonarqube/extensions
  - cmibills_sonarqube_logs:/opt/sonarqube/logs
```

**Purpose:** Code quality analysis & reporting  
**URL:** `http://localhost:9001`

#### Nexus (Docker Registry & Maven Repository)
```yaml
service: nexus
container_name: nexus
image: sonatype/nexus3:3.68.1
ports:
  - 8081  (Nexus UI)
  - 5001  (Docker Registry)
volumes:
  - cmibills_nexus_data:/nexus-data
environment:
  - INSTALL4J_ADD_VM_PARAMS=-Xms512m -Xmx1g -XX:MaxDirectMemorySize=512m
```

**Purpose:** Docker image registry & NuGet package repository  
**Docker Registry:** `192.168.88.132:5001`  
**Image Tags:** All service images pushed here

**Example Push:**
```bash
docker build -t 192.168.88.132:5001/cmibills.payment:latest .
docker push 192.168.88.132:5001/cmibills.payment:latest
```

### Service Discovery & Configuration

#### Consul
```yaml
service: consul
container_name: consul
image: hashicorp/consul:1.18.1
command: agent -server -ui -bootstrap-expect=1 -client=0.0.0.0
ports:
  - 8500  (HTTP API & UI)
  - 8600/udp  (DNS)
volumes:
  - cmibills_consul_data:/consul/data
environment:
  - CONSUL_BIND_INTERFACE=eth0
healthcheck:
  test: ["CMD", "consul", "members"]
  interval: 10s
  timeout: 5s
  retries: 3
```

**Purpose:** Service discovery & configuration management  
**URL:** `http://localhost:8500`

**Service Registration (Auto-discovered by ABP):**
- All services register automatically
- Health checks enabled per service
- Deregistration on graceful shutdown

### Notifications & Alerts

#### Ntfy (Push Notification Service)
```yaml
service: ntfy
container_name: cmibills-ntfy
image: binwiederhier/ntfy
ports: 8066
command: serve
environment:
  NTFY_BASE_URL: http://localhost:8066
  NTFY_CACHE_FILE: /var/lib/ntfy/cache.db
  NTFY_AUTH_FILE: /var/lib/ntfy/auth.db
  NTFY_AUTH_DEFAULT_ACCESS: read-only
  NTFY_ENABLE_LOGIN: true
  NTFY_BEHIND_PROXY: true
  NTFY_ATTACHMENT_CACHE_DIR: /var/lib/ntfy/attachments
volumes:
  - cmibills_ntfy_data:/var/lib/ntfy
```

**Purpose:** Server-sent notifications (pub/sub)  
**URL:** `http://localhost:8066`

**Setup:** First admin user creation
```bash
docker exec -e NTFY_PASSWORD='cmi2026' cmibills-ntfy ntfy user add --role=admin cmibills-backend
```

---

## File 4: docker-compose.jenkins.yml

**Location:** `etc/jenkins/docker-compose.jenkins.yml`  
**Services:** 1 (CI/CD orchestrator)  
**Purpose:** Build, test, and deploy pipeline automation

### Jenkins Service
```yaml
service: jenkins
container_name: jenkins
build:
  context: .
  dockerfile: jenkins.Dockerfile
ports:
  - 8080  (Web UI)
  - 50000 (Agent communication)
volumes:
  - cmibills_jenkins_home:/var/jenkins_home
  - /var/run/docker.sock:/var/run/docker.sock
  - /usr/bin/docker:/usr/bin/docker
  - /usr/local/bin/docker-compose:/usr/local/bin/docker-compose
environment:
  - JAVA_OPTS=-Djenkins.install.runSetupWizard=false -Dhudson.model.DirectoryBrowserSupport.CSP=
  - JENKINS_OPTS=--prefix=/jenkins
privileged: true
user: root
```

**Purpose:** CI/CD automation  
**URL:** `http://localhost:8080/jenkins`

**Plugins & Integration:**
- Docker plugin (for container builds)
- Git plugin
- Maven/Gradle integration
- SonarQube integration
- Nexus integration

**Pipeline Jobs:**
- Build microservices
- Run tests
- Push to Nexus
- Deploy to Kubernetes (if applicable)

---

## Startup Sequence

### Order of Operations

```
1. Create Docker network
   docker network create cmibills

2. Start Infrastructure (docker-compose.infrastructure.yml)
   docker-compose -f etc/docker/docker-compose.infrastructure.yml up -d
   
   Wait for health:
   ✓ PostgreSQL ready
   ✓ Redis ready
   ✓ RabbitMQ ready
   ✓ Elasticsearch ready
   ✓ Consul ready

3. Start Core Services (docker-compose.core.yml)
   docker-compose -f etc/docker/docker-compose.core.yml up -d
   
   Wait for health:
   ✓ Auth Server (44306/health)
   ✓ Web Gateway (44396/health)
   ✓ Identity Service (44368/health)
   ✓ Other core services

4. Start Business Services (docker-compose.business.yml)
   docker-compose -f etc/docker/docker-compose.business.yml up -d
   
   Wait for health:
   ✓ Payment Service (44380/health)
   ✓ Notification Service (44336/health)
   ✓ Other business services

5. Verify All Services
   docker-compose ps (all files)
   
   Check health endpoints:
   curl http://localhost:44396/health (Web Gateway)
```

### Quick Start Command

```bash
#!/bin/bash
# Start all services

# Create network
docker network create cmibills 2>/dev/null || true

# Start infrastructure
docker-compose -f etc/docker/docker-compose.infrastructure.yml up -d

# Start core
docker-compose -f etc/docker/docker-compose.core.yml up -d

# Start business
docker-compose -f etc/docker/docker-compose.business.yml up -d

# Verify
docker-compose -f etc/docker/docker-compose.*.yml ps
```

---

## Networking Architecture

### Network Topology

```
     External World (HTTPS)
            ↓
    ┌───────────────────┐
    │   Web Gateway     │ :44396
    │   (API Proxy)     │
    └─────────┬─────────┘
              │
    ┌─────────┴──────────────────┐
    │                            │
    │    Docker Network:         │
    │    cmibills (bridge)       │
    │                            │
    │  ┌──────────────┐          │
    │  │Core Services │          │
    │  │   (ports)    │          │
    │  └──────────────┘          │
    │  ┌──────────────┐          │
    │  │Business Svcs │          │
    │  │   (ports)    │          │
    │  └──────────────┘          │
    │  ┌──────────────┐          │
    │  │Infrastructure│          │
    │  │   (DB/MQ)    │          │
    │  └──────────────┘          │
    └────────────────────────────┘
```

### Service-to-Service Communication

**Internal (via Docker DNS):**
```
payment:44380 → http://cmibills_merchantconfiguration:44301
payment:7002 (gRPC) → cmibills_merchantconfiguration:7005
```

**Message Bus:**
```
All services → rabbitmq:5672 (AMQP)
```

**Caching:**
```
All services → redis:6379
```

**Logging:**
```
All services → elasticsearch:9200
```

---

## Port Mapping Summary

| Port | Service | Purpose |
|------|---------|---------|
| 44301 | Merchant Config | REST API |
| 44303 | Audit Logging | REST API |
| 44306 | Auth Server | OpenID Connect + REST API |
| 44336 | Notification | REST API |
| 44345 | SaaS | REST API |
| 44347 | POSAuthentication | REST API |
| 44354 | Administration | REST API |
| 44360 | Reconciliation | REST API |
| 44368 | Identity | REST API |
| 44369 | GDPR | REST API |
| 44380 | Payment | REST API |
| 44381 | File Management | REST API |
| 44393 | Language | REST API |
| 44396 | Web Gateway | API Gateway |
| 5672 | RabbitMQ | AMQP |
| 5001 | Nexus | Docker Registry |
| 6379 | Redis | Cache |
| 8080 | Jenkins | CI/CD UI |
| 8081 | Nexus | Package UI |
| 8500 | Consul | Service Discovery |
| 8066 | Ntfy | Notifications |
| 9001 | SonarQube | Code Quality |
| 9090 | Prometheus | Metrics |
| 9200 | Elasticsearch | Logs |
| 15672 | RabbitMQ | Management UI |
| 3001 | Grafana | Dashboards |
| 5601 | Kibana | Log Visualization |
| 7002-7008 | Services | gRPC Ports |

---

## Health Check Strategy

### Service Health Endpoints

All services expose:
```
GET /health → 200 OK
```

**Health Check Response:**
```json
{
  "status": "Healthy",
  "checks": {
    "database": "Healthy",
    "redis": "Healthy",
    "rabbitmq": "Healthy"
  }
}
```

### Infrastructure Health Checks

```bash
# PostgreSQL
docker exec sonarqube-db pg_isready

# Redis
docker exec redis redis-cli ping

# RabbitMQ
docker exec rabbitmq rabbitmq-diagnostics -q ping

# Elasticsearch
curl -s http://localhost:9200/_cluster/health | jq .status

# Consul
curl -s http://localhost:8500/v1/status/leader
```

---

## Volume Management

### Volume Types

| Volume | Services | Retention | Cleanup |
|--------|----------|-----------|---------|
| `cmibills_*_service` | Each service | Persistent | Manual |
| `cmibills_postgresql_data` | PostgreSQL | Persistent | Manual |
| `cmibills_rabbitmq` | RabbitMQ | Persistent | Manual |
| `cmibills_elasticdata` | Elasticsearch | Persistent | Manual |
| `cmibills_grafana_storage` | Grafana | Persistent | Manual |
| `cmibills_prometheus_*` | Prometheus | Persistent | Manual |
| `cmibills_nexus_data` | Nexus | Persistent | Manual |
| `cmibills_jenkins_home` | Jenkins | Persistent | Manual |

### Backup Strategy

```bash
# Backup PostgreSQL
docker exec sonarqube-db pg_dump -U postgres > backup.sql

# Backup volumes
docker cp sonarqube-db:/var/lib/postgresql/data ./pg-backup/
```

---

## Scaling & Performance

### Current Configuration

```
Development:
- Single node Elasticsearch
- Single PostgreSQL instance
- Single Redis instance
- Single RabbitMQ broker
- Single Consul agent
```

### Production Scaling

For production, consider:

1. **Database:** Master-slave replication
2. **Redis:** Sentinel or cluster mode
3. **RabbitMQ:** Cluster with 3+ nodes
4. **Elasticsearch:** Multi-node cluster
5. **Services:** Multiple replicas per service
6. **Orchestration:** Kubernetes instead of Docker Compose

---

## Troubleshooting

### Service Won't Start

```bash
# Check logs
docker logs cmibills_payment

# Check dependencies
docker ps (verify infrastructure running)

# Test database connectivity
docker exec cmibills_payment dotnet migrate
```

### Message Queue Issues

```bash
# Check RabbitMQ status
docker exec rabbitmq rabbitmq-diagnostics status

# Clear queues (caution!)
docker exec rabbitmq rabbitmqctl purge_queue_async queue_name
```

### Disk Space Issues

```bash
# Check volume sizes
docker system df

# Clean up
docker volume prune
docker image prune
```

---

