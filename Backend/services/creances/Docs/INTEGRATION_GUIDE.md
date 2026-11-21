# 🔗 Guide d'Intégration - Créances Service

## 🏗️ Architecture d'Intégration

### **Services Intégrés**

| Service | Port | Endpoint | Utilisation |
|---------|------|----------|-------------|
| **Créances Service** | 44360 | `/api/creances/*` | Service principal de gestion des créances |
| **Administration Service** | 44340 | `/api/administration/*` | Gestion des créanciers et utilisateurs |
| **Payment Service** | 44342 | `/api/payment/*` | Traitement des paiements |
| **Audit Logging Service** | 44350 | `/api/audit-logging/*` | Traçabilité des opérations |

### **Services Externes**

| Service | URL | Utilisation |
|---------|-----|-------------|
| **Fatourati** | `https://api.fatourati.ma` | Système de paiement principal |
| **Keycloak** | `https://keycloak.cmibills.ma` | Gestion des identités |
| **Elasticsearch** | `http://elasticsearch.cmibills.ma:9200` | Centralisation des logs |
| **PostgreSQL** | `postgresql.cmibills.ma:5432` | Base de données des créances |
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

builder.Services.AddHttpClient("PaymentService", client =>
{
    client.BaseAddress = new Uri("http://payment-service:44342/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient("AuditLoggingService", client =>
{
    client.BaseAddress = new Uri("http://audit-logging-service:44350/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Configuration pour Fatourati
builder.Services.AddHttpClient("FatouratiClient", client =>
{
    client.BaseAddress = new Uri("https://api.fatourati.ma/");
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {configuration["Fatourati:ApiKey"]}");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});
```

### **Utilisation des Clients HTTP**
```csharp
public class CreancesIntegrationService : ITransientDependency
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<CreancesIntegrationService> _logger;

    public CreancesIntegrationService(
        IHttpClientFactory httpClientFactory, 
        ILogger<CreancesIntegrationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task SyncBillsWithFatouratiAsync(List<BillDto> bills)
    {
        var client = _httpClientFactory.CreateClient("FatouratiClient");
        
        try
        {
            var syncRequest = new
            {
                bills = bills.Select(bill => new
                {
                    id = bill.Id,
                    reference = bill.Reference,
                    externalReference = bill.ExternalReference,
                    name = bill.Name,
                    amount = bill.Amount,
                    currency = bill.Currency,
                    status = bill.Status
                })
            };
            
            var response = await client.PostAsJsonAsync("/api/v1/bills/sync", syncRequest);
            response.EnsureSuccessStatusCode();
            
            _logger.LogInformation("Synced {Count} bills with Fatourati", bills.Count);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to sync bills with Fatourati");
            throw;
        }
    }
}
```

## 🔄 Flux d'Intégration

### **1. Création d'une Créance**
```mermaid
sequenceDiagram
    participant Client
    participant CreancesService
    participant AdministrationService
    participant Fatourati
    participant Database
    
    Client->>CreancesService: POST /api/creances/bills
    CreancesService->>AdministrationService: Vérifier le créancier
    AdministrationService-->>CreancesService: Créancier validé
    CreancesService->>Database: Enregistrer la créance
    Database-->>CreancesService: Créance créée
    CreancesService->>Fatourati: Synchroniser la créance
    Fatourati-->>CreancesService: Créance synchronisée
    CreancesService-->>Client: Créance créée avec succès
```

### **2. Synchronisation avec Fatourati**
```mermaid
sequenceDiagram
    participant CreancesService
    participant Fatourati
    participant Database
    participant AuditService
    
    CreancesService->>Database: Récupérer les créances à synchroniser
    Database-->>CreancesService: Liste des créances
    CreancesService->>Fatourati: POST /api/v1/bills/sync
    Fatourati-->>CreancesService: Résultat de synchronisation
    CreancesService->>Database: Mettre à jour les statuts
    CreancesService->>AuditService: Logger l'opération
    AuditService-->>CreancesService: Opération loggée
```

## 📦 Modèles de Données d'Intégration

### **Bill Integration Model**
```csharp
public class BillIntegrationDto
{
    public Guid Id { get; set; }
    public Guid BillerId { get; set; }
    public string Reference { get; set; }
    public string ExternalReference { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public string Currency { get; set; }
    public string Priority { get; set; }
    public string Status { get; set; }
    public string FtouratiId { get; set; }
    public DateTime SyncDate { get; set; }
    public bool IsActive { get; set; }
    public string Notes { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
}
```

### **Fatourati Sync Model**
```csharp
public class FatouratiSyncRequest
{
    public List<FatouratiBill> Bills { get; set; }
    public bool ForceSync { get; set; }
    public string SyncReason { get; set; }
}

public class FatouratiBill
{
    public string Id { get; set; }
    public string Reference { get; set; }
    public string ExternalReference { get; set; }
    public string Name { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; }
    public string Status { get; set; }
    public DateTime DueDate { get; set; }
    public string Category { get; set; }
    public string Priority { get; set; }
}
```

### **Sync Result Model**
```csharp
public class SyncResultDto
{
    public Guid SyncId { get; set; }
    public string Status { get; set; }
    public int TotalBills { get; set; }
    public int SyncedBills { get; set; }
    public int FailedBills { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public List<SyncError> Errors { get; set; } = new();
}

public class SyncError
{
    public string BillId { get; set; }
    public string ErrorCode { get; set; }
    public string ErrorMessage { get; set; }
    public string Field { get; set; }
}
```

### **Error Response Model**
```csharp
public class CreancesErrorResponse
{
    public string Code { get; set; }
    public string Message { get; set; }
    public string Target { get; set; }
    public List<CreancesErrorDetail> Details { get; set; } = new();
    public InnerError InnerError { get; set; }
}

public class CreancesErrorDetail
{
    public string Code { get; set; }
    public string Message { get; set; }
    public string Field { get; set; }
}
```

## 🛡️ Gestion des Erreurs et Retry

### **Politique de Retry avec Polly**
```csharp
services.AddHttpClient("ResilientFatouratiClient")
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
    var response = await _httpClient.PostAsJsonAsync("/api/creances/bills", billDto);
    
    if (!response.IsSuccessStatusCode)
    {
        var errorContent = await response.Content.ReadAsStringAsync();
        var error = JsonSerializer.Deserialize<CreancesErrorResponse>(errorContent);
        
        throw new CreancesIntegrationException(
            $"Bill creation failed: {error.Message}", 
            error.Code);
    }
    
    return await response.Content.ReadFromJsonAsync<BillDto>();
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    _logger.LogWarning("Creances service not found: {Message}", ex.Message);
    throw new ServiceNotFoundException("Creances service not available", ex);
}
catch (HttpRequestException ex)
{
    _logger.LogError(ex, "HTTP request failed during bill integration");
    throw new CreancesIntegrationException("HTTP communication failed", ex);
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
var client = _httpClientFactory.CreateClient("CreancesService");
var token = await _tokenProvider.GetAccessTokenAsync();

client.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", token);
client.DefaultRequestHeaders.Add("X-Service-Name", "PaymentService");
client.DefaultRequestHeaders.Add("X-Correlation-ID", Guid.NewGuid().ToString());
client.DefaultRequestHeaders.Add("X-Request-ID", Guid.NewGuid().ToString());
```

## 📊 Monitoring et Logging

### **Logging des Intégrations**
```csharp
_logger.LogInformation("Starting bill sync with {Service} for {Operation}", 
    "Fatourati", "BulkSync");

var stopwatch = Stopwatch.StartNew();

try
{
    // Opération d'intégration
    await _integrationService.SyncBillsWithFatouratiAsync(bills);
    
    stopwatch.Stop();
    
    _logger.LogInformation("Bill sync completed successfully in {ElapsedMs}ms", 
        stopwatch.ElapsedMilliseconds);
}
catch (Exception ex)
{
    stopwatch.Stop();
    
    _logger.LogError(ex, "Bill sync failed after {ElapsedMs}ms", 
        stopwatch.ElapsedMilliseconds);
    
    // Métriques d'échec
    _metrics.RecordSyncFailure("Fatourati", "BulkSync");
}
```

### **Métriques d'Intégration**
```csharp
public class CreancesIntegrationMetrics
{
    private readonly Counter _syncSuccessCounter;
    private readonly Counter _syncFailureCounter;
    private readonly Histogram _syncDuration;
    private readonly Counter _billsProcessedCounter;

    public CreancesIntegrationMetrics()
    {
        _syncSuccessCounter = Metrics.CreateCounter(
            "creances_sync_success_total", 
            "Number of successful bill syncs",
            new CounterConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _syncFailureCounter = Metrics.CreateCounter(
            "creances_sync_failure_total", 
            "Number of failed bill syncs",
            new CounterConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _syncDuration = Metrics.CreateHistogram(
            "creances_sync_duration_seconds", 
            "Duration of bill sync operations",
            new HistogramConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _billsProcessedCounter = Metrics.CreateCounter(
            "creances_bills_processed_total", 
            "Number of bills processed",
            new CounterConfiguration { LabelNames = new[] { "service", "status" } });
    }

    public void RecordSyncSuccess(string service, string operation, double durationSeconds)
    {
        _syncSuccessCounter.WithLabels(service, operation).Inc();
        _syncDuration.WithLabels(service, operation).Observe(durationSeconds);
    }
    
    public void RecordBillsProcessed(string service, int count, string status = "success")
    {
        _billsProcessedCounter.WithLabels(service, status).Inc(count);
    }
}
```

## 🧪 Tests d'Intégration

### **Tests avec WebApplicationFactory**
```csharp
[Collection(IntegrationTestCollection.Name)]
public class CreancesIntegrationTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;
    private readonly HttpClient _client;

    public CreancesIntegrationTests(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Should_Create_Bill_And_Sync_With_Fatourati()
    {
        // Arrange
        var billDto = new BillCreateDto
        {
            BillerId = Guid.NewGuid(),
            Reference = "CRE-2025-001",
            ExternalReference = "EXT-REF-001",
            Name = "Test Bill",
            Description = "Test Description",
            Category = "Test",
            Currency = "MAD",
            Priority = "Normal",
            Status = "Active",
            FtouratiId = "FT-001",
            SyncDate = DateTime.UtcNow,
            IsActive = true,
            Notes = "Test notes"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/creances/bills", billDto);

        // Assert
        response.EnsureSuccessStatusCode();
        
        var createdBill = await response.Content.ReadFromJsonAsync<BillDto>();
        Assert.NotNull(createdBill);
        Assert.Equal("CRE-2025-001", createdBill.Reference);
        
        // Vérifier que la synchronisation avec Fatourati a été déclenchée
        var syncService = _factory.Services.GetRequiredService<MockFatouratiSyncService>();
        var syncedBill = await syncService.GetSyncedBillAsync(createdBill.Id);
        Assert.NotNull(syncedBill);
    }
}
```

### **Mock des Services Externes**
```csharp
public class MockFatouratiSyncService : IFatouratiSyncService
{
    private readonly Dictionary<Guid, BillDto> _syncedBills = new();

    public Task<BillDto> GetSyncedBillAsync(Guid billId)
    {
        if (_syncedBills.TryGetValue(billId, out var bill))
        {
            return Task.FromResult(bill);
        }
        
        throw new NotFoundException("Bill not found in Fatourati");
    }

    public Task SyncBillAsync(BillDto bill)
    {
        _syncedBills[bill.Id] = bill;
        return Task.CompletedTask;
    }
}
```

## 🚀 Déploiement et Configuration

### **Variables d'Environnement**
```bash
# Service URLs
ADMINISTRATION_SERVICE_URL=http://administration-service:44340
PAYMENT_SERVICE_URL=http://payment-service:44342
AUDIT_LOGGING_SERVICE_URL=http://audit-logging-service:44350

# External Services
FATOURATI_BASE_URL=https://api.fatourati.ma
FATOURATI_API_KEY=your-fatourati-api-key
KEYCLOAK_AUTHORITY=https://keycloak.cmibills.ma/auth/realms/cmibills
ELASTICSEARCH_URL=http://elasticsearch:9200
POSTGRESQL_CONNECTION_STRING=Host=postgresql;Port=5432;Database=cmibills_creances
REDIS_CONNECTION_STRING=redis:6379

# Security
JWT_AUDIENCE=creances-service
ELASTICSEARCH_USERNAME=elastic
ELASTICSEARCH_PASSWORD=password
```

### **Configuration Docker Compose**
```yaml
version: '3.8'
services:
  creances-service:
    image: cmibills/creances-service:latest
    ports:
      - "44360:44360"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ADMINISTRATION_SERVICE_URL=http://administration-service:44340
      - FATOURATI_BASE_URL=https://api.fatourati.ma
      - FATOURATI_API_KEY=your-api-key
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
      - POSTGRES_DB=cmibills_creances
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=password

  redis:
    image: redis:7-alpine
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🔗 Intégrations supportées** : Administration, Payment, Fatourati, Audit Logging  
**👥 Public cible** : Développeurs, Architectes d'intégration
