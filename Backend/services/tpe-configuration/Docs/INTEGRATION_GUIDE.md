# 🔗 Guide d'Intégration - TPE Configuration Service

## 🎯 Vue d'ensemble

Ce document décrit comment intégrer le service TPE Configuration avec les autres services de l'écosystème CMI Bills. Le service fournit une API simple pour la gestion des configurations TPE et s'intègre parfaitement avec l'architecture existante.

## 🏗️ Architecture d'Intégration

### **Services Intégrés**
```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   TPE Terminal  │    │  Web Backoffice │    │  Mobile Apps    │
└─────────┬───────┘    └─────────┬───────┘    └─────────┬───────┘
          │                      │                      │
          └──────────────────────┼──────────────────────┘
                                 │
                    ┌─────────────▼─────────────┐
                    │  TPE Configuration API   │
                    │     (Port 44337)         │
                    └─────────────┬─────────────┘
                                 │
                    ┌─────────────▼─────────────┐
                    │   File System Storage    │
                    │  (tpe_payment_config.json) │
                    └───────────────────────────┘
```

### **Intégration ABP.IO**
Le service suit les standards ABP.IO pour une intégration transparente avec l'écosystème existant.

## 🔌 Intégration avec Applications

### **1. Configuration HTTP Client (ABP.IO)**

#### **Configuration dans Program.cs**
```csharp
// Ajouter dans la configuration des services
builder.Services.AddHttpClient("TpeConfiguration", client =>
{
    client.BaseAddress = new Uri("http://192.168.88.132:44337/");
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "CMIBills-Service/1.0");
});
```

#### **Configuration dans appsettings.json**
```json
{
  "RemoteServices": {
    "TpeConfiguration": {
      "BaseUrl": "http://192.168.88.132:44337/",
      "Timeout": "00:00:30"
    }
  }
}
```

### **2. Service HTTP Client**

#### **Créer : TpeConfigurationService.cs**
```csharp
using System.Text.Json;

namespace CMIBills.Web.Services
{
    /// <summary>
    /// Service pour l'intégration avec le service TPE Configuration
    /// </summary>
    public class TpeConfigurationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TpeConfigurationService> _logger;

        public TpeConfigurationService(IHttpClientFactory httpClientFactory, ILogger<TpeConfigurationService> logger)
        {
            _httpClient = httpClientFactory.CreateClient("TpeConfiguration");
            _logger = logger;
        }

        /// <summary>
        /// Récupère la configuration TPE complète
        /// </summary>
        public async Task<TpeConfigurationDto?> GetConfigurationAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/tpe-configuration");

                if (response.IsSuccessStatusCode)
                {
                    var jsonContent = await response.Content.ReadAsStringAsync();
                    var configuration = JsonSerializer.Deserialize<TpeConfigurationDto>(jsonContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return configuration;
                }

                _logger.LogError("Failed to retrieve TPE configuration: {StatusCode}", response.StatusCode);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving TPE configuration");
                return null;
            }
        }

        /// <summary>
        /// Met à jour la configuration TPE
        /// </summary>
        public async Task<(bool Success, string Message)> UpdateConfigurationAsync(TpeConfigurationDto configuration)
        {
            try
            {
                var jsonContent = JsonSerializer.Serialize(configuration, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync("api/tpe-configuration", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<TpeUpdateResponse>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return (true, result?.Message ?? "Configuration mise à jour avec succès");
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to update TPE configuration: {StatusCode} - {Error}", response.StatusCode, errorContent);
                return (false, $"Erreur HTTP {response.StatusCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating TPE configuration");
                return (false, "Erreur de communication");
            }
        }

        /// <summary>
        /// Vérifie la santé du service
        /// </summary>
        public async Task<bool> IsServiceHealthyAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/tpe-configuration/health");

                if (response.IsSuccessStatusCode)
                {
                    var jsonContent = await response.Content.ReadAsStringAsync();
                    var health = JsonSerializer.Deserialize<TpeHealthResponse>(jsonContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return health?.Status == "healthy";
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking TPE configuration service health");
                return false;
            }
        }
    }
}

// Modèles de données
public class TpeConfigurationDto
{
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public TpeConfigurationDataDto? Data { get; set; }
    public TpeConfigurationMetadataDto? Metadata { get; set; }
}

public class TpeConfigurationDataDto
{
    public TpeInfoDto? TpeInfo { get; set; }
    public PushConfigurationDto? PushConfiguration { get; set; }
    public PaymentMethodsDto? PaymentMethods { get; set; }
    public SecurityConfigDto? SecurityConfig { get; set; }
    public PrintingConfigDto? PrintingConfig { get; set; }
    public CreditorConfigDto? CreditorConfig { get; set; }
    public List<MenuDto>? MenuConfiguration { get; set; }
    public NetworkConfigDto? NetworkConfig { get; set; }
    public ComplianceDto? Compliance { get; set; }
    public MaintenanceDto? Maintenance { get; set; }
}

public class TpeHealthResponse
{
    public string Status { get; set; } = string.Empty;
    public string Service { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
}

public class TpeUpdateResponse
{
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
```

### **3. Intégration dans les Contrôleurs ABP.IO**

#### **Exemple : ConfigurationController.cs**
```csharp
using CMIBills.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace CMIBills.Web.Controllers
{
    [ApiController]
    [Route("api/configurations")]
    public class ConfigurationController : ControllerBase
    {
        private readonly TpeConfigurationService _tpeConfigService;

        public ConfigurationController(TpeConfigurationService tpeConfigService)
        {
            _tpeConfigService = tpeConfigService;
        }

        [HttpGet("tpe")]
        public async Task<IActionResult> GetTpeConfiguration()
        {
            var config = await _tpeConfigService.GetConfigurationAsync();

            if (config == null)
            {
                return StatusCode(500, "Erreur de récupération de la configuration TPE");
            }

            return Ok(config);
        }

        [HttpPost("tpe")]
        public async Task<IActionResult> UpdateTpeConfiguration([FromBody] TpeConfigurationDto configuration)
        {
            var (success, message) = await _tpeConfigService.UpdateConfigurationAsync(configuration);

            if (success)
            {
                return Ok(new { message });
            }

            return BadRequest(new { error = message });
        }

        [HttpGet("health")]
        public async Task<IActionResult> CheckHealth()
        {
            var isHealthy = await _tpeConfigService.IsServiceHealthyAsync();

            return Ok(new
            {
                service = "TPE Configuration Integration",
                healthy = isHealthy,
                timestamp = DateTime.UtcNow
            });
        }
    }
}
```

## 📱 Intégration avec Applications Mobiles

### **Configuration pour Android/iOS**

#### **Service HTTP Client (TypeScript)**
```typescript
// Service pour applications mobiles
export class TpeConfigurationService {
  private baseUrl = 'http://192.168.88.132:44337/api/tpe-configuration';

  async getConfiguration(): Promise<TpeConfiguration> {
    try {
      const response = await fetch(this.baseUrl);
      const result = await response.json();

      if (response.ok) {
        return result;
      }

      throw new Error(result.message || 'Erreur de récupération');
    } catch (error) {
      console.error('TPE Configuration error:', error);
      throw error;
    }
  }

  async updateConfiguration(config: TpeConfiguration): Promise<void> {
    try {
      const response = await fetch(this.baseUrl, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify(config),
      });

      const result = await response.json();

      if (!response.ok) {
        throw new Error(result.message || 'Erreur de mise à jour');
      }
    } catch (error) {
      console.error('TPE Configuration update error:', error);
      throw error;
    }
  }

  async checkHealth(): Promise<boolean> {
    try {
      const response = await fetch(`${this.baseUrl}/health`);
      const result = await response.json();
      return result.status === 'healthy';
    } catch (error) {
      console.error('Health check error:', error);
      return false;
    }
  }
}
```

### **Utilisation dans les Composants**
```typescript
// Dans un composant React Native
import { TpeConfigurationService } from '../services/TpeConfigurationService';

export class TpeSettingsScreen extends Component {
  private configService = new TpeConfigurationService();

  async componentDidMount() {
    try {
      // Récupérer la configuration
      const config = await this.configService.getConfiguration();

      // Appliquer les paramètres
      this.applyConfiguration(config);
    } catch (error) {
      console.error('Erreur de chargement:', error);
    }
  }

  private applyConfiguration(config: TpeConfiguration) {
    // Appliquer les couleurs
    this.setState({
      primaryColor: config.data?.creditor_config?.brand_colors?.primary_color,
      terminalId: config.data?.tpe_info?.terminal_id,
    });

    // Configurer les moyens de paiement
    if (config.data?.payment_methods) {
      this.configurePaymentMethods(config.data.payment_methods);
    }
  }
}
```

## 🖥️ Intégration avec Backoffice Web

### **Pages Razor ABP.IO**

#### **Créer : Pages/TpeConfigurations/Index.cshtml**
```html
@page "/TpeConfigurations"
@using CMIBills.Web.Models
@model CMIBills.Web.Pages.TpeConfigurations.IndexModel
@{
    PageLayout.Content.Title = "Configuration TPE";
    PageLayout.Content.BreadCrumb.Add("Administration", "/");
    PageLayout.Content.BreadCrumb.Add("Configuration TPE");
}

<div class="card">
    <div class="card-header">
        <div class="row">
            <div class="col-md-6">
                <h3>
                    <i class="fas fa-cog"></i>
                    Configuration TPE
                </h3>
            </div>
            <div class="col-md-6 text-end">
                <button type="button" class="btn btn-primary" data-bs-toggle="modal" data-bs-target="#updateConfigModal">
                    <i class="fas fa-edit"></i>
                    Modifier Configuration
                </button>
            </div>
        </div>
    </div>

    <div class="card-body">
        @if (Model.Configuration != null)
        {
            <!-- Affichage de la configuration actuelle -->
            <div class="row">
                <div class="col-md-6">
                    <h5>Informations TPE</h5>
                    <p><strong>Terminal ID:</strong> @Model.Configuration.Data?.TpeInfo?.TerminalId</p>
                    <p><strong>Modèle:</strong> @Model.Configuration.Data?.TpeInfo?.Model</p>
                    <p><strong>Status:</strong> @Model.Configuration.Data?.TpeInfo?.Status</p>
                </div>
                <div class="col-md-6">
                    <h5>Configuration Push</h5>
                    <p><strong>Mode Push:</strong> @(Model.Configuration.Data?.PushConfiguration?.PushModeActive == true ? "Actif" : "Inactif")</p>
                    <p><strong>Timeout:</strong> @Model.Configuration.Data?.PushConfiguration?.PushSettings?.AutoReturnTimeout secondes</p>
                </div>
            </div>

            <!-- Menus -->
            <div class="row mt-4">
                <div class="col-md-12">
                    <h5>Menus Disponibles</h5>
                    <div class="row">
                        @foreach (var menu in Model.Configuration.Data?.MenuConfiguration ?? new List<MenuDto>())
                        {
                            <div class="col-md-3 mb-3">
                                <div class="card @(menu.Show ? "border-success" : "border-secondary")">
                                    <div class="card-body text-center">
                                        <h6 class="card-title">@menu.Label</h6>
                                        <span class="badge @(menu.Show ? "bg-success" : "bg-secondary")">
                                            @(menu.Show ? "Visible" : "Masqué")
                                        </span>
                                    </div>
                                </div>
                            </div>
                        }
                    </div>
                </div>
            </div>
        }
        else
        {
            <div class="alert alert-warning">
                <i class="fas fa-exclamation-triangle"></i>
                Impossible de charger la configuration TPE.
            </div>
        }
    </div>
</div>

<!-- Modale de modification -->
@await Html.PartialAsync("_UpdateConfigurationModal", Model.Configuration)
```

#### **Code-behind : Pages/TpeConfigurations/Index.cshtml.cs**
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using CMIBills.Web.Services;

namespace CMIBills.Web.Pages.TpeConfigurations
{
    public class IndexModel : PageModel
    {
        private readonly TpeConfigurationService _tpeConfigService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(TpeConfigurationService tpeConfigService, ILogger<IndexModel> logger)
        {
            _tpeConfigService = tpeConfigService;
            _logger = logger;
        }

        [BindProperty]
        public TpeConfigurationDto? Configuration { get; set; }

        [BindProperty]
        public TpeConfigurationDto? UpdatedConfiguration { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                Configuration = await _tpeConfigService.GetConfigurationAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la configuration TPE");
            }
        }

        public async Task<IActionResult> OnPostUpdateAsync()
        {
            try
            {
                if (UpdatedConfiguration != null)
                {
                    var (success, message) = await _tpeConfigService.UpdateConfigurationAsync(UpdatedConfiguration);

                    if (success)
                    {
                        TempData["SuccessMessage"] = message;
                        return RedirectToPage();
                    }
                    else
                    {
                        TempData["ErrorMessage"] = message;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration TPE");
                TempData["ErrorMessage"] = "Erreur lors de la mise à jour";
            }

            return Page();
        }

        public async Task<IActionResult> OnGetHealthAsync()
        {
            var isHealthy = await _tpeConfigService.IsServiceHealthyAsync();

            return new JsonResult(new
            {
                healthy = isHealthy,
                timestamp = DateTime.UtcNow
            });
        }
    }
}
```

## 🔄 Intégration Temps Réel

### **Notifications de Changement**
```csharp
// Service de notification (optionnel)
public class ConfigurationChangeNotificationService
{
    private readonly TpeConfigurationService _tpeConfigService;

    public async Task NotifyConfigurationChangedAsync(TpeConfigurationDto newConfiguration)
    {
        // Recharger la configuration depuis le service
        var currentConfig = await _tpeConfigService.GetConfigurationAsync();

        // Notifier les composants qui en ont besoin
        await NotifyComponentsAsync(currentConfig);

        // Log de l'événement
        _logger.LogInformation("Configuration TPE mise à jour: {TerminalId}",
            newConfiguration.Data?.TpeInfo?.TerminalId);
    }
}
```

## 🧪 Tests d'Intégration

### **Tests Automatisés**
```csharp
[Test]
public async Task Should_Retrieve_TPE_Configuration()
{
    // Arrange
    var service = new TpeConfigurationService(_httpClientFactory.Object, _logger.Object);

    // Act
    var result = await service.GetConfigurationAsync();

    // Assert
    result.Should().NotBeNull();
    result?.Data?.TpeInfo?.TerminalId.Should().NotBeNullOrEmpty();
    result?.Data?.PaymentMethods.Should().NotBeNull();
}

[Test]
public async Task Should_Update_TPE_Configuration()
{
    // Arrange
    var service = new TpeConfigurationService(_httpClientFactory.Object, _logger.Object);
    var configuration = new TpeConfigurationDto
    {
        Data = new TpeConfigurationDataDto
        {
            TpeInfo = new TpeInfoDto { TerminalId = "TPE_TEST_INTEGRATION" }
        }
    };

    // Act
    var (success, message) = await service.UpdateConfigurationAsync(configuration);

    // Assert
    success.Should().BeTrue();
    message.Should().Contain("succès");
}
```

### **Tests de Performance**
```bash
# Test de charge avec Apache Bench
ab -n 1000 -c 10 http://192.168.88.132:44337/api/tpe-configuration

# Test avec PowerShell
Measure-Command {
    for ($i = 0; $i -lt 100; $i++) {
        Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method GET
    }
} | Select-Object TotalMilliseconds
```

## 🔧 Configuration des Services Consommateurs

### **Application Web ABP.IO**
```json
{
  "RemoteServices": {
    "TpeConfiguration": {
      "BaseUrl": "http://192.168.88.132:44337/",
      "Timeout": "00:00:30"
    }
  },
  "Features": {
    "TpeConfiguration": {
      "Enabled": true,
      "CacheTimeout": "00:05:00",
      "RetryPolicy": {
        "MaxRetries": 3,
        "DelayBetweenRetries": "00:00:02"
      }
    }
  }
}
```

### **Application Mobile**
```json
{
  "ApiEndpoints": {
    "TpeConfiguration": "http://192.168.88.132:44337/api/tpe-configuration"
  },
  "Configuration": {
    "CacheEnabled": true,
    "CacheTimeout": 300000,
    "OfflineMode": true
  }
}
```

## 📈 Monitoring d'Intégration

### **Métriques à Surveiller**
- **Taux de succès** des appels au service TPE Configuration
- **Temps de réponse** des intégrations
- **Erreurs de réseau** entre services
- **Disponibilité** du service TPE Configuration

### **Alertes Recommandées**
- Échec d'appel > 5%
- Temps de réponse > 500ms
- Service TPE Configuration indisponible
- Erreurs de validation > 10%

## 🔮 Évolutions d'Intégration

### **Phase 1 : Actuelle**
- ✅ Intégration HTTP REST basique
- ✅ Service HTTP client configuré
- ✅ Gestion d'erreurs robuste

### **Phase 2 : Court Terme**
- 🔄 Cache Redis pour configurations fréquentes
- 🔄 Retry policy automatique
- 🔄 Circuit breaker
- 🔄 Timeout configurables

### **Phase 3 : Moyen Terme**
- 🔄 Authentification JWT
- 🔄 Rate limiting
- 🔄 WebSockets pour notifications temps réel
- 🔄 Event Bus pour propagation des changements

### **Phase 4 : Long Terme**
- 🔄 Service Mesh (Istio)
- 🔄 Distributed tracing
- 🔄 Auto-scaling basé sur la charge
- 🔄 API Gateway centralisé

## 📚 Ressources

### **Documentation Technique**
- [Spécifications Techniques](TECHNICAL_SPECIFICATIONS.md)
- [Documentation API](API_DOCUMENTATION.md)
- [Guide de Déploiement](DEPLOYMENT_GUIDE.md)

### **Exemples de Code**
- **Repository GitHub** : [Lien vers repo]
- **Collection Postman** : [Lien vers collection]
- **Exemples d'intégration** : [Lien vers exemples]

---

**Version** : 1.0.3
**Intégrations supportées** : ABP.IO, Applications Web, Applications Mobiles
**Dernière mise à jour** : 24/09/2025
