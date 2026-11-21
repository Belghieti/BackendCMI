# 🔧 Spécifications Techniques - GDPR Service

## 🏗️ Architecture Technique

### **Pattern Architectural**
- **Style** : Microservice RESTful avec ABP Framework
- **Framework** : ASP.NET Core 9.0 + ABP Framework 9.2.0
- **Pattern** : Domain-Driven Design (DDD) avec Clean Architecture
- **Stockage** : PostgreSQL + ABP GDPR Module
- **API** : RESTful avec convention REST

### **Diagramme d'Architecture**
```
┌─────────────────────────────────────────────────────────────┐
│                    GDPR Service                            │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   Contrôle  │  │    Service  │  │      Domain         │  │
│  │   -lers     │  │    Layer    │  │      Layer          │  │
│  │             │  │             │  │  - Consent Entity   │  │
│  └─────────────┘  └─────────────┘  │  - Repositories     │  │
│                                    │  - Domain Services  │  │
│  ┌─────────────┐  ┌─────────────┐  │  - Value Objects    │  │
│  │   HTTP API  │  │ Application │  │  - Events           │  │
│  │   Layer     │  │   Layer     │  └─────────────────────┘  │
│  └─────────────┘  └─────────────┘                           │
├─────────────────────────────────────────────────────────────┤
│                   Infrastructure Layer                      │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   EF Core   │  │  Audit      │  │    Logging          │  │
│  │   Data      │  │  Logging    │  │  (Serilog+ES)       │  │
│  │   Access    │  │             │  │                     │  │
│  └─────────────┘  └─────────────┘  └─────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

## 🔧 Composants Techniques

### **1. Contrôleurs (Controllers)**

#### **DemoController**
- **Responsabilités** : Endpoints de démonstration et tests
- **Route** : `/api/gdpr/demo`
- **Méthodes** :
  - `GET hello` : Endpoint de test hello world
  - `GET hello-authorized` : Endpoint de test avec authentification

#### **HomeController** 
- **Responsabilités** : Redirection vers Swagger UI
- **Route** : `/`
- **Méthodes** :
  - `GET Index` : Redirige vers `/swagger`

### **2. Services Métier (Application Layer)**

#### **ConsentAppService**
```csharp
public interface IConsentAppService : IApplicationService
{
    Task<ConsentDto> GetAsync(Guid id);
    Task<PagedResultDto<ConsentDto>> GetListAsync(GetConsentsInput input);
    Task<ConsentDto> CreateAsync(ConsentCreateDto input);
    Task<ConsentDto> UpdateAsync(Guid id, ConsentUpdateDto input);
    Task RevokeAsync(Guid id, ConsentRevokeDto input);
    Task DeleteAsync(Guid id);
}
```

#### **DataExportAppService**
```csharp
public interface IDataExportAppService : IApplicationService
{
    Task<DataExportDto> CreateExportAsync(DataExportCreateDto input);
    Task<DataExportDto> GetExportAsync(Guid exportId);
    Task<Stream> DownloadExportAsync(Guid exportId);
    Task<DataExportStatusDto> GetExportStatusAsync(Guid exportId);
}
```

#### **DataDeletionAppService**
```csharp
public interface IDataDeletionAppService : IApplicationService
{
    Task<DataDeletionDto> CreateDeletionAsync(DataDeletionCreateDto input);
    Task<DataDeletionDto> GetDeletionAsync(Guid deletionId);
    Task<DataDeletionStatusDto> GetDeletionStatusAsync(Guid deletionId);
}
```

### **3. Modèles de Domaine (Domain Layer)**

#### **Consent Entity**
```csharp
public class Consent : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid UserId { get; set; }
    public virtual string UserName { get; set; }
    public virtual string ConsentType { get; set; }
    public virtual ConsentStatus Status { get; set; }
    public virtual DateTime? GrantedAt { get; set; }
    public virtual DateTime? RevokedAt { get; set; }
    public virtual DateTime? ExpirationDate { get; set; }
    public virtual string Purpose { get; set; }
    public virtual string LegalBasis { get; set; }
    public virtual List<string> DataCategories { get; set; }
    public virtual ConsentMetadata Metadata { get; set; }
    
    // Méthodes de domaine
    public void Grant(DateTime grantedAt, string grantedBy);
    public void Revoke(DateTime revokedAt, string revokedBy, string reason);
    public bool IsValid();
    public bool IsExpired();
    public void Extend(DateTime newExpirationDate);
}
```

#### **ConsentMetadata Value Object**
```csharp
public class ConsentMetadata : ValueObject
{
    public string Source { get; private set; }
    public string IpAddress { get; private set; }
    public string UserAgent { get; private set; }
    public Dictionary<string, string> CustomProperties { get; private set; }
    
    public ConsentMetadata(string source, string ipAddress, string userAgent)
    {
        Source = source;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        CustomProperties = new Dictionary<string, string>();
    }
    
    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Source;
        yield return IpAddress;
    }
}
```

### **4. Infrastructure Data Access**

#### **DbContext Principal**
```csharp
public class GdprServiceDbContext : AbpDbContext<GdprServiceDbContext>
{
    public DbSet<Consent> Consents { get; set; }
    public DbSet<DataExport> DataExports { get; set; }
    public DbSet<DataDeletion> DataDeletions { get; set; }
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        builder.Entity<Consent>(b =>
        {
            b.ToTable("Consents");
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.UserName).IsRequired().HasMaxLength(100);
            b.Property(x => x.ConsentType).IsRequired().HasMaxLength(50);
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Purpose).IsRequired().HasMaxLength(500);
            b.Property(x => x.LegalBasis).IsRequired().HasMaxLength(50);
            
            b.HasIndex(x => new { x.UserId, x.ConsentType });
            b.HasIndex(x => x.Status);
            b.HasIndex(x => new { x.GrantedAt, x.ExpirationDate });
            
            b.OwnsOne(x => x.Metadata, metadata =>
            {
                metadata.Property(x => x.Source).HasMaxLength(100);
                metadata.Property(x => x.IpAddress).HasMaxLength(45);
                metadata.Property(x => x.UserAgent).HasMaxLength(500);
            });
        });
        
        builder.Entity<DataExport>(b =>
        {
            b.ToTable("DataExports");
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Format).IsRequired().HasMaxLength(20);
            
            b.HasIndex(x => new { x.UserId, x.CreatedAt });
            b.HasIndex(x => x.Status);
        });
        
        builder.Entity<DataDeletion>(b =>
        {
            b.ToTable("DataDeletions");
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Reason).IsRequired().HasMaxLength(500);
            
            b.HasIndex(x => new { x.UserId, x.CreatedAt });
            b.HasIndex(x => x.Status);
        });
    }
}
```

## 🛠️ Configuration Technique

### **Configuration AppSettings**
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=CMIBills_Gdpr;Username=admin;Password=password",
    "Redis": "localhost:6379"
  },
  "ElasticSearch": {
    "Url": "http://localhost:9200",
    "IsLoggingEnabled": true,
    "IndexFormat": "cmibills-gdpr-{0:yyyy.MM}"
  },
  "Auth": {
    "Authority": "https://keycloak.cmibills.ma/auth/realms/cmibills",
    "Audience": "gdpr-service"
  },
  "Gdpr": {
    "DefaultConsentExpirationDays": 365,
    "DataRetentionDays": 2555,
    "ExportFormat": "json",
    "EnableDataAnonymization": true,
    "RequireExplicitConsent": true
  },
  "DataProtection": {
    "EncryptionKey": "your-encryption-key",
    "EnableEncryption": true,
    "EncryptionAlgorithm": "AES256"
  }
}
```

### **Dépendances NuGet Principales**
```xml
<!-- ABP Framework -->
<PackageReference Include="Volo.Abp.Gdpr.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Gdpr.Application" Version="9.2.0" />
<PackageReference Include="Volo.Abp.Gdpr.HttpApi" Version="9.2.0" />
<PackageReference Include="Volo.Abp.EntityFrameworkCore.PostgreSql" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AuditLogging.EntityFrameworkCore" Version="9.2.0" />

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
    options.AddPolicy("GdprRead", policy =>
        policy.RequireClaim("permission", "Gdpr.Consents.Read"));
    
    options.AddPolicy("GdprWrite", policy =>
        policy.RequireClaim("permission", "Gdpr.Consents.Write"));
    
    options.AddPolicy("GdprExport", policy =>
        policy.RequireClaim("permission", "Gdpr.Data.Export"));
    
    options.AddPolicy("GdprDelete", policy =>
        policy.RequireClaim("permission", "Gdpr.Data.Delete"));
});
```

### **Permissions ABP**
```csharp
public class GdprServicePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var gdprGroup = context.AddGroup("Gdpr");
        
        var consentsPermission = gdprGroup.AddPermission("Gdpr.Consents");
        consentsPermission.AddChild("Gdpr.Consents.Read");
        consentsPermission.AddChild("Gdpr.Consents.Write");
        consentsPermission.AddChild("Gdpr.Consents.Delete");
        
        var dataPermission = gdprGroup.AddPermission("Gdpr.Data");
        dataPermission.AddChild("Gdpr.Data.Export");
        dataPermission.AddChild("Gdpr.Data.Delete");
        dataPermission.AddChild("Gdpr.Data.Audit");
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
        IndexFormat = "cmibills-gdpr-{0:yyyy.MM}",
        ModifyConnectionSettings = conn => conn.BasicAuthentication("elastic", "password")
    })
    .Enrich.WithProperty("Service", "GdprService")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName();
```

### **Métriques Prometheus**
```csharp
public class GdprMetrics
{
    private readonly Counter _consentsGrantedCounter = Metrics.CreateCounter(
        "cmibills_consents_granted_total", 
        "Number of consents granted", 
        new CounterConfiguration { LabelNames = new[] { "consent_type", "legal_basis" } });
    
    private readonly Counter _consentsRevokedCounter = Metrics.CreateCounter(
        "cmibills_consents_revoked_total", 
        "Number of consents revoked",
        new CounterConfiguration { LabelNames = new[] { "consent_type" } });
    
    private readonly Counter _dataExportsCounter = Metrics.CreateCounter(
        "cmibills_data_exports_total", 
        "Number of data exports requested",
        new CounterConfiguration { LabelNames = new[] { "format", "status" } });
    
    private readonly Counter _dataDeletionsCounter = Metrics.CreateCounter(
        "cmibills_data_deletions_total", 
        "Number of data deletion requests",
        new CounterConfiguration { LabelNames = new[] { "status" } });
    
    private readonly Histogram _exportProcessingDuration = Metrics.CreateHistogram(
        "cmibills_export_processing_duration_seconds", 
        "Duration of data export processing",
        new HistogramConfiguration { LabelNames = new[] { "format", "data_size" } });
    
    public void IncrementConsentsGranted(string consentType, string legalBasis) => 
        _consentsGrantedCounter.WithLabels(consentType, legalBasis).Inc();
    
    public void RecordExportProcessingDuration(string format, string dataSize, double durationSeconds) => 
        _exportProcessingDuration.WithLabels(format, dataSize).Observe(durationSeconds);
}
```

### **Health Checks**
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "redis")
    .AddCheck<GdprComplianceHealthCheck>("gdpr_compliance");
```

## 🚀 Performance et Scaling

### **Optimisations Base de Données**
- Index sur les champs de recherche fréquents (userId, consentType, status)
- Pagination pour toutes les listes
- Cache Redis pour les consentements fréquemment accédés
- Requêtes optimisées avec EF Core Includes

### **Configuration Redis Cache**
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = configuration.GetConnectionString("Redis");
    options.InstanceName = "GdprService:";
});
```

### **Traitement des Exports de Données**
```csharp
public class DataExportProcessor : ITransientDependency
{
    private readonly ILogger<DataExportProcessor> _logger;
    private readonly IDataExportRepository _dataExportRepository;
    
    public async Task<DataExportResult> ProcessExportAsync(DataExport export)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            // Collecter les données personnelles
            var personalData = await CollectPersonalDataAsync(export.UserId, export.DataCategories);
            
            // Générer l'export selon le format demandé
            var exportData = await GenerateExportAsync(personalData, export.Format);
            
            // Sauvegarder l'export
            var filePath = await SaveExportAsync(exportData, export.Id);
            
            stopwatch.Stop();
            
            return new DataExportResult
            {
                Success = true,
                FilePath = filePath,
                ProcessingTime = stopwatch.Elapsed,
                DataSize = exportData.Length
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process data export {ExportId}", export.Id);
            throw;
        }
    }
}
```

## 🔧 Migrations et Déploiement

### **Commandes EF Core**
```bash
# Créer une migration
dotnet ef migrations add InitialCreate --project CMIBills.GdprService

# Appliquer les migrations
dotnet ef database update --project CMIBills.GdprService

# Générer un script SQL
dotnet ef migrations script --project CMIBills.GdprService
```

### **Dockerfile Configuration**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44380

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.GdprService.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.GdprService.dll"]
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🏗️ Architecture validée** : Microservices DDD avec ABP  
**🔧 Stack technique** : .NET 9 + PostgreSQL + GDPR Module  
**👥 Public cible** : Architectes, Lead Developers
