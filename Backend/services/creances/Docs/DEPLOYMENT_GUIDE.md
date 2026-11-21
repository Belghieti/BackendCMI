# 🚀 Guide de Déploiement - Créances Service

## 🎯 Environnements de Déploiement

| Environnement | URL | Port | Description |
|---------------|-----|------|-------------|
| **Développement** | http://localhost | 44360 | Environnement local pour tests et développement |
| **Staging** | http://staging.cmibills.ma | 44360 | Pré-production pour validation QA |
| **Production** | http://api.cmibills.ma | 44360 | Environnement live pour production |

## 🔧 Prérequis

### **Logiciels et Outils Nécessaires**
- **.NET SDK** : Version 9.0 ou supérieure
- **Docker** : Version 20+ avec Docker Compose
- **PostgreSQL** : Version 15+ (avec accès à une instance)
- **Redis** : Version 7+ (pour le caching)
- **Elasticsearch** : Version 8+ (pour l'indexation des logs)
- **Keycloak** : Instance configurée pour l'authentification
- **Fatourati** : Accès à l'API Fatourati
- **Git** : Pour cloner le repository
- **kubectl** (optionnel) : Si déploiement sur Kubernetes

### **Configuration Environnementale**
- Variables d'environnement dans un fichier `.env` ou via Docker Compose :
  ```env
  ASPNETCORE_ENVIRONMENT=Development
  ConnectionStrings__Default=Host=localhost;Port=5432;Database=CMIBills_Creances;Username=admin;Password=securepassword
  ConnectionStrings__Redis=localhost:6379
  ElasticSearch__Url=http://elasticsearch:9200
  ElasticSearch__IsLoggingEnabled=true
  Auth__Authority=https://keycloak.cmibills.ma/auth/realms/cmibills
  Auth__Audience=creances-service
  Fatourati__BaseUrl=https://api.fatourati.ma
  Fatourati__ApiKey=your-fatourati-api-key
  Creances__MaxBillsPerSync=1000
  Creances__SyncIntervalMinutes=15
  Creances__RetentionDays=365
  ```

## 📦 Étapes de Déploiement

### **1. Cloner le Repository**
```bash
# Cloner le projet
mkdir CMIBills && cd CMIBills
git clone https://github.com/cmibills/backend.git
cd services/creances
```

### **2. Restaurer les Dépendances**
```bash
dotnet restore CMIBills.Creances.csproj
```

### **3. Configurer les Bases de Données**
- Assurez-vous que PostgreSQL est opérationnel.
- Appliquer les migrations EF Core :
```bash
dotnet ef database update --project CMIBills.Creances
```
- Vérifier Redis et créer un cache si nécessaire.
- Configurer Elasticsearch pour l'indexation des logs.

### **4. Construire et Lancer avec Docker**
- Utiliser le Dockerfile fourni :
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44360

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["CMIBills.Creances.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CMIBills.Creances.dll"]
```

- Lancer avec Docker Compose :
```bash
docker-compose up -d --build
```

### **5. Vérifier le Déploiement**
- Accéder à l'endpoint de health check :
```bash
curl http://localhost:44360/api/creances/health
```
- Résultat attendu :
```json
{
  "status": "healthy",
  "service": "CreancesService"
}
```

- Vérifier Swagger UI à `http://localhost:44360/swagger` pour tester les API.

### **6. Déploiement en Production**
- Utiliser un orchestrateur comme Kubernetes :
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: creances-service
spec:
  replicas: 3
  selector:
    matchLabels:
      app: creances-service
  template:
    metadata:
      labels:
        app: creances-service
    spec:
      containers:
      - name: creances-service
        image: cmibills/creances-service:latest
        ports:
        - containerPort: 44360
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: Production
        - name: ConnectionStrings__Default
          value: "Host=prod-postgres;..."
        - name: Fatourati__BaseUrl
          value: "https://api.fatourati.ma"
        - name: Fatourati__ApiKey
          valueFrom:
            secretKeyRef:
              name: fatourati-secret
              key: api-key
```

- Appliquer avec :
```bash
kubectl apply -f deployment.yaml
```

### **7. Rollback et Maintenance**
- **Rollback** : Utiliser les tags Git et Docker pour restaurer une version précédente.
- **Mises à jour** : Exécuter `dotnet ef migrations add NewMigration` puis redéployer.
- **Scripts de Maintenance** :
```bash
# Script de backup base de données
pg_dump -U admin CMIBills_Creances > backup.sql

# Script de synchronisation avec Fatourati
curl -X POST "http://localhost:44360/api/creances/bills/sync-fatourati" \
  -H "Authorization: Bearer <token>" \
  -d '{"forceSync": true}'

# Script de vérification Elasticsearch
curl -X GET "http://elasticsearch:9200/cmibills-creances-*/_count"
```

### **8. Monitoring Post-Déploiement**
- **Outils** : Prometheus pour les métriques, ELK Stack pour les logs.
- **Alertes** : Configurer des alertes sur Grafana pour les échecs de synchronisation ou les temps de réponse élevés.

## ⚠️ Gestion des Erreurs Courantes

| Erreur | Cause | Solution |
|--------|-------|----------|
| **Connexion DB échouée** | Mauvaise chaîne de connexion | Vérifier les variables d'environnement et les logs |
| **Authentification échouée** | Token invalide | Régénérer le token Keycloak et tester |
| **Port occupé** | Conflit de ports | Changer le port ou libérer le conflit |
| **Image Docker manquante** | Build non effectué | Exécuter `docker-compose build` |
| **Fatourati indisponible** | Service externe non accessible | Vérifier la connectivité et les credentials |
| **Mémoire insuffisante** | Charge élevée | Augmenter les ressources ou optimiser |

### **Exemple de Script de Déploiement Automatisé**
```bash
#!/bin/bash
set -e

echo "Démarrage du déploiement Créances Service..."
git pull origin main
dotnet restore
dotnet ef database update
docker-compose down
docker-compose up -d --build

# Attendre que le service soit prêt
echo "Attente du démarrage du service..."
sleep 30

# Vérifier la santé du service
curl -f http://localhost:44360/api/creances/health || exit 1

# Vérifier la connectivité Fatourati
curl -f http://localhost:44360/api/creances/bills/sync-fatourati/status || exit 1

echo "Déploiement terminé avec succès!"
```

---

**🚀 Dernière mise à jour** : 08/09/2025  
**📋 Version du guide** : 1.0  
**👥 Public cible** : DevOps, Développeurs
