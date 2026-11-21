# CMIBills ThemeManagement Service

## Description
Service de gestion des thèmes pour CMIBills - Version 2

## Architecture
Ce service utilise ABP.IO framework avec une architecture en couches :
- **CMIBills.ThemeManagement.Contracts** : Contrats d'application, DTOs et interfaces
- **CMIBills.ThemeManagement** : Service principal avec API et logique métier
- **CMIBills.ThemeManagement.Tests** : Tests d'intégration

## Configuration
- Port par défaut : 44339
- Base de données : PostgreSQL
- Cache : Redis
- Message broker : RabbitMQ

## Déploiement
Pour tester en local, utilisez :
```bash
dotnet run --project CMIBills.ThemeManagement
```

## API
L'API Swagger est disponible à l'adresse : http://localhost:44339/swagger

## Dépendances
- .NET 9.0
- ABP.IO 9.2.0
- PostgreSQL
- Redis
- RabbitMQ
