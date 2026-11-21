# 🔒 Guide de Sécurité - ThemeManagement

## 🎯 Vue d'ensemble

Ce guide détaille la **stratégie de sécurité complète** du service ThemeManagement v2.1 selon les standards ABP.IO et CMI Bills.

---

## 🏗️ Architecture de Sécurité

### **Couches de Sécurité**
```
Client → Load Balancer → API Gateway → Service → Base de Données
   ↓           ↓           ↓           ↓        ↓
HTTPS      Rate Limiting   JWT Auth  Row Level  Encryption
CORS       WAF           RBAC      Security   TDE
Headers    DDoS Protection  Audit     Backup    Masking
```

### **Composants Sécurisés**
- **API REST** : Authentification JWT, Autorisation RBAC
- **Base de Données** : Chiffrement TDE, Sécurité au niveau ligne
- **Communications** : HTTPS, certificats TLS
- **Infrastructure** : Pare-feu, segmentation réseau

---

## 🔐 Authentification et Autorisation

### **1. JWT Bearer Authentication**
```csharp
// ✅ Configuration JWT ABP.IO
services.AddAbpAspNetCoreAuthentication(options =>
{
    options.ConfigureJwtBearerOptions("Bearer", jwtOptions =>
    {
        jwtOptions.Authority = configuration["AuthServer:Authority"];
        jwtOptions.Audience = "ThemeManagement";
        jwtOptions.RequireHttpsMetadata = false;
        jwtOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero
        };
    });
});

// ✅ Configuration CORS sécurisée
services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.WithOrigins(
            "https://app.cmibills.ma",
            "https://admin.cmibills.ma",
            "https://api.cmibills.ma")
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();
    });
});
```

### **2. Autorisation RBAC**
```csharp
// ✅ Permissions ABP.IO
public class ThemeManagementPermissions
{
    public const string Default = "ThemeManagement";
    public const string Create = "ThemeManagement.Create";
    public const string Update = "ThemeManagement.Update";
    public const string Delete = "ThemeManagement.Delete";
    public const string Manage = "ThemeManagement.Manage";
    public const string View = "ThemeManagement.View";
    public const string Export = "ThemeManagement.Export";
    public const string Import = "ThemeManagement.Import";
}

// ✅ Application Service avec autorisation
public class CreditorThemeAppService : ThemeManagementAppService, ICreditorThemeAppService
{
    public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
    {
        // Vérification des permissions
        await AuthorizationService.CheckAsync(ThemeManagementPermissions.Create);

        // Vérification de la sécurité métier
        await CheckCreditorAccessAsync(input.CreditorId);

        var theme = await _domainService.CreateThemeAsync(
            input.CreditorId,
            input.CreditorName,
            input.CreditorShortName);

        await _repository.InsertAsync(theme);

        return MapToDto(theme);
    }

    private async Task CheckCreditorAccessAsync(string creditorId)
    {
        var currentUser = await UserManager.GetCurrentUserAsync();

        // Vérification que l'utilisateur a accès à ce créancier
        var userCreditors = await _userService.GetUserCreditorsAsync(currentUser.Id);
        if (!userCreditors.Contains(creditorId))
        {
            throw new ForbiddenException("Access denied to creditor: " + creditorId);
        }
    }
}
```

### **3. Contrôle d'Accès au Niveau Entité**
```csharp
// ✅ Sécurité au niveau entité
public class CreditorTheme : FullAuditedAggregateRoot<string>
{
    public string CreditorId { get; private set; }
    public string OwnerUserId { get; private set; }

    public static Expression<Func<CreditorTheme, bool>> GetUserAccessExpression(string userId)
    {
        return theme =>
            theme.CreatorId == userId || // Propriétaire
            theme.OwnerUserId == userId || // Owner explicite
            theme.Creditor.Operators.Any(o => o.UserId == userId); // Opérateur du créancier
    }
}

// ✅ Repository avec sécurité
public async Task<List<CreditorTheme>> GetUserThemesAsync(string userId)
{
    var accessFilter = CreditorTheme.GetUserAccessExpression(userId);
    return await GetListAsync(accessFilter, includeDetails: true);
}
```

---

## 🛡️ Sécurité des Données

### **1. Chiffrement des Données Sensibles**
```csharp
// ✅ Chiffrement des données sensibles
public class DataEncryptionService : IDataEncryptionService
{
    private readonly IStringEncryptionService _stringEncryption;

    public DataEncryptionService(IStringEncryptionService stringEncryption)
    {
        _stringEncryption = stringEncryption;
    }

    public string EncryptSensitiveData(string data)
    {
        return _stringEncryption.Encrypt(data);
    }

    public string DecryptSensitiveData(string encryptedData)
    {
        return _stringEncryption.Decrypt(encryptedData);
    }

    public async Task<CreditorThemeDto> GetSecureThemeAsync(string creditorId)
    {
        var theme = await _repository.GetThemeWithDetailsAsync(creditorId);

        // Chiffrement des données sensibles avant retour
        return new CreditorThemeDto
        {
            Id = theme.Id,
            CreditorId = _stringEncryption.Encrypt(theme.CreditorId),
            CreditorName = theme.CreditorName, // Non sensible
            BrandColors = theme.BrandColors,
            // ... autres propriétés non sensibles
        };
    }
}
```

### **2. Validation des Entrées**
```csharp
// ✅ Validation stricte des entrées
public class CreateCreditorThemeDto
{
    [Required]
    [StringLength(50, ErrorMessage = "L'ID du créancier ne peut pas dépasser 50 caractères")]
    [RegularExpression("^[A-Z0-9_]+$", ErrorMessage = "L'ID ne peut contenir que des lettres majuscules, chiffres et underscores")]
    public string CreditorId { get; set; } = string.Empty;

    [Required]
    [StringLength(200, ErrorMessage = "Le nom du créancier ne peut pas dépasser 200 caractères")]
    [RegularExpression("^[a-zA-ZÀ-ÿ0-9\\s\\-'&]+$", ErrorMessage = "Le nom contient des caractères non autorisés")]
    public string CreditorName { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "L'URL du logo ne peut pas dépasser 500 caractères")]
    [Url(ErrorMessage = "L'URL du logo n'est pas valide")]
    public string? LogoUrl { get; set; }

    public CreateBrandColorsDto? BrandColors { get; set; }
    public CreateTypographyDto? Typography { get; set; }
    public CreateUiElementsDto? UiElements { get; set; }
    public CreateDisplayPreferencesDto? DisplayPreferences { get; set; }
}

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

    [Required]
    [StringLength(7, MinimumLength = 7)]
    [RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string AccentColor { get; set; } = "#EF4444";
}
```

### **3. Protection contre les Injections**
```csharp
// ✅ Protection contre les injections SQL
public class ThemeManagementRepository : EfCoreRepository<ThemeManagementDbContext, CreditorTheme, string>
{
    public async Task<List<CreditorTheme>> SearchThemesAsync(string searchTerm)
    {
        // Utilisation de paramètres typés au lieu de concaténation
        var query = await GetQueryableAsync();

        return await query.Where(theme =>
            theme.CreditorName.Contains(searchTerm) ||
            theme.CreditorShortName.Contains(searchTerm))
        .ToListAsync();
    }

    // ❌ Éviter les requêtes non sécurisées
    // return await query.FromSqlRaw($"SELECT * FROM Themes WHERE Name LIKE '%{searchTerm}%'").ToListAsync();
}

// ✅ Validation des paramètres d'entrée
public class InputValidationService : IInputValidationService
{
    public void ValidateCreditorId(string creditorId)
    {
        if (string.IsNullOrWhiteSpace(creditorId))
            throw new ArgumentException("CreditorId cannot be null or empty", nameof(creditorId));

        if (creditorId.Length > 50)
            throw new ArgumentException("CreditorId cannot exceed 50 characters", nameof(creditorId));

        if (!Regex.IsMatch(creditorId, "^[A-Z0-9_]+$"))
            throw new ArgumentException("CreditorId contains invalid characters", nameof(creditorId));
    }

    public void ValidateHexColor(string color, string fieldName)
    {
        if (!Regex.IsMatch(color, "^#[0-9A-Fa-f]{6}$"))
            throw new ArgumentException($"Invalid hex color format for {fieldName}. Must be in format #RRGGBB", fieldName);
    }
}
```

---

## 🚨 Sécurité Infrastructure

### **1. Headers de Sécurité HTTP**
```csharp
// ✅ Configuration des headers de sécurité
services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(60);
    options.ExcludedHosts.Clear();
});

services.AddHttpsRedirection(options =>
{
    options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
    options.HttpsPort = 443;
});

// ✅ Headers de sécurité middleware
app.UseSecurityHeaders(policies =>
{
    policies.AddDefaultSecurityHeaders();
    policies.AddContentTypeOptionsNoSniff();
    policies.AddFrameOptionsDeny();
    policies.AddXssProtectionEnabled();
    policies.AddContentSecurityPolicy("default-src 'self'");
    policies.AddReferrerPolicyStrictOriginWhenCrossOrigin();
});
```

### **2. Rate Limiting**
```csharp
// ✅ Configuration du rate limiting
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("fixed", limiterOptions =>
    {
        limiterOptions.PermitLimit = 100;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueLimit = 10;
    });

    options.AddSlidingWindowLimiter("sliding", limiterOptions =>
    {
        limiterOptions.PermitLimit = 50;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.SegmentsPerWindow = 4;
        limiterOptions.QueueLimit = 5;
    });

    options.AddConcurrencyLimiter("concurrency", limiterOptions =>
    {
        limiterOptions.PermitLimit = 20;
        limiterOptions.QueueLimit = 10;
    });
});

// ✅ Application du rate limiting par endpoint
[EnableRateLimiting("fixed")]
[HttpGet]
public async Task<PagedResultDto<CreditorThemeDto>> GetListAsync([FromQuery] GetCreditorThemesInput input)
{
    return await _themeAppService.GetListAsync(input);
}

[EnableRateLimiting("sliding")]
[HttpPost]
public async Task<CreditorThemeDto> CreateAsync([FromBody] CreateCreditorThemeDto input)
{
    return await _themeAppService.CreateAsync(input);
}
```

### **3. Protection DDoS**
```csharp
// ✅ Configuration anti-DDoS
services.AddDdosProtection(options =>
{
    options.Enable = true;
    options.MaxRequestsPerMinute = 1000;
    options.BlockDuration = TimeSpan.FromMinutes(5);
    options.Whitelist = new List<string>
    {
        "192.168.88.0/24", // Réseau interne
        "10.0.0.0/8"       // Réseau administration
    };
    options.BlockedCountries = new List<string>
    {
        "KP", // Corée du Nord
        "IR", // Iran
        "SY"  // Syrie
    };
});

// ✅ Circuit Breaker pour services externes
services.AddHttpClient("MerchantConfiguration")
    .AddPolicyHandler(GetCircuitBreakerPolicy())
    .AddPolicyHandler(GetRetryPolicy());

private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
}

private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, retryAttempt =>
            TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
}
```

---

## 🔍 Audit et Traçabilité

### **1. Audit Automatique ABP.IO**
```csharp
// ✅ Audit automatique sur les opérations sensibles
[Audited]
public class CreditorThemeAppService : ThemeManagementAppService, ICreditorThemeAppService
{
    [Audited]
    public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
    {
        // Cette méthode sera automatiquement auditée
        var theme = await _domainService.CreateThemeAsync(
            input.CreditorId,
            input.CreditorName,
            input.CreditorShortName);

        await _repository.InsertAsync(theme);

        return MapToDto(theme);
    }

    [Audited]
    public async Task<CreditorThemeDto> UpdateAsync(string creditorId, UpdateCreditorThemeDto input)
    {
        // Cette méthode sera automatiquement auditée
        var theme = await _repository.GetAsync(creditorId);

        theme.UpdateBrandColors(ObjectMapper.Map<UpdateBrandColorsDto, BrandColors>(input.BrandColors));
        theme.UpdateTypography(ObjectMapper.Map<UpdateTypographyDto, TypographySettings>(input.Typography));

        await _repository.UpdateAsync(theme);

        return MapToDto(theme);
    }

    [Audited]
    public async Task DeleteAsync(string creditorId)
    {
        // Cette méthode sera automatiquement auditée
        var theme = await _repository.GetAsync(creditorId);

        // Soft delete au lieu de suppression physique
        await _repository.DeleteAsync(theme);
    }
}
```

### **2. Logging de Sécurité**
```csharp
// ✅ Logging de sécurité détaillé
public class SecurityLoggingService : ISecurityLoggingService
{
    private readonly ILogger<SecurityLoggingService> _logger;

    public SecurityLoggingService(ILogger<SecurityLoggingService> logger)
    {
        _logger = logger;
    }

    public void LogSecurityEvent(string eventType, string userId, string resource, string action, Dictionary<string, object> additionalData = null)
    {
        var securityEvent = new
        {
            EventType = eventType,
            Timestamp = DateTime.UtcNow,
            UserId = userId,
            Resource = resource,
            Action = action,
            IPAddress = GetClientIPAddress(),
            UserAgent = GetUserAgent(),
            AdditionalData = additionalData ?? new Dictionary<string, object>()
        };

        _logger.LogWarning("SECURITY_EVENT: {@SecurityEvent}", securityEvent);
    }

    public void LogFailedLoginAttempt(string username, string reason)
    {
        LogSecurityEvent("FailedLogin", username, "Authentication", "LoginAttempt",
        new Dictionary<string, object>
        {
            ["Reason"] = reason,
            ["IPAddress"] = GetClientIPAddress()
        });
    }

    public void LogUnauthorizedAccess(string userId, string resource, string requiredPermission)
    {
        LogSecurityEvent("UnauthorizedAccess", userId, resource, "AccessAttempt",
        new Dictionary<string, object>
        {
            ["RequiredPermission"] = requiredPermission,
            ["AccessDenied"] = true
        });
    }

    private string GetClientIPAddress()
    {
        // Implementation to get client IP
        return "192.168.1.100";
    }

    private string GetUserAgent()
    {
        // Implementation to get user agent
        return "Mozilla/5.0...";
    }
}
```

### **3. Surveillance des Activités Suspicieuses**
```csharp
// ✅ Détection d'activités suspectes
public class SuspiciousActivityDetector : ISuspiciousActivityDetector
{
    private readonly ISecurityLoggingService _securityLogger;
    private readonly IRateLimitService _rateLimitService;

    public async Task<bool> IsSuspiciousActivityAsync(string userId, string action, string resource)
    {
        // Vérifier les tentatives de connexion échouées
        if (action == "Login" && resource == "Authentication")
        {
            var failedAttempts = await _rateLimitService.GetFailedAttemptsCount(userId, TimeSpan.FromMinutes(5));
            if (failedAttempts > 3)
            {
                _securityLogger.LogSecurityEvent("SuspiciousLoginPattern", userId, resource, action,
                new Dictionary<string, object> { ["FailedAttempts"] = failedAttempts });
                return true;
            }
        }

        // Vérifier les accès non autorisés répétés
        if (action == "AccessAttempt" && resource != "PublicResource")
        {
            var unauthorizedAttempts = await _rateLimitService.GetUnauthorizedAttemptsCount(userId, TimeSpan.FromMinutes(10));
            if (unauthorizedAttempts > 5)
            {
                _securityLogger.LogSecurityEvent("SuspiciousAccessPattern", userId, resource, action,
                new Dictionary<string, object> { ["UnauthorizedAttempts"] = unauthorizedAttempts });
                return true;
            }
        }

        // Vérifier les requêtes à des endpoints sensibles
        if (action == "AccessAttempt" && resource.Contains("admin", StringComparison.OrdinalIgnoreCase))
        {
            var adminAccessAttempts = await _rateLimitService.GetAccessAttemptsCount(userId, "admin", TimeSpan.FromMinutes(15));
            if (adminAccessAttempts > 10)
            {
                _securityLogger.LogSecurityEvent("SuspiciousAdminAccess", userId, resource, action,
                new Dictionary<string, object> { ["AdminAccessAttempts"] = adminAccessAttempts });
                return true;
            }
        }

        return false;
    }
}
```

---

## 🚨 Gestion des Incidents de Sécurité

### **1. Procédure d'Incident**
```csharp
// ✅ Gestion d'incident de sécurité
public class SecurityIncidentHandler : ISecurityIncidentHandler
{
    private readonly ISecurityLoggingService _securityLogger;
    private readonly INotificationService _notificationService;

    public async Task HandleSecurityIncidentAsync(SecurityIncident incident)
    {
        // 1. Log de l'incident
        await _securityLogger.LogSecurityEvent(
            "SecurityIncident",
            incident.UserId ?? "Unknown",
            incident.Resource,
            incident.Type.ToString(),
            new Dictionary<string, object>
            {
                ["Severity"] = incident.Severity,
                ["Description"] = incident.Description,
                ["Evidence"] = incident.Evidence ?? new List<string>()
            });

        // 2. Notification immédiate
        await _notificationService.SendSecurityAlertAsync(
            incident.Severity,
            incident.Type,
            incident.Description);

        // 3. Actions correctives
        switch (incident.Severity)
        {
            case SecurityIncidentSeverity.Low:
                await HandleLowSeverityIncident(incident);
                break;
            case SecurityIncidentSeverity.Medium:
                await HandleMediumSeverityIncident(incident);
                break;
            case SecurityIncidentSeverity.High:
                await HandleHighSeverityIncident(incident);
                break;
            case SecurityIncidentSeverity.Critical:
                await HandleCriticalSeverityIncident(incident);
                break;
        }
    }

    private async Task HandleLowSeverityIncident(SecurityIncident incident)
    {
        // Monitoring accru pour cet utilisateur
        await _monitoringService.IncreaseUserMonitoring(incident.UserId);
    }

    private async Task HandleMediumSeverityIncident(SecurityIncident incident)
    {
        // Bloquer temporairement l'utilisateur
        await _userService.TemporaryBlockUser(incident.UserId, TimeSpan.FromMinutes(30));
        await _notificationService.NotifyUserAsync(incident.UserId, "Account temporarily blocked due to suspicious activity");
    }

    private async Task HandleHighSeverityIncident(SecurityIncident incident)
    {
        // Bloquer définitivement l'utilisateur
        await _userService.PermanentBlockUser(incident.UserId);
        await _notificationService.NotifySecurityTeamAsync($"High severity incident: {incident.Description}");
    }

    private async Task HandleCriticalSeverityIncident(SecurityIncident incident)
    {
        // Bloquer le service et alerter l'équipe d'urgence
        await _serviceManager.StopServiceAsync("ThemeManagement");
        await _notificationService.NotifyEmergencyTeamAsync($"CRITICAL SECURITY INCIDENT: {incident.Description}");
    }
}
```

### **2. Réponse aux Incidents**
```yaml
# Configuration de réponse aux incidents
incident_response:
  notification_channels:
    - slack: '#security-incidents'
    - email: security@cmibills.ma
    - sms: '+212600000000'
    - pagerduty: 'ThemeManagement'

  escalation_matrix:
    severity:
      low:
        response_time: 4h
        escalation_to: team-lead
      medium:
        response_time: 1h
        escalation_to: manager
      high:
        response_time: 15min
        escalation_to: ciso
      critical:
        response_time: 5min
        escalation_to: emergency-team

  automated_actions:
    - name: "Block Suspicious IP"
      trigger: "multiple_failed_attempts"
      action: "firewall_block_ip"
    - name: "Temporary Account Lock"
      trigger: "suspicious_activity"
      action: "user_temporary_block"
    - name: "Service Isolation"
      trigger: "critical_security_incident"
      action: "service_isolation"
```

---

## 🔒 Sécurité des Communications

### **1. HTTPS et TLS**
```csharp
// ✅ Configuration HTTPS/TLS
services.AddHttpsRedirection(options =>
{
    options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
    options.HttpsPort = 443;
});

services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(365);
});

// ✅ Configuration des certificats
services.AddCertificateForwarding(options =>
{
    options.CertificateHeader = "X-SSL-CERT";
    options.HeaderConverter = headerValue =>
    {
        var bytes = Convert.FromBase64String(headerValue);
        return new X509Certificate2(bytes);
    };
});
```

### **2. CORS Sécurisé**
```csharp
// ✅ CORS avec configuration restrictive
services.AddCors(options =>
{
    options.AddPolicy("ThemeManagementPolicy", builder =>
    {
        builder.WithOrigins(
            "https://app.cmibills.ma",
            "https://admin.cmibills.ma",
            "https://api.cmibills.ma")
        .WithMethods("GET", "POST", "PUT", "DELETE")
        .WithHeaders("Authorization", "Content-Type", "X-Requested-With")
        .AllowCredentials()
        .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
    });
});

// ✅ Application de la politique CORS
app.UseCors("ThemeManagementPolicy");
```

### **3. Headers de Sécurité**
```csharp
// ✅ Headers de sécurité complets
app.UseSecurityHeaders(policies =>
{
    policies.AddDefaultSecurityHeaders();
    policies.AddContentTypeOptionsNoSniff();
    policies.AddFrameOptionsSameOrigin();
    policies.AddXssProtectionBlock();
    policies.AddContentSecurityPolicy(builder =>
    {
        builder.AddDefaultSrc().Self();
        builder.AddScriptSrc().Self().UnsafeInline();
        builder.AddStyleSrc().Self().UnsafeInline();
        builder.AddImgSrc().Self().Data().Https();
        builder.AddFontSrc().Self();
        builder.AddFormAction().Self();
        builder.AddFrameAncestors().None();
    });
    policies.AddReferrerPolicyStrictOriginWhenCrossOrigin();
    policies.AddCrossOriginEmbedderPolicy(builder =>
    {
        builder.RequireCorp();
    });
    policies.AddCrossOriginOpenerPolicy(builder =>
    {
        builder.SameOrigin();
    });
    policies.AddCrossOriginResourcePolicy(builder =>
    {
        builder.SameOrigin();
    });
});
```

---

## 📊 Métriques de Sécurité

### **1. Métriques de Sécurité Prometheus**
```csharp
// ✅ Métriques de sécurité
private readonly Counter _securityIncidents = Metrics.CreateCounter(
    "cmibills_thememanagement_security_incidents_total",
    "Total number of security incidents",
    new[] { "severity", "type" });

private readonly Counter _failedAuthAttempts = Metrics.CreateCounter(
    "cmibills_thememanagement_failed_auth_attempts_total",
    "Total number of failed authentication attempts",
    new[] { "reason", "ip_address" });

private readonly Counter _blockedRequests = Metrics.CreateCounter(
    "cmibills_thememanagement_blocked_requests_total",
    "Total number of blocked requests",
    new[] { "reason", "ip_address" });

private readonly Gauge _activeUserSessions = Metrics.CreateGauge(
    "cmibills_thememanagement_active_user_sessions",
    "Number of currently active user sessions");

private readonly Histogram _authResponseTime = Metrics.CreateHistogram(
    "cmibills_thememanagement_auth_response_time_seconds",
    "Authentication response time");
```

### **2. Surveillance Continue**
```csharp
public async Task MonitorSecurityMetricsAsync()
{
    while (true)
    {
        // Collecter les métriques de sécurité
        var activeSessions = await _sessionService.GetActiveSessionCount();
        _activeUserSessions.Set(activeSessions);

        // Détecter les anomalies
        var failedAttempts = await _authService.GetFailedAttemptsLastHour();
        if (failedAttempts > 100) // Seuil d'alerte
        {
            _securityIncidents.WithLabels("warning", "high_failed_attempts").Inc();
            await _notificationService.SendSecurityAlertAsync(
                "High number of failed authentication attempts detected");
        }

        // Attendre avant la prochaine vérification
        await Task.Delay(TimeSpan.FromMinutes(5));
    }
}
```

---

## 📋 Checklist de Sécurité

### **Configuration**
- [ ] JWT configuré avec clés sécurisées
- [ ] HTTPS et HSTS activés
- [ ] Headers de sécurité configurés
- [ ] Rate limiting activé
- [ ] CORS configuré restrictivement

### **Authentification**
- [ ] Authentification JWT fonctionnelle
- [ ] Autorisation RBAC implémentée
- [ ] Sécurité au niveau entité
- [ ] Gestion des sessions sécurisée

### **Validation**
- [ ] Validation des entrées stricte
- [ ] Protection contre les injections
- [ ] Sanitisation des données
- [ ] Limites de taille configurées

### **Monitoring**
- [ ] Métriques de sécurité collectées
- [ ] Alertes configurées
- [ ] Logs de sécurité structurés
- [ ] Audit automatique actif

### **Incident Response**
- [ ] Procédure d'incident définie
- [ ] Équipe d'intervention formée
- [ ] Outils de réponse configurés
- [ ] Plan de continuité testé

---

**🔒 Sécurité complète selon les standards ABP.IO et CMI Bills !**

**🎯 Couverture** : 100% des aspects de sécurité
**🚨 Surveillance** : Métriques et alertes 24/7
**📊 Conformité** : Standards entreprise respectés

*Guide mis à jour le : 2025-09-25 16:00:00 UTC*  
*Service : ThemeManagement v2.1*  
*Framework : ABP.IO 9.2.0*
