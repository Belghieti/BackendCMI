# 📋 Plan d'Action - Service ThemeManagement v2.0

## 🎯 Actions Immédiates (24-48h)

### 1. **Finalisation des Endpoints CRUD** ⚡ URGENT
**Objectif** : Implémenter les endpoints selon le pattern CMI Bills

```csharp
// À implémenter dans ThemeManagementAppService
public async Task<PagedResultDto<CreditorThemeDto>> GetListAsync(GetCreditorThemesInput input)
{
    // Pagination comme MerchantConfiguration
    var totalCount = await _themeRepository.GetCountAsync(input.Filter);
    var items = await _themeRepository.GetListAsync(input.SkipCount, input.MaxResultCount, input.Filter);

    return new PagedResultDto<CreditorThemeDto>
    {
        TotalCount = totalCount,
        Items = ObjectMapper.Map<List<CreditorTheme>, List<CreditorThemeDto>>(items)
    };
}

public async Task<CreditorThemeDto> GetAsync(string creditorId)
{
    // Récupération par ID comme POSAuthentication
    var theme = await _themeRepository.GetAsync(creditorId);
    return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
}

public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
{
    // Validation et création comme Creances
    var theme = ObjectMapper.Map<CreateCreditorThemeDto, CreditorTheme>(input);
    await _themeRepository.InsertAsync(theme);
    return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
}
```

**Actions :**
- [ ] Créer `ThemeManagementAppService` avec CRUD complet
- [ ] Définir les DTOs (`CreditorThemeDto`, `CreateCreditorThemeDto`, etc.)
- [ ] Implémenter `GetCreditorThemesInput` avec filtres
- [ ] Ajouter validation Data Annotations

### 2. **Intégration avec MerchantConfiguration** 🔗 URGENT
**Objectif** : Récupérer automatiquement les créanciers

```csharp
// Dans ThemeManagementAppService
private readonly IHttpClientFactory _httpClientFactory;

public async Task<List<CreditorLookupDto>> GetAvailableCreditorsAsync()
{
    var client = _httpClientFactory.CreateClient("MerchantConfiguration");
    var response = await client.GetAsync("api/merchant-configuration/creditors");

    if (response.IsSuccessStatusCode)
    {
        var creditors = await response.Content.ReadFromJsonAsync<List<CreditorLookupDto>>();
        return creditors;
    }

    return new List<CreditorLookupDto>();
}
```

**Actions :**
- [ ] Ajouter HTTP Client pour MerchantConfiguration
- [ ] Créer `CreditorLookupDto` pour la liste déroulante
- [ ] Implémenter endpoint `/api/theme/available-creditors`
- [ ] Tester l'intégration avec service existant

### 3. **Enrichissement Configuration TPE** 🎨 CRITIQUE
**Objectif** : Mettre à jour automatiquement les configs TPE existantes

```csharp
// Service d'enrichissement TPE
public async Task UpdateTpeConfigWithThemeAsync(string terminalId, string creditorId)
{
    // 1. Récupérer config TPE actuelle
    var config = await _tpeConfigurationService.GetConfigAsync(terminalId);

    // 2. Récupérer thème du créancier
    var theme = await _themeService.GetThemeAsync(creditorId);

    // 3. Enrichir la section creditor_config
    config.Data.CreditorConfig = new CreditorConfig
    {
        CreditorId = creditorId,
        ThemeMode = theme.DisplayPreferences.ThemeMode,
        BrandColors = theme.BrandColors,
        Typography = theme.Typography,
        UiElements = theme.UiElements
    };

    // 4. Sauvegarder config mise à jour
    await _tpeConfigurationService.UpdateConfigAsync(terminalId, config);
}
```

**Actions :**
- [ ] Créer service d'enrichissement TPE
- [ ] Implémenter mise à jour automatique des configs
- [ ] Tester avec configurations existantes
- [ ] Valider format JSON `creditor_config`

### 4. **Validation et Tests** ✅ IMPORTANT
**Objectif** : S'assurer que tout fonctionne correctement

**Actions :**
- [ ] Tester tous les endpoints CRUD
- [ ] Valider l'enrichissement TPE
- [ ] Vérifier l'intégration avec autres services
- [ ] Tester la prévisualisation des thèmes

---

## 🎨 Actions à Moyen Terme (1-2 semaines)

### 5. **Fonctionnalités Avancées**

#### Génération Automatique de Thèmes
```csharp
public async Task<CreditorThemeDto> GenerateDefaultThemeAsync(string creditorId)
{
    var theme = new CreditorTheme
    {
        CreditorId = creditorId,
        BrandColors = _themeGenerator.GenerateDefaultColors(),
        Typography = _themeGenerator.GenerateDefaultTypography(),
        UiElements = _themeGenerator.GenerateDefaultUiElements(),
        DisplayPreferences = _themeGenerator.GenerateDefaultPreferences()
    };

    await _themeRepository.InsertAsync(theme);
    return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
}
```

#### Clonage de Thèmes
```csharp
public async Task<CreditorThemeDto> CloneThemeAsync(string sourceCreditorId, string targetCreditorId)
{
    var sourceTheme = await _themeRepository.GetAsync(sourceCreditorId);
    var clonedTheme = sourceTheme.CloneFor(targetCreditorId);

    await _themeRepository.InsertAsync(clonedTheme);
    return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(clonedTheme);
}
```

### 6. **Interface de Prévisualisation**
**Objectif** : Permettre aux utilisateurs de voir les thèmes en temps réel

- [ ] Créer composants React/Vue pour prévisualisation
- [ ] Intégrer sélecteurs de couleurs
- [ ] Ajouter validation temps réel
- [ ] Permettre sauvegarde avec prévisualisation

### 7. **Gestion des Versions**
**Objectif** : Suivre l'évolution des thèmes

```csharp
public async Task<List<CreditorThemeVersionDto>> GetThemeVersionsAsync(string creditorId)
{
    var versions = await _themeVersionRepository.GetListAsync(creditorId);
    return ObjectMapper.Map<List<CreditorThemeVersion>, List<CreditorThemeVersionDto>>(versions);
}
```

---

## 📊 Actions d'Optimisation (2-4 semaines)

### 8. **Monitoring et Métriques**

#### Health Checks Avancés
```csharp
public async Task<HealthCheckResult> CheckThemeServiceHealthAsync()
{
    var result = new HealthCheckResult();

    // Vérifier connexion base de données
    try
    {
        await _themeRepository.GetCountAsync();
        result.Database = HealthStatus.Healthy;
    }
    catch
    {
        result.Database = HealthStatus.Unhealthy;
    }

    // Vérifier intégration services externes
    try
    {
        var creditors = await GetAvailableCreditorsAsync();
        result.ExternalServices = HealthStatus.Healthy;
    }
    catch
    {
        result.ExternalServices = HealthStatus.Unhealthy;
    }

    return result;
}
```

#### Métriques Dashboard
- [ ] Implémenter métriques Prometheus
- [ ] Créer dashboard Grafana
- [ ] Ajouter alerting automatique
- [ ] Monitoring des performances

### 9. **Optimisations Performance**

#### Cache Redis
```csharp
public async Task<CreditorThemeDto> GetThemeWithCacheAsync(string creditorId)
{
    var cacheKey = $"Theme:{creditorId}";

    var cachedTheme = await _redisCache.GetAsync<CreditorThemeDto>(cacheKey);
    if (cachedTheme != null)
    {
        return cachedTheme;
    }

    var theme = await _themeRepository.GetAsync(creditorId);
    var themeDto = ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);

    await _redisCache.SetAsync(cacheKey, themeDto, TimeSpan.FromHours(1));

    return themeDto;
}
```

#### Pagination Côté Serveur
- [ ] Optimiser requêtes base de données
- [ ] Ajouter index sur colonnes fréquentes
- [ ] Implémenter lazy loading
- [ ] Cache intelligent

---

## 🔧 Actions Techniques

### 10. **Configuration et Déploiement**

#### Variables d'Environnement
```json
{
  "ThemeManagement": {
    "MaxThemesPerCreditor": 5,
    "DefaultThemeMode": "light",
    "CacheExpirationHours": 24,
    "EnableAutoGeneration": true
  }
}
```

#### Scripts de Déploiement
- [ ] Script de migration automatique
- [ ] Script de validation de configuration
- [ ] Script de test d'intégration
- [ ] Documentation de déploiement

### 11. **Sécurité et Permissions**

#### Gestion des Permissions
```csharp
public class ThemeManagementPermissions
{
    public const string Themes = "ThemeManagement.Themes";
    public const string Themes_Create = "ThemeManagement.Themes.Create";
    public const string Themes_Edit = "ThemeManagement.Themes.Edit";
    public const string Themes_Delete = "ThemeManagement.Themes.Delete";
    public const string Themes_Generate = "ThemeManagement.Themes.Generate";
    public const string Themes_Clone = "ThemeManagement.Themes.Clone";
}
```

#### Validation Sécurité
- [ ] Validation JWT sur tous endpoints
- [ ] Rate limiting sur endpoints sensibles
- [ ] Audit logging des modifications
- [ ] Chiffrement des données sensibles

---

## 📋 Checklist de Validation

### Tests Fonctionnels
- [ ] Tous les endpoints CRUD répondent correctement
- [ ] Intégration avec MerchantConfiguration fonctionne
- [ ] Enrichissement TPE config opérationnel
- [ ] Prévisualisation temps réel disponible
- [ ] Génération automatique de thèmes

### Tests de Performance
- [ ] Temps de réponse < 2 secondes
- [ ] Cache Redis opérationnel
- [ ] Pagination efficace
- [ ] Monitoring Prometheus actif

### Tests d'Intégration
- [ ] Services externes accessibles
- [ ] Configuration TPE enrichie automatiquement
- [ ] Thèmes appliqués sur terminaux
- [ ] Logs et métriques collectés

### Tests de Sécurité
- [ ] Authentification JWT requise
- [ ] Permissions correctement appliquées
- [ ] Données validées côté serveur
- [ ] Audit trail fonctionnel

---

## 🎯 Indicateurs de Succès

### Métriques Cibles
- **Disponibilité** : > 99.9%
- **Temps de réponse moyen** : < 500ms
- **Taux d'erreur** : < 0.1%
- **Couverture de cache** : > 90%
- **Thèmes générés** : 100% des créanciers

### Critères d'Acceptation
- [ ] Service déployé et accessible en production
- [ ] Intégration complète avec écosystème CMI Bills
- [ ] Interface utilisateur intuitive et réactive
- [ ] Monitoring et alerting opérationnels
- [ ] Documentation complète et à jour

---

*Plan d'action généré le: 2025-01-20*  
*Service: ThemeManagement v2.0*  
*Port: 44339*  
*Équipe: CMI Bills Development*  
*Statut: Planification active*
