# 🔧 Spécifications Techniques - Notification Service

## 🏗️ Architecture Technique

### **Pattern Architectural**
- **Style** : Microservice RESTful avec ABP Framework
- **Framework** : ASP.NET Core 9.0 + ABP Framework 9.2.0
- **Pattern** : Domain-Driven Design (DDD) avec Clean Architecture
- **Stockage** : PostgreSQL + Queue System
- **API** : RESTful avec convention REST

### **Diagramme d'Architecture**
```
┌─────────────────────────────────────────────────────────────┐
│                Notification Service                        │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   Contrôle  │  │    Service  │  │      Domain         │  │
│  │   -lers     │  │    Layer    │  │      Layer          │  │
│  │             │  │             │  │  - Notification     │  │
│  └─────────────┘  └─────────────┘  │    Entity           │  │
│                                    │  - Repositories     │  │
│  ┌─────────────┐  ┌─────────────┐  │  - Domain Services  │  │
│  │   HTTP API  │  │ Application │  │  - Value Objects    │  │
│  │   Layer     │  │   Layer     │  │  - Events           │  │
│  └─────────────┘  └─────────────┘  └─────────────────────┘  │
├─────────────────────────────────────────────────────────────┤
│                   Infrastructure Layer                      │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │   EF Core   │  │  Queue      │  │    Logging          │  │
│  │   Data      │  │  System     │  │  (Serilog+ES)       │  │
│  │   Access    │  │             │  │                     │  │
│  └─────────────┘  └─────────────┘  └─────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

## 🔧 Composants Techniques

### **1. Contrôleurs (Controllers)**

#### **DemoController**
- **Responsabilités** : Endpoints de démonstration et tests
- **Route** : `/api/notification/demo`
- **Méthodes** :
  - `GET hello` : Endpoint de test hello world
  - `GET hello-authorized` : Endpoint de test avec authentification

#### **HomeController** 
- **Responsabilités** : Redirection vers Swagger UI
- **Route** : `/`
- **Méthodes** :
  - `GET Index` : Redirige vers `/swagger`

### **2. Services Métier (Application Layer)**

#### **NotificationAppService**
```csharp
public interface INotificationAppService : IApplicationService
{
    // Gestion des notifications
    Task<NotificationDto> GetNotificationAsync(Guid id);
    Task<PagedResultDto<NotificationDto>> GetNotificationsAsync(GetNotificationsInput input);
    Task<NotificationDto> SendNotificationAsync(SendNotificationDto input);
    Task<BulkNotificationResultDto> SendBulkNotificationsAsync(SendBulkNotificationsDto input);
    Task<NotificationDto> UpdateNotificationAsync(Guid id, UpdateNotificationDto input);
    Task DeleteNotificationAsync(Guid id);
    
    // Gestion des templates
    Task<NotificationTemplateDto> GetTemplateAsync(Guid id);
    Task<PagedResultDto<NotificationTemplateDto>> GetTemplatesAsync(GetTemplatesInput input);
    Task<NotificationTemplateDto> CreateTemplateAsync(CreateTemplateDto input);
    Task<NotificationTemplateDto> UpdateTemplateAsync(Guid id, UpdateTemplateDto input);
    Task DeleteTemplateAsync(Guid id);
    
    // Gestion des préférences
    Task<UserNotificationPreferencesDto> GetUserPreferencesAsync(Guid userId);
    Task UpdateUserPreferencesAsync(Guid userId, UpdateUserPreferencesDto input);
    
    // Statistiques et rapports
    Task<NotificationStatisticsDto> GetStatisticsAsync(GetStatisticsInput input);
    Task<NotificationReportDto> GenerateReportAsync(GenerateReportInput input);
}
```

### **3. Modèles de Domaine (Domain Layer)**

#### **Notification Entity**
```csharp
public class Notification : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid UserId { get; set; }
    public virtual string UserName { get; set; }
    public virtual string Type { get; set; }
    public virtual string Title { get; set; }
    public virtual string Message { get; set; }
    public virtual string Channel { get; set; }
    public virtual NotificationStatus Status { get; set; }
    public virtual NotificationPriority Priority { get; set; }
    public virtual DateTime? ScheduledAt { get; set; }
    public virtual DateTime? SentAt { get; set; }
    public virtual DateTime? ReadAt { get; set; }
    public virtual string Metadata { get; set; }
    public virtual List<NotificationAttachment> Attachments { get; set; }
    public virtual int RetryCount { get; set; }
    public virtual string ErrorMessage { get; set; }
    
    // Méthodes de domaine
    public void MarkAsSent(DateTime sentAt);
    public void MarkAsRead(DateTime readAt);
    public void MarkAsFailed(string errorMessage);
    public void IncrementRetryCount();
    public bool CanRetry();
    public void UpdateStatus(NotificationStatus status);
}
```

#### **NotificationTemplate Entity**
```csharp
public class NotificationTemplate : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual string Name { get; set; }
    public virtual string Type { get; set; }
    public virtual string Channel { get; set; }
    public virtual string Subject { get; set; }
    public virtual string Body { get; set; }
    public virtual string Variables { get; set; }
    public virtual bool IsActive { get; set; }
    public virtual string Language { get; set; }
    
    // Méthodes de domaine
    public void Activate();
    public void Deactivate();
    public void UpdateContent(string subject, string body);
    public List<string> GetVariables();
    public string ProcessTemplate(Dictionary<string, string> variables);
}
```

#### **UserNotificationPreferences Entity**
```csharp
public class UserNotificationPreferences : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid UserId { get; set; }
    public virtual string UserName { get; set; }
    public virtual string Preferences { get; set; }
    public virtual string QuietHours { get; set; }
    public virtual string Language { get; set; }
    
    // Méthodes de domaine
    public void UpdatePreferences(NotificationPreferences preferences);
    public void UpdateQuietHours(QuietHours quietHours);
    public void UpdateLanguage(string language);
    public NotificationPreferences GetPreferences();
    public QuietHours GetQuietHours();
    public bool IsNotificationAllowed(string type, string channel, DateTime dateTime);
}
```

### **4. Infrastructure Data Access**

#### **DbContext Principal**
```csharp
public class NotificationDbContext : AbpDbContext<NotificationDbContext>
{
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<NotificationTemplate> NotificationTemplates { get; set; }
    public DbSet<UserNotificationPreferences> UserNotificationPreferences { get; set; }
    public DbSet<NotificationAttachment> NotificationAttachments { get; set; }
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        builder.Entity<Notification>(b =>
        {
            b.ToTable("Notifications");
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.UserName).IsRequired().HasMaxLength(100);
            b.Property(x => x.Type).IsRequired().HasMaxLength(50);
            b.Property(x => x.Title).IsRequired().HasMaxLength(255);
            b.Property(x => x.Message).IsRequired().HasMaxLength(2000);
            b.Property(x => x.Channel).IsRequired().HasMaxLength(20);
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Priority).IsRequired();
            b.Property(x => x.Metadata).HasColumnType("jsonb");
            
            b.HasIndex(x => new { x.UserId, x.CreatedAt });
            b.HasIndex(x => new { x.Type, x.Status });
            b.HasIndex(x => new { x.Channel, x.Status });
            b.HasIndex(x => x.ScheduledAt);
        });
        
        builder.Entity<NotificationTemplate>(b =>
        {
            b.ToTable("NotificationTemplates");
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
            b.Property(x => x.Type).IsRequired().HasMaxLength(50);
            b.Property(x => x.Channel).IsRequired().HasMaxLength(20);
            b.Property(x => x.Subject).IsRequired().HasMaxLength(255);
            b.Property(x => x.Body).IsRequired().HasMaxLength(5000);
            b.Property(x => x.Variables).HasColumnType("jsonb");
            b.Property(x => x.Language).HasMaxLength(10);
            
            b.HasIndex(x => new { x.Type, x.Channel, x.IsActive });
            b.HasIndex(x => x.Language);
        });
        
        builder.Entity<UserNotificationPreferences>(b =>
        {
            b.ToTable("UserNotificationPreferences");
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.UserName).IsRequired().HasMaxLength(100);
            b.Property(x => x.Preferences).HasColumnType("jsonb");
            b.Property(x => x.QuietHours).HasColumnType("jsonb");
            b.Property(x => x.Language).HasMaxLength(10);
            
            b.HasIndex(x => x.UserId).IsUnique();
        });
    }
}
```

## 🛠️ Configuration Technique

### **Configuration AppSettings**
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=CMIBills_Notification;Username=admin;Password=password",
    "Redis": "localhost:6379"
  },
  "ElasticSearch": {
    "Url": "http://localhost:9200",
    "IsLoggingEnabled": true,
    "IndexFormat": "cmibills-notification-{0:yyyy.MM}"
  },
  "Auth": {
    "Authority": "https://keycloak.cmibills.ma/auth/realms/cmibills",
    "Audience": "notification-service"
  },
  "Notification": {
    "MaxRetryCount": 3,
    "RetryDelayMinutes": 5,
    "BatchSize": 100,
    "QueueName": "notifications",
    "EnableBatching": true,
    "EnableScheduling": true
  },
  "Providers": {
    "Email": {
      "SmtpHost": "smtp.gmail.com",
      "SmtpPort": 587,
      "Username": "noreply@cmibills.ma",
      "Password": "password",
      "EnableSsl": true
    },
    "Sms": {
      "Provider": "Twilio",
      "AccountSid": "your_account_sid",
      "AuthToken": "your_auth_token",
      "FromNumber": "+1234567890"
    },
    "Push": {
      "Provider": "Firebase",
      "ServerKey": "your_server_key",
      "SenderId": "your_sender_id"
    }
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
    options.AddPolicy("NotificationRead", policy =>
        policy.RequireClaim("permission", "Notification.Read"));
    
    options.AddPolicy("NotificationWrite", policy =>
        policy.RequireClaim("permission", "Notification.Write"));
    
    options.AddPolicy("NotificationSend", policy =>
        policy.RequireClaim("permission", "Notification.Send"));
    
    options.AddPolicy("NotificationManage", policy =>
        policy.RequireClaim("permission", "Notification.Manage"));
});
```

### **Permissions ABP**
```csharp
public class NotificationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var notificationGroup = context.AddGroup("Notification");
        
        var notificationPermission = notificationGroup.AddPermission("Notification.Notifications");
        notificationPermission.AddChild("Notification.Notifications.Read");
        notificationPermission.AddChild("Notification.Notifications.Write");
        notificationPermission.AddChild("Notification.Notifications.Send");
        notificationPermission.AddChild("Notification.Notifications.Delete");
        
        var templatePermission = notificationGroup.AddPermission("Notification.Templates");
        templatePermission.AddChild("Notification.Templates.Read");
        templatePermission.AddChild("Notification.Templates.Write");
        templatePermission.AddChild("Notification.Templates.Delete");
        
        var preferencesPermission = notificationGroup.AddPermission("Notification.Preferences");
        preferencesPermission.AddChild("Notification.Preferences.Read");
        preferencesPermission.AddChild("Notification.Preferences.Write");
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
        IndexFormat = "cmibills-notification-{0:yyyy.MM}",
        ModifyConnectionSettings = conn => conn.BasicAuthentication("elastic", "password")
    })
    .Enrich.WithProperty("Service", "NotificationService")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName();
```

### **Métriques Prometheus**
```csharp
public class NotificationMetrics
{
    private readonly Counter _notificationsSentCounter = Metrics.CreateCounter(
        "cmibills_notifications_sent_total", 
        "Number of notifications sent", 
        new CounterConfiguration { LabelNames = new[] { "type", "channel", "status" } });
    
    private readonly Counter _notificationsDeliveredCounter = Metrics.CreateCounter(
        "cmibills_notifications_delivered_total", 
        "Number of notifications delivered",
        new CounterConfiguration { LabelNames = new[] { "type", "channel" } });
    
    private readonly Counter _notificationsFailedCounter = Metrics.CreateCounter(
        "cmibills_notifications_failed_total", 
        "Number of notifications failed",
        new CounterConfiguration { LabelNames = new[] { "type", "channel", "error_type" } });
    
    private readonly Histogram _notificationProcessingDuration = Metrics.CreateHistogram(
        "cmibills_notification_processing_duration_seconds", 
        "Duration of notification processing",
        new HistogramConfiguration { LabelNames = new[] { "type", "channel" } });
    
    private readonly Gauge _notificationsInQueue = Metrics.CreateGauge(
        "cmibills_notifications_in_queue", 
        "Number of notifications in queue");
    
    public void IncrementNotificationsSent(string type, string channel, string status) => 
        _notificationsSentCounter.WithLabels(type, channel, status).Inc();
    
    public void RecordNotificationProcessingDuration(string type, string channel, double durationSeconds) => 
        _notificationProcessingDuration.WithLabels(type, channel).Observe(durationSeconds);
}
```

### **Health Checks**
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "redis")
    .AddCheck<NotificationServiceHealthCheck>("notification_service");
```

## 🚀 Performance et Scaling

### **Optimisations Base de Données**
- Index sur les champs de recherche fréquents (userId, type, status, channel)
- Pagination pour toutes les listes
- Cache Redis pour les templates fréquemment utilisés
- Requêtes optimisées avec EF Core Includes

### **Configuration Redis Cache**
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = configuration.GetConnectionString("Redis");
    options.InstanceName = "NotificationService:";
});
```

### **Traitement des Notifications**
```csharp
public class NotificationProcessor : ITransientDependency
{
    private readonly ILogger<NotificationProcessor> _logger;
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailProvider _emailProvider;
    private readonly ISmsProvider _smsProvider;
    private readonly IPushProvider _pushProvider;
    
    public async Task<NotificationResult> ProcessNotificationAsync(Notification notification)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            // Sélectionner le fournisseur approprié
            var provider = GetProvider(notification.Channel);
            
            // Traiter la notification
            var result = await provider.SendAsync(notification);
            
            stopwatch.Stop();
            
            // Mettre à jour le statut
            if (result.Success)
            {
                notification.MarkAsSent(DateTime.UtcNow);
            }
            else
            {
                notification.MarkAsFailed(result.ErrorMessage);
            }
            
            await _notificationRepository.UpdateAsync(notification);
            
            return new NotificationResult
            {
                Success = result.Success,
                ProcessingTime = stopwatch.Elapsed,
                ErrorMessage = result.ErrorMessage
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process notification {NotificationId}", notification.Id);
            notification.MarkAsFailed(ex.Message);
            await _notificationRepository.UpdateAsync(notification);
            throw;
        }
    }
    
    private INotificationProvider GetProvider(string channel)
    {
        return channel switch
        {
            "email" => _emailProvider,
            "sms" => _smsProvider,
            "push" => _pushProvider,
            _ => throw new NotSupportedException($"Channel {channel} is not supported")
        };
    }
}
```

## 🔧 Migrations et Déploiement

### **Commandes EF Core**
```bash
# Créer une migration
dotnet ef migrations add InitialCreate --project CMIBills.Notification

# Appliquer les migrations
dotnet ef database update --project CMIBills.Notification

# Générer un script SQL
dotnet ef migrations script --project CMIBills.Notification
```

### **Dockerfile Configuration**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44400

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.Notification.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.Notification.dll"]
```

---

**🔄 Dernière mise à jour** : 08/09/2025  
**🏗️ Architecture validée** : Microservices DDD avec ABP  
**🔧 Stack technique** : .NET 9 + PostgreSQL + Queue System  
**👥 Public cible** : Architectes, Lead Developers
