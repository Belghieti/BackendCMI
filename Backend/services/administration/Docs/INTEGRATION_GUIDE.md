# 🔗 Guide d'Intégration - Administration Service

## 🏗️ Architecture d'Intégration

### **Services Intégrés**

| Service | Port | Endpoint | Utilisation |
|---------|------|----------|-------------|
| **Administration Service** | 44340 | `/api/administration/*` | Service principal d'administration |
| **Identity Service** | 44341 | `/api/identity/*` | Gestion des identités et authentification |
| **Payment Service** | 44342 | `/api/payment/*` | Traitement des transactions de paiement |
| **Reporting Service** | 44343 | `/api/reporting/*` | Génération de rapports et statistiques |

### **Services Externes**

| Service | URL | Utilisation |
|---------|-----|-------------|
| **Keycloak** | `https://keycloak.cmibills.ma` | Gestion des identités et SSO |
| **Elasticsearch** | `http://elasticsearch.cmibills.ma:9200` | Centralisation des logs |
| **PostgreSQL** | `postgresql.cmibills.ma:5432` | Base de données principale |
| **Redis** | `redis.cmibills.ma:6379` | Cache distribué |
| **Salesforce** | `https://cmibills.my.salesforce.com` | Gestion des réclamations |

## 🔧 Configuration HTTP Client

### **Configuration dans Program.cs**
```csharp
// Configuration des clients HTTP pour les services internes
builder.Services.AddHttpClient("IdentityService", client =>
{
    client.BaseAddress = new Uri("http://identity-service:44341/");
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

builder.Services.AddHttpClient("PaymentService", client =>
{
    client.BaseAddress = new Uri("http://payment-service:44342/");
    client.Timeout = TimeSpan.FromSeconds(45);
});

builder.Services.AddHttpClient("ReportingService", client =>
{
    client.BaseAddress = new Uri("http://reporting-service:44343/");
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Configuration pour les services externes
builder.Services.AddHttpClient("SalesforceClient", client =>
{
    client.BaseAddress = new Uri("https://cmibills.my.salesforce.com/");
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {configuration["Salesforce:Token"]}");
});
```

### **Utilisation des Clients HTTP**
```csharp
public class UserIntegrationService : ITransientDependency
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<UserIntegrationService> _logger;

    public UserIntegrationService(
        IHttpClientFactory httpClientFactory, 
        ILogger<UserIntegrationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task SyncUserWithIdentityService(UserDto user)
    {
        var client = _httpClientFactory.CreateClient("IdentityService");
        
        try
        {
            var response = await client.PostAsJsonAsync("/api/identity/users/sync", user);
            response.EnsureSuccessStatusCode();
            
            _logger.LogInformation("User {UserId} synced successfully with Identity Service", user.Id);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to sync user {UserId} with Identity Service", user.Id);
            throw;
        }
    }
}
```

## 🔄 Flux d'Intégration

### **1. Création d'Utilisateur**
```mermaid
sequenceDiagram
    participant Client
    participant Administration
    participant Identity
    participant Keycloak
    
    Client->>Administration: POST /api/administration/users
    Administration->>Identity: POST /api/identity/users (sync)
    Identity->>Keycloak: Create user in Keycloak
    Keycloak-->>Identity: User created
    Identity-->>Administration: User synced
    Administration-->>Client: User created response
```

### **2. Gestion des Permissions**
```mermaid
sequenceDiagram
    participant Backoffice
    participant Administration
    participant Identity
    
    Backoffice->>Administration: GET /api/administration/permissions
    Administration->>Identity: GET /api/identity/permissions
    Identity-->>Administration: Permissions list
    Administration-->>Backoffice: Formatted permissions
```

## 📦 Modèles de Données d'Intégration

### **User Sync Model**
```csharp
public class UserSyncDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; }
    public string Email { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public bool IsActive { get; set; }
    public List<string> Roles { get; set; } = new();
    public Dictionary<string, string> Attributes { get; set; } = new();
}
```

### **Permission Model**
```csharp
public class PermissionGroupDto
{
    public string Name { get; set; }
    public string DisplayName { get; set; }
    public List<PermissionDto> Permissions { get; set; } = new();
}

public class PermissionDto
{
    public string Name { get; set; }
    public string DisplayName { get; set; }
    public string Description { get; set; }
    public bool IsGranted { get; set; }
}
```

### **Error Response Model**
```csharp
public class ApiErrorResponse
{
    public string Code { get; set; }
    public string Message { get; set; }
    public string Target { get; set; }
    public List<ApiErrorDetail> Details { get; set; } = new();
    public InnerError InnerError { get; set; }
}

public class ApiErrorDetail
{
    public string Code { get; set; }
    public string Message { get; set; }
}
```

## 🛡️ Gestion des Erreurs et Retry

### **Politique de Retry avec Polly**
```csharp
services.AddHttpClient("ResilientIdentityService")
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
    var response = await _httpClient.PostAsJsonAsync("/api/endpoint", data);
    
    if (!response.IsSuccessStatusCode)
    {
        var errorContent = await response.Content.ReadAsStringAsync();
        var error = JsonSerializer.Deserialize<ApiErrorResponse>(errorContent);
        
        throw new IntegrationException(
            $"Integration failed: {error.Message}", 
            error.Code);
    }
    
    return await response.Content.ReadFromJsonAsync<TResponse>();
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    _logger.LogWarning("Resource not found during integration: {Message}", ex.Message);
    throw new ResourceNotFoundException("Requested resource not found", ex);
}
catch (HttpRequestException ex)
{
    _logger.LogError(ex, "HTTP request failed during integration");
    throw new IntegrationException("HTTP communication failed", ex);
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
var client = _httpClientFactory.CreateClient("IdentityService");
var token = await _tokenProvider.GetAccessTokenAsync();

client.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", token);
client.DefaultRequestHeaders.Add("X-Service-Name", "AdministrationService");
client.DefaultRequestHeaders.Add("X-Correlation-ID", Guid.NewGuid().ToString());
```

## 📊 Monitoring et Logging

### **Logging des Intégrations**
```csharp
_logger.LogInformation("Starting integration with {Service} for {Operation}", 
    "IdentityService", "UserSync");

var stopwatch = Stopwatch.StartNew();

try
{
    // Opération d'intégration
    await _integrationService.SyncDataAsync();
    
    stopwatch.Stop();
    
    _logger.LogInformation("Integration completed successfully in {ElapsedMs}ms", 
        stopwatch.ElapsedMilliseconds);
}
catch (Exception ex)
{
    stopwatch.Stop();
    
    _logger.LogError(ex, "Integration failed after {ElapsedMs}ms", 
        stopwatch.ElapsedMilliseconds);
    
    // Métriques d'échec
    _metrics.RecordIntegrationFailure("IdentityService", "UserSync");
}
```

### **Métriques d'Intégration**
```csharp
public class IntegrationMetrics
{
    private readonly Counter _integrationSuccessCounter;
    private readonly Counter _integrationFailureCounter;
    private readonly Histogram _integrationDuration;

    public IntegrationMetrics()
    {
        _integrationSuccessCounter = Metrics.CreateCounter(
            "integration_success_total", 
            "Number of successful integrations",
            new CounterConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _integrationFailureCounter = Metrics.CreateCounter(
            "integration_failure_total", 
            "Number of failed integrations",
            new CounterConfiguration { LabelNames = new[] { "service", "operation" } });
            
        _integrationDuration = Metrics.CreateHistogram(
            "integration_duration_seconds", 
            "Duration of integration operations",
            new HistogramConfiguration { LabelNames = new[] { "service", "operation" } });
    }

    public void RecordIntegrationSuccess(string service, string operation, double durationSeconds)
    {
        _integrationSuccessCounter.WithLabels(service, operation).Inc();
        _integrationDuration.WithLabels(service, operation).Observe(durationSeconds);
    }
}
```

## 🧪 Tests d'Intégration

### **Tests avec WebApplicationFactory**
```csharp
[Collection(IntegrationTestCollection.Name)]
public class UserIntegrationTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;
    private readonly HttpClient _client;

    public UserIntegrationTests(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Should_Sync_User_With_Identity_Service()
    {
        // Arrange
        var userDto = new UserCreateDto
        {
            UserName = "test.user",
            Email = "test.user@cmibills.ma",
            FirstName = "Test",
            LastName = "User"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/administration/users", userDto);

        // Assert
        response.EnsureSuccessStatusCode();
        
        var createdUser = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(createdUser);
        Assert.Equal("test.user", createdUser.UserName);
        
        // Vérifier que l'utilisateur a été synchronisé avec Identity Service
        var identityService = _factory.Services.GetRequiredService<MockIdentityService>();
        var syncedUser = await identityService.GetUserAsync(createdUser.Id);
        Assert.NotNull(syncedUser);
    }
}
```

### **Mock des Services Externes**
```csharp
public class MockIdentityService : IIdentityService
{
    private readonly Dictionary<Guid, UserSyncDto> _users = new();

    public Task<UserSyncDto> GetUserAsync(Guid userId)
    {
        if (_users.TryGetValue(userId, out var user))
        {
            return Task.FromResult(user);
        }
        
        throw new NotFoundException("User not found");
    }

    public Task<UserSyncDto> CreateUserAsync(UserSyncDto user)
    {
        user.Id = Guid.NewGuid();
        _users[user.Id] = user;
        return Task.FromResult(user);
    }
}
```

## 🚀 Déploiement et Configuration

### **Variables d'Environnement**
```bash
# Service URLs
IDENTITY_SERVICE_URL=http://identity-service:44341
PAYMENT_SERVICE_URL=http://payment-service:44342
REPORTING_SERVICE_URL=http://reporting-service:44343

# External Services
KEYCLOAK_AUTHORITY=https://keycloak.cmibills.ma/auth/realms/cmibills
ELASTICSEARCH_URL=http://elasticsearch:9200
POSTGRESQL_CONNECTION_STRING=Host=postgresql;Port=5432;Database=cmibills_admin
REDIS_CONNECTION_STRING=redis:6379

# Security
JWT_AUDIENCE=administration-service
SALESFORCE_ACCESS_TOKEN=your_salesforce_token
```

### **Configuration Docker Compose**
```yaml
version: '3.8'
services:
  administration-service:
    image: cmibills/administration-service:latest
    ports:
      - "44340:44340"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - IDENTITY_SERVICE_URL=http://identity-service:44341
      - KEYCLOAK_AUTHORITY=https://keycloak.cmibills.ma/auth/realms/cmibills
    depends_on:
      - identity-service
      - postgresql
      - redis

  identity-service:
    image: cmibills/identity-service:latest
    ports:
      - "44341:44341"

  postgresql:
    image: postgres:15
    environment:
      - POSTGRES_DB=cmibills_admin
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=password

  redis:
    image: redis:7-alpine
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🔗 Intégrations supportées** : Identity, Payment, Reporting, Keycloak, Salesforce  
**👥 Public cible** : Développeurs, Architectes d'intégration
