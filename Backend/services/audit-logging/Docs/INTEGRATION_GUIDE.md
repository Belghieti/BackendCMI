# 🔗 Guide d'Intégration - Audit Logging Service

## 🏗️ Architecture d'Intégration

### **Services Intégrés**

| Service | Port | Endpoint | Utilisation |
|---------|------|----------|-------------|
| **Audit Logging Service** | 44350 | `/api/audit-logging/*` | Service principal d'audit |
| **Administration Service** | 44340 | `/api/administration/*` | Logs des actions administratives |
| **Identity Service** | 44341 | `/api/identity/*` | Logs d'authentification |
| **Payment Service** | 44342 | `/api/payment/*` | Logs des transactions |

### **Services Externes**

| Service | URL | Utilisation |
|---------|-----|-------------|
| **Keycloak** | `https://keycloak.cmibills.ma` | Logs d'authentification et autorisation |
| **Elasticsearch** | `http://elasticsearch.cmibills.ma:9200` | Centralisation et analyse des logs |
| **PostgreSQL** | `postgresql.cmibills.ma:5432` | Base de données des logs d'audit |
| **Redis** | `redis.cmibills.ma:6379` | Cache distribué |

## 🔧 Configuration HTTP Client

### **Configuration dans Program.cs**
```csharp
// Configuration des clients HTTP pour les services internes
builder.Services.AddHttpClient("AdministrationService", client =>
{
    client.BaseAddress = new Uri("http://administration-service:44340/");
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

builder.Services.AddHttpClient("IdentityService", client =>
{
    client.BaseAddress = new Uri("http://identity-service:44341/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient("PaymentService", client =>
{
    client.BaseAddress = new Uri("http://payment-service:44342/");
    client.Timeout = TimeSpan.FromSeconds(45);
});

// Configuration pour les services externes
builder.Services.AddHttpClient("ElasticsearchClient", client =>
{
    client.BaseAddress = new Uri("http://elasticsearch:9200/");
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.Add("Authorization", $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes("elastic:password"))}");
});
```

### **Utilisation des Clients HTTP**
```csharp
public class AuditLogIntegrationService : ITransientDependency
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AuditLogIntegrationService> _logger;

    public AuditLogIntegrationService(
        IHttpClientFactory httpClientFactory, 
        ILogger<AuditLogIntegrationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task SyncAuditLogsWithElasticsearchAsync(List<AuditLogDto> auditLogs)
    {
        var client = _httpClientFactory.CreateClient("ElasticsearchClient");
        
        try
        {
            var bulkRequest = new
            {
                index = new { _index = "cmibills-audit-logs", _type = "_doc" },
                body = auditLogs.Select(log => new { index = new { _id = log.Id } })
                    .Concat(auditLogs.Select(log => log))
            };
            
            var response = await client.PostAsJsonAsync("/_bulk", bulkRequest);
            response.EnsureSuccessStatusCode();
            
            _logger.LogInformation("Synced {Count} audit logs with Elasticsearch", auditLogs.Count);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to sync audit logs with Elasticsearch");
            throw;
        }
    }
}
```

## 🔄 Flux d'Intégration

### **1. Enregistrement d'un Log d'Audit**
```mermaid
sequenceDiagram
    participant Client
    participant Service
    participant AuditLogging
    participant Database
    participant Elasticsearch
    
    Client->>Service: Action utilisateur
    Service->>AuditLogging: POST /api/audit-logging/audit-logs
    AuditLogging->>Database: Enregistrer le log
    Database-->>AuditLogging: Log enregistré
    AuditLogging->>Elasticsearch: Indexer le log
    Elasticsearch-->>AuditLogging: Log indexé
    AuditLogging-->>Service: Log créé
    Service-->>Client: Action terminée
```

### **2. Consultation des Logs d'Audit**
```mermaid
sequenceDiagram
    participant Backoffice
    participant AuditLogging
    participant Database
    participant Elasticsearch
    
    Backoffice->>AuditLogging: GET /api/audit-logging/audit-logs/search
    AuditLogging->>Database: Recherche dans la base
    Database-->>AuditLogging: Résultats de la recherche
    AuditLogging->>Elasticsearch: Recherche avancée (optionnel)
    Elasticsearch-->>AuditLogging: Résultats enrichis
    AuditLogging-->>Backoffice: Logs d'audit
```

## 📦 Modèles de Données d'Intégration

### **AuditLog Integration Model**
```csharp
public class AuditLogIntegrationDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; }
    public string UserName { get; set; }
    public string Action { get; set; }
    public string EntityType { get; set; }
    public string EntityId { get; set; }
    public DateTime ExecutionTime { get; set; }
    public int ExecutionDuration { get; set; }
    public string ClientIpAddress { get; set; }
    public string BrowserInfo { get; set; }
    public string HttpMethod { get; set; }
    public string Url { get; set; }
    public int HttpStatusCode { get; set; }
    public string Comments { get; set; }
    public Dictionary<string, object> ExtraProperties { get; set; }
    public string ServiceName { get; set; }
    public string CorrelationId { get; set; }
}
```

### **AuditLog Search Model**
```csharp
public class AuditLogSearchInput
{
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string UserId { get; set; }
    public List<string> Actions { get; set; }
    public List<string> EntityTypes { get; set; }
    public string SearchText { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string SortBy { get; set; } = "ExecutionTime";
    public string SortOrder { get; set; } = "desc";
}
```

### **AuditLog Statistics Model**
```csharp
public class AuditLogStatisticsDto
{
    public string Period { get; set; }
    public long TotalLogs { get; set; }
    public int UniqueUsers { get; set; }
    public List<ActionStatistic> TopActions { get; set; }
    public List<UserStatistic> TopUsers { get; set; }
    public List<EntityTypeStatistic> TopEntityTypes { get; set; }
    public List<DailyActivity> DailyActivity { get; set; }
}

public class ActionStatistic
{
    public string Action { get; set; }
    public long Count { get; set; }
}
```

### **Error Response Model**
```csharp
public class AuditLogErrorResponse
{
    public string Code { get; set; }
    public string Message { get; set; }
    public string Target { get; set; }
    public List<AuditLogErrorDetail> Details { get; set; } = new();
    public InnerError InnerError { get; set; }
}

public class AuditLogErrorDetail
{
    public string Code { get; set; }
    public string Message { get; set; }
    public string Field { get; set; }
}
```

## 🛡️ Gestion des Erreurs et Retry

### **Politique de Retry avec Polly**
```csharp
services.AddHttpClient("ResilientElasticsearchClient")
    .AddTransientHttpErrorPolicy(policy => 
        policy.WaitAndRetryAsync(3, retryAttempt => 
            TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
    .AddTransientHttpErrorPolicy(policy => 
        policy.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)));
```

### **Gestion des Exceptions**
```csharp
try
{
    var response = await _httpClient.PostAsJsonAsync("/api/audit-logging/audit-logs", auditLog);
    
    if (!response.IsSuccessStatusCode)
    {
        var errorContent = await response.Content.ReadAsStringAsync();
        var error = JsonSerializer.Deserialize<AuditLogErrorResponse>(errorContent);
        
        throw new AuditLogIntegrationException(
            $"Audit log creation failed: {error.Message}", 
            error.Code);
    }
    
    return await response.Content.ReadFromJsonAsync<AuditLogDto>();
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    _logger.LogWarning("Audit logging service not found: {Message}", ex.Message);
    throw new ServiceNotFoundException("Audit logging service not available", ex);
}
catch (HttpRequestException ex)
{
    _logger.LogError(ex, "HTTP request failed during audit log integration");
    throw new AuditLogIntegrationException("HTTP communication failed", ex);
}
```

## 🔐 Sécurité et Authentification

### **Configuration JWT Bearer**
```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = configuration["Auth:Authority"];
        options.Audience = configuration["Auth:Audience"];
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true
        };
    });
```

### **Headers d'Authentification**
```csharp
// Dans les clients HTTP
var client = _httpClientFactory.CreateClient("AuditLoggingService");
var token = await _tokenProvider.GetAccessTokenAsync();

client.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", token);
client.DefaultRequestHeaders.Add("X-Service-Name", "AdministrationService");
client.DefaultRequestHeaders.Add("X-Correlation-ID", Guid.NewGuid().ToString());
client.DefaultRequestHeaders.Add("X-Request-ID", Guid.NewGuid().ToString());
```

## 📊 Monitoring et Logging

### **Logging des Intégrations**
```csharp
_logger.LogInformation("Starting audit log integration with {Service} for {Operation}", 
    "Elasticsearch", "BulkIndex");

var stopwatch = Stopwatch.StartNew();

try
{
    // Opération d'intégration
    await _integrationService.SyncAuditLogsAsync(auditLogs);
    
    stopwatch.Stop();
    
    _logger.LogInformation("Audit log integration completed successfully in {ElapsedMs}ms", 
        stopwatch.ElapsedMilliseconds);
}
catch (Exception ex)
{
    stopwatch.Stop();
    
    _logger.LogError(ex, "Audit log integration failed after {ElapsedMs}ms", 
        stopwatch.ElapsedMilliseconds);
    
    // Métriques d'échec
    _metrics.RecordIntegrationFailure("Elasticsearch", "BulkIndex");
}
```

### **Métriques d'Intégration**
```csharp
public class AuditLogIntegrationMetrics
{
    private readonly Counter _integrationSuccessCounter;
    private readonly Counter _integrationFailureCounter;
    private readonly Histogram _integrationDuration;
    private readonly Counter _auditLogsProcessedCounter;

    public AuditLogIntegrationMetrics()
    {
        _integrationSuccessCounter = Metrics.CreateCounter(
            "audit_log_integration_success_total", 
            "Number of successful audit log integrations",
            new CounterConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _integrationFailureCounter = Metrics.CreateCounter(
            "audit_log_integration_failure_total", 
            "Number of failed audit log integrations",
            new CounterConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _integrationDuration = Metrics.CreateHistogram(
            "audit_log_integration_duration_seconds", 
            "Duration of audit log integration operations",
            new HistogramConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _auditLogsProcessedCounter = Metrics.CreateCounter(
            "audit_logs_processed_total", 
            "Number of audit logs processed",
            new CounterConfiguration { LabelNames = new[] { "service", "status" } });
    }

    public void RecordIntegrationSuccess(string service, string operation, double durationSeconds)
    {
        _integrationSuccessCounter.WithLabels(service, operation).Inc();
        _integrationDuration.WithLabels(service, operation).Observe(durationSeconds);
    }
    
    public void RecordAuditLogsProcessed(string service, int count, string status = "success")
    {
        _auditLogsProcessedCounter.WithLabels(service, status).Inc(count);
    }
}
```

## 🧪 Tests d'Intégration

### **Tests avec WebApplicationFactory**
```csharp
[Collection(IntegrationTestCollection.Name)]
public class AuditLogIntegrationTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;
    private readonly HttpClient _client;

    public AuditLogIntegrationTests(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Should_Create_Audit_Log_And_Sync_With_Elasticsearch()
    {
        // Arrange
        var auditLogDto = new AuditLogCreateDto
        {
            UserId = "test.user",
            UserName = "Test User",
            Action = "Create",
            EntityType = "User",
            EntityId = "user123",
            ExecutionTime = DateTime.UtcNow,
            ExecutionDuration = 100,
            HttpMethod = "POST",
            Url = "/api/users",
            HttpStatusCode = 200
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/audit-logging/audit-logs", auditLogDto);

        // Assert
        response.EnsureSuccessStatusCode();
        
        var createdAuditLog = await response.Content.ReadFromJsonAsync<AuditLogDto>();
        Assert.NotNull(createdAuditLog);
        Assert.Equal("test.user", createdAuditLog.UserId);
        
        // Vérifier que le log a été synchronisé avec Elasticsearch
        var elasticsearchService = _factory.Services.GetRequiredService<MockElasticsearchService>();
        var indexedLog = await elasticsearchService.GetAuditLogAsync(createdAuditLog.Id);
        Assert.NotNull(indexedLog);
    }
}
```

### **Mock des Services Externes**
```csharp
public class MockElasticsearchService : IElasticsearchService
{
    private readonly Dictionary<Guid, AuditLogDto> _indexedLogs = new();

    public Task<AuditLogDto> GetAuditLogAsync(Guid id)
    {
        if (_indexedLogs.TryGetValue(id, out var log))
        {
            return Task.FromResult(log);
        }
        
        throw new NotFoundException("Audit log not found in Elasticsearch");
    }

    public Task IndexAuditLogAsync(AuditLogDto auditLog)
    {
        _indexedLogs[auditLog.Id] = auditLog;
        return Task.CompletedTask;
    }
}
```

## 🚀 Déploiement et Configuration

### **Variables d'Environnement**
```bash
# Service URLs
ADMINISTRATION_SERVICE_URL=http://administration-service:44340
IDENTITY_SERVICE_URL=http://identity-service:44341
PAYMENT_SERVICE_URL=http://payment-service:44342

# External Services
KEYCLOAK_AUTHORITY=https://keycloak.cmibills.ma/auth/realms/cmibills
ELASTICSEARCH_URL=http://elasticsearch:9200
POSTGRESQL_CONNECTION_STRING=Host=postgresql;Port=5432;Database=cmibills_audit
REDIS_CONNECTION_STRING=redis:6379

# Security
JWT_AUDIENCE=audit-logging-service
ELASTICSEARCH_USERNAME=elastic
ELASTICSEARCH_PASSWORD=password
```

### **Configuration Docker Compose**
```yaml
version: '3.8'
services:
  audit-logging-service:
    image: cmibills/audit-logging-service:latest
    ports:
      - "44350:44350"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ADMINISTRATION_SERVICE_URL=http://administration-service:44340
      - ELASTICSEARCH_URL=http://elasticsearch:9200
    depends_on:
      - administration-service
      - postgresql
      - redis
      - elasticsearch

  administration-service:
    image: cmibills/administration-service:latest
    ports:
      - "44340:44340"

  elasticsearch:
    image: elasticsearch:8.11.0
    environment:
      - discovery.type=single-node
      - xpack.security.enabled=false
    ports:
      - "9200:9200"

  postgresql:
    image: postgres:15
    environment:
      - POSTGRES_DB=cmibills_audit
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=password

  redis:
    image: redis:7-alpine
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🔗 Intégrations supportées** : Administration, Identity, Payment, Elasticsearch  
**👥 Public cible** : Développeurs, Architectes d'intégration
