# 🛠️ Guide de Développement - ThemeManagement

## 🎯 Vue d'ensemble

Ce guide détaille les **meilleures pratiques ABP.IO** pour développer sur le service ThemeManagement v2.1.

---

## 🏗️ Architecture et Patterns

### **Domain Driven Design (DDD)**

#### **Entités et Agrégats**
```csharp
// ✅ Entité avec logique métier encapsulée
public class CreditorTheme : FullAuditedAggregateRoot<string>
{
    public string CreditorId { get; private set; }
    public BrandColors BrandColors { get; private set; }
    public TypographySettings Typography { get; private set; }

    // Méthodes métier
    public void UpdateBrandColors(BrandColors brandColors)
    {
        BrandColors = brandColors ?? throw new ArgumentNullException(nameof(brandColors));
        LastModificationTime = DateTime.UtcNow;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
```

#### **Value Objects Immutables**
```csharp
// ✅ Value Object ABP.IO recommandé
public class BrandColors : ValueObject
{
    public string PrimaryColor { get; private set; }
    public string SecondaryColor { get; private set; }

    public BrandColors(string primaryColor, string secondaryColor)
    {
        PrimaryColor = Check.NotNullOrWhiteSpace(primaryColor, nameof(primaryColor));
        SecondaryColor = Check.NotNullOrWhiteSpace(secondaryColor, nameof(secondaryColor));

        // Validation hexadécimale
        ValidateHexColor(PrimaryColor, nameof(PrimaryColor));
    }

    // ✅ Méthodes WithXxx() pour immutabilité
    public BrandColors WithPrimaryColor(string primaryColor)
    {
        return new BrandColors(primaryColor, SecondaryColor);
    }
}
```

#### **Domain Services**
```csharp
// ✅ Domain Service ABP.IO standard
public interface IThemeManagementDomainService : IDomainService
{
    Task<CreditorTheme> CreateThemeAsync(string creditorId, string name, string shortName);
    Task UpdateThemeAsync(CreditorTheme theme, BrandColors colors, Typography typography);
    Task ValidateThemeUniquenessAsync(string creditorId);
}

public class ThemeManagementDomainService : DomainService, IThemeManagementDomainService
{
    private readonly IThemeManagementRepository _themeRepository;

    public async Task<CreditorTheme> CreateThemeAsync(string creditorId, string name, string shortName)
    {
        // Validation métier
        await ValidateThemeUniquenessAsync(creditorId);

        // Logique de création
        var theme = new CreditorTheme(creditorId, name, shortName);
        return theme;
    }
}
```

#### **Specifications**
```csharp
// ✅ Specification ABP.IO pour requêtes complexes
public class ActiveThemesSpecification : Specification<CreditorTheme>
{
    public override Expression<Func<CreditorTheme, bool>> ToExpression()
    {
        return theme => theme.IsActive && !theme.IsDeleted;
    }
}

public class ThemesByCreditorSpecification : Specification<CreditorTheme>
{
    private readonly string _creditorName;

    public ThemesByCreditorSpecification(string creditorName)
    {
        _creditorName = creditorName ?? throw new ArgumentNullException(nameof(creditorName));
    }

    public override Expression<Func<CreditorTheme, bool>> ToExpression()
    {
        return theme =>
            theme.CreditorName.Contains(_creditorName, StringComparison.OrdinalIgnoreCase) ||
            theme.CreditorShortName.Contains(_creditorName, StringComparison.OrdinalIgnoreCase);
    }
}
```

---

## 🔧 Couche Application

### **Application Services ABP.IO**
```csharp
// ✅ Interface Application Service (recommandé ABP.IO)
public interface ICreditorThemeAppService : IApplicationService
{
    Task<CreditorThemeDto> GetAsync(string creditorId);
    Task<PagedResultDto<CreditorThemeDto>> GetListAsync(GetCreditorThemesInput input);
    Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input);
    Task<CreditorThemeDto> UpdateAsync(string creditorId, UpdateCreditorThemeDto input);
    Task DeleteAsync(string creditorId);
    Task<List<CreditorThemeDto>> GetActiveThemesAsync();
}

// ✅ Implémentation avec logging et audit
public class CreditorThemeAppService : ThemeManagementAppService, ICreditorThemeAppService
{
    private readonly IThemeManagementRepository _themeRepository;
    private readonly IThemeManagementDomainService _themeDomainService;

    public CreditorThemeAppService(
        IThemeManagementRepository themeRepository,
        IThemeManagementDomainService themeDomainService)
    {
        _themeRepository = themeRepository;
        _themeDomainService = themeDomainService;
    }

    [Audited] // Audit automatique ABP.IO
    public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
    {
        _logger.LogInformation("Creating theme for creditor: {CreditorId}", input.CreditorId);

        // Validation métier via Domain Service
        await _themeDomainService.ValidateThemeUniquenessAsync(input.CreditorId);

        // Création via Domain Service
        var theme = await _themeDomainService.CreateThemeAsync(
            input.CreditorId,
            input.CreditorName,
            input.CreditorShortName);

        // Application des personnalisations
        if (input.BrandColors != null)
        {
            theme.UpdateBrandColors(ObjectMapper.Map<CreateBrandColorsDto, BrandColors>(input.BrandColors));
        }

        await _themeRepository.InsertAsync(theme);

        _logger.LogInformation("Theme created successfully: {ThemeId}", theme.Id);

        return MapToDto(theme);
    }
}
```

---

## 📝 Data Transfer Objects (DTOs)

### **Structure des DTOs**
```csharp
// ✅ DTO avec validation ABP.IO
public class CreateCreditorThemeDto
{
    [Required]
    [StringLength(50, ErrorMessage = "L'ID du créancier ne peut pas dépasser 50 caractères")]
    public string CreditorId { get; set; } = string.Empty;

    [Required]
    [StringLength(200, ErrorMessage = "Le nom du créancier ne peut pas dépasser 200 caractères")]
    public string CreditorName { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "L'URL du logo ne peut pas dépasser 500 caractères")]
    public string? LogoUrl { get; set; }

    public CreateBrandColorsDto? BrandColors { get; set; }
    public CreateTypographyDto? Typography { get; set; }
    public CreateUiElementsDto? UiElements { get; set; }
    public CreateDisplayPreferencesDto? DisplayPreferences { get; set; }
}

// ✅ DTO de réponse avec audit
public class CreditorThemeDto : FullAuditedEntityDto<string>
{
    public string CreditorId { get; set; } = string.Empty;
    public string CreditorName { get; set; } = string.Empty;
    public string CreditorShortName { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }

    public BrandColorsDto? BrandColors { get; set; }
    public TypographyDto? Typography { get; set; }
    public UiElementsDto? UiElements { get; set; }
    public DisplayPreferencesDto? DisplayPreferences { get; set; }

    public bool IsActive { get; set; }
    public string Version { get; set; } = string.Empty;
}
```

### **Validation avec Data Annotations**
```csharp
// ✅ Validation des couleurs hexadécimales
public class BrandColorsDto
{
    [Required]
    [StringLength(7, MinimumLength = 7, ErrorMessage = "La couleur doit être au format hexadécimal (#RRGGBB)")]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Format hexadécimal invalide")]
    public string PrimaryColor { get; set; } = "#1E40AF";

    [Required]
    [StringLength(7, MinimumLength = 7)]
    [RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string SecondaryColor { get; set; } = "#3B82F6";
}
```

---

## 📦 Couche Infrastructure

### **Repository Pattern ABP.IO**
```csharp
// ✅ Interface repository ABP.IO
public interface IThemeManagementRepository : IRepository<CreditorTheme, string>
{
    Task<CreditorTheme> FindByCreditorIdAsync(string creditorId);
    Task<List<CreditorTheme>> GetListAsync(
        int skipCount,
        int maxResultCount,
        string? sorting,
        string? filter = null,
        bool? isActive = null);
    Task<long> GetCountAsync(string? filter = null, bool? isActive = null);
    Task<List<CreditorTheme>> GetActiveThemesAsync();
    Task<CreditorTheme> GetThemeWithDetailsAsync(string creditorId);
    Task<bool> ExistsAsync(string creditorId);
    Task DeleteByCreditorIdAsync(string creditorId);
}

// ✅ Implémentation EF Core
public class EfCoreThemeManagementRepository :
    EfCoreRepository<ThemeManagementDbContext, CreditorTheme, string>,
    IThemeManagementRepository
{
    public async Task<List<CreditorTheme>> GetListAsync(
        int skipCount,
        int maxResultCount,
        string? sorting,
        string? filter = null,
        bool? isActive = null)
    {
        var dbSet = await GetDbSetAsync();

        var query = dbSet
            .Include(theme => theme.BrandColors)
            .Include(theme => theme.Typography)
            .Include(theme => theme.UiElements)
            .Include(theme => theme.DisplayPreferences)
            .AsQueryable();

        // Appliquer les filtres
        if (!string.IsNullOrEmpty(filter))
        {
            query = query.Where(theme =>
                theme.CreditorName.Contains(filter) ||
                theme.CreditorShortName.Contains(filter) ||
                theme.CreditorId.Contains(filter));
        }

        if (isActive.HasValue)
        {
            query = query.Where(theme => theme.IsActive == isActive.Value);
        }

        // Appliquer le tri
        if (!string.IsNullOrEmpty(sorting))
        {
            query = query.OrderBy(sorting);
        }
        else
        {
            query = query.OrderByDescending(theme => theme.CreationTime);
        }

        // Pagination
        query = query
            .Skip(skipCount)
            .Take(maxResultCount);

        return await query.ToListAsync();
    }

    public async Task<List<CreditorTheme>> GetActiveThemesAsync()
    {
        var specification = new ActiveThemesSpecification();
        return await GetListAsync(specification, includeDetails: true);
    }
}
```

### **Configuration Entity Framework**
```csharp
// ✅ Configuration EF Core ABP.IO
protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);

    // Configuration des entités métier
    ConfigureCreditorThemes(builder);

    // Configuration des entités système
    builder.Entity<IncomingEventRecord>(b =>
    {
        b.ToTable($"{EventDbSchema}_EventInbox");
        b.ConfigureByConvention();
        b.HasKey(x => x.Id);
        b.Property(x => x.EventType).HasMaxLength(256);
        b.Property(x => x.EventData).HasMaxLength(4000);
    });

    // Value Objects avec OwnsOne
    builder.Entity<CreditorTheme>(b =>
    {
        b.OwnsOne(x => x.BrandColors, bc =>
        {
            bc.Property(p => p.PrimaryColor).HasColumnName("Brand_PrimaryColor").IsRequired();
            bc.Property(p => p.SecondaryColor).HasColumnName("Brand_SecondaryColor").IsRequired();
            // ... autres propriétés
        });

        b.OwnsOne(x => x.Typography, t =>
        {
            t.Property(p => p.FontFamilyPrimary).HasColumnName("Typography_FontFamilyPrimary").IsRequired();
            // ... autres propriétés
        });
    });
}
```

---

## 🎯 API Controllers

### **RESTful API avec ABP.IO**
```csharp
// ✅ Controller RESTful ABP.IO
[Route("api/theme")]
[ApiController]
public class CreditorThemeController : AbpController
{
    private readonly ICreditorThemeAppService _themeAppService;

    public CreditorThemeController(ICreditorThemeAppService themeAppService)
    {
        _themeAppService = themeAppService;
    }

    // ✅ GET /api/theme - Liste paginée
    [HttpGet]
    public async Task<PagedResultDto<CreditorThemeDto>> GetListAsync([FromQuery] GetCreditorThemesInput input)
    {
        return await _themeAppService.GetListAsync(input);
    }

    // ✅ GET /api/theme/{creditorId} - Par ID
    [HttpGet("{creditorId}")]
    public async Task<CreditorThemeDto> GetAsync(string creditorId)
    {
        return await _themeAppService.GetAsync(creditorId);
    }

    // ✅ GET /api/theme/active - Thèmes actifs
    [HttpGet("active")]
    public async Task<ListResultDto<CreditorThemeDto>> GetActiveThemesAsync()
    {
        var themes = await _themeAppService.GetActiveThemesAsync();
        return new ListResultDto<CreditorThemeDto>(themes);
    }

    // ✅ POST /api/theme - Créer
    [HttpPost]
    [Audited]
    public async Task<CreditorThemeDto> CreateAsync([FromBody] CreateCreditorThemeDto input)
    {
        return await _themeAppService.CreateAsync(input);
    }

    // ✅ PUT /api/theme/{creditorId} - Mettre à jour
    [HttpPut("{creditorId}")]
    [Audited]
    public async Task<CreditorThemeDto> UpdateAsync(string creditorId, [FromBody] UpdateCreditorThemeDto input)
    {
        return await _themeAppService.UpdateAsync(creditorId, input);
    }

    // ✅ DELETE /api/theme/{creditorId} - Supprimer
    [HttpDelete("{creditorId}")]
    [Audited]
    public async Task DeleteAsync(string creditorId)
    {
        await _themeAppService.DeleteAsync(creditorId);
    }
}
```

---

## 📊 Logging et Audit

### **Logging Structuré ABP.IO**
```csharp
// ✅ Configuration Serilog dans Program.cs
Log.Logger = new LoggerConfiguration()
    .WriteTo.Async(c => c.File("Logs/logs.txt"))
    .WriteTo.Async(c => c.Console())
    .WriteTo.Async(c => c.Elasticsearch(
        new ElasticsearchSinkOptions(new Uri(configuration["ElasticSearch:Url"]!))
        {
            AutoRegisterTemplate = true,
            IndexFormat = "CMIBills-log-{0:yyyy.MM}"
        }))
    .CreateBootstrapLogger();

// ✅ Logging dans Application Service
[Audited] // Audit automatique
public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
{
    _logger.LogInformation("Creating theme for creditor: {CreditorId} by User: {UserId}",
        input.CreditorId, CurrentUser.Id);

    try
    {
        // Logique métier...
        var theme = await _themeDomainService.CreateThemeAsync(
            input.CreditorId,
            input.CreditorName,
            input.CreditorShortName);

        await _themeRepository.InsertAsync(theme);

        _logger.LogInformation("Theme created successfully: {ThemeId} for Creditor: {CreditorId}",
            theme.Id, theme.CreditorId);

        return MapToDto(theme);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to create theme for creditor: {CreditorId}", input.CreditorId);
        throw new UserFriendlyException("Erreur lors de la création du thème", ex);
    }
}
```

---

## 🧪 Tests ABP.IO

### **Tests Unitaires Recommandés**
```csharp
public class CreditorThemeAppService_Tests : ThemeManagementApplicationTestBase
{
    private readonly ICreditorThemeAppService _themeAppService;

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
        var result = await _themeAppService.CreateAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.CreditorId.ShouldBe("TEST_001");
        result.CreditorName.ShouldBe("Test Creditor");
        result.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task Should_Throw_Exception_When_Creating_Duplicate_Theme()
    {
        // Arrange
        var duplicateInput = new CreateCreditorThemeDto
        {
            CreditorId = "DUPLICATE",
            CreditorName = "Duplicate Creditor",
            CreditorShortName = "DupCred"
        };

        // Créer d'abord un thème
        await _themeAppService.CreateAsync(duplicateInput);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UserFriendlyException>(() =>
            _themeAppService.CreateAsync(duplicateInput));

        exception.Message.ShouldContain("Theme already exists");
    }
}
```

### **Tests d'Intégration**
```csharp
public class ThemeManagementApi_Tests : ThemeManagementWebApplicationFactory<Program>
{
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

        // Assert - Create & Get
        createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var getResponse = await _client.GetAsync("/api/theme/API_TEST");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var theme = await getResponse.Content.ReadFromJsonAsync<CreditorThemeDto>();
        theme.ShouldNotBeNull();
        theme.CreditorId.ShouldBe("API_TEST");
    }
}
```

---

## 🔧 Ajout de Nouvelles Fonctionnalités

### **1. Créer les DTOs d'abord**
```csharp
// 1. Créer les DTOs dans DTOs/
public class CreateNewFeatureDto
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}

// 2. Ajouter au DTO principal si nécessaire
public class CreditorThemeDto
{
    // ... propriétés existantes
    public CreateNewFeatureDto? NewFeature { get; set; }
}
```

### **2. Implémenter la Logique Métier**
```csharp
// 3. Ajouter méthode dans Application Service
public async Task<CreditorThemeDto> AddNewFeatureAsync(string creditorId, CreateNewFeatureDto input)
{
    var theme = await _themeRepository.GetAsync(creditorId);

    // Logique métier
    theme.AddNewFeature(input.Name, input.Description);

    await _themeRepository.UpdateAsync(theme);

    return MapToDto(theme);
}

// 4. Ajouter méthode dans Entité
public void AddNewFeature(string name, string? description)
{
    // Validation et logique métier
    NewFeature = new NewFeature(name, description);
    LastModificationTime = DateTime.UtcNow;
}
```

### **3. Ajouter l'Endpoint API**
```csharp
// 5. Ajouter endpoint dans Controller
[HttpPost("{creditorId}/new-feature")]
[Audited]
public async Task<CreditorThemeDto> AddNewFeatureAsync(string creditorId, [FromBody] CreateNewFeatureDto input)
{
    return await _themeAppService.AddNewFeatureAsync(creditorId, input);
}
```

### **4. Ajouter les Tests**
```csharp
// 6. Ajouter tests unitaires
[Fact]
public async Task Should_Add_New_Feature_To_Theme()
{
    var input = new CreateNewFeatureDto
    {
        Name = "Test Feature",
        Description = "Test Description"
    };

    var result = await _themeAppService.AddNewFeatureAsync("TEST_001", input);

    result.NewFeature.ShouldNotBeNull();
    result.NewFeature.Name.ShouldBe("Test Feature");
}
```

### **5. Mettre à Jour la Documentation**
```markdown
## Nouvelles Fonctionnalités

### Ajout de NewFeature
- `POST /api/theme/{creditorId}/new-feature` - Ajouter une nouvelle fonctionnalité
```

---

## 📚 Ressources et Références

### **Documentation ABP.IO**
- **[Domain Driven Design](https://docs.abp.io/en/abp/latest/Domain-Driven-Design)** - Guide DDD
- **[Application Services](https://docs.abp.io/en/abp/latest/Application-Services)** - Guide App Services
- **[Data Transfer Objects](https://docs.abp.io/en/abp/latest/Data-Transfer-Objects)** - Guide DTOs
- **[Repository Pattern](https://docs.abp.io/en/abp/latest/Repositories)** - Guide Repository

### **Standards CMI Bills**
- **[CRUD Services Documentation](CRUD_SERVICES_DOCUMENTATION.md)** - Patterns des services existants
- **[API Documentation](API_DOCUMENTATION.md)** - Standards API
- **[Technical Specs](TECHNICAL_SPECS.md)** - Architecture de référence

### **Outils Recommandés**
- **Swagger UI** : http://localhost:44339/swagger
- **Health Check** : http://localhost:44339/api/theme/health
- **Diagnostic** : http://localhost:44339/api/theme/diagnostic

---

**🎯 Suivez ce guide pour développer selon les standards ABP.IO et CMI Bills**

**📞 Pour toute question** : Consultez les autres guides ou contactez l'équipe

*Guide mis à jour le : 2025-09-25 14:00:00 UTC*  
*Service : ThemeManagement v2.1*  
*Framework : ABP.IO 9.2.0*
