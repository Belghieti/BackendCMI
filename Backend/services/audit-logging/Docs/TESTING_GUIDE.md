# 🧪 Guide de Tests - Audit Logging Service

## 🎯 Stratégie de Tests

### **Types de Tests**
1. **Tests Unitaires** : Composants individuels (Services, Repositories, Domain)
2. **Tests d'Intégration** : Endpoints API complets avec base de données
3. **Tests de Performance** : Charge et stress sur les opérations critiques
4. **Tests de Sécurité** : Authentification, autorisation, validation des données

### **Exemple de Test Unitaires**
```csharp
[Test]
public void Should_Create_AuditLog_When_ValidDataProvided()
{
    // Arrange
    var auditLog = new AuditLog(
        "user123", 
        "John Doe", 
        "Create", 
        "User", 
        "entity123", 
        DateTime.UtcNow, 
        150);

    // Act
    auditLog.SetHttpContext("POST", "/api/users", 200);
    auditLog.AddExtraProperty("oldValues", new { name = "Old Name" });
    auditLog.AddExtraProperty("newValues", new { name = "New Name" });

    // Assert
    Assert.That(auditLog.HttpMethod, Is.EqualTo("POST"));
    Assert.That(auditLog.HttpStatusCode, Is.EqualTo(200));
    Assert.That(auditLog.ExtraProperties.Count, Is.EqualTo(2));
}
```

## 🔧 Configuration des Tests

### **Tests d'Intégration avec WebApplicationFactory**
```csharp
public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remplacer la base de données par une base de test
            services.RemoveAll<DbContextOptions<AuditLoggingServiceDbContext>>();
            services.AddDbContext<AuditLoggingServiceDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDb");
            });

            // Remplacer les services externes par des mocks
            services.AddScoped<IElasticsearchService, MockElasticsearchService>();
        });
    }
}
```

### **Tests de Performance**
```csharp
[Test]
public async Task Should_Handle_Concurrent_AuditLog_Creation()
{
    // Arrange
    var tasks = new List<Task>();
    var auditLogs = new List<AuditLogDto>();

    // Act - Créer 1000 logs en parallèle
    for (int i = 0; i < 1000; i++)
    {
        tasks.Add(Task.Run(async () =>
        {
            var auditLog = new AuditLogCreateDto
            {
                UserId = $"user{i}",
                Action = "Test",
                EntityType = "TestEntity",
                EntityId = $"entity{i}",
                ExecutionTime = DateTime.UtcNow
            };
            
            var response = await _client.PostAsJsonAsync("/api/audit-logging/audit-logs", auditLog);
            response.EnsureSuccessStatusCode();
        }));
    }

    await Task.WhenAll(tasks);

    // Assert - Vérifier que tous les logs ont été créés
    var countResponse = await _client.GetAsync("/api/audit-logging/audit-logs?pageSize=1");
    var result = await countResponse.Content.ReadFromJsonAsync<PagedResultDto<AuditLogDto>>();
    Assert.That(result.TotalCount, Is.GreaterThanOrEqualTo(1000));
}
```

## 📊 Tests de Charge

### **Configuration JMeter**
```xml
<?xml version="1.0" encoding="UTF-8"?>
<jmeterTestPlan version="1.2">
  <hashTree>
    <TestPlan testname="Audit Logging Load Test">
      <elementProp name="TestPlan.arguments" elementType="Arguments" guiclass="ArgumentsPanel">
        <collectionProp name="Arguments.arguments"/>
      </elementProp>
      <stringProp name="TestPlan.user_define_classpath"></stringProp>
      <boolProp name="TestPlan.functional_mode">false</boolProp>
      <boolProp name="TestPlan.tearDown_on_shutdown">true</boolProp>
      <boolProp name="TestPlan.serialize_threadgroups">false</boolProp>
      <elementProp name="TestPlan.arguments" elementType="Arguments" guiclass="ArgumentsPanel">
        <collectionProp name="Arguments.arguments"/>
      </elementProp>
      <stringProp name="TestPlan.user_define_classpath"></stringProp>
    </TestPlan>
  </hashTree>
</jmeterTestPlan>
```

### **Scénarios de Test**
1. **Création de logs** : 1000 req/s pendant 5 minutes
2. **Recherche de logs** : 500 req/s pendant 10 minutes
3. **Export de logs** : 50 req/s pendant 15 minutes
4. **Statistiques** : 200 req/s pendant 20 minutes

## 🔐 Tests de Sécurité

### **Tests d'Authentification**
```csharp
[Test]
public async Task Should_Return_401_When_No_Token_Provided()
{
    // Act
    var response = await _client.GetAsync("/api/audit-logging/audit-logs");

    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
}

[Test]
public async Task Should_Return_403_When_Invalid_Permissions()
{
    // Arrange
    var token = await GetTokenWithLimitedPermissions();
    _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    // Act
    var response = await _client.PostAsJsonAsync("/api/audit-logging/audit-logs", new AuditLogCreateDto());

    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
}
```

### **Tests de Validation des Données**
```csharp
[Test]
public async Task Should_Return_400_When_Invalid_Data_Provided()
{
    // Arrange
    var invalidAuditLog = new AuditLogCreateDto
    {
        UserId = "", // Invalid: empty string
        Action = null, // Invalid: null value
        EntityType = "A".PadRight(200, 'A') // Invalid: too long
    };

    // Act
    var response = await _client.PostAsJsonAsync("/api/audit-logging/audit-logs", invalidAuditLog);

    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    
    var errorContent = await response.Content.ReadAsStringAsync();
    Assert.That(errorContent, Does.Contain("UserId"));
    Assert.That(errorContent, Does.Contain("Action"));
    Assert.That(errorContent, Does.Contain("EntityType"));
}
```

## 🧪 Tests d'Intégration

### **Tests avec Base de Données**
```csharp
[Test]
public async Task Should_Create_And_Retrieve_AuditLog()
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
    var createResponse = await _client.PostAsJsonAsync("/api/audit-logging/audit-logs", auditLogDto);
    createResponse.EnsureSuccessStatusCode();
    
    var createdAuditLog = await createResponse.Content.ReadFromJsonAsync<AuditLogDto>();
    
    var getResponse = await _client.GetAsync($"/api/audit-logging/audit-logs/{createdAuditLog.Id}");
    getResponse.EnsureSuccessStatusCode();
    
    var retrievedAuditLog = await getResponse.Content.ReadFromJsonAsync<AuditLogDto>();

    // Assert
    Assert.That(retrievedAuditLog.Id, Is.EqualTo(createdAuditLog.Id));
    Assert.That(retrievedAuditLog.UserId, Is.EqualTo("test.user"));
    Assert.That(retrievedAuditLog.Action, Is.EqualTo("Create"));
}
```

### **Tests avec Services Externes**
```csharp
[Test]
public async Task Should_Sync_With_Elasticsearch_When_AuditLog_Created()
{
    // Arrange
    var mockElasticsearchService = _factory.Services.GetRequiredService<MockElasticsearchService>();
    var auditLogDto = new AuditLogCreateDto { /* ... */ };

    // Act
    var response = await _client.PostAsJsonAsync("/api/audit-logging/audit-logs", auditLogDto);
    response.EnsureSuccessStatusCode();
    
    var createdAuditLog = await response.Content.ReadFromJsonAsync<AuditLogDto>();
    
    // Attendre la synchronisation
    await Task.Delay(1000);

    // Assert
    var indexedLog = await mockElasticsearchService.GetAuditLogAsync(createdAuditLog.Id);
    Assert.That(indexedLog, Is.Not.Null);
    Assert.That(indexedLog.Id, Is.EqualTo(createdAuditLog.Id));
}
```

## 📈 Métriques de Test

### **Indicateurs de Performance**
- **Temps de réponse** : < 100ms pour 95% des requêtes
- **Débit** : > 1000 req/s pour la création de logs
- **Disponibilité** : > 99.9% pendant les tests de charge
- **Taux d'erreur** : < 0.1% pendant les tests normaux

### **Métriques de Qualité**
- **Couverture de code** : > 90%
- **Tests unitaires** : > 80% du code
- **Tests d'intégration** : 100% des endpoints API
- **Tests de sécurité** : 100% des scénarios critiques

## 🚀 Exécution des Tests

### **Commandes de Test**
```bash
# Tests unitaires
dotnet test --filter "Category=Unit"

# Tests d'intégration
dotnet test --filter "Category=Integration"

# Tests de performance
dotnet test --filter "Category=Performance"

# Tous les tests
dotnet test

# Avec couverture de code
dotnet test --collect:"XPlat Code Coverage"
```

### **Configuration CI/CD**
```yaml
name: Tests
on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v2
    - name: Setup .NET
      uses: actions/setup-dotnet@v1
      with:
        dotnet-version: '9.0.x'
    - name: Restore dependencies
      run: dotnet restore
    - name: Build
      run: dotnet build --no-restore
    - name: Test
      run: dotnet test --no-build --verbosity normal --collect:"XPlat Code Coverage"
    - name: Upload coverage
      uses: codecov/codecov-action@v1
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🧪 Couverture de tests** : 90%+  
**👥 Public cible** : QA, Développeurs
