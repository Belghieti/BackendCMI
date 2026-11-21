# 🔧 Spécifications Techniques - Administration Service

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
│                   Administration Service                    │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   Contrôle  │  │    Service  │  │      Domain         │  │
│  │   -lers     │  │    Layer    │  │      Layer          │  │
│  │             │  │             │  │  - Entities         │  │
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
- **Route** : `/api/administration/demo`
- **Méthodes** :
  - `GET hello` : Endpoint de test hello world

#### **HomeController** 
- **Responsabilités** : Redirection vers Swagger UI
- **Route** : `/`
- **Méthodes** :
  - `GET Index` : Redirige vers `/swagger`

### **2. Services Métier (Application Layer)**

#### **UserAppService**
```csharp
public interface IUserAppService : IApplicationService
{
    Task<UserDto> GetAsync(Guid id);
    Task<PagedResultDto<UserDto>> GetListAsync(UserGetListInput input);
    Task<UserDto> CreateAsync(UserCreateDto input);
    Task<UserDto> UpdateAsync(Guid id, UserUpdateDto input);
    Task DeleteAsync(Guid id);
}
```

#### **PermissionAppService**
```csharp
public interface IPermissionAppService : IApplicationService
{
    Task<PermissionGroupDto> GetAsync();
    Task UpdateAsync(UpdatePermissionsDto input);
}
```

#### **ReferenceDataAppService** (TPE, PDV, Créanciers)
```csharp
public interface IReferenceDataAppService : IApplicationService
{
    // Gestion TPE
    Task<TpeDto> CreateTpeAsync(TpeCreateDto input);
    Task<PagedResultDto<TpeDto>> GetTpeListAsync(TpeGetListInput input);
    
    // Gestion PDV
    Task<PdvDto> CreatePdvAsync(PdvCreateDto input);
    
    // Gestion Créanciers
    Task<CreancierDto> CreateCreancierAsync(CreancierCreateDto input);
}
```

### **3. Modèles de Domaine (Domain Layer)**

#### **User Aggregate**
```csharp
public class User : AggregateRoot<Guid>, IUser
{
    public string UserName { get; private set; }
    public string Email { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreationTime { get; private set; }
    
    // Méthodes de domaine
    public void UpdateProfile(string firstName, string lastName, string email);
    public void Activate();
    public void Deactivate();
}
```

#### **Tpe Entity**
```csharp
public class Tpe : AggregateRoot<Guid>
{
    public string SerialNumber { get; private set; }
    public string Model { get; private set; }
    public Guid CreancierId { get; private set; }
    public Guid? PdvId { get; private set; }
    public bool IsActive { get; private set; }
    public TpeConfiguration Configuration { get; private set; }
    
    public void UpdateConfiguration(TpeConfiguration configuration);
    public void AssignToPdv(Guid pdvId);
}
```

#### **Value Objects**
```csharp
public class TpeConfiguration : ValueObject
{
    public List<string> PaymentMethods { get; private set; }
    public decimal MaxAmount { get; private set; }
    public bool SupportsContactless { get; private set; }
    
    protected override IEnumerable<object> GetAtomicValues();
}
```

### **4. Infrastructure Data Access**

#### **DbContext Principal**
```csharp
public class AdministrationServiceDbContext : AbpDbContext<AdministrationServiceDbContext>
{
    public DbSet<User> Users { get; set; }
    public DbSet<Tpe> Tpes { get; set; }
    public DbSet<Pdv> Pdvs { get; set; }
    public DbSet<Creancier> Creanciers { get; set; }
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        builder.Entity<Tpe>(b =>
        {
            b.ToTable("Tpes");
            b.Property(x => x.SerialNumber).IsRequired().HasMaxLength(50);
            b.HasIndex(x => x.SerialNumber).IsUnique();
        });
    }
}
```

#### **Repository Pattern**
```csharp
public interface ITpeRepository : IRepository<Tpe, Guid>
{
    Task<Tpe> GetBySerialNumberAsync(string serialNumber);
    Task<List<Tpe>> GetActiveTpesByCreancierAsync(Guid creancierId);
    Task<int> GetCountByStatusAsync(bool isActive);
}
```

## 🛠️ Configuration Technique

### **Configuration AppSettings**
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=CMIBills_Admin;Username=admin;Password=password",
    "Redis": "localhost:6379"
  },
  "ElasticSearch": {
    "Url": "http://localhost:9200",
    "IsLoggingEnabled": true
  },
  "Auth": {
    "Authority": "https://keycloak.cmibills.ma/auth/realms/cmibills",
    "Audience": "administration-service"
  },
  "Cors": {
    "AllowedOrigins": ["http://localhost:3000", "https://backoffice.cmibills.ma"]
  }
}
```

### **Dépendances NuGet Principales**
```xml
<!-- ABP Framework -->
<PackageReference Include="Volo.Abp.AspNetCore.Mvc" Version="9.2.0" />
<PackageReference Include="Volo.Abp.EntityFrameworkCore.PostgreSql" Version="9.2.0" />
<PackageReference Include="Volo.Abp.PermissionManagement.EntityFrameworkCore" Version="9.2.0" />

<!-- Database -->
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4" />

<!-- Logging -->
<PackageReference Include="Serilog.AspNetCore" Version="9.0.0" />
<PackageReference Include="Serilog.Sinks.ElasticSearch" Version="10.0.0" />

<!-- Monitoring -->
<PackageReference Include="prometheus-net.AspNetCore" Version="8.2.1" />

<!-- Security -->
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.4" />
```

## 🔐 Sécurité et Authentification

### **Stratégie d'Authentification**
```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = configuration["Auth:Authority"];
        options.Audience = configuration["Auth:Audience"];
        options.RequireHttpsMetadata = false;
    });
```

### **Politiques d'Autorisation**
```csharp
services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("admin").RequireClaim("scope", "administration-service"));
    
    options.AddPolicy("ManageUsers", policy =>
        policy.RequireClaim("permission", "AdministrationService.Users.Manage"));
});
```

### **Permissions ABP**
```csharp
public class AdministrationServicePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var administrationGroup = context.AddGroup("AdministrationService");
        
        var usersPermission = administrationGroup.AddPermission("AdministrationService.Users");
        usersPermission.AddChild("AdministrationService.Users.Create");
        usersPermission.AddChild("AdministrationService.Users.Read");
        usersPermission.AddChild("AdministrationService.Users.Update");
        usersPermission.AddChild("AdministrationService.Users.Delete");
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
        IndexFormat = "cmibills-administration-{0:yyyy.MM}",
        ModifyConnectionSettings = conn => conn.BasicAuthentication("elastic", "password")
    })
    .Enrich.WithProperty("Service", "AdministrationService")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName();
```

### **Métriques Prometheus**
```csharp
public class CMIBillsMetrics
{
    private readonly Counter _helloCounter = Metrics.CreateCounter(
        "cmibills_hello_total", 
        "Number of hello endpoint calls", 
        new CounterConfiguration { LabelNames = new[] { "method" } });
    
    public void IncrementHelloCounter() => _helloCounter.WithLabels("GET").Inc();
}
```

### **Health Checks**
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "redis")
    .AddUrlGroup(new Uri("https://keycloak.cmibills.ma"), name: "keycloak");
```

## 🚀 Performance et Scaling

### **Optimisations Base de Données**
- Index sur les champs de recherche fréquents
- Pagination pour toutes les listes
- Cache Redis pour les données fréquemment accédées
- Requêtes optimisées avec EF Core Includes

### **Configuration Redis Cache**
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = configuration.GetConnectionString("Redis");
    options.InstanceName = "AdministrationService:";
});
```

### **Politiques de Retry**
```csharp
services.AddHttpClient("KeycloakClient")
    .AddPolicyHandler(GetRetryPolicy())
    .AddPolicyHandler(GetCircuitBreakerPolicy());

private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() => 
    HttpPolicyExtensions.HandleTransientHttpError()
        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
```

## 🔧 Migrations et Déploiement

### **Commandes EF Core**
```bash
# Créer une migration
dotnet ef migrations add InitialCreate --project CMIBills.AdministrationService

# Appliquer les migrations
dotnet ef database update --project CMIBills.AdministrationService

# Générer un script SQL
dotnet ef migrations script --project CMIBills.AdministrationService
```

### **Dockerfile Configuration**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44340

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.AdministrationService.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.AdministrationService.dll"]
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🏗️ Architecture validée** : Microservices DDD avec ABP  
**🔧 Stack technique** : .NET 9 + PostgreSQL + Docker  
**👥 Public cible** : Architectes, Lead Developers
