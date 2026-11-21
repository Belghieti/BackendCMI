# 📊 Guide de Monitoring et Métriques - ThemeManagement

## 🎯 Vue d'ensemble

Ce guide détaille la **stratégie de monitoring complète** du service ThemeManagement v2.1 selon les standards ABP.IO et CMI Bills.

---

## 🏗️ Architecture de Monitoring

### **Couches de Monitoring**
```
Applications (ThemeManagement) → Métriques → Collecteurs → Stockage → Visualisation → Alertes
     ↓                              ↓           ↓          ↓          ↓           ↓
  Health Checks                Prometheus   InfluxDB   Grafana    Slack     OpsGenie
  Logs Serilog                 ELK Stack    Elasticsearch Kibana    Email     SMS
  Traces OpenTelemetry         Jaeger       Jaeger UI    Dashboards Teams     PagerDuty
```

### **Composants Monitorés**
- **Service Principal** : ThemeManagement API
- **Base de Données** : PostgreSQL
- **Cache** : Redis
- **Message Queue** : RabbitMQ
- **Infrastructure** : Docker/Kubernetes

---

## 📊 Métriques Prometheus

### **1. Configuration Prometheus**
```yaml
# prometheus.yml
global:
  scrape_interval: 15s
  evaluation_interval: 15s

scrape_configs:
  - job_name: 'thememanagement'
    static_configs:
      - targets: ['thememanagement:80']
    scrape_interval: 5s
    metrics_path: /metrics

  - job_name: 'postgresql'
    static_configs:
      - targets: ['postgresql:5432']

  - job_name: 'redis'
    static_configs:
      - targets: ['redis:6379']

  - job_name: 'rabbitmq'
    static_configs:
      - targets: ['rabbitmq:15692']
```

### **2. Métriques Application**
```csharp
// ✅ Métriques ABP.IO intégrées
public class ThemeManagementMetricProvider
{
    private readonly Counter _themesCreated = Metrics.CreateCounter(
        "cmibills_thememanagement_themes_created_total",
        "Number of themes created");

    private readonly Counter _themesDeleted = Metrics.CreateCounter(
        "cmibills_thememanagement_themes_deleted_total",
        "Number of themes deleted");

    private readonly Gauge _activeThemes = Metrics.CreateGauge(
        "cmibills_thememanagement_active_themes",
        "Number of currently active themes");

    private readonly Histogram _requestDuration = Metrics.CreateHistogram(
        "cmibills_thememanagement_request_duration_seconds",
        "Duration of HTTP requests",
        new HistogramConfiguration
        {
            Buckets = Histogram.LinearBuckets(0.01, 0.05, 20)
        });

    private readonly Counter _errorsTotal = Metrics.CreateCounter(
        "cmibills_thememanagement_errors_total",
        "Total number of errors",
        new[] { "endpoint", "status_code" });
}
```

### **3. Métriques Métier**
```csharp
// ✅ Métriques métier personnalisées
public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
{
    using var timer = _requestDuration.NewTimer();

    try
    {
        _logger.LogInformation("Creating theme for creditor: {CreditorId}", input.CreditorId);

        await _domainService.ValidateThemeUniquenessAsync(input.CreditorId);

        var theme = await _domainService.CreateThemeAsync(
            input.CreditorId,
            input.CreditorName,
            input.CreditorShortName);

        await _repository.InsertAsync(theme);

        // Incrémenter les métriques
        _themesCreated.Inc();
        await UpdateActiveThemesGauge();

        _logger.LogInformation("Theme created successfully: {ThemeId}", theme.Id);

        return MapToDto(theme);
    }
    catch (Exception ex)
    {
        // Incrémenter les métriques d'erreur
        _errorsTotal.WithLabels("create", "500").Inc();
        _logger.LogError(ex, "Failed to create theme for creditor: {CreditorId}", input.CreditorId);
        throw;
    }
}

private async Task UpdateActiveThemesGauge()
{
    var activeCount = await _repository.GetActiveThemesAsync();
    _activeThemes.Set(activeCount.Count);
}
```

---

## 📈 Dashboards Grafana

### **1. Dashboard Principal - Vue d'ensemble**
```json
{
  "title": "ThemeManagement - Vue d'ensemble",
  "panels": [
    {
      "title": "Disponibilité du Service",
      "type": "stat",
      "targets": [
        {
          "expr": "up{job=\"thememanagement\"}",
          "legendFormat": "Disponibilité"
        }
      ]
    },
    {
      "title": "Temps de Réponse Moyen",
      "type": "graph",
      "targets": [
        {
          "expr": "rate(http_request_duration_seconds_sum[5m]) / rate(http_request_duration_seconds_count[5m])",
          "legendFormat": "Temps de réponse (secondes)"
        }
      ]
    },
    {
      "title": "Nombre de Thèmes",
      "type": "stat",
      "targets": [
        {
          "expr": "cmibills_thememanagement_active_themes",
          "legendFormat": "Thèmes Actifs"
        }
      ]
    },
    {
      "title": "Erreurs par Endpoint",
      "type": "table",
      "targets": [
        {
          "expr": "rate(cmibills_thememanagement_errors_total[5m])",
          "legendFormat": "{{endpoint}} - {{status_code}}"
        }
      ]
    }
  ]
}
```

### **2. Dashboard Performance**
```json
{
  "title": "ThemeManagement - Performance",
  "panels": [
    {
      "title": "Latence par Endpoint",
      "type": "heatmap",
      "targets": [
        {
          "expr": "histogram_quantile(0.95, rate(http_request_duration_seconds_bucket[5m]))",
          "legendFormat": "{{endpoint}}"
        }
      ]
    },
    {
      "title": "Requêtes par Seconde",
      "type": "graph",
      "targets": [
        {
          "expr": "rate(http_requests_total[5m])",
          "legendFormat": "RPS"
        }
      ]
    },
    {
      "title": "Utilisation CPU",
      "type": "graph",
      "targets": [
        {
          "expr": "rate(container_cpu_usage_seconds_total{name=~\"thememanagement.*\"}[5m])",
          "legendFormat": "CPU Usage"
        }
      ]
    },
    {
      "title": "Utilisation Mémoire",
      "type": "graph",
      "targets": [
        {
          "expr": "container_memory_usage_bytes{name=~\"thememanagement.*\"}",
          "legendFormat": "Memory Usage"
        }
      ]
    }
  ]
}
```

### **3. Dashboard Métier**
```json
{
  "title": "ThemeManagement - Métier",
  "panels": [
    {
      "title": "Thèmes par Créancier",
      "type": "piechart",
      "targets": [
        {
          "expr": "cmibills_thememanagement_themes_by_creditor",
          "legendFormat": "{{creditor}}"
        }
      ]
    },
    {
      "title": "Couleurs les Plus Utilisées",
      "type": "barchart",
      "targets": [
        {
          "expr": "cmibills_thememanagement_most_used_colors",
          "legendFormat": "{{color}}"
        }
      ]
    },
    {
      "title": "Évolution du Nombre de Thèmes",
      "type": "graph",
      "targets": [
        {
          "expr": "cmibills_thememanagement_active_themes",
          "legendFormat": "Thèmes Actifs"
        },
        {
          "expr": "cmibills_thememanagement_themes_created_total - cmibills_thememanagement_themes_deleted_total",
          "legendFormat": "Thèmes Totaux"
        }
      ]
    }
  ]
}
```

---

## 📝 Logging et Observabilité

### **1. Configuration Serilog**
```csharp
// ✅ Configuration Serilog avancée
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "ThemeManagement")
    .Enrich.WithProperty("Version", "2.1.0")
    .Enrich.WithCorrelationId()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File("Logs/thememanagement-.txt",
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.Elasticsearch(
        new ElasticsearchSinkOptions(new Uri("http://elasticsearch:9200"))
        {
            AutoRegisterTemplate = true,
            AutoRegisterTemplateVersion = AutoRegisterTemplateVersion.ESv6,
            IndexFormat = "cmibills-thememanagement-{0:yyyy.MM}",
            BatchPostingLimit = 50,
            Period = TimeSpan.FromSeconds(2)
        })
    .WriteTo.Http("http://loki:3100", HttpMethod.Post)
    .CreateLogger();
```

### **2. Logs Structurés**
```csharp
// ✅ Logging structuré recommandé
[Audited]
public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
{
    using (_logger.BeginScope(new Dictionary<string, object>
    {
        ["CreditorId"] = input.CreditorId,
        ["UserId"] = CurrentUser.Id?.ToString() ?? "Anonymous",
        ["CorrelationId"] = Activity.Current?.Id ?? Guid.NewGuid().ToString()
    }))
    {
        _logger.LogInformation("Starting theme creation process");

        try
        {
            // Validation
            _logger.LogDebug("Validating theme uniqueness for {CreditorId}", input.CreditorId);
            await _domainService.ValidateThemeUniquenessAsync(input.CreditorId);

            // Création
            _logger.LogDebug("Creating theme entity for {CreditorId}", input.CreditorId);
            var theme = await _domainService.CreateThemeAsync(
                input.CreditorId,
                input.CreditorName,
                input.CreditorShortName);

            // Sauvegarde
            _logger.LogDebug("Saving theme to database");
            await _repository.InsertAsync(theme);

            _logger.LogInformation("Theme created successfully: {ThemeId} for creditor {CreditorId}",
                theme.Id, input.CreditorId);

            return MapToDto(theme);
        }
        catch (UserFriendlyException ex)
        {
            _logger.LogWarning(ex, "Business rule violation for creditor {CreditorId}", input.CreditorId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating theme for creditor {CreditorId}", input.CreditorId);
            throw;
        }
    }
}
```

### **3. Logs de Performance**
```csharp
// ✅ Logs de performance détaillés
public async Task<PagedResultDto<CreditorThemeDto>> GetListAsync(GetCreditorThemesInput input)
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        _logger.LogDebug("Getting themes list with filter: {@Filter}", new
        {
            input.Filter,
            input.Sorting,
            input.SkipCount,
            input.MaxResultCount
        });

        var totalCount = await _repository.GetCountAsync(input.Filter, input.IsActive);
        var themes = await _repository.GetListAsync(
            input.SkipCount,
            input.MaxResultCount,
            input.Sorting,
            input.Filter,
            input.IsActive);

        stopwatch.Stop();

        _logger.LogInformation("Retrieved {Count} themes in {ElapsedMs}ms",
            themes.Count, stopwatch.ElapsedMilliseconds);

        return new PagedResultDto<CreditorThemeDto>
        {
            TotalCount = totalCount,
            Items = ObjectMapper.Map<List<CreditorTheme>, List<CreditorThemeDto>>(themes)
        };
    }
    catch (Exception ex)
    {
        stopwatch.Stop();
        _logger.LogError(ex, "Error getting themes list in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
        throw;
    }
}
```

---

## 🚨 Alertes et Notifications

### **1. Règles d'Alertes Prometheus**
```yaml
# alert-rules.yml
groups:
  - name: thememanagement
    rules:
      # Disponibilité
      - alert: ThemeManagementDown
        expr: up{job="thememanagement"} == 0
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "ThemeManagement service is down"
          description: "ThemeManagement has been down for more than 1 minute."

      # Performance
      - alert: HighLatency
        expr: histogram_quantile(0.95, rate(http_request_duration_seconds_bucket[5m])) > 2
        for: 2m
        labels:
          severity: warning
        annotations:
          summary: "High API latency detected"
          description: "95th percentile latency is above 2 seconds for more than 2 minutes."

      # Erreurs
      - alert: HighErrorRate
        expr: rate(http_requests_total{status=~"5.."}[5m]) / rate(http_requests_total[5m]) > 0.1
        for: 2m
        labels:
          severity: critical
        annotations:
          summary: "High error rate detected"
          description: "Error rate is above 10% for more than 2 minutes."

      # Métier
      - alert: NoActiveThemes
        expr: cmibills_thememanagement_active_themes == 0
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "No active themes found"
          description: "No themes are currently active in the system."

      # Ressources
      - alert: HighMemoryUsage
        expr: container_memory_usage_bytes{name=~"thememanagement.*"} / container_spec_memory_limit_bytes{name=~"thememanagement.*"} > 0.9
        for: 2m
        labels:
          severity: warning
        annotations:
          summary: "High memory usage"
          description: "Memory usage is above 90% for more than 2 minutes."
```

### **2. Configuration des Notifications**
```yaml
# alertmanager.yml
route:
  group_by: ['alertname']
  group_wait: 10s
  group_interval: 10s
  repeat_interval: 1h
  receiver: 'team-monitoring'

  routes:
    - match:
        severity: critical
      receiver: 'team-devops'
      continue: true

    - match:
        service: thememanagement
      receiver: 'team-thememanagement'
      continue: true

receivers:
  - name: 'team-monitoring'
    slack_configs:
      - api_url: 'https://hooks.slack.com/services/...'

  - name: 'team-devops'
    email_configs:
      - to: 'devops@cmibills.ma'
    slack_configs:
      - api_url: 'https://hooks.slack.com/services/...'

  - name: 'team-thememanagement'
    slack_configs:
      - channel: '#thememanagement-alerts'
        api_url: 'https://hooks.slack.com/services/...'
    email_configs:
      - to: 'thememanagement@cmibills.ma'
```

### **3. Escalade des Alertes**
```yaml
# Escalade basée sur la durée
routes:
  - match:
      severity: critical
    receiver: 'team-devops'
    continue: true
    routes:
      - match:
          alertname: 'ThemeManagementDown'
        receiver: 'team-devops'
        continue: true
        routes:
          - match:
              alertname: 'ThemeManagementDown'
            receiver: 'team-lead'
            group_wait: 5m
            repeat_interval: 30m
```

---

## 🔍 Debugging et Troubleshooting

### **1. Métriques de Debug**
```csharp
// ✅ Métriques de debug pour troubleshooting
private readonly Counter _dbConnectionErrors = Metrics.CreateCounter(
    "cmibills_thememanagement_db_connection_errors_total",
    "Database connection errors");

private readonly Histogram _dbQueryDuration = Metrics.CreateHistogram(
    "cmibills_thememanagement_db_query_duration_seconds",
    "Database query duration");

private readonly Counter _externalServiceCalls = Metrics.CreateCounter(
    "cmibills_thememanagement_external_service_calls_total",
    "External service calls",
    new[] { "service", "method", "result" });

public async Task<List<CreditorThemeDto>> GetThemesByCreditorAsync(string creditorName)
{
    using var dbTimer = _dbQueryDuration.NewTimer();

    try
    {
        var themes = await _repository.GetThemesByCreditorAsync(creditorName);

        _externalServiceCalls.WithLabels("repository", "GetThemesByCreditor", "success").Inc();

        return ObjectMapper.Map<List<CreditorTheme>, List<CreditorThemeDto>>(themes);
    }
    catch (Exception ex)
    {
        _dbConnectionErrors.Inc();
        _externalServiceCalls.WithLabels("repository", "GetThemesByCreditor", "error").Inc();
        _logger.LogError(ex, "Database error in GetThemesByCreditor");
        throw;
    }
}
```

### **2. Health Checks Détaillés**
```csharp
// ✅ Health checks avancés
public async Task<HealthCheckResult> GetDetailedHealthAsync()
{
    var result = new HealthCheckResult();

    // Vérifier la base de données
    try
    {
        await _repository.GetCountAsync();
        result.Database = new ComponentHealth
        {
            Status = HealthStatus.Healthy,
            ResponseTime = stopwatch.ElapsedMilliseconds,
            Message = "Database connection successful"
        };
    }
    catch (Exception ex)
    {
        result.Database = new ComponentHealth
        {
            Status = HealthStatus.Unhealthy,
            Message = $"Database error: {ex.Message}"
        };
    }

    // Vérifier Redis
    try
    {
        var redisStatus = await _redisCache.PingAsync();
        result.Redis = new ComponentHealth
        {
            Status = redisStatus ? HealthStatus.Healthy : HealthStatus.Unhealthy,
            Message = redisStatus ? "Redis connection successful" : "Redis connection failed"
        };
    }
    catch (Exception ex)
    {
        result.Redis = new ComponentHealth
        {
            Status = HealthStatus.Unhealthy,
            Message = $"Redis error: {ex.Message}"
        };
    }

    // Vérifier RabbitMQ
    try
    {
        var rabbitStatus = await _rabbitMqService.CheckConnectionAsync();
        result.RabbitMQ = new ComponentHealth
        {
            Status = rabbitStatus ? HealthStatus.Healthy : HealthStatus.Unhealthy,
            Message = rabbitStatus ? "RabbitMQ connection successful" : "RabbitMQ connection failed"
        };
    }
    catch (Exception ex)
    {
        result.RabbitMQ = new ComponentHealth
        {
            Status = HealthStatus.Unhealthy,
            Message = $"RabbitMQ error: {ex.Message}"
        };
    }

    return result;
}
```

---

## 📊 Métriques de Capacité

### **1. Métriques de Charge**
```promql
# Requêtes par seconde
rate(http_requests_total[5m])

# Latence moyenne
rate(http_request_duration_seconds_sum[5m]) / rate(http_request_duration_seconds_count[5m])

# Erreurs par minute
rate(http_requests_total{status=~"5.."}[1m])

# Thèmes actifs
cmibills_thememanagement_active_themes

# Utilisation CPU
rate(container_cpu_usage_seconds_total{name=~"thememanagement.*"}[5m])

# Utilisation Mémoire
container_memory_usage_bytes{name=~".*thememanagement.*"}

# Connexions base de données actives
pg_stat_activity_count{datname="ThemeManagement"}
```

### **2. Métriques de Qualité**
```promql
# Taux de succès
rate(http_requests_total{status!~"5.."}[5m]) / rate(http_requests_total[5m])

# Temps de réponse 95e percentile
histogram_quantile(0.95, rate(http_request_duration_seconds_bucket[5m]))

# Disponibilité sur 24h
avg_over_time(up{job="thememanagement"}[24h])

# Nombre d'erreurs critiques
rate(cmibills_thememanagement_errors_total{status_code="500"}[5m])
```

---

## 🔧 Outils de Monitoring

### **1. Prometheus**
- **URL** : http://monitoring.cmibills.ma:9090
- **Query** : http://monitoring.cmibills.ma:9090/graph
- **Targets** : http://monitoring.cmibills.ma:9090/targets

### **2. Grafana**
- **URL** : http://monitoring.cmibills.ma:3000
- **Dashboards** :
  - Vue d'ensemble : http://monitoring.cmibills.ma:3000/d/thememanagement-overview
  - Performance : http://monitoring.cmibills.ma:3000/d/thememanagement-performance
  - Métier : http://monitoring.cmibills.ma:3000/d/thememanagement-business

### **3. Elasticsearch**
- **URL** : http://monitoring.cmibills.ma:9200
- **Index** : cmibills-thememanagement-*

### **4. Kibana**
- **URL** : http://monitoring.cmibills.ma:5601
- **Dashboards** :
  - Logs ThemeManagement : http://monitoring.cmibills.ma:5601/app/discover#/?_a=(index:cmibills-thememanagement-*)
  - Analytics : http://monitoring.cmibills.ma:5601/app/dashboard

### **5. AlertManager**
- **URL** : http://monitoring.cmibills.ma:9093
- **Alertes** : http://monitoring.cmibills.ma:9093/#/alerts

---

## 📋 Checklist de Monitoring

### **Configuration**
- [ ] Métriques Prometheus configurées
- [ ] Dashboards Grafana créés
- [ ] Règles d'alertes définies
- [ ] Notifications configurées

### **Tests**
- [ ] Health checks fonctionnels
- [ ] Métriques collectées
- [ ] Alertes testées
- [ ] Dashboards accessibles

### **Production**
- [ ] Monitoring actif 24/7
- [ ] Métriques de performance collectées
- [ ] Alertes opérationnelles
- [ ] Historique des logs conservé

---

**📊 Monitoring complet selon les standards ABP.IO et CMI Bills !**

**🎯 Couverture** : 100% des composants critiques
**🚨 Alertes** : Configuration complète
**📈 Métriques** : Collecte temps réel

*Guide mis à jour le : 2025-09-25 15:30:00 UTC*  
*Service : ThemeManagement v2.1*  
*Framework : ABP.IO 9.2.0*
