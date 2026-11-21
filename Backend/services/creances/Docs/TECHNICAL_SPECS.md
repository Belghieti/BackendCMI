# 🔧 Spécifications Techniques - Créances Service

## 🏗️ Architecture Technique

### **Pattern Architectural**
- **Style** : Microservice RESTful avec ABP Framework
- **Framework** : ASP.NET Core 9.0 + ABP Framework 9.2.0
- **Pattern** : Domain-Driven Design (DDD) avec Clean Architecture
- **Stockage** : PostgreSQL 15+ avec Entity Framework Core
- **API** : RESTful avec convention REST

### **Diagramme d'Architecture**
```
┌─────────────────────────────────────────────────────────────┐
│                    Créances Service                        │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   Contrôle  │  │    Service  │  │      Domain         │  │
│  │   -lers     │  │    Layer    │  │      Layer          │  │
│  │             │  │             │  │  - Bill Entity      │  │
│  └─────────────┘  └─────────────┘  │  - Repositories     │  │
│                                    │  - Domain Services  │  │
│  ┌─────────────┐  ┌─────────────┐  │  - Value Objects    │  │
│  │   HTTP API  │  │ Application │  │  - Events           │  │
│  │   Layer     │  │   Layer     │  └─────────────────────┘  │
│  └─────────────┘  └─────────────┘                           │
├─────────────────────────────────────────────────────────────┤
│                   Infrastructure Layer                      │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   EF Core   │  │  Caching    │  │    Logging          │  │
│  │   Data      │  │  (Redis)    │  │  (Serilog+ES)       │  │
│  │   Access    │  │             │  │                     │  │
│  └─────────────┘  └─────────────┘  └─────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

## 🔧 Composants Techniques

### **1. Contrôleurs (Controllers)**

#### **DemoController**
- **Responsabilités** : Endpoints de démonstration et tests
- **Route** : `/api/creances/demo`
- **Méthodes** :
  - `GET hello` : Endpoint de test hello world
  - `GET hello-authorized` : Endpoint de test avec authentification

#### **HomeController** 
- **Responsabilités** : Redirection vers Swagger UI
- **Route** : `/`
- **Méthodes** :
  - `GET Index` : Redirige vers `/swagger`

### **2. Services Métier (Application Layer)**

#### **BillsAppService**
```csharp
public interface IBillsAppService : IApplicationService
{
    Task<BillDto> GetAsync(Guid id);
    Task<PagedResultDto<BillDto>> GetListAsync(GetBillsInput input);
    Task<BillDto> CreateAsync(BillCreateDto input);
    Task<BillDto> UpdateAsync(Guid id, BillUpdateDto input);
    Task DeleteAsync(Guid id);
}
```

#### **BillsConfigurationAppService**
```csharp
public interface IBillsConfigurationAppService : IApplicationService
{
    Task<List<BillDto>> GetAuthorizedBillsAsync(Guid billerId);
    Task AuthorizeBillAsync(Guid billId, BillAuthorizationDto input);
    Task ConfigureThresholdsAsync(Guid billId, BillThresholdsDto input);
    Task ConfigureRecurrenceAsync(Guid billId, BillRecurrenceDto input);
}
```

#### **BillsSyncAppService**
```csharp
public interface IBillsSyncAppService : IApplicationService
{
    Task<SyncResultDto> SyncWithFatouratiAsync(BillsSyncInput input);
    Task<SyncStatusDto> GetSyncStatusAsync(Guid syncId);
    Task<ImportResultDto> ImportBillsAsync(BillsImportInput input);
    Task<ExportResultDto> ExportBillsAsync(BillsExportInput input);
}
```

### **3. Modèles de Domaine (Domain Layer)**

#### **Bill Entity**
```csharp
public class Bill : BillBase
{
    public Bill(Guid id, Guid billerId, string reference, string externalReference, 
                string name, string description, string category, string currency, 
                string priority, string status, string ftouratiId, DateTime syncDate, 
                bool isActive, string notes) 
        : base(id, billerId, reference, externalReference, name, description, 
               category, currency, priority, status, ftouratiId, syncDate, isActive, notes)
    {
    }
    
    // Méthodes de domaine
    public void UpdateStatus(string newStatus);
    public void Activate();
    public void Deactivate();
    public void UpdateSyncDate(DateTime syncDate);
    public void UpdateFtouratiId(string ftouratiId);
}
```

#### **BillManager Domain Service**
```csharp
public class BillManager : DomainService
{
    public async Task<Bill> CreateAsync(Guid billerId, string reference, 
        string externalReference, string name, string description, string category, 
        string currency, string priority, string status, string ftouratiId, 
        DateTime syncDate, bool isActive, string notes)
    {
        // Logique de création de créance
        // Validation des règles métier
        // Génération des identifiants
    }
    
    public async Task<Bill> UpdateAsync(Guid id, Guid billerId, string reference, 
        string externalReference, string name, string description, string category, 
        string currency, string priority, string status, string ftouratiId, 
        DateTime syncDate, bool isActive, string notes)
    {
        // Logique de mise à jour de créance
        // Validation des modifications
        // Gestion des conflits
    }
}
```

#### **Value Objects**
```csharp
public class BillReference : ValueObject
{
    public string Value { get; private set; }
    
    public BillReference(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Reference cannot be empty");
            
        Value = value;
    }
    
    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Value;
    }
}

public class BillAmount : ValueObject
{
    public decimal Value { get; private set; }
    public string Currency { get; private set; }
    
    public BillAmount(decimal value, string currency)
    {
        if (value < 0)
            throw new ArgumentException("Amount cannot be negative");
            
        Value = value;
        Currency = currency;
    }
    
    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Value;
        yield return Currency;
    }
}
```

### **4. Infrastructure Data Access**

#### **DbContext Principal**
```csharp
public class CreancesDbContext : AbpDbContext<CreancesDbContext>
{
    public DbSet<Bill> Bills { get; set; }
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        builder.Entity<Bill>(b =>
        {
            b.ToTable("Bills");
            b.Property(x => x.Reference).IsRequired().HasMaxLength(BillConsts.ReferenceMaxLength);
            b.Property(x => x.ExternalReference).IsRequired().HasMaxLength(BillConsts.ExternalReferenceMaxLength);
            b.Property(x => x.Name).IsRequired().HasMaxLength(BillConsts.NameMaxLength);
            b.Property(x => x.Category).IsRequired().HasMaxLength(BillConsts.CategoryMaxLength);
            b.Property(x => x.Currency).IsRequired().HasMaxLength(BillConsts.CurrencyMaxLength);
            b.Property(x => x.Priority).IsRequired().HasMaxLength(BillConsts.PriorityMaxLength);
            b.Property(x => x.Status).IsRequired().HasMaxLength(BillConsts.StatusMaxLength);
            b.Property(x => x.FtouratiId).IsRequired().HasMaxLength(BillConsts.FtouratiIdMaxLength);
            
            b.HasIndex(x => new { x.BillerId, x.Reference });
            b.HasIndex(x => x.ExternalReference);
            b.HasIndex(x => x.FtouratiId);
            b.HasIndex(x => new { x.Status, x.IsActive });
        });
    }
}
```

#### **Repository Pattern**
```csharp
public interface IBillRepository : IRepository<Bill, Guid>
{
    Task<List<Bill>> GetByBillerIdAsync(Guid billerId);
    Task<List<Bill>> GetByStatusAsync(string status);
    Task<List<Bill>> GetByCategoryAsync(string category);
    Task<Bill> GetByReferenceAsync(string reference);
    Task<List<Bill>> GetActiveBillsAsync();
    Task<long> GetCountByBillerIdAsync(Guid billerId);
    Task<List<Bill>> GetBillsForSyncAsync();
}
```

## 🛠️ Configuration Technique

### **Configuration AppSettings**
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=CMIBills_Creances;Username=admin;Password=password",
    "Redis": "localhost:6379"
  },
  "ElasticSearch": {
    "Url": "http://localhost:9200",
    "IsLoggingEnabled": true,
    "IndexFormat": "cmibills-creances-{0:yyyy.MM}"
  },
  "Auth": {
    "Authority": "https://keycloak.cmibills.ma/auth/realms/cmibills",
    "Audience": "creances-service"
  },
  "Fatourati": {
    "BaseUrl": "https://api.fatourati.ma",
    "ApiKey": "your-api-key",
    "Timeout": 30,
    "RetryCount": 3
  },
  "Creances": {
    "MaxBillsPerSync": 1000,
    "SyncIntervalMinutes": 15,
    "RetentionDays": 365
  }
}
```

### **Dépendances NuGet Principales**
```xml
<!-- ABP Framework -->
<PackageReference Include="Volo.Abp.EntityFrameworkCore.PostgreSql" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AspNetCore.Mvc" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Http.Client" Version="9.2.0" />

<!-- Database -->
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4" />

<!-- Logging -->
<PackageReference Include="Serilog.AspNetCore" Version="9.0.0" />
<PackageReference Include="Serilog.Sinks.ElasticSearch" Version="10.0.0" />

<!-- Monitoring -->
<PackageReference Include="prometheus-net.AspNetCore" Version="8.2.1" />

<!-- Export -->
<PackageReference Include="MiniExcel" Version="1.36.0" />

<!-- Security -->
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.4" />
```

## 🔐 Sécurité et Authentification

### **Stratégie d'Authentification**
```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddAbpJwtBearer(options =>
    {
        options.Authority = configuration["AuthServer:Authority"];
        options.Audience = configuration["AuthServer:Audience"];
        options.RequireHttpsMetadata = false;
    });
```

### **Politiques d'Autorisation**
```csharp
services.AddAuthorization(options =>
{
    options.AddPolicy("BillsRead", policy =>
        policy.RequireClaim("permission", "Creances.Bills.Read"));
    
    options.AddPolicy("BillsCreate", policy =>
        policy.RequireClaim("permission", "Creances.Bills.Create"));
    
    options.AddPolicy("BillsSync", policy =>
        policy.RequireClaim("permission", "Creances.Bills.Sync"));
});
```

### **Permissions ABP**
```csharp
public class CreancesPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var creancesGroup = context.AddGroup("Creances");
        
        var billsPermission = creancesGroup.AddPermission("Creances.Bills");
        billsPermission.AddChild("Creances.Bills.Read");
        billsPermission.AddChild("Creances.Bills.Create");
        billsPermission.AddChild("Creances.Bills.Update");
        billsPermission.AddChild("Creances.Bills.Delete");
        billsPermission.AddChild("Creances.Bills.Sync");
        billsPermission.AddChild("Creances.Bills.Export");
    }
}
```

## 📊 Monitoring et Logging

### **Configuration Serilog + Elasticsearch**
```csharp
loggerConfiguration
    .WriteTo.Elasticsearch(new ElasticsearchSinkOptions(new Uri(configuration["ElasticSearch:Url"]!))
    {
        AutoRegisterTemplate = true,
        IndexFormat = "cmibills-creances-{0:yyyy.MM}",
        ModifyConnectionSettings = conn => conn.BasicAuthentication("elastic", "password")
    })
    .Enrich.WithProperty("Service", "CreancesService")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName();
```

### **Métriques Prometheus**
```csharp
public class CreancesMetrics
{
    private readonly Counter _billsCreatedCounter = Metrics.CreateCounter(
        "cmibills_bills_created_total", 
        "Number of bills created", 
        new CounterConfiguration { LabelNames = new[] { "category", "priority" } });
    
    private readonly Counter _billsSyncedCounter = Metrics.CreateCounter(
        "cmibills_bills_synced_total", 
        "Number of bills synced with Fatourati",
        new CounterConfiguration { LabelNames = new[] { "status" } });
    
    private readonly Histogram _billSyncDuration = Metrics.CreateHistogram(
        "cmibills_bill_sync_duration_seconds", 
        "Duration of bill sync operations",
        new HistogramConfiguration { LabelNames = new[] { "operation" } });
    
    public void IncrementBillsCreated(string category, string priority) => 
        _billsCreatedCounter.WithLabels(category, priority).Inc();
}
```

### **Health Checks**
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "redis")
    .AddUrlGroup(new Uri("https://api.fatourati.ma"), name: "fatourati");
```

## 🚀 Performance et Scaling

### **Optimisations Base de Données**
- Index sur les champs de recherche fréquents (billerId, reference, status)
- Pagination pour toutes les listes
- Cache Redis pour les données fréquemment accédées
- Requêtes optimisées avec EF Core Includes

### **Configuration Redis Cache**
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = configuration.GetConnectionString("Redis");
    options.InstanceName = "CreancesService:";
});
```

### **Synchronisation Fatourati**
```csharp
public class FatouratiSyncService : ITransientDependency
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<FatouratiSyncService> _logger;
    
    public async Task<SyncResult> SyncBillsAsync(List<Bill> bills)
    {
        var client = _httpClientFactory.CreateClient("FatouratiClient");
        
        var syncTasks = bills.Select(bill => SyncSingleBillAsync(client, bill));
        var results = await Task.WhenAll(syncTasks);
        
        return new SyncResult
        {
            TotalBills = bills.Count,
            SyncedBills = results.Count(r => r.Success),
            FailedBills = results.Count(r => !r.Success),
            Errors = results.Where(r => !r.Success).Select(r => r.Error).ToList()
        };
    }
}
```

## 🔧 Migrations et Déploiement

### **Commandes EF Core**
```bash
# Créer une migration
dotnet ef migrations add InitialCreate --project CMIBills.Creances

# Appliquer les migrations
dotnet ef database update --project CMIBills.Creances

# Générer un script SQL
dotnet ef migrations script --project CMIBills.Creances
```

### **Dockerfile Configuration**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44360

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.Creances.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.Creances.dll"]
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🏗️ Architecture validée** : Microservices DDD avec ABP  
**🔧 Stack technique** : .NET 9 + PostgreSQL + Docker  
**👥 Public cible** : Architectes, Lead Developers
