# ADR-001: Adoption d'une Architecture Microservices

**Status:** Accepté  
**Date:** 2025-05-15  
**Auteur:** Badre Zouiri  
**Reviewers:** Architecture Committee CMI

## Contexte

CMI Bills doit gérer des volumes de transactions élevés pour multiple créanciers (ONEE, CNSS, Impôts) avec des besoins de scalabilité, disponibilité et isolation par tenant.

## Décision

Nous adoptons une **architecture microservices** basée sur ABP Framework avec les principes suivants :

### Services identifiés
1. **Payment Service** - Cœur métier paiements
2. **Merchant Configuration** - Configuration PDV/TPE  
3. **POS Authentication** - Sécurité terminaux
4. **Identity Service** - Gestion utilisateurs
5. **Services support** - Audit, Files, Notifications, etc.

### Patterns appliqués
- **Database per Service** - Isolation données par service
- **API Gateway** - Point d'entrée unique avec routing
- **Event-Driven** - Communication asynchrone via RabbitMQ
- **Circuit Breaker** - Résilience aux pannes
- **Distributed Tracing** - Observabilité cross-service

## Alternatives considérées

### 1. Monolithe modulaire
**Avantages:**
- Simplicité déploiement initial
- Transactions ACID cross-modules
- Debugging plus simple

**Inconvénients:**
- Scalabilité limitée
- Risque single point of failure
- Couplage fort entre domaines métier
- Difficile à maintenir avec équipes multiples

**Décision:** Rejeté car ne répond pas aux besoins de scalabilité

### 2. Microservices purs (sans framework)
**Avantages:**
- Contrôle total sur chaque service
- Optimisation maximale
- Technologies différentes par service

**Inconvénients:**
- Temps développement très long
- Réinvention patterns communs
- Complexité cross-cutting concerns
- Expertise technique très élevée requise

**Décision:** Rejeté car time-to-market critique

### 3. Architecture serverless
**Avantages:**
- Auto-scaling automatique
- Coûts variables selon usage
- Pas de gestion infrastructure

**Inconvénients:**
- Vendor lock-in Azure/AWS
- Cold starts problématiques
- Debugging complexe
- Limitations timeout (15min max Azure Functions)

**Décision:** Rejeté car besoins long-running processes

## Conséquences

### Positives
- **Scalabilité indépendante** - Chaque service scale selon ses besoins
- **Isolation pannes** - Panne d'un service n'affecte pas les autres
- **Équipes autonomes** - Développement parallèle par service
- **Technologies appropriées** - Stack optimisé par domaine métier
- **Déploiements indépendants** - Release cycles découplés

### Négatives
- **Complexité opérationnelle** - Monitoring, logging, debugging distribué
- **Consistance éventuelle** - Pas de transactions ACID cross-service
- **Latence réseau** - Communication inter-service via HTTP
- **Tests d'intégration** - Plus complexes à mettre en place
- **Gestion configurations** - Multiple configurations à maintenir

### Mitigations mises en place
- **ABP Framework** - Réduction complexité avec patterns standardisés
- **Centralized Logging** - Elasticsearch pour correlation logs
- **Service Mesh** (futur) - Communication sécurisée et observabilité
- **Integration Tests** - Environnement test complet avec TestContainers
- **Configuration Management** - Helm charts avec values par environment

## Implémentation

### Découpage services
```
Domaine Métier → Service
├── Paiements → Payment Service
├── Configuration → Merchant Configuration  
├── Sécurité → POS Authentication Service
├── Identité → Identity Service (ABP)
├── Conformité → Audit Logging Service (ABP)
└── Support → File, Notification, Language services (ABP)
```

### Technologies par service
- **Custom Business Services:** ABP Framework + PostgreSQL
- **Standard Services:** ABP Pro modules + configuration
- **Innovation Services:** ASP.NET Core pur (Theme Management)

### Communication patterns
- **Synchrone (HTTP):** Configuration, validation, données critiques
- **Asynchrone (RabbitMQ):** Notifications, analytics, non-critical updates
- **Cache (Redis):** Sessions, configurations, données de référence

## Métriques de succès

### Objectifs quantifiables
- **Availability:** >99.9% par service
- **Response Time:** <3s pour paiements, <500ms pour APIs
- **Throughput:** >1000 TPS peak capacity
- **Deployment Frequency:** Daily deployments possibles
- **Mean Time to Recovery:** <30min pour incidents

### Résultats atteints (v1.0.0)
- **Availability:** 99.92% moyenne sur 3 mois
- **Response Time:** 245ms moyenne Payment Service
- **Throughput:** 750 TPS testé en load testing
- **Deployments:** 5 services déployés indépendamment
- **MTTR:** 18min moyenne sur incidents Q3

## Review et Evolution

### Prochaines évaluations
- **Q4 2025:** Review performance et coûts opérationnels  
- **Q1 2026:** Évaluation service mesh (Istio/Linkerd)
- **Q2 2026:** Migration possible vers cloud-native patterns

### Critères de révision
- Volume transactions >10k TPS
- Nouveaux créanciers nécessitant isolation forte
- Réglementations nouvelles (Open Banking PSD3)
- Évolution technologique majeure

---

**ADR-001 - Architecture Microservices CMI Bills**  
**Auteur:** Badre Zouiri - Lead Architect  
**Status:** ✅ Accepté et Implémenté  
**Prochaine Review:** Q4 2025




