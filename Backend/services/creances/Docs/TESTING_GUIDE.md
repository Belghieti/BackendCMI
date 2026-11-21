# 🧪 Guide de Tests - Créances Service

## 🎯 Stratégie de Tests

### **Types de Tests**
1. **Tests Unitaires** : Composants individuels (Services, Repositories, Domain)
2. **Tests d'Intégration** : Endpoints API complets avec base de données
3. **Tests de Performance** : Charge et stress sur les opérations critiques
4. **Tests de Sécurité** : Authentification, autorisation, validation des données

### **Exemple de Test Unitaires**
```csharp
[Test]
public void Should_Create_Bill_When_ValidDataProvided()
{
    // Arrange
    var bill = new Bill(
        Guid.NewGuid(),
        Guid.NewGuid(),
        "CRE-2025-001",
        "EXT-REF-001",
        "Test Bill",
        "Test Description",
        "Test",
        "MAD",
        "Normal",
        "Active",
        "FT-001",
        DateTime.UtcNow,
        true,
        "Test notes"
    );

    // Act
    bill.UpdateStatus("Paid");
    bill.Deactivate();

    // Assert
    Assert.That(bill.Status, Is.EqualTo("Paid"));
    Assert.That(bill.IsActive, Is.False);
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
            services.RemoveAll<DbContextOptions<CreancesDbContext>>();
            services.AddDbContext<CreancesDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDb");
            });

            // Remplacer les services externes par des mocks
            services.AddScoped<IFatouratiSyncService, MockFatouratiSyncService>();
        });
    }
}
```

### **Tests de Performance**
```csharp
[Test]
public async Task Should_Handle_Concurrent_Bill_Creation()
{
    // Arrange
    var tasks = new List<Task>();
    var bills = new List<BillCreateDto>();

    // Act - Créer 500 bills en parallèle
    for (int i = 0; i < 500; i++)
    {
        tasks.Add(Task.Run(async () =>
        {
            var bill = new BillCreateDto
            {
                BillerId = Guid.NewGuid(),
                Reference = $"CRE-2025-{i:D3}",
                ExternalReference = $"EXT-REF-{i:D3}",
                Name = $"Test Bill {i}",
                Description = "Test Description",
                Category = "Test",
                Currency = "MAD",
                Priority = "Normal",
                Status = "Active",
                FtouratiId = $"FT-{i:D3}",
                SyncDate = DateTime.UtcNow,
                IsActive = true,
                Notes = "Test notes"
            };
            
            var response = await _client.PostAsJsonAsync("/api/creances/bills", bill);
            response.EnsureSuccessStatusCode();
        }));
    }

    await Task.WhenAll(tasks);

    // Assert - Vérifier que tous les bills ont été créés
    var countResponse = await _client.GetAsync("/api/creances/bills?pageSize=1");
    var result = await countResponse.Content.ReadFromJsonAsync<PagedResultDto<BillDto>>();
    Assert.That(result.TotalCount, Is.GreaterThanOrEqualTo(500));
}
```

## 📊 Tests de Charge

### **Configuration JMeter**
```xml
<?xml version="1.0" encoding="UTF-8"?>
<jmeterTestPlan version="1.2">
  <hashTree>
    <TestPlan testname="Creances Load Test">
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
1. **Création de bills** : 500 req/s pendant 5 minutes
2. **Consultation de bills** : 300 req/s pendant 10 minutes
3. **Synchronisation Fatourati** : 100 req/s pendant 15 minutes
4. **Export de bills** : 50 req/s pendant 20 minutes

## 🔐 Tests de Sécurité

### **Tests d'Authentification**
```csharp
[Test]
public async Task Should_Return_401_When_No_Token_Provided()
{
    // Act
    var response = await _client.GetAsync("/api/creances/bills");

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
    var response = await _client.PostAsJsonAsync("/api/creances/bills", new BillCreateDto());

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
    var invalidBill = new BillCreateDto
    {
        BillerId = Guid.Empty, // Invalid: empty GUID
        Reference = "", // Invalid: empty string
        Name = null, // Invalid: null value
        Category = "A".PadRight(200, 'A') // Invalid: too long
    };

    // Act
    var response = await _client.PostAsJsonAsync("/api/creances/bills", invalidBill);

    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    
    var errorContent = await response.Content.ReadAsStringAsync();
    Assert.That(errorContent, Does.Contain("BillerId"));
    Assert.That(errorContent, Does.Contain("Reference"));
    Assert.That(errorContent, Does.Contain("Name"));
    Assert.That(errorContent, Does.Contain("Category"));
}
```

## 🧪 Tests d'Intégration

### **Tests avec Base de Données**
```csharp
[Test]
public async Task Should_Create_And_Retrieve_Bill()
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
    var createResponse = await _client.PostAsJsonAsync("/api/creances/bills", billDto);
    createResponse.EnsureSuccessStatusCode();
    
    var createdBill = await createResponse.Content.ReadFromJsonAsync<BillDto>();
    
    var getResponse = await _client.GetAsync($"/api/creances/bills/{createdBill.Id}");
    getResponse.EnsureSuccessStatusCode();
    
    var retrievedBill = await getResponse.Content.ReadFromJsonAsync<BillDto>();

    // Assert
    Assert.That(retrievedBill.Id, Is.EqualTo(createdBill.Id));
    Assert.That(retrievedBill.Reference, Is.EqualTo("CRE-2025-001"));
    Assert.That(retrievedBill.Name, Is.EqualTo("Test Bill"));
}
```

### **Tests avec Services Externes**
```csharp
[Test]
public async Task Should_Sync_With_Fatourati_When_Bill_Created()
{
    // Arrange
    var mockFatouratiService = _factory.Services.GetRequiredService<MockFatouratiSyncService>();
    var billDto = new BillCreateDto { /* ... */ };

    // Act
    var response = await _client.PostAsJsonAsync("/api/creances/bills", billDto);
    response.EnsureSuccessStatusCode();
    
    var createdBill = await response.Content.ReadFromJsonAsync<BillDto>();
    
    // Attendre la synchronisation
    await Task.Delay(1000);

    // Assert
    var syncedBill = await mockFatouratiService.GetSyncedBillAsync(createdBill.Id);
    Assert.That(syncedBill, Is.Not.Null);
    Assert.That(syncedBill.Id, Is.EqualTo(createdBill.Id));
}
```

## 📈 Métriques de Test

### **Indicateurs de Performance**
- **Temps de réponse API** : < 100ms pour 95% des requêtes
- **Débit** : > 500 req/s pour la création de bills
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
