# CMI Bills

**Créé par:** B3G  
**Responsable du projet:** B3G

[![Build Status](https://img.shields.io/badge/build-passing-brightgreen)](https://github.com/cmi/cmibills/actions)
[![Coverage](https://img.shields.io/badge/coverage-85%25-brightgreen)](https://codecov.io/gh/cmi/cmibills)
[![Security](https://img.shields.io/badge/security-PCI%20DSS%20Level%201-blue)](https://snyk.io/test/github/cmi/cmibills)
[![License](https://img.shields.io/badge/license-Proprietary-red)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-9.0-blue)](https://dotnet.microsoft.com/)
[![ABP](https://img.shields.io/badge/ABP-8.3-orange)](https://abp.io/)

Plateforme de paiement électronique pour créanciers marocains (ONEE, CNSS, Impôts, etc.). Architecture microservices basée sur ABP Framework avec support multi-canal : TPE, QR Code, applications mobiles.

## 🚀 Quick Start

```bash
# Setup complet en 3 minutes
git clone https://github.com/cmi/cmibills.git
cd cmibills/Backend
./scripts/dev-setup.ps1
```

**Prérequis:** .NET 9.0, Docker Desktop, PostgreSQL

## 🏗️ Architecture

- **16 microservices** ABP Framework
- **Multi-canal** : TPE physiques, QR Code, apps mobiles
- **Sécurité** : PCI DSS Level 1, OAuth2, RSA 2048
- **Performance** : 1000+ TPS, <3s response time

```
┌─────────────────┬─────────────────┬─────────────────┐
│  Frontend Apps  │   API Gateway   │   Auth Server   │
├─────────────────┼─────────────────┼─────────────────┤
│ Web (44306)     │ Web GW (44325)  │ OAuth2 (44344)  │
│ Mobile (Native) │ Public (44334)  │ Identity (44368)│
└─────────────────┴─────────────────┴─────────────────┘
           │               │               │
    ┌──────┴───────────────┴───────────────┴──────┐
    │              Core Services                   │
    ├──────────────┬──────────────┬──────────────┤
    │ Payment      │ Merchant     │ POS Auth     │
    │ (44369)      │ Config       │ (44347)      │
    │              │ (44301)      │              │
    └──────────────┴──────────────┴──────────────┘
```

## 📚 Documentation

| Section | Description | Audience |
|---------|-------------|----------|
| [**Architecture**](docs/architecture/overview.md) | Design système, décisions techniques | Architects, Senior Devs |
| [**API Reference**](docs/api/README.md) | Documentation APIs complète | Developers, Integrators |
| [**Development**](docs/development/getting-started.md) | Setup dev, standards, testing | Developers |
| [**Operations**](docs/operations/deployment.md) | Déploiement, monitoring, runbooks | DevOps, SRE |
| [**Security**](docs/security/overview.md) | Threat model, compliance PCI DSS | Security, Compliance |
| [**Business**](docs/business/functional-specs.md) | Spécifications métier, SFD | Business Analysts, PO |

## 🔧 Services

### Services métier principaux
- **Payment Service** (44369) - Traitement paiements, intégration CMI Gateway
- **Merchant Configuration** (44301) - Gestion PDV, TPE, opérateurs  
- **POS Authentication** (44347) - Auth terminaux, challenge RSA 2048
- **Creances Service** (44314) - Gestion créances, workflows métier

### Services support
- **Theme Management** (44339) - Personnalisation UI créanciers *(Innovation CMI)*
- **Identity Service** (44368) - Utilisateurs, rôles, permissions ABP
- **Audit Logging** (44302) - Conformité, logs Elasticsearch
- **File Management** (44350) - Stockage fichiers, BLOB storage

[**Liste complète des 16 services →**](docs/architecture/services-overview.md)

## ⚡ Installation

### Développement local
```bash
# 1. Infrastructure
docker-compose -f etc/docker/docker-compose.infrastructure.yml up -d

# 2. Build solution  
dotnet restore CMIBills.sln
dotnet build CMIBills.sln

# 3. Run services
./scripts/run-all-services.ps1
```

### Production
```bash
# Kubernetes avec Helm
helm install cmibills ./etc/helm/cmibills --namespace cmibills
```

Voir [**Guide Installation Complète →**](docs/development/getting-started.md)

## 🧪 Tests

```bash
# Tests unitaires
dotnet test

# Tests d'intégration
dotnet test --filter Category=Integration

# Tests E2E
./scripts/run-e2e-tests.ps1
```

**Coverage:** 85% minimum requis | **CI/CD:** Tests automatiques sur chaque PR

## 📊 Status Production

| Service | Status | Uptime | Response Time |
|---------|--------|--------|---------------|
| Payment Service | ✅ Production | 99.9% | 245ms avg |
| Theme Management | ✅ Production v2.0.0 | 99.8% | 85ms avg |
| POS Authentication | ✅ Production | 99.95% | 120ms avg |
| Merchant Configuration | ✅ Production | 99.9% | 180ms avg |

[**Dashboard Monitoring →**](https://monitoring.cmibills.ma)

## 🔐 Sécurité

- **PCI DSS Level 1** - Certifié pour traitement cartes
- **OAuth2/OpenID Connect** - Authentification centralisée  
- **TLS 1.3** - Chiffrement transport
- **RSA 2048** - Authentification terminaux TPE
- **Audit complet** - Tous événements tracés

[**Security Model →**](docs/security/threat-model.md) | [**Compliance →**](docs/security/pci-dss-compliance.md)

## 🆘 Support

- **Issues:** [GitHub Issues](https://github.com/cmi/cmibills/issues)
- **Documentation:** https://docs.cmibills.ma
- **Email Technique:** dev@cmibills.ma
- **Slack:** #cmibills-support
- **Urgences Production:** [Incident Response](docs/operations/incident-response.md)

## 📋 Contributing

Voir [CONTRIBUTING.md](CONTRIBUTING.md) pour :
- Setup environnement développement
- Standards code et review process
- Testing requirements  
- Release process

## 📄 License

Propriétaire - **CMI (Crédit du Maroc International)**  
Tous droits réservés. Voir [LICENSE](LICENSE) pour détails.

---

**CMI Bills v1.0** - Plateforme de paiement électronique  
**Créé par:** B3G | **Responsable:** B3G | **Organisation:** CMI (Le centre monétique interbancaire)
