# 🔧 Spécifications Techniques - Audit Logging Service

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
│                   Audit Logging Service                    │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   Contrôle  │  │    Service  │  │      Domain         │  │
│  │   -lers     │  │    Layer    │  │      Layer          │  │
│  │             │  │             │  │  - AuditLog         │  │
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
- **Route** : `/api/audit-logging/demo`
- **Méthodes** :
  - `GET hello` : Endpoint de test hello world
  - `GET hello-authorized` : Endpoint de test avec authentification

#### **HomeController** 
- **Responsabilités** : Redirection vers Swagger UI
- **Route** : `/`
- **Méthodes** :
  - `GET Index` : Redirige vers `/swagger`

### **2. Services Métier (Application Layer)**

#### **AuditLogAppService**
```csharp
public interface IAuditLogAppService : IApplicationService
{
    Task<AuditLogDto> GetAsync(Guid id);
    Task<PagedResultDto<AuditLogDto>> GetListAsync(AuditLogGetListInput input);
    Task<PagedResultDto<AuditLogDto>> SearchAsync(AuditLogSearchInput input);
    Task<AuditLogStatisticsDto> GetStatisticsAsync(AuditLogStatisticsInput input);
    Task<AuditLogExportDto> ExportAsync(AuditLogExportInput input);
}
```

#### **AuditLogSearchAppService**
```csharp
public interface IAuditLogSearchAppService : IApplicationService
{
    Task<AuditLogSearchResultDto> SearchAsync(AuditLogSearchInput input);
    Task<List<AuditLogFacetDto>> GetFacetsAsync(AuditLogFacetInput input);
    Task<AuditLogExportDto> ExportSearchResultsAsync(AuditLogSearchInput input);
}
```

#### **AuditLogStatisticsAppService**
```csharp
public interface IAuditLogStatisticsAppService : IApplicationService
{
    Task<AuditLogStatisticsDto> GetStatisticsAsync(AuditLogStatisticsInput input);
    Task<List<AuditLogTrendDto>> GetTrendsAsync(AuditLogTrendInput input);
    Task<List<AuditLogAlertDto>> GetAlertsAsync();
}
```

### **3. Modèles de Domaine (Domain Layer)**

#### **AuditLog Entity**
```csharp
public class AuditLog : AggregateRoot<Guid>
{
    public string UserId { get; private set; }
    public string UserName { get; private set; }
    public string Action { get; private set; }
    public string EntityType { get; private set; }
    public string EntityId { get; private set; }
    public DateTime ExecutionTime { get; private set; }
    public int ExecutionDuration { get; private set; }
    public string ClientIpAddress { get; private set; }
    public string BrowserInfo { get; private set; }
    public string HttpMethod { get; private set; }
    public string Url { get; private set; }
    public int HttpStatusCode { get; private set; }
    public string Comments { get; private set; }
    public Dictionary<string, object> ExtraProperties { get; private set; }
    
    // Méthodes de domaine
    public void UpdateExecutionDuration(int duration);
    public void AddExtraProperty(string key, object value);
    public void SetHttpContext(string method, string url, int statusCode);
}
```

#### **AuditLogSearchCriteria Value Object**
```csharp
public class AuditLogSearchCriteria : ValueObject
{
    public DateTime? StartTime { get; private set; }
    public DateTime? EndTime { get; private set; }
    public string UserId { get; private set; }
    public List<string> Actions { get; private set; }
    public List<string> EntityTypes { get; private set; }
    public string SearchText { get; private set; }
    
    protected override IEnumerable<object> GetAtomicValues();
}
```

### **4. Infrastructure Data Access**

#### **DbContext Principal**
```csharp
public class AuditLoggingServiceDbContext : AbpDbContext<AuditLoggingServiceDbContext>
{
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        builder.Entity<AuditLog>(b =>
        {
            b.ToTable("AuditLogs");
            b.Property(x => x.UserId).IsRequired().HasMaxLength(256);
            b.Property(x => x.Action).IsRequired().HasMaxLength(128);
            b.Property(x => x.EntityType).IsRequired().HasMaxLength(128);
            b.Property(x => x.EntityId).HasMaxLength(128);
            
            b.HasIndex(x => new { x.ExecutionTime, x.UserId });
            b.HasIndex(x => new { x.EntityType, x.EntityId });
            b.HasIndex(x => x.Action);
        });
        
        builder.ConfigureAuditLogging();
    }
}
```

#### **Repository Pattern**
```csharp
public interface IAuditLogRepository : IRepository<AuditLog, Guid>
{
    Task<List<AuditLog>> GetByUserIdAsync(string userId, DateTime? startTime, DateTime? endTime);
    Task<List<AuditLog>> GetByEntityAsync(string entityType, string entityId);
    Task<List<AuditLog>> SearchAsync(AuditLogSearchCriteria criteria, int skip, int take);
    Task<long> GetCountAsync(AuditLogSearchCriteria criteria);
    Task<List<AuditLogStatistics>> GetStatisticsAsync(AuditLogStatisticsCriteria criteria);
}
```

## 🛠️ Configuration Technique

### **Configuration AppSettings**
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=CMIBills_AuditLogging;Username=admin;Password=password",
    "Redis": "localhost:6379"
  },
  "ElasticSearch": {
    "Url": "http://localhost:9200",
    "IsLoggingEnabled": true,
    "IndexFormat": "cmibills-audit-{0:yyyy.MM}"
  },
  "Auth": {
    "Authority": "https://keycloak.cmibills.ma/auth/realms/cmibills",
    "Audience": "audit-logging-service"
  },
  "AuditLogging": {
    "RetentionDays": 365,
    "EnableSensitiveDataLogging": false,
    "MaxLogSize": 1048576
  }
}
```

### **Dépendances NuGet Principales**
```xml
<!-- ABP Framework -->
<PackageReference Include="Volo.Abp.AuditLogging.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AuditLogging.Application" Version="9.2.0" />
<PackageReference Include="Volo.Abp.AuditLogging.HttpApi" Version="9.2.0" />
<PackageReference Include="Volo.Abp.EntityFrameworkCore.PostgreSql" Version="9.2.0" />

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
    options.AddPolicy("AuditLogRead", policy =>
        policy.RequireClaim("permission", "AuditLoggingService.AuditLogs.Read"));
    
    options.AddPolicy("AuditLogExport", policy =>
        policy.RequireClaim("permission", "AuditLoggingService.AuditLogs.Export"));
});
```

### **Permissions ABP**
```csharp
public class AuditLoggingServicePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var auditLoggingGroup = context.AddGroup("AuditLoggingService");
        
        var auditLogsPermission = auditLoggingGroup.AddPermission("AuditLoggingService.AuditLogs");
        auditLogsPermission.AddChild("AuditLoggingService.AuditLogs.Read");
        auditLogsPermission.AddChild("AuditLoggingService.AuditLogs.Export");
        auditLogsPermission.AddChild("AuditLoggingService.AuditLogs.Statistics");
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
        IndexFormat = "cmibills-audit-{0:yyyy.MM}",
        ModifyConnectionSettings = conn => conn.BasicAuthentication("elastic", "password")
    })
    .Enrich.WithProperty("Service", "AuditLoggingService")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName();
```

### **Métriques Prometheus**
```csharp
public class CMIBillsMetrics
{
    private readonly Counter _auditLogsCounter = Metrics.CreateCounter(
        "cmibills_audit_logs_total", 
        "Number of audit logs created", 
        new CounterConfiguration { LabelNames = new[] { "action", "entity_type" } });
    
    private readonly Histogram _auditLogDuration = Metrics.CreateHistogram(
        "cmibills_audit_log_duration_seconds", 
        "Duration of audit log operations",
        new HistogramConfiguration { LabelNames = new[] { "operation" } });
    
    public void IncrementAuditLogCounter(string action, string entityType) => 
        _auditLogsCounter.WithLabels(action, entityType).Inc();
}
```

### **Health Checks**
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "redis")
    .AddElasticsearch(elasticsearchUrl, name: "elasticsearch");
```

## 🚀 Performance et Scaling

### **Optimisations Base de Données**
- Index sur les champs de recherche fréquents (executionTime, userId, entityType)
- Partitioning par date pour les logs volumineux
- Pagination pour toutes les listes
- Cache Redis pour les statistiques fréquemment accédées

### **Configuration Redis Cache**
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = configuration.GetConnectionString("Redis");
    options.InstanceName = "AuditLoggingService:";
});
```

### **Politiques de Rétention**
```csharp
public class AuditLogRetentionService : ITransientDependency
{
    public async Task CleanupOldLogsAsync()
    {
        var retentionDays = _configuration.GetValue<int>("AuditLogging:RetentionDays");
        var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
        
        await _auditLogRepository.DeleteAsync(x => x.ExecutionTime < cutoffDate);
    }
}
```

## 🔧 Migrations et Déploiement

### **Commandes EF Core**
```bash
# Créer une migration
dotnet ef migrations add InitialCreate --project CMIBills.AuditLoggingService

# Appliquer les migrations
dotnet ef database update --project CMIBills.AuditLoggingService

# Générer un script SQL
dotnet ef migrations script --project CMIBills.AuditLoggingService
```

### **Dockerfile Configuration**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44350

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.AuditLoggingService.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.AuditLoggingService.dll"]
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🏗️ Architecture validée** : Microservices DDD avec ABP  
**🔧 Stack technique** : .NET 9 + PostgreSQL + Docker  
**👥 Public cible** : Architectes, Lead Developers
