# 🔧 Spécifications Techniques - File Management Service

## 🏗️ Architecture Technique

### **Pattern Architectural**
- **Style** : Microservice RESTful avec ABP Framework
- **Framework** : ASP.NET Core 9.0 + ABP Framework 9.2.0
- **Pattern** : Domain-Driven Design (DDD) avec Clean Architecture
- **Stockage** : PostgreSQL + ABP File Management + Blob Storage
- **API** : RESTful avec convention REST

### **Diagramme d'Architecture**
```
┌─────────────────────────────────────────────────────────────┐
│                File Management Service                     │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   Contrôle  │  │    Service  │  │      Domain         │  │
│  │   -lers     │  │    Layer    │  │      Layer          │  │
│  │             │  │             │  │  - File Entity      │  │
│  └─────────────┘  └─────────────┘  │  - Repositories     │  │
│                                    │  - Domain Services  │  │
│  ┌─────────────┐  ┌─────────────┐  │  - Value Objects    │  │
│  │   HTTP API  │  │ Application │  │  - Events           │  │
│  │   Layer     │  │   Layer     │  └─────────────────────┘  │
│  └─────────────┘  └─────────────┘                           │
├─────────────────────────────────────────────────────────────┤
│                   Infrastructure Layer                      │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   EF Core   │  │  Blob       │  │    Logging          │  │
│  │   Data      │  │  Storage    │  │  (Serilog+ES)       │  │
│  │   Access    │  │             │  │                     │  │
│  └─────────────┘  └─────────────┘  └─────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

## 🔧 Composants Techniques

### **1. Contrôleurs (Controllers)**

#### **DemoController**
- **Responsabilités** : Endpoints de démonstration et tests
- **Route** : `/api/file-management/demo`
- **Méthodes** :
  - `GET hello` : Endpoint de test hello world
  - `GET hello-authorized` : Endpoint de test avec authentification

#### **HomeController** 
- **Responsabilités** : Redirection vers Swagger UI
- **Route** : `/`
- **Méthodes** :
  - `GET Index` : Redirige vers `/swagger`

### **2. Services Métier (Application Layer)**

#### **FileManagementAppService**
```csharp
public interface IFileManagementAppService : IApplicationService
{
    Task<FileDto> GetAsync(Guid id);
    Task<PagedResultDto<FileDto>> GetListAsync(GetFilesInput input);
    Task<FileDto> UploadAsync(FileUploadDto input);
    Task<Stream> DownloadAsync(Guid id);
    Task<FileDto> UpdateAsync(Guid id, FileUpdateDto input);
    Task DeleteAsync(Guid id);
    Task<FileDto> ShareAsync(Guid id, FileShareDto input);
    Task<FilePermissionsDto> GetPermissionsAsync(Guid id);
}
```

#### **FileSearchAppService**
```csharp
public interface IFileSearchAppService : IApplicationService
{
    Task<FileSearchResultDto> SearchAsync(FileSearchInput input);
    Task<List<FileFacetDto>> GetFacetsAsync(FileSearchInput input);
    Task<FileStatisticsDto> GetStatisticsAsync(FileStatisticsInput input);
}
```

### **3. Modèles de Domaine (Domain Layer)**

#### **File Entity**
```csharp
public class File : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual string FileName { get; set; }
    public virtual string OriginalFileName { get; set; }
    public virtual string FileType { get; set; }
    public virtual long FileSize { get; set; }
    public virtual Guid OwnerId { get; set; }
    public virtual string OwnerName { get; set; }
    public virtual bool IsPublic { get; set; }
    public virtual int DownloadCount { get; set; }
    public virtual FileMetadata Metadata { get; set; }
    public virtual List<FilePermission> Permissions { get; set; }
    
    // Méthodes de domaine
    public void IncrementDownloadCount();
    public void UpdateMetadata(FileMetadata metadata);
    public void AddPermission(FilePermission permission);
    public void RemovePermission(Guid userId);
    public bool CanAccess(Guid userId, string permission);
}
```

#### **FileMetadata Value Object**
```csharp
public class FileMetadata : ValueObject
{
    public string Description { get; private set; }
    public List<string> Tags { get; private set; }
    public string Category { get; private set; }
    public Dictionary<string, string> CustomProperties { get; private set; }
    
    public FileMetadata(string description, List<string> tags, string category)
    {
        Description = description;
        Tags = tags ?? new List<string>();
        Category = category;
        CustomProperties = new Dictionary<string, string>();
    }
    
    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Description;
        yield return Category;
    }
}
```

### **4. Infrastructure Data Access**

#### **DbContext Principal**
```csharp
public class FileManagementServiceDbContext : AbpDbContext<FileManagementServiceDbContext>
{
    public DbSet<File> Files { get; set; }
    public DbSet<FilePermission> FilePermissions { get; set; }
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        builder.Entity<File>(b =>
        {
            b.ToTable("Files");
            b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            b.Property(x => x.OriginalFileName).IsRequired().HasMaxLength(255);
            b.Property(x => x.FileType).IsRequired().HasMaxLength(100);
            b.Property(x => x.OwnerId).IsRequired();
            b.Property(x => x.OwnerName).IsRequired().HasMaxLength(100);
            
            b.HasIndex(x => new { x.OwnerId, x.FileName });
            b.HasIndex(x => x.FileType);
            b.HasIndex(x => new { x.IsPublic, x.CreationTime });
            
            b.OwnsOne(x => x.Metadata, metadata =>
            {
                metadata.Property(x => x.Description).HasMaxLength(500);
                metadata.Property(x => x.Category).HasMaxLength(100);
            });
        });
        
        builder.Entity<FilePermission>(b =>
        {
            b.ToTable("FilePermissions");
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.Permission).IsRequired().HasMaxLength(50);
            
            b.HasIndex(x => new { x.FileId, x.UserId });
        });
    }
}
```

## 🛠️ Configuration Technique

### **Configuration AppSettings**
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=CMIBills_FileManagement;Username=admin;Password=password",
    "Redis": "localhost:6379"
  },
  "ElasticSearch": {
    "Url": "http://localhost:9200",
    "IsLoggingEnabled": true,
    "IndexFormat": "cmibills-filemanagement-{0:yyyy.MM}"
  },
  "Auth": {
    "Authority": "https://keycloak.cmibills.ma/auth/realms/cmibills",
    "Audience": "file-management-service"
  },
  "FileManagement": {
    "MaxFileSize": 104857600,
    "AllowedFileTypes": ["pdf", "doc", "docx", "jpg", "jpeg", "png", "gif"],
    "StorageProvider": "Database",
    "EnableCompression": true,
    "EnableEncryption": true
  },
  "BlobStorage": {
    "Provider": "Database",
    "ContainerName": "files",
    "EnableCdn": false
  }
}
```

### **Dépendances NuGet Principales**
```xml
<!-- ABP Framework -->
<PackageReference Include="Volo.FileManagement.EntityFrameworkCore" Version="9.2.0" />
<PackageReference Include="Volo.FileManagement.Application" Version="9.2.0" />
<PackageReference Include="Volo.FileManagement.HttpApi" Version="9.2.0" />
<PackageReference Include="Volo.Abp.EntityFrameworkCore.PostgreSql" Version="9.2.0" />
<PackageReference Include="Volo.Abp.BlobStoring.Database.EntityFrameworkCore" Version="9.2.0" />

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
    options.AddPolicy("FileRead", policy =>
        policy.RequireClaim("permission", "FileManagement.Files.Read"));
    
    options.AddPolicy("FileWrite", policy =>
        policy.RequireClaim("permission", "FileManagement.Files.Write"));
    
    options.AddPolicy("FileDelete", policy =>
        policy.RequireClaim("permission", "FileManagement.Files.Delete"));
    
    options.AddPolicy("FileShare", policy =>
        policy.RequireClaim("permission", "FileManagement.Files.Share"));
});
```

### **Permissions ABP**
```csharp
public class FileManagementServicePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var fileManagementGroup = context.AddGroup("FileManagement");
        
        var filesPermission = fileManagementGroup.AddPermission("FileManagement.Files");
        filesPermission.AddChild("FileManagement.Files.Read");
        filesPermission.AddChild("FileManagement.Files.Write");
        filesPermission.AddChild("FileManagement.Files.Delete");
        filesPermission.AddChild("FileManagement.Files.Share");
        filesPermission.AddChild("FileManagement.Files.Upload");
        filesPermission.AddChild("FileManagement.Files.Download");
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
        IndexFormat = "cmibills-filemanagement-{0:yyyy.MM}",
        ModifyConnectionSettings = conn => conn.BasicAuthentication("elastic", "password")
    })
    .Enrich.WithProperty("Service", "FileManagementService")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName();
```

### **Métriques Prometheus**
```csharp
public class FileManagementMetrics
{
    private readonly Counter _filesUploadedCounter = Metrics.CreateCounter(
        "cmibills_files_uploaded_total", 
        "Number of files uploaded", 
        new CounterConfiguration { LabelNames = new[] { "file_type", "category" } });
    
    private readonly Counter _filesDownloadedCounter = Metrics.CreateCounter(
        "cmibills_files_downloaded_total", 
        "Number of files downloaded",
        new CounterConfiguration { LabelNames = new[] { "file_type" } });
    
    private readonly Histogram _fileUploadDuration = Metrics.CreateHistogram(
        "cmibills_file_upload_duration_seconds", 
        "Duration of file upload operations",
        new HistogramConfiguration { LabelNames = new[] { "file_type", "file_size" } });
    
    private readonly Gauge _totalFilesGauge = Metrics.CreateGauge(
        "cmibills_total_files", 
        "Total number of files stored");
    
    public void IncrementFilesUploaded(string fileType, string category) => 
        _filesUploadedCounter.WithLabels(fileType, category).Inc();
    
    public void RecordFileUploadDuration(string fileType, string fileSize, double durationSeconds) => 
        _fileUploadDuration.WithLabels(fileType, fileSize).Observe(durationSeconds);
}
```

### **Health Checks**
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "redis")
    .AddCheck<FileStorageHealthCheck>("file_storage");
```

## 🚀 Performance et Scaling

### **Optimisations Base de Données**
- Index sur les champs de recherche fréquents (ownerId, fileName, fileType)
- Pagination pour toutes les listes
- Cache Redis pour les métadonnées fréquemment accédées
- Requêtes optimisées avec EF Core Includes

### **Configuration Redis Cache**
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = configuration.GetConnectionString("Redis");
    options.InstanceName = "FileManagementService:";
});
```

### **Gestion des Fichiers**
```csharp
public class FileStorageService : ITransientDependency
{
    private readonly IBlobContainer _blobContainer;
    private readonly ILogger<FileStorageService> _logger;
    
    public async Task<FileStorageResult> StoreFileAsync(Stream fileStream, string fileName, string contentType)
    {
        var fileId = Guid.NewGuid();
        var blobName = $"{fileId}/{fileName}";
        
        try
        {
            await _blobContainer.SaveAsync(blobName, fileStream);
            
            return new FileStorageResult
            {
                FileId = fileId,
                BlobName = blobName,
                Success = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store file {FileName}", fileName);
            throw;
        }
    }
    
    public async Task<Stream> GetFileAsync(string blobName)
    {
        return await _blobContainer.GetAsync(blobName);
    }
}
```

## 🔧 Migrations et Déploiement

### **Commandes EF Core**
```bash
# Créer une migration
dotnet ef migrations add InitialCreate --project CMIBills.FileManagementService

# Appliquer les migrations
dotnet ef database update --project CMIBills.FileManagementService

# Générer un script SQL
dotnet ef migrations script --project CMIBills.FileManagementService
```

### **Dockerfile Configuration**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44370

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.FileManagementService.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.FileManagementService.dll"]
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🏗️ Architecture validée** : Microservices DDD avec ABP  
**🔧 Stack technique** : .NET 9 + PostgreSQL + Blob Storage  
**👥 Public cible** : Architectes, Lead Developers
