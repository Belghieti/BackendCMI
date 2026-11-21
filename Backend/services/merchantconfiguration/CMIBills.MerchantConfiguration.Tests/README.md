# 🧪 Tests - Merchant Configuration Service

## 📋 Vue d'ensemble

Ce projet contient la suite de tests complète pour le service de configuration marchande CMI Bills. Il couvre tous les aspects du service selon les meilleures pratiques ABP.IO et les standards de qualité de l'industrie.

## 🎯 Objectifs des Tests

- ✅ **Couverture complète** : 90%+ de couverture de code
- ✅ **Qualité fonctionnelle** : Validation de tous les cas d'usage métier
- ✅ **Performance** : Tests de charge et de performance
- ✅ **Sécurité** : Validation des contrôles d'accès et permissions
- ✅ **Intégration** : Tests end-to-end entre services
- ✅ **Maintenabilité** : Tests automatisés et maintenables

## 🏗️ Structure des Tests

```
CMIBills.MerchantConfiguration.Tests/
├── Unit/                          # Tests unitaires
│   ├── Domain/
│   │   ├── Entities/              # Tests des entités domain
│   │   ├── DomainServices/        # Tests des services domain
│   │   └── ValueObjects/          # Tests des objets de valeur
│   ├── Application/
│   │   ├── Services/              # Tests des services application
│   │   └── DTOs/                  # Tests des DTOs et validation
│   └── Infrastructure/
│       ├── Repositories/          # Tests des repositories
│       └── ExternalServices/      # Tests des services externes
├── Integration/                    # Tests d'intégration
│   ├── Database/                  # Tests de base de données
│   ├── API/                       # Tests d'API REST
│   └── External/                  # Tests d'intégration externe
├── EndToEnd/                      # Tests End-to-End
│   ├── Scenarios/                 # Scénarios métier complets
│   └── Workflows/                 # Tests de workflow
├── Performance/                   # Tests de performance
│   ├── LoadTests/                 # Tests de charge
│   └── StressTests/               # Tests de stress
├── TestConfiguration.cs           # Configuration des tests
├── MerchantConfigurationTestsModule.cs  # Module de test ABP
├── MerchantConfigurationIntegrationTestBase.cs  # Base de test
└── README.md                      # Documentation des tests
```

## 🚀 Exécution des Tests

### **Prérequis**
- .NET 9.0 SDK
- Visual Studio 2022 ou VS Code
- SQLite (pour les tests en mémoire)

### **Exécution via CLI**
```bash
# Exécuter tous les tests
dotnet test

# Exécuter les tests unitaires uniquement
dotnet test --filter Category=Unit

# Exécuter les tests d'intégration uniquement
dotnet test --filter Category=Integration

# Exécuter les tests End-to-End uniquement
dotnet test --filter Category=EndToEnd

# Exécuter les tests de performance uniquement
dotnet test --filter Category=Performance

# Exécuter avec couverture de code
dotnet test --collect:"XPlat Code Coverage"

# Exécuter en parallèle
dotnet test --parallel
```

### **Exécution via Visual Studio**
1. Ouvrir la solution dans Visual Studio
2. Utiliser Test Explorer pour exécuter les tests
3. Configurer les filtres selon le type de test souhaité

## 📊 Types de Tests

### **1. Tests Unitaires (Unit Tests)**
- **Entités Domain** : Validation des règles métier, création, modification
- **Services Domain** : Logique métier des acteurs, validation
- **Services Application** : CRUD operations, validation des DTOs
- **DTOs et Validation** : Contraintes, formats, valeurs

### **2. Tests d'Intégration (Integration Tests)**
- **Base de Données** : CRUD operations, transactions, concurrency
- **API REST** : Endpoints, validation, codes de réponse
- **gRPC** : Communication inter-services, performance
- **Services Externes** : Intégration Fatourati, Keycloak

### **3. Tests End-to-End (E2E Tests)**
- **Scénarios Métier** : Onboarding marchand complet
- **Workflows** : Processus d'approbation, validation
- **Intégration** : Communication entre tous les services

### **4. Tests de Performance**
- **Tests de Charge** : 1000+ req/s, temps de réponse < 150ms
- **Tests de Stress** : Mémoire, connexions, concurrence
- **Tests de Throughput** : Débit, latence, disponibilité

## 🔧 Configuration des Tests

### **Paramètres de Performance**
```csharp
public static class Performance
{
    public const int MaxConcurrentRequests = 100;
    public const int MaxResponseTimeMs = 150;
    public const int MaxMemoryIncreaseMB = 100;
    public const int TargetThroughputPerSecond = 100;
}
```

### **Paramètres de Base de Données**
```csharp
public static class Database
{
    public const string TestConnectionString = "Data Source=:memory:";
    public const int MaxTestRecords = 10000;
    public const int BatchSize = 100;
}
```

## 📈 Métriques et KPIs

### **Couverture de Code**
- **Minimum** : 90% de couverture globale
- **Critique** : 95% pour les services métier
- **Domain** : 100% pour les entités et règles métier

### **Performance**
- **Temps de réponse** : < 150ms pour 95% des requêtes
- **Throughput** : 800+ requêtes par seconde
- **Disponibilité** : 99.9%+ uptime

### **Qualité**
- **Défauts** : < 1 défaut par 1000 lignes de code
- **Maintenabilité** : Indice de complexité cyclomatique < 10
- **Documentation** : 100% des APIs documentées

## 🛠️ Outils et Technologies

### **Frameworks de Test**
- **xUnit** : Framework de test principal
- **Shouldly** : Assertions fluides
- **NSubstitute** : Mocking et stubbing
- **FluentAssertions** : Assertions expressives

### **Outils d'Intégration**
- **TestContainers** : Bases de données isolées
- **WireMock** : Simulation de services externes
- **TestServer** : Tests d'API en mémoire

### **Outils de Performance**
- **NBomber** : Tests de charge
- **BenchmarkDotNet** : Tests de performance
- **dotMemory** : Profiling mémoire

## 📋 Checklist de Validation

### **Avant Déploiement**
- [ ] Tous les tests unitaires passent
- [ ] Couverture de code ≥ 90%
- [ ] Tests d'intégration validés
- [ ] Tests E2E fonctionnels
- [ ] Tests de performance validés
- [ ] Tests de sécurité passés
- [ ] Documentation à jour

### **Critères d'Acceptation**
- [ ] Aucun test rouge
- [ ] Temps d'exécution < 5 minutes
- [ ] Couverture critique = 100%
- [ ] Performance conforme aux SLA
- [ ] Sécurité validée

## 🔄 Maintenance et Évolution

### **Mise à Jour Continue**
- **Nouveaux tests** : Pour chaque nouvelle fonctionnalité
- **Révision périodique** : Trimestrielle des tests existants
- **Optimisation** : Amélioration continue des performances

### **Monitoring**
- **Dashboard** : Suivi en temps réel des métriques
- **Alertes** : Notification automatique des échecs
- **Rapports** : Génération automatique des rapports

## 📚 Documentation Supplémentaire

- [Plan de Test Complet](TEST_PLAN.md)
- [Configuration des Tests](TestConfiguration.cs)
- [Base de Test d'Intégration](MerchantConfigurationIntegrationTestBase.cs)
- [Module de Test ABP](MerchantConfigurationTestsModule.cs)

## 🤝 Contribution

### **Ajout de Nouveaux Tests**
1. Suivre la structure existante
2. Utiliser les conventions de nommage
3. Documenter les cas de test
4. Maintenir la couverture de code

### **Conventions de Nommage**
- **Classes de test** : `{EntityName}Tests`
- **Méthodes de test** : `{Action}_With{Condition}_Should{ExpectedResult}`
- **Données de test** : `{EntityName}TestData`

---

*Cette suite de tests est conforme aux standards ABP.IO et aux meilleures pratiques de l'industrie pour assurer la qualité et la fiabilité du service de configuration marchande CMI Bills.*
