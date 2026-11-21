# 🤝 Guide de Contribution - ThemeManagement

## 🎯 Vue d'ensemble

Ce guide explique comment contribuer au projet **ThemeManagement v2.1** selon les standards CMI Bills et ABP.IO.

---

## 🚀 Workflow de Contribution

### **1. Préparation de l'environnement**
```bash
# 1. Fork le repository
git clone https://github.com/your-org/cmibills-thememanagement.git
cd cmibills-thememanagement

# 2. Créer une branche pour votre feature
git checkout -b feature/votre-nom-fonctionnalite
git checkout -b fix/votre-correction-bug
git checkout -b docs/votre-documentation

# 3. Installer les dépendances
dotnet restore CMIBills.ThemeManagement.csproj

# 4. Vérifier que tout fonctionne
dotnet build CMIBills.ThemeManagement.csproj
dotnet test CMIBills.ThemeManagement.Tests.csproj
```

### **2. Développement**
```bash
# Faire vos modifications
# Respecter les standards ABP.IO
# Ajouter des tests
# Mettre à jour la documentation

# Vérifier les changements
git status
git diff
```

### **3. Tests et Validation**
```bash
# Tests unitaires
dotnet test CMIBills.ThemeManagement.Tests.csproj --filter Unit

# Tests d'intégration
dotnet test CMIBills.ThemeManagement.Tests.csproj --filter Integration

# Tests end-to-end
dotnet test CMIBills.ThemeManagement.Tests.csproj --filter EndToEnd

# Couverture de code
dotnet test --collect:"XPlat Code Coverage"
```

### **4. Commit et Push**
```bash
# Ajouter les fichiers modifiés
git add .

# Commit avec message conventionnel
git commit -m "feat: ajouter nouvelle fonctionnalité de thème"
git commit -m "fix: corriger bug de validation"
git commit -m "docs: mettre à jour la documentation"
git commit -m "test: ajouter tests pour nouvelle feature"

# Push vers votre fork
git push origin feature/votre-nom-fonctionnalite
```

### **5. Pull Request**
1. Aller sur GitHub
2. Créer une Pull Request depuis votre branche
3. Remplir le template de PR
4. Attendre la review

---

## 📝 Standards de Code

### **Conventions de Nommage ABP.IO**

#### **Classes et Interfaces**
```csharp
// ✅ Interfaces avec préfixe I
public interface ICreditorThemeAppService : IApplicationService
{
    Task<CreditorThemeDto> GetAsync(string creditorId);
}

// ✅ Classes d'implémentation
public class CreditorThemeAppService : ThemeManagementAppService, ICreditorThemeAppService
{
    // Implementation
}

// ✅ Value Objects
public class BrandColors : ValueObject
{
    public string PrimaryColor { get; private set; }
}

// ✅ Domain Services
public interface IThemeManagementDomainService : IDomainService
{
    Task<CreditorTheme> CreateThemeAsync(string creditorId, string name, string shortName);
}
```

#### **Méthodes et Propriétés**
```csharp
// ✅ Méthodes async avec suffixe Async
public async Task<CreditorThemeDto> GetAsync(string creditorId)
{
    var theme = await _repository.GetAsync(creditorId);
    return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
}

// ✅ Propriétés privées avec underscore
private readonly IThemeManagementRepository _repository;

// ✅ Méthodes privées
private CreditorThemeDto MapToDto(CreditorTheme theme)
{
    return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
}
```

### **Structure des Dossiers**
```
CMIBills.ThemeManagement/
├── Controllers/              # 🎯 API Controllers
│   ├── CreditorThemeController.cs
│   └── HealthController.cs
├── DTOs/                    # 📝 Data Transfer Objects
│   ├── CreditorThemeDto.cs
│   └── CreateCreditorThemeDto.cs
├── Data/                    # 📦 Repositories & Entities
│   ├── CreditorTheme.cs
│   └── EfCoreThemeManagementRepository.cs
├── ValueObjects/            # 🎨 Value Objects
│   ├── BrandColors.cs
│   └── TypographySettings.cs
├── Specifications/          # 🔍 Query Specifications
│   └── ActiveThemesSpecification.cs
├── Services/                # 🔧 Application & Domain Services
│   ├── CreditorThemeAppService.cs
│   └── ThemeManagementDomainService.cs
└── Tests/                   # 🧪 Tests
    ├── Unit/
    ├── Integration/
    └── EndToEnd/
```

---

## 🧪 Tests Obligatoires

### **Pour Chaque Nouvelle Fonctionnalité**
```csharp
// ✅ Tests unitaires requis
public class NewFeature_Tests : ThemeManagementApplicationTestBase
{
    [Fact]
    public async Task Should_Work_Correctly()
    {
        // Arrange
        var input = new CreateNewFeatureDto { /* ... */ };

        // Act
        var result = await _service.NewFeatureAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.Name.ShouldBe("expected");
    }

    [Fact]
    public async Task Should_Throw_Exception_For_Invalid_Input()
    {
        // Arrange
        var invalidInput = new CreateNewFeatureDto { /* invalid */ };

        // Act & Assert
        await Assert.ThrowsAsync<UserFriendlyException>(() =>
            _service.NewFeatureAsync(invalidInput));
    }
}

// ✅ Tests d'intégration requis
public class NewFeatureApi_Tests : ThemeManagementWebApplicationFactory<Program>
{
    [Fact]
    public async Task Should_Create_NewFeature_Via_API()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/theme/new-feature", input);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
```

### **Couverture de Code Minimale**
- **Value Objects** : 95%
- **Domain Services** : 90%
- **Application Services** : 85%
- **Repositories** : 80%
- **DTOs** : 75%

---

## 📚 Documentation Requise

### **Pour Chaque Contribution**
1. **Code Comments** : Tous les nouveaux membres publics
2. **XML Documentation** : Pour les APIs publiques
3. **Tests** : Couverture complète
4. **README Updates** : Si nouvelle fonctionnalité majeure

### **Format de Documentation XML**
```csharp
/// <summary>
/// Creates a new creditor theme with the specified configuration.
/// </summary>
/// <param name="input">The theme creation input containing creditor information and styling options.</param>
/// <returns>The created theme with all details populated.</returns>
/// <exception cref="UserFriendlyException">Thrown when theme already exists for the creditor.</exception>
[HttpPost]
public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
{
    // Implementation
}
```

---

## 🔄 Types de Contributions

### **1. Nouvelles Fonctionnalités (feat)**
```bash
git commit -m "feat: ajouter génération automatique de thèmes"
git commit -m "feat: implémenter clonage de thèmes entre créanciers"
```

**Critères d'acceptation :**
- Tests unitaires complets
- Tests d'intégration
- Documentation mise à jour
- Validation par l'équipe

### **2. Corrections de Bugs (fix)**
```bash
git commit -m "fix: corriger validation des couleurs hexadécimales"
git commit -m "fix: résoudre problème de concurrence dans repository"
```

**Critères d'acceptation :**
- Test reproduisant le bug
- Correction implémentée
- Tests de non-régression
- Documentation si nécessaire

### **3. Refactorisation (refactor)**
```bash
git commit -m "refactor: extraire logique métier dans Domain Service"
git commit -m "refactor: optimiser requêtes avec Specifications"
```

**Critères d'acceptation :**
- Pas de changement fonctionnel
- Amélioration de la maintenabilité
- Tests existants passent
- Performance améliorée si applicable

### **4. Documentation (docs)**
```bash
git commit -m "docs: ajouter guide de développement ABP.IO"
git commit -m "docs: mettre à jour API documentation"
```

**Critères d'acceptation :**
- Documentation claire et complète
- Exemples d'utilisation
- Références appropriées
- Validation par l'équipe technique

### **5. Tests (test)**
```bash
git commit -m "test: ajouter tests end-to-end pour CRUD"
git commit -m "test: améliorer couverture de code Value Objects"
```

**Critères d'acceptation :**
- Tests pertinents et utiles
- Couverture améliorée
- Pas de duplication
- Exécution rapide

---

## 📋 Template de Pull Request

### **Format Requis**
```markdown
## Description
[Description claire et concise de la contribution]

## Type de Contribution
- [ ] 🆕 Nouvelle fonctionnalité (feat)
- [ ] 🐛 Correction de bug (fix)
- [ ] 🔄 Refactorisation (refactor)
- [ ] 📚 Documentation (docs)
- [ ] 🧪 Tests (test)

## Checklist
- [ ] Tests unitaires ajoutés/modifiés
- [ ] Tests d'intégration ajoutés/modifiés
- [ ] Documentation mise à jour
- [ ] Code review effectuée
- [ ] Tous les tests passent
- [ ] Couverture de code maintenue/améliorée

## Captures d'écran
[Si applicable, ajouter des captures d'écran]

## Tests Effectués
- [ ] Tests unitaires
- [ ] Tests d'intégration
- [ ] Tests end-to-end
- [ ] Tests de performance
- [ ] Tests de sécurité

## Environnements Testés
- [ ] Développement local
- [ ] Docker
- [ ] Kubernetes

## Breaking Changes
- [ ] Oui (détailler)
- [ ] Non

## Référence Issue
Closes #123 (si applicable)
```

---

## 🏗️ Architecture et Patterns

### **Patterns ABP.IO Recommandés**
1. **Domain Driven Design** : Entités, Value Objects, Domain Services
2. **Repository Pattern** : Interface + implémentation EF Core
3. **Application Services** : Coordination et orchestration
4. **DTOs** : Séparation des couches
5. **Specifications** : Requêtes complexes et testables

### **Standards de Code**
```csharp
// ✅ Respecter les standards ABP.IO
public class ThemeManagementAppService : ApplicationService
{
    private readonly IThemeManagementRepository _repository;
    private readonly IThemeManagementDomainService _domainService;
    private readonly ILogger<ThemeManagementAppService> _logger;

    public ThemeManagementAppService(
        IThemeManagementRepository repository,
        IThemeManagementDomainService domainService,
        ILogger<ThemeManagementAppService> logger)
    {
        _repository = repository;
        _domainService = domainService;
        _logger = logger;
    }

    [Audited] // Audit automatique
    public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
    {
        _logger.LogInformation("Creating theme for creditor: {CreditorId}", input.CreditorId);

        // Validation via Domain Service
        await _domainService.ValidateThemeUniquenessAsync(input.CreditorId);

        // Logique métier
        var theme = await _domainService.CreateThemeAsync(
            input.CreditorId,
            input.CreditorName,
            input.CreditorShortName);

        await _repository.InsertAsync(theme);

        _logger.LogInformation("Theme created successfully: {ThemeId}", theme.Id);

        return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
    }
}
```

---

## 🧪 Tests et Validation

### **Tests Requis par Type de Contribution**

#### **Nouvelles Fonctionnalités**
- Tests unitaires pour la logique métier
- Tests d'intégration pour les endpoints
- Tests end-to-end pour les scénarios complets
- Tests de performance si applicable

#### **Corrections de Bugs**
- Test reproduisant le bug
- Test de la correction
- Tests de non-régression
- Tests edge cases

#### **Refactorisation**
- Tous les tests existants passent
- Tests de performance comparatifs
- Tests de charge si optimisation

---

## 📞 Support et Contact

### **Équipe Responsable**
- **Lead Developer** : @theme-management-lead
- **Code Reviewers** : @cmibills-developers
- **Product Owner** : @cmibills-po

### **Canaux de Communication**
- **GitHub Issues** : Pour les bugs et fonctionnalités
- **Discussions** : Pour les questions générales
- **Email** : dev@cmibills.ma (support urgent)

### **Réunions**
- **Daily Standup** : 9h00 (lundi-vendredi)
- **Code Review** : En continu via GitHub
- **Sprint Planning** : Bi-hebdomadaire

---

## 🚀 Bonnes Pratiques

### **Commits Atomiques**
- Un commit = une fonctionnalité/correction
- Messages clairs et explicites
- Pas de commits de masse

### **Code Review**
- Expliquer le contexte et les choix
- Répondre aux commentaires
- Accepter les suggestions d'amélioration

### **Tests**
- Tester tous les cas d'usage
- Inclure les cas d'erreur
- Maintenir la couverture > 80%

### **Documentation**
- Documenter le code complexe
- Mettre à jour les guides
- Ajouter des exemples d'utilisation

---

## 🎯 Critères d'Acceptation

### **Fonctionnalités**
- [ ] Tests passent (unitaires + intégration)
- [ ] Code review approuvée
- [ ] Documentation mise à jour
- [ ] Aucun warning de compilation
- [ ] Couverture maintenue

### **Corrections**
- [ ] Bug reproduit et corrigé
- [ ] Tests de non-régression
- [ ] Pas d'impact sur autres fonctionnalités
- [ ] Documentation si nécessaire

### **Refactorisation**
- [ ] Amélioration mesurable
- [ ] Tests passent
- [ ] Performance améliorée
- [ ] Code plus maintenable

---

**🤝 Merci pour votre contribution au projet ThemeManagement !**

**📚 Consultez les autres guides pour plus de détails :**
- **[Development Guide](DEVELOPMENT_GUIDE.md)** - Standards de développement
- **[Testing](TESTING.md)** - Guide des tests
- **[API Documentation](API_DOCUMENTATION.md)** - Documentation API

*Guide mis à jour le : 2025-09-25 15:00:00 UTC*  
*Service : ThemeManagement v2.1*  
*Framework : ABP.IO 9.2.0*
