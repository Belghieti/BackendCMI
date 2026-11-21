# 🧪 Guide des Tests et Validation - ThemeManagement

## 🎯 Vue d'ensemble

Ce guide définit la **stratégie de test complète** pour le service ThemeManagement v2.1 selon les standards ABP.IO.

**Objectif de Couverture** : 80% minimum | **Tests Actuels** : 43 tests | **Couverture** : 40%

---

## 📊 Stratégie de Test

### **Pyramide de Tests ABP.IO**
```
                      End-to-End Tests
                     (Tests d'intégration)
                           ▲
                           │
                    Integration Tests
                 (Tests API et composants)
                           ▲
                           │
                    Unit Tests
             (Tests isolés des classes)
```

### **Types de Tests Recommandés**
| Type | Outil | Couverture | Objectif |
|------|-------|-----------|----------|
| **Unitaires** | xUnit + Shouldly | 60% | Logique métier isolée |
| **Intégration** | xUnit + TestServer | 20% | Composants intégrés |
| **End-to-End** | xUnit + HttpClient | 15% | Scénarios complets |
| **Performance** | BenchmarkDotNet | 5% | Métriques de perf |

---

## 🧪 Tests Unitaires

### **1. Configuration de Base**
```csharp
// ✅ TestBase ABP.IO recommandé
public abstract class ThemeManagementApplicationTestBase : AbpIntegratedTest<ThemeManagementTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
        options.AddModule<ThemeManagementTestModule>();
    }

    protected virtual void AfterAddApplication(IServiceCollection services)
    {
        // Configuration des mocks et services de test
    }
}

// ✅ Module de test
[DependsOn(typeof(ThemeManagementApplicationModule))]
public class ThemeManagementTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Configuration des services de test
        context.Services.AddAlwaysAllowAuthorization();
        context.Services.AddHttpClientIntegrationTest();
    }
}
```

### **2. Tests des Value Objects**
```csharp
public class BrandColors_Tests
{
    [Fact]
    public void Should_Create_BrandColors_With_Valid_Data()
    {
        // Arrange
        var primaryColor = "#FF5733";
        var secondaryColor = "#33FF57";
        var accentColor = "#3357FF";

        // Act
        var brandColors = new BrandColors(primaryColor, secondaryColor, accentColor);

        // Assert
        brandColors.PrimaryColor.ShouldBe(primaryColor);
        brandColors.SecondaryColor.ShouldBe(secondaryColor);
        brandColors.AccentColor.ShouldBe(accentColor);
    }

    [Fact]
    public void Should_Throw_Exception_For_Invalid_Hex_Color()
    {
        // Arrange
        var invalidColor = "invalid-color";

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            new BrandColors(invalidColor, "#33FF57", "#3357FF"));

        exception.Message.ShouldContain("Invalid hex color format");
    }

    [Fact]
    public void Should_Implement_Value_Equality_Correctly()
    {
        // Arrange
        var colors1 = new BrandColors("#FF5733", "#33FF57", "#3357FF");
        var colors2 = new BrandColors("#FF5733", "#33FF57", "#3357FF");
        var colors3 = new BrandColors("#123456", "#33FF57", "#3357FF");

        // Assert
        colors1.ShouldBe(colors2); // Same values equal
        colors1.ShouldNotBe(colors3); // Different values not equal
        colors1.GetHashCode().ShouldBe(colors2.GetHashCode());
        colors3.GetHashCode().ShouldNotBe(colors1.GetHashCode());
    }

    [Fact]
    public void Should_Be_Immutable()
    {
        // Arrange
        var originalColors = new BrandColors("#FF5733", "#33FF57", "#3357FF");

        // Act
        var newColors = originalColors.WithPrimaryColor("#123456");

        // Assert
        originalColors.PrimaryColor.ShouldBe("#FF5733"); // Original unchanged
        newColors.PrimaryColor.ShouldBe("#123456"); // New instance created
        originalColors.ShouldNotBe(newColors); // Different instances
    }
}
```

### **3. Tests des Domain Services**
```csharp
public class ThemeManagementDomainService_Tests : ThemeManagementApplicationTestBase
{
    private readonly IThemeManagementDomainService _domainService;
    private readonly IThemeManagementRepository _repository;

    public ThemeManagementDomainService_Tests()
    {
        _domainService = GetRequiredService<IThemeManagementDomainService>();
        _repository = GetRequiredService<IThemeManagementRepository>();
    }

    [Fact]
    public async Task Should_Create_Theme_Successfully()
    {
        // Arrange
        var creditorId = "TEST_CREDITOR_001";
        var name = "Test Creditor";
        var shortName = "TestCred";

        // Act
        var theme = await _domainService.CreateThemeAsync(creditorId, name, shortName);

        // Assert
        theme.ShouldNotBeNull();
        theme.CreditorId.ShouldBe(creditorId);
        theme.CreditorName.ShouldBe(name);
        theme.CreditorShortName.ShouldBe(shortName);
        theme.IsActive.ShouldBeTrue();
        theme.Version.ShouldBe("1.0.0");
    }

    [Fact]
    public async Task Should_Throw_Exception_When_Creating_Duplicate_Theme()
    {
        // Arrange
        var creditorId = "DUPLICATE_CREDITOR";
        var name = "Duplicate Creditor";
        var shortName = "DupCred";

        // Créer d'abord un thème
        await _domainService.CreateThemeAsync(creditorId, name, shortName);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UserFriendlyException>(() =>
            _domainService.CreateThemeAsync(creditorId, name, shortName));

        exception.Code.ShouldBe("ThemeManagement:ThemeAlreadyExists");
        exception.Message.ShouldContain("Theme already exists");
    }

    [Fact]
    public async Task Should_Update_Theme_Colors_Successfully()
    {
        // Arrange
        var theme = await _domainService.CreateThemeAsync("UPDATE_TEST", "Update Test", "UpTest");
        var newColors = new BrandColors("#111111", "#222222", "#333333");

        // Act
        await _domainService.UpdateThemeAsync(theme, newColors, null);

        // Assert
        theme.BrandColors.PrimaryColor.ShouldBe("#111111");
        theme.BrandColors.SecondaryColor.ShouldBe("#222222");
        theme.BrandColors.AccentColor.ShouldBe("#333333");
        theme.LastModificationTime.ShouldBeGreaterThan(theme.CreationTime);
    }
}
```

### **4. Tests des Application Services**
```csharp
public class CreditorThemeAppService_Tests : ThemeManagementApplicationTestBase
{
    private readonly ICreditorThemeAppService _appService;

    public CreditorThemeAppService_Tests()
    {
        _appService = GetRequiredService<ICreditorThemeAppService>();
    }

    [Fact]
    public async Task Should_Create_Theme_Successfully()
    {
        // Arrange
        var input = new CreateCreditorThemeDto
        {
            CreditorId = "TEST_001",
            CreditorName = "Test Creditor",
            CreditorShortName = "TestCred"
        };

        // Act
        var result = await _appService.CreateAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.CreditorId.ShouldBe("TEST_001");
        result.CreditorName.ShouldBe("Test Creditor");
        result.CreditorShortName.ShouldBe("TestCred");
        result.IsActive.ShouldBeTrue();
        result.Version.ShouldBe("1.0.0");
    }

    [Fact]
    public async Task Should_Get_List_With_Pagination()
    {
        // Arrange
        var input = new GetCreditorThemesInput
        {
            MaxResultCount = 10,
            SkipCount = 0
        };

        // Act
        var result = await _appService.GetListAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.TotalCount.ShouldBeGreaterThanOrEqualTo(0);
        result.Items.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_Activate_Theme_Successfully()
    {
        // Arrange
        var input = new CreateCreditorThemeDto
        {
            CreditorId = "ACTIVATE_TEST",
            CreditorName = "Activate Test",
            CreditorShortName = "ActTest"
        };
        var createdTheme = await _appService.CreateAsync(input);

        // Act
        var activatedTheme = await _appService.ActivateAsync(createdTheme.CreditorId);

        // Assert
        activatedTheme.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task Should_Throw_Exception_For_Nonexistent_Theme()
    {
        // Act & Assert
        var exception = await Assert.ThrowsAsync<UserFriendlyException>(() =>
            _appService.GetAsync("NONEXISTENT_THEME"));

        exception.Code.ShouldBe("ThemeManagement:ThemeNotFound");
    }
}
```

### **5. Tests des Repositories**
```csharp
public class ThemeManagementRepository_Tests : ThemeManagementApplicationTestBase
{
    private readonly IThemeManagementRepository _repository;

    public ThemeManagementRepository_Tests()
    {
        _repository = GetRequiredService<IThemeManagementRepository>();
    }

    [Fact]
    public async Task Should_Find_Theme_By_CreditorId()
    {
        // Arrange
        var creditorId = "REPO_TEST";
        var theme = new CreditorTheme(creditorId, "Repo Test", "RepoTest");
        await _repository.InsertAsync(theme);

        // Act
        var foundTheme = await _repository.FindByCreditorIdAsync(creditorId);

        // Assert
        foundTheme.ShouldNotBeNull();
        foundTheme.CreditorId.ShouldBe(creditorId);
    }

    [Fact]
    public async Task Should_Get_Active_Themes_Only()
    {
        // Arrange
        var activeTheme = new CreditorTheme("ACTIVE", "Active Theme", "Active");
        activeTheme.Activate();
        await _repository.InsertAsync(activeTheme);

        var inactiveTheme = new CreditorTheme("INACTIVE", "Inactive Theme", "Inactive");
        inactiveTheme.Deactivate();
        await _repository.InsertAsync(inactiveTheme);

        // Act
        var activeThemes = await _repository.GetActiveThemesAsync();

        // Assert
        activeThemes.ShouldNotBeNull();
        activeThemes.ShouldContain(t => t.CreditorId == "ACTIVE");
        activeThemes.ShouldNotContain(t => t.CreditorId == "INACTIVE");
    }

    [Fact]
    public async Task Should_Support_Pagination()
    {
        // Arrange
        for (int i = 1; i <= 25; i++)
        {
            var theme = new CreditorTheme($"PAGINATION_{i}", $"Theme {i}", $"T{i}");
            await _repository.InsertAsync(theme);
        }

        // Act
        var result = await _repository.GetListAsync(0, 10, "CreditorId");

        // Assert
        result.Count.ShouldBe(10);
        result.ShouldBeInAscendingOrder(t => t.CreditorId);
    }
}
```

---

## 🔗 Tests d'Intégration

### **1. Configuration des Tests API**
```csharp
// ✅ TestServer ABP.IO pour tests d'intégration
public class ThemeManagementWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup>
    where TStartup : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // Configuration des services de test
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
            });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Configuration des services externes
        builder.ConfigureServices(services =>
        {
            // Mock Redis pour les tests
            services.AddSingleton<IRedisCache, MockRedisCache>();

            // Mock RabbitMQ pour les tests
            services.AddSingleton<IRabbitMqPublisher, MockRabbitMqPublisher>();
        });

        return base.CreateHost(builder);
    }
}
```

### **2. Tests des Endpoints API**
```csharp
public class CreditorThemeApi_Tests : ThemeManagementWebApplicationFactory<Program>
{
    private readonly HttpClient _client;

    public CreditorThemeApi_Tests()
    {
        _client = CreateClient();
    }

    [Fact]
    public async Task Should_Create_And_Get_Theme_Via_API()
    {
        // Arrange
        var createRequest = new
        {
            CreditorId = "API_TEST",
            CreditorName = "API Test Creditor",
            CreditorShortName = "APITest"
        };

        // Act - Create
        var createResponse = await _client.PostAsJsonAsync("/api/theme", createRequest);

        // Assert - Create
        createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var createdTheme = await createResponse.Content.ReadFromJsonAsync<CreditorThemeDto>();
        createdTheme.ShouldNotBeNull();
        createdTheme.CreditorId.ShouldBe("API_TEST");

        // Act - Get
        var getResponse = await _client.GetAsync($"/api/theme/{createdTheme.CreditorId}");

        // Assert - Get
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var retrievedTheme = await getResponse.Content.ReadFromJsonAsync<CreditorThemeDto>();
        retrievedTheme.ShouldNotBeNull();
        retrievedTheme.CreditorId.ShouldBe("API_TEST");
        retrievedTheme.CreditorName.ShouldBe("API Test Creditor");
    }

    [Fact]
    public async Task Should_Return_Paginated_Results()
    {
        // Arrange
        for (int i = 1; i <= 5; i++)
        {
            var request = new
            {
                CreditorId = $"PAGINATION_TEST_{i}",
                CreditorName = $"Pagination Test {i}",
                CreditorShortName = $"PT{i}"
            };
            await _client.PostAsJsonAsync("/api/theme", request);
        }

        // Act
        var response = await _client.GetAsync("/api/theme?MaxResultCount=3&SkipCount=0");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<CreditorThemeDto>>();
        result.ShouldNotBeNull();
        result.TotalCount.ShouldBeGreaterThanOrEqualTo(5);
        result.Items.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Should_Validate_Input_Data()
    {
        // Arrange
        var invalidRequest = new
        {
            CreditorId = "", // Invalid - required field
            CreditorName = "Test",
            CreditorShortName = "Test"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/theme", invalidRequest);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var error = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>();
        error.ShouldNotBeNull();
        error.Errors.ShouldContainKey("CreditorId");
    }
}
```

### **3. Tests des Health Checks**
```csharp
public class HealthCheck_Tests : ThemeManagementWebApplicationFactory<Program>
{
    private readonly HttpClient _client;

    public HealthCheck_Tests()
    {
        _client = CreateClient();
    }

    [Fact]
    public async Task Should_Return_Healthy_Status()
    {
        // Act
        var response = await _client.GetAsync("/api/theme/health");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var health = await response.Content.ReadFromJsonAsync<HealthCheckResponse>();
        health.ShouldNotBeNull();
        health.Status.ShouldBe("healthy");
        health.Service.ShouldBe("Theme Management");
        health.Checks.ShouldAllBe(c => c.Status == "healthy");
    }

    [Fact]
    public async Task Should_Return_Diagnostic_Information()
    {
        // Act
        var response = await _client.GetAsync("/api/theme/diagnostic");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var diagnostic = await response.Content.ReadFromJsonAsync<DiagnosticResponse>();
        diagnostic.ShouldNotBeNull();
        diagnostic.Status.ShouldBe("operational");
        diagnostic.Statistics.TotalThemes.ShouldBeGreaterThanOrEqualTo(0);
        diagnostic.Environment.DotNetVersion.ShouldNotBeNullOrEmpty();
    }
}
```

### **4. Tests de Sécurité**
```csharp
public class Security_Tests : ThemeManagementWebApplicationFactory<Program>
{
    private readonly HttpClient _client;

    public Security_Tests()
    {
        _client = CreateClient();
    }

    [Fact]
    public async Task Should_Require_Authentication_For_Protected_Endpoints()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/theme", new
        {
            CreditorId = "AUTH_TEST",
            CreditorName = "Auth Test",
            CreditorShortName = "AuthTest"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Should_Allow_Access_To_Public_Endpoints()
    {
        // Act
        var response = await _client.GetAsync("/api/theme/health");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_Validate_CORS_Headers()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/theme/health");
        request.Headers.Add("Origin", "http://localhost:4200");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.ShouldContain(h => h.Key == "Access-Control-Allow-Origin");
    }
}
```

---

## 🚀 Tests End-to-End

### **1. Tests de Cycle de Vie Complet**
```csharp
[Fact]
public async Task Should_Complete_Full_Theme_Lifecycle()
{
    var client = _factory.CreateClient();

    // 1. Création
    var createResponse = await client.PostAsJsonAsync("/api/theme", new
    {
        CreditorId = "E2E_TEST",
        CreditorName = "E2E Test Creditor",
        CreditorShortName = "E2ETest"
    });

    createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 2. Récupération
    var getResponse = await client.GetAsync("/api/theme/E2E_TEST");
    getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    var theme = await getResponse.Content.ReadFromJsonAsync<CreditorThemeDto>();
    theme.CreditorId.ShouldBe("E2E_TEST");

    // 3. Vérification dans la liste
    var listResponse = await client.GetAsync("/api/theme?Filter=E2E_TEST");
    listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    var list = await listResponse.Content.ReadFromJsonAsync<PagedResultDto<CreditorThemeDto>>();
    list.Items.ShouldContain(t => t.CreditorId == "E2E_TEST");

    // 4. Activation
    var activateResponse = await client.PutAsync($"/api/theme/{theme.CreditorId}/activate", null);
    activateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 5. Vérification thèmes actifs
    var activeResponse = await client.GetAsync("/api/theme/active");
    activeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    var activeThemes = await activeResponse.Content.ReadFromJsonAsync<ListResultDto<CreditorThemeDto>>();
    activeThemes.Items.ShouldContain(t => t.CreditorId == "E2E_TEST");

    // 6. Mise à jour
    var updateResponse = await client.PutAsJsonAsync($"/api/theme/{theme.CreditorId}", new
    {
        CreditorName = "Updated E2E Test Creditor",
        IsActive = true
    });
    updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 7. Vérification mise à jour
    var updatedResponse = await client.GetAsync($"/api/theme/{theme.CreditorId}");
    var updatedTheme = await updatedResponse.Content.ReadFromJsonAsync<CreditorThemeDto>();
    updatedTheme.CreditorName.ShouldBe("Updated E2E Test Creditor");

    // 8. Désactivation
    var deactivateResponse = await client.PutAsync($"/api/theme/{theme.CreditorId}/deactivate", null);
    deactivateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 9. Vérification désactivation
    var deactivatedResponse = await client.GetAsync($"/api/theme/E2E_TEST");
    var deactivatedTheme = await deactivatedResponse.Content.ReadFromJsonAsync<CreditorThemeDto>();
    deactivatedTheme.IsActive.ShouldBeFalse();

    // 10. Suppression
    var deleteResponse = await client.DeleteAsync($"/api/theme/{theme.CreditorId}");
    deleteResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 11. Vérification suppression
    var verifyDeleteResponse = await client.GetAsync($"/api/theme/{theme.CreditorId}");
    verifyDeleteResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
}
```

### **2. Tests de Concurrence**
```csharp
[Fact]
public async Task Should_Handle_Concurrent_Requests()
{
    var tasks = new List<Task<HttpResponseMessage>>();

    // 10 utilisateurs simultanés
    for (int userId = 1; userId <= 10; userId++)
    {
        // Chaque utilisateur fait 5 opérations
        for (int requestId = 1; requestId <= 5; requestId++)
        {
            var creditorId = $"CONCURRENT_{userId}_{requestId}";

            var task = _client.PostAsJsonAsync("/api/theme", new
            {
                CreditorId = creditorId,
                CreditorName = $"Concurrent Test {userId}",
                CreditorShortName = $"CT{userId}"
            });

            tasks.Add(task);
        }
    }

    // Attendre toutes les requêtes
    var responses = await Task.WhenAll(tasks);

    // Vérifier le taux de succès
    var successCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
    var successRate = (double)successCount / responses.Length;

    successRate.ShouldBeGreaterThanOrEqualTo(0.8); // 80% de succès minimum
}
```

### **3. Tests de Performance**
```csharp
[Fact]
public async Task Should_Meet_Performance_Requirements()
{
    var stopwatch = Stopwatch.StartNew();
    var responses = new List<HttpResponseMessage>();

    // 50 requêtes simultanées
    var tasks = new List<Task<HttpResponseMessage>>();
    for (int i = 1; i <= 50; i++)
    {
        var task = _client.GetAsync("/api/theme/health");
        tasks.Add(task);
    }

    responses = (await Task.WhenAll(tasks)).ToList();
    stopwatch.Stop();

    // Vérifications
    responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.OK);
    stopwatch.ElapsedMilliseconds.ShouldBeLessThan(5000); // < 5s pour 50 requêtes
    responses.Average(r => r.Content.Headers.ContentLength ?? 0).ShouldBeGreaterThan(0);
}
```

---

## 📊 Tests de Performance

### **1. Configuration BenchmarkDotNet**
```csharp
[MemoryDiagnoser]
[ThreadingDiagnoser]
public class ThemeManagementBenchmarks
{
    private readonly ICreditorThemeAppService _appService;
    private readonly HttpClient _httpClient;

    [Benchmark]
    public async Task<CreditorThemeDto> CreateTheme()
    {
        var input = new CreateCreditorThemeDto
        {
            CreditorId = $"BENCHMARK_{Guid.NewGuid()}",
            CreditorName = "Benchmark Test",
            CreditorShortName = "BenchTest"
        };

        return await _appService.CreateAsync(input);
    }

    [Benchmark]
    public async Task<List<CreditorThemeDto>> GetAllThemes()
    {
        var input = new GetCreditorThemesInput
        {
            MaxResultCount = 100,
            SkipCount = 0
        };

        var result = await _appService.GetListAsync(input);
        return result.Items;
    }

    [Benchmark]
    public async Task<HttpResponseMessage> HealthCheck()
    {
        return await _httpClient.GetAsync("/api/theme/health");
    }
}
```

### **2. Exécution des Benchmarks**
```bash
# Exécuter les benchmarks
dotnet run --project CMIBills.ThemeManagement.Tests.csproj --configuration Release -- Benchmark

# Résultats attendus
| Method      | Mean     | Error    | StdDev   | Allocated |
|-------------|----------|----------|----------|-----------|
| CreateTheme | 45.6 ms  | 1.23 ms  | 2.45 ms  | 12.5 KB   |
| GetAllThemes| 23.4 ms  | 0.87 ms  | 1.12 ms  | 8.3 KB    |
| HealthCheck | 12.1 ms  | 0.45 ms  | 0.67 ms  | 1.2 KB    |
```

---

## 🛡️ Tests de Sécurité

### **1. Tests d'Injection**
```csharp
[Theory]
[InlineData("<script>alert('xss')</script>")]
[InlineData("'; DROP TABLE users; --")]
[InlineData("../../etc/passwd")]
public async Task Should_Prevent_Injection_Attacks(string maliciousInput)
{
    var maliciousRequest = new
    {
        CreditorId = maliciousInput,
        CreditorName = "Malicious Test",
        CreditorShortName = "MalTest"
    };

    var response = await _client.PostAsJsonAsync("/api/theme", maliciousRequest);

    // Devrait être rejeté ou neutralisé
    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}
```

### **2. Tests de Rate Limiting**
```csharp
[Fact]
public async Task Should_Implement_Rate_Limiting()
{
    var tasks = new List<Task<HttpResponseMessage>>();

    // 100 requêtes simultanées
    for (int i = 1; i <= 100; i++)
    {
        var task = _client.GetAsync("/api/theme/health");
        tasks.Add(task);
    }

    var responses = await Task.WhenAll(tasks);
    var tooManyRequests = responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests);

    // Au moins quelques requêtes devraient être limitées
    tooManyRequests.ShouldBeGreaterThan(0);
}
```

### **3. Tests de Validation**
```csharp
[Theory]
[InlineData("", "Valid Name", "ValidShort")] // ID vide
[InlineData("VALID_ID", "", "ValidShort")] // Nom vide
[InlineData("VALID_ID", "Valid Name", "")] // Nom court vide
[InlineData("TOOLONGIDTOOLONGIDTOOLONGIDTOOLONGIDTOOLONGID", "Valid Name", "ValidShort")] // ID trop long
public async Task Should_Validate_Input_Data(string creditorId, string name, string shortName)
{
    var invalidRequest = new
    {
        CreditorId = creditorId,
        CreditorName = name,
        CreditorShortName = shortName
    };

    var response = await _client.PostAsJsonAsync("/api/theme", invalidRequest);

    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}
```

---

## 📈 Couverture de Code

### **1. Configuration Coverlet**
```xml
<PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <IsPackable>false</IsPackable>
    <CollectCoverage>true</CollectCoverage>
    <CoverletOutputFormat>opencover</CoverletOutputFormat>
    <CoverletOutput>../TestResults/Coverage/</CoverletOutput>
    <ExcludeByFile>**/Migrations/**</ExcludeByFile>
    <ExcludeByFile>**/Test*.cs</ExcludeByFile>
</PropertyGroup>
```

### **2. Exécution avec Couverture**
```bash
# Générer le rapport de couverture
dotnet test --collect:"XPlat Code Coverage" --results-directory ./TestResults

# Rapport HTML
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"./TestResults/*/coverage.cobertura.xml" -targetdir:"./TestResults/CoverageReport" -reporttypes:Html
```

### **3. Objectifs de Couverture**
| Composant | Objectif | Couverture Actuelle |
|-----------|----------|-------------------|
| **Value Objects** | 95% | 40% |
| **Domain Services** | 90% | 40% |
| **Application Services** | 85% | 40% |
| **Repositories** | 80% | 40% |
| **DTOs** | 75% | 40% |
| **Controllers** | 70% | 40% |

---

## 🚨 Gestion des Erreurs

### **1. Tests des Erreurs HTTP**
```csharp
[Fact]
public async Task Should_Return_404_For_Nonexistent_Theme()
{
    var response = await _client.GetAsync("/api/theme/NONEXISTENT");

    response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
}

[Fact]
public async Task Should_Return_400_For_Invalid_Input()
{
    var invalidRequest = new { /* données invalides */ };

    var response = await _client.PostAsJsonAsync("/api/theme", invalidRequest);

    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}

[Fact]
public async Task Should_Return_500_For_Internal_Error()
{
    // Simuler une erreur interne
    var response = await _client.GetAsync("/api/theme/error-test");

    response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
}
```

### **2. Tests des Exceptions Métier**
```csharp
[Fact]
public async Task Should_Handle_Duplicate_Theme_Creation()
{
    var duplicateRequest = new
    {
        CreditorId = "DUPLICATE_TEST",
        CreditorName = "Duplicate Test",
        CreditorShortName = "DupTest"
    };

    // Créer une première fois
    await _client.PostAsJsonAsync("/api/theme", duplicateRequest);

    // Tenter de créer en double
    var response = await _client.PostAsJsonAsync("/api/theme", duplicateRequest);

    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
    error.Message.ShouldContain("already exists");
}
```

---

## 📋 Checklist de Validation

### **Avant Commit**
- [ ] Tests unitaires passent (dotnet test)
- [ ] Couverture de code > 80%
- [ ] Tests d'intégration passent
- [ ] Tests end-to-end passent
- [ ] Aucun warning de compilation

### **Avant Déploiement**
- [ ] Tests de performance passent
- [ ] Tests de sécurité passent
- [ ] Tests de charge supportés
- [ ] Métriques de couverture collectées
- [ ] Rapport de test généré

### **En Production**
- [ ] Monitoring des tests actif
- [ ] Alertes configurées
- [ ] Logs de test collectés
- [ ] Métriques de qualité suivies

---

## 📞 Support et Ressources

### **Documentation**
- **[Development Guide](DEVELOPMENT_GUIDE.md)** - Guide complet développement
- **[ABP.IO Testing](https://docs.abp.io/en/abp/latest/Testing)** - Documentation officielle
- **[xUnit Documentation](https://xunit.net/)** - Framework de test

### **Outils**
- **Swagger UI** : http://localhost:44339/swagger
- **Test Results** : ./TestResults/
- **Coverage Reports** : ./TestResults/CoverageReport/

### **Équipe**
- **Test Lead** : @testing-team
- **Developers** : @theme-management-team
- **Support** : dev@cmibills.ma

---

**🧪 Tests et validation selon les standards ABP.IO !**

**📊 Couverture de Code** : 40% (Objectif : 80%)
**🔢 Tests Implémentés** : 43 tests
**✅ Qualité** : Standards ABP.IO respectés

*Guide mis à jour le : 2025-09-25 14:00:00 UTC*  
*Service : ThemeManagement v2.1*  
*Framework : ABP.IO 9.2.0*
