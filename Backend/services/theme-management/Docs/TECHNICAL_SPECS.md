# Spécifications Techniques - ThemeManagement

## Architecture
- Framework : ABP.IO 9.2.0
- Runtime : .NET 9.0
- Architecture : Service-NoLayer

## Base de données
- SGBD : PostgreSQL
- ORM : Entity Framework Core
- Migrations : Automatiques au démarrage

## Cache et Performance
- Cache distribué : Redis
- Verrous distribués : Redis
- Monitoring : Prometheus metrics

## Sécurité
- Authentification : JWT Bearer
- Autorisation : ABP Permission System
- CORS : Configurable

## Déploiement
- Test local : dotnet run
- Script de lancement : run.ps1
- Configuration : appsettings.json

## Monitoring
- Health Checks : ASP.NET Core Health Checks
- Logs : Serilog avec Elasticsearch
- Métriques : Prometheus
