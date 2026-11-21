# 🔧 Spécifications Techniques - Merchant Configuration Service

## 🏗️ Architecture Technique

### **Pattern Architectural**
- **Style** : Microservice RESTful + gRPC avec ABP Framework
- **Framework** : ASP.NET Core 9.0 + ABP Framework 9.2.0
- **Pattern** : Domain-Driven Design (DDD) avec Clean Architecture
- **Stockage** : PostgreSQL + Configuration JSON
- **API** : RESTful + gRPC avec convention REST

### **Diagramme d'Architecture**
```
┌─────────────────────────────────────────────────────────────┐
│              Merchant Configuration Service                │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   Contrôle  │  │    Service  │  │      Domain         │  │
│  │   -lers     │  │    Layer    │  │      Layer          │  │
│  │             │  │             │  │  - Actor Entity     │  │
│  └─────────────┘  └─────────────┘  │  - Repositories     │  │
│                                    │  - Domain Services  │  │
│  ┌─────────────┐  ┌─────────────┐  │  - Value Objects    │  │
│  │   HTTP API  │  │ Application │  │  - Events           │  │
│  │   + gRPC    │  │   Layer     │  └─────────────────────┘  │
│  └─────────────┘  └─────────────┘                           │
├─────────────────────────────────────────────────────────────┤
│                   Infrastructure Layer                      │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   EF Core   │  │  gRPC       │  │    Logging          │  │
│  │   Data      │  │  Services   │  │  (Serilog+ES)       │  │
│  │   Access    │  │             │  │                     │  │
│  └─────────────┘  └─────────────┘  └─────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

## 🔧 Composants Techniques

### **1. Contrôleurs (Controllers)**

#### **DemoController**
- **Responsabilités** : Endpoints de démonstration et configuration TPE
- **Route** : `/api/merchant-configuration/demo`
- **Méthodes** :
  - `GET hello` : Endpoint de test hello world
  - `GET hello-authorized` : Endpoint de test avec authentification
  - `GET tpe-config` : Récupération de la configuration TPE
  - `PUT tpe-config` : Mise à jour de la configuration TPE
  - `GET diagnostic` : Diagnostic du système TPE

#### **TpeController**
- **Responsabilités** : Gestion des terminaux de paiement
- **Route** : `/api/merchant-configuration/tpe`
- **Méthodes** : Gestion des terminaux et configuration

#### **DiagnosticController**
- **Responsabilités** : Diagnostic et monitoring du service
- **Route** : `/api/merchant-configuration/diagnostic`
- **Méthodes** : Endpoints de diagnostic

### **2. Services Métier (Application Layer)**

#### **MerchantConfigurationAppService**
```csharp
public interface IMerchantConfigurationAppService : IApplicationService
{
    // Gestion des acteurs
    Task<ActorDto> GetActorAsync(Guid id);
    Task<PagedResultDto<ActorDto>> GetActorsAsync(GetActorsInput input);
    Task<ActorDto> CreateActorAsync(CreateActorDto input);
    Task<ActorDto> UpdateActorAsync(Guid id, UpdateActorDto input);
    Task DeleteActorAsync(Guid id);
    
    // Gestion des billers
    Task<BillerDto> GetBillerAsync(Guid id);
    Task<PagedResultDto<BillerDto>> GetBillersAsync(GetBillersInput input);
    Task<BillerDto> CreateBillerAsync(CreateBillerDto input);
    Task<BillerDto> UpdateBillerAsync(Guid id, UpdateBillerDto input);
    
    // Gestion des terminaux
    Task<TerminalBrandDto> GetTerminalBrandAsync(Guid id);
    Task<PagedResultDto<TerminalBrandDto>> GetTerminalBrandsAsync(GetTerminalBrandsInput input);
    Task<TerminalModelDto> GetTerminalModelAsync(Guid id);
    Task<PagedResultDto<TerminalModelDto>> GetTerminalModelsAsync(GetTerminalModelsInput input);
    
    // Gestion des points de vente
    Task<PointOfServiceDto> GetPointOfServiceAsync(Guid id);
    Task<PagedResultDto<PointOfServiceDto>> GetPointsOfServiceAsync(GetPointsOfServiceInput input);
    Task<PointOfServiceDto> CreatePointOfServiceAsync(CreatePointOfServiceDto input);
}
```

### **3. Modèles de Domaine (Domain Layer)**

#### **Actor Entity**
```csharp
public class Actor : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual string Name { get; set; }
    public virtual string Code { get; set; }
    public virtual string Description { get; set; }
    public virtual Guid ActorTypeId { get; set; }
    public virtual bool IsActive { get; set; }
    public virtual ActorType ActorType { get; set; }
    public virtual List<ActorRelation> Relations { get; set; }
    
    // Méthodes de domaine
    public void Activate();
    public void Deactivate();
    public void UpdateName(string name);
    public void UpdateDescription(string description);
}
```

#### **Biller Entity**
```csharp
public class Biller : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid ActorId { get; set; }
    public virtual string BusinessType { get; set; }
    public virtual string VatNumber { get; set; }
    public virtual string BankAccountNumber { get; set; }
    public virtual string BankName { get; set; }
    public virtual string Iban { get; set; }
    public virtual string Swift { get; set; }
    public virtual decimal CreditLimit { get; set; }
    public virtual decimal CurrentBalance { get; set; }
    public virtual int PaymentTerms { get; set; }
    public virtual DateTime? ContractStartDate { get; set; }
    public virtual DateTime? ContractEndDate { get; set; }
    public virtual decimal CommissionRate { get; set; }
    public virtual string RiskLevel { get; set; }
    public virtual string KycStatus { get; set; }
    public virtual string FatouratiId { get; set; }
    public virtual DateTime? LastSyncDate { get; set; }
    
    // Méthodes de domaine
    public void UpdateCreditLimit(decimal newLimit);
    public void UpdateCommissionRate(decimal newRate);
    public void UpdateKycStatus(string status);
    public bool IsContractValid();
}
```

### **4. Infrastructure Data Access**

#### **DbContext Principal**
```csharp
public class MerchantConfigurationDbContext : AbpDbContext<MerchantConfigurationDbContext>
{
    public DbSet<Actor> Actors { get; set; }
    public DbSet<ActorType> ActorTypes { get; set; }
    public DbSet<Biller> Billers { get; set; }
    public DbSet<Operator> Operators { get; set; }
    public DbSet<PointOfService> PointsOfServices { get; set; }
    public DbSet<TerminalBrand> TerminalBrands { get; set; }
    public DbSet<TerminalModel> TerminalModels { get; set; }
    public DbSet<TerminalType> TerminalTypes { get; set; }
    public DbSet<TerminalStatus> TerminalStatuses { get; set; }
    public DbSet<TerminalOperatingSystem> TerminalOperatingSystems { get; set; }
    public DbSet<TerminalCapacity> TerminalCapacities { get; set; }
    public DbSet<ActorRelation> ActorRelations { get; set; }
    public DbSet<ActorRelationType> ActorRelationTypes { get; set; }
    public DbSet<ActorPaymentMethod> ActorPaymentMethods { get; set; }
    public DbSet<OperatorBiller> OperatorBillers { get; set; }
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        // Configuration des entités
        builder.Entity<Actor>(b =>
        {
            b.ToTable("Actors");
            b.Property(x => x.Name).IsRequired().HasMaxLength(255);
            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Description).HasMaxLength(500);
            b.HasIndex(x => x.Code).IsUnique();
            b.HasIndex(x => new { x.ActorTypeId, x.IsActive });
        });
        
        builder.Entity<Biller>(b =>
        {
            b.ToTable("Billers");
            b.Property(x => x.BusinessType).IsRequired().HasMaxLength(100);
            b.Property(x => x.VatNumber).HasMaxLength(50);
            b.Property(x => x.BankAccountNumber).HasMaxLength(50);
            b.Property(x => x.BankName).HasMaxLength(100);
            b.Property(x => x.Iban).HasMaxLength(50);
            b.Property(x => x.Swift).HasMaxLength(20);
            b.Property(x => x.CreditLimit).HasColumnType("decimal(18,2)");
            b.Property(x => x.CurrentBalance).HasColumnType("decimal(18,2)");
            b.Property(x => x.CommissionRate).HasColumnType("decimal(5,2)");
            b.HasIndex(x => x.ActorId);
            b.HasIndex(x => x.FatouratiId);
        });
        
        // Autres configurations...
    }
}
```

## 🛠️ Configuration Technique

### **Configuration AppSettings**
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=CMIBills_MerchantConfiguration;Username=admin;Password=password",
    "Redis": "localhost:6379"
  },
  "ElasticSearch": {
    "Url": "http://localhost:9200",
    "IsLoggingEnabled": true,
    "IndexFormat": "cmibills-merchantconfig-{0:yyyy.MM}"
  },
  "Auth": {
    "Authority": "https://keycloak.cmibills.ma/auth/realms/cmibills",
    "Audience": "merchant-configuration-service"
  },
  "Grpc": {
    "Port": 50051,
    "EnableTls": false,
    "MaxReceiveMessageSize": 4194304,
    "MaxSendMessageSize": 4194304
  },
  "TpeConfiguration": {
    "FilePath": "Resources/tpe_payment_config_mock.json",
    "BackupEnabled": true,
    "AutoSave": true
  }
}
```

### **Dépendances NuGet Principales**
```xml
<!-- ABP Framework -->
<PackageReference Include="Volo.Abp.EntityFrameworkCore.PostgreSql" Version="9.2.0" />
<PackageReference Include="Volo.Abp.FeatureManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.PermissionManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.SettingManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.LanguageManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.BlobStoring.Database.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Saas.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AuditLogging.EntityFrameworkCore" Version="9.2.0" />

<!-- gRPC -->
<PackageReference Include="Grpc.AspNetCore.Server" Version="2.67.0" />
<PackageReference Include="Grpc.Net.ClientFactory" Version="2.67.0" />
<PackageReference Include="Grpc.Tools" Version="2.69.0" />
<PackageReference Include="Google.Protobuf" Version="3.29.3" />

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
    options.AddPolicy("MerchantConfigRead", policy =>
        policy.RequireClaim("permission", "MerchantConfiguration.Read"));
    
    options.AddPolicy("MerchantConfigWrite", policy =>
        policy.RequireClaim("permission", "MerchantConfiguration.Write"));
    
    options.AddPolicy("MerchantConfigDelete", policy =>
        policy.RequireClaim("permission", "MerchantConfiguration.Delete"));
    
    options.AddPolicy("TpeConfigManage", policy =>
        policy.RequireClaim("permission", "MerchantConfiguration.TpeConfig"));
});
```

### **Permissions ABP**
```csharp
public class MerchantConfigurationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var merchantConfigGroup = context.AddGroup("MerchantConfiguration");
        
        var actorsPermission = merchantConfigGroup.AddPermission("MerchantConfiguration.Actors");
        actorsPermission.AddChild("MerchantConfiguration.Actors.Read");
        actorsPermission.AddChild("MerchantConfiguration.Actors.Write");
        actorsPermission.AddChild("MerchantConfiguration.Actors.Delete");
        
        var billersPermission = merchantConfigGroup.AddPermission("MerchantConfiguration.Billers");
        billersPermission.AddChild("MerchantConfiguration.Billers.Read");
        billersPermission.AddChild("MerchantConfiguration.Billers.Write");
        billersPermission.AddChild("MerchantConfiguration.Billers.Delete");
        
        var tpePermission = merchantConfigGroup.AddPermission("MerchantConfiguration.TpeConfig");
        tpePermission.AddChild("MerchantConfiguration.TpeConfig.Read");
        tpePermission.AddChild("MerchantConfiguration.TpeConfig.Write");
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
        IndexFormat = "cmibills-merchantconfig-{0:yyyy.MM}",
        ModifyConnectionSettings = conn => conn.BasicAuthentication("elastic", "password")
    })
    .Enrich.WithProperty("Service", "MerchantConfigurationService")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName();
```

### **Métriques Prometheus**
```csharp
public class MerchantConfigurationMetrics
{
    private readonly Counter _actorsCreatedCounter = Metrics.CreateCounter(
        "cmibills_actors_created_total", 
        "Number of actors created", 
        new CounterConfiguration { LabelNames = new[] { "actor_type" } });
    
    private readonly Counter _billersCreatedCounter = Metrics.CreateCounter(
        "cmibills_billers_created_total", 
        "Number of billers created",
        new CounterConfiguration { LabelNames = new[] { "business_type" } });
    
    private readonly Counter _tpeConfigUpdatesCounter = Metrics.CreateCounter(
        "cmibills_tpe_config_updates_total", 
        "Number of TPE configuration updates");
    
    private readonly Histogram _tpeConfigUpdateDuration = Metrics.CreateHistogram(
        "cmibills_tpe_config_update_duration_seconds", 
        "Duration of TPE configuration updates");
    
    public void IncrementActorsCreated(string actorType) => 
        _actorsCreatedCounter.WithLabels(actorType).Inc();
    
    public void RecordTpeConfigUpdateDuration(double durationSeconds) => 
        _tpeConfigUpdateDuration.Observe(durationSeconds);
}
```

### **Health Checks**
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "redis")
    .AddCheck<MerchantConfigurationHealthCheck>("merchant_configuration");
```

## 🚀 Performance et Scaling

### **Optimisations Base de Données**
- Index sur les champs de recherche fréquents (code, name, actorTypeId)
- Pagination pour toutes les listes
- Cache Redis pour les configurations fréquemment accédées
- Requêtes optimisées avec EF Core Includes

### **Configuration Redis Cache**
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = configuration.GetConnectionString("Redis");
    options.InstanceName = "MerchantConfigurationService:";
});
```

### **Gestion de la Configuration TPE**
```csharp
public class TpeConfigurationService : ITransientDependency
{
    private readonly ILogger<TpeConfigurationService> _logger;
    private readonly string _configFilePath;
    
    public async Task<TpeConfiguration> GetConfigurationAsync()
    {
        try
        {
            var jsonContent = await File.ReadAllTextAsync(_configFilePath);
            return JsonSerializer.Deserialize<TpeConfiguration>(jsonContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read TPE configuration");
            throw;
        }
    }
    
    public async Task UpdateConfigurationAsync(TpeConfiguration configuration)
    {
        try
        {
            var jsonContent = JsonSerializer.Serialize(configuration, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            
            await File.WriteAllTextAsync(_configFilePath, jsonContent);
            
            // Backup de la configuration
            await CreateBackupAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update TPE configuration");
            throw;
        }
    }
}
```

## 🔧 Migrations et Déploiement

### **Commandes EF Core**
```bash
# Créer une migration
dotnet ef migrations add InitialCreate --project CMIBills.MerchantConfiguration

# Appliquer les migrations
dotnet ef database update --project CMIBills.MerchantConfiguration

# Générer un script SQL
dotnet ef migrations script --project CMIBills.MerchantConfiguration
```

### **Dockerfile Configuration**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44390
EXPOSE 50051

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.MerchantConfiguration.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.MerchantConfiguration.dll"]
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🏗️ Architecture validée** : Microservices DDD avec ABP + gRPC  
**🔧 Stack technique** : .NET 9 + PostgreSQL + gRPC  
**👥 Public cible** : Architectes, Lead Developers
