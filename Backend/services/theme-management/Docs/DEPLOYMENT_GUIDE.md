# 🚀 Guide de Déploiement - ThemeManagement

## 🎯 Vue d'ensemble

Ce guide détaille le déploiement du service **ThemeManagement v2.1** dans différents environnements.

---

## 🏗️ Architecture de Déploiement

### **Environnements**
```
Environnements CMI Bills:
├── Development (localhost:44339)     # Développement local
├── Staging (192.168.88.132:44340)    # Tests d'intégration
└── Production (192.168.88.132:44339) # Production
```

### **Composants Déployés**
- **Service Principal** : ThemeManagement API
- **Base de Données** : PostgreSQL
- **Cache** : Redis
- **Message Queue** : RabbitMQ
- **Monitoring** : Prometheus + Grafana

---

## 🐳 Déploiement Docker

### **1. Configuration Docker**

#### **Dockerfile (Production Ready)**
```dockerfile
# Utiliser l'image de base .NET 9.0
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# Créer utilisateur non-root pour la sécurité
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser

# Utiliser l'image SDK pour la compilation
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copier les fichiers de projet
COPY CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj ./CMIBills.ThemeManagement/
COPY CMIBills.ThemeManagement.Contracts/CMIBills.ThemeManagement.Contracts.csproj ./CMIBills.ThemeManagement.Contracts/

# Restaurer les dépendances
RUN dotnet restore CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj

# Copier le code source
COPY . .

# Compiler et publier l'application
RUN dotnet publish CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj -c Release -o /app/publish

# Image finale
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

# Configuration de santé
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:80/api/theme/health || exit 1

ENTRYPOINT ["dotnet", "CMIBills.ThemeManagement.dll"]
```

#### **docker-compose.yml (Développement)**
```yaml
version: '3.8'

services:
  thememanagement:
    build:
      context: .
      dockerfile: CMIBills.ThemeManagement/Dockerfile
    ports:
      - "44339:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ASPNETCORE_URLS=http://+:80
      - ConnectionStrings__ThemeManagement=Host=postgres;Port=5432;Database=ThemeManagement;User ID=postgres;Password=***REMOVED***;
      - Redis__Configuration=redis:6379
      - RabbitMQ__Connections__Default__HostName=rabbitmq
    depends_on:
      - postgres
      - redis
      - rabbitmq
    networks:
      - cmibills-network

  postgres:
    image: postgres:15-alpine
    environment:
      POSTGRES_DB: ThemeManagement
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: ***REMOVED***
    volumes:
      - postgres_data:/var/lib/postgresql/data
    ports:
      - "5432:5432"
    networks:
      - cmibills-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - cmibills-network

  rabbitmq:
    image: rabbitmq:3-management-alpine
    environment:
      RABBITMQ_DEFAULT_USER: guest
      RABBITMQ_DEFAULT_PASS: guest
    ports:
      - "5672:5672"
      - "15672:15672"
    networks:
      - cmibills-network

networks:
  cmibills-network:
    driver: bridge

volumes:
  postgres_data:
```

### **2. Build et Déploiement**

#### **Build de l'Image**
```bash
# Build local
docker build -t thememanagement:local -f CMIBills.ThemeManagement/Dockerfile .

# Build pour registry
docker build -t 192.168.88.132:5001/cmibills.thememanagement:latest -f CMIBills.ThemeManagement/Dockerfile .

# Push vers registry
docker push 192.168.88.132:5001/cmibills.thememanagement:latest
```

#### **Déploiement avec Docker Compose**
```bash
# Démarrer tous les services
docker-compose up -d

# Vérifier les logs
docker-compose logs -f thememanagement

# Redémarrer un service
docker-compose restart thememanagement
```

#### **Déploiement Manuel**
```bash
# Arrêter le service existant
docker stop cmibills.thememanagement || true
docker rm cmibills.thememanagement || true

# Déployer la nouvelle version
docker run -d \
  --name cmibills.thememanagement \
  --network cmibills-network \
  -p 44339:80 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e ASPNETCORE_URLS=http://+:80 \
  --restart unless-stopped \
  192.168.88.132:5001/cmibills.thememanagement:latest
```

---

## ☸️ Déploiement Kubernetes

### **1. Déploiement Namespace**
```yaml
# namespace-thememanagement.yaml
apiVersion: v1
kind: Namespace
metadata:
  name: cmibills-thememanagement
  labels:
    name: cmibills-thememanagement
```

### **2. ConfigMap**
```yaml
# configmap-thememanagement.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: thememanagement-config
  namespace: cmibills-thememanagement
data:
  ASPNETCORE_ENVIRONMENT: "Production"
  ASPNETCORE_URLS: "http://+:80"
  ConnectionStrings__ThemeManagement: "Host=postgresql.cmibills;Port=5432;Database=ThemeManagement;User ID=postgres;Password=***REMOVED***;"
  Redis__Configuration: "redis.cmibills:6379"
  RabbitMQ__Connections__Default__HostName: "rabbitmq.cmibills"
```

### **3. Secret**
```yaml
# secret-thememanagement.yaml
apiVersion: v1
kind: Secret
metadata:
  name: thememanagement-secrets
  namespace: cmibills-thememanagement
type: Opaque
data:
  # Base64 encoded
  POSTGRES_PASSWORD: ***REMOVED***
  RABBITMQ_PASSWORD: Z3Vlc3Q=
```

### **4. Deployment**
```yaml
# deployment-thememanagement.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: thememanagement
  namespace: cmibills-thememanagement
  labels:
    app: thememanagement
spec:
  replicas: 3
  selector:
    matchLabels:
      app: thememanagement
  template:
    metadata:
      labels:
        app: thememanagement
    spec:
      containers:
      - name: thememanagement
        image: 192.168.88.132:5001/cmibills.thememanagement:latest
        ports:
        - containerPort: 80
        envFrom:
        - configMapRef:
            name: thememanagement-config
        - secretRef:
            name: thememanagement-secrets
        resources:
          requests:
            memory: "128Mi"
            cpu: "100m"
          limits:
            memory: "512Mi"
            cpu: "500m"
        livenessProbe:
          httpGet:
            path: /api/theme/health
            port: 80
          initialDelaySeconds: 30
          periodSeconds: 10
        readinessProbe:
          httpGet:
            path: /api/theme/health
            port: 80
          initialDelaySeconds: 5
          periodSeconds: 5
```

### **5. Service**
```yaml
# service-thememanagement.yaml
apiVersion: v1
kind: Service
metadata:
  name: thememanagement
  namespace: cmibills-thememanagement
spec:
  selector:
    app: thememanagement
  ports:
  - name: http
    port: 80
    targetPort: 80
  type: ClusterIP
```

### **6. Ingress**
```yaml
# ingress-thememanagement.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: thememanagement-ingress
  namespace: cmibills-thememanagement
  annotations:
    nginx.ingress.kubernetes.io/rewrite-target: /
spec:
  rules:
  - host: thememanagement.cmibills.local
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: thememanagement
            port:
              number: 80
```

### **7. Déploiement Kubernetes**
```bash
# Créer le namespace
kubectl apply -f namespace-thememanagement.yaml

# Déployer les composants
kubectl apply -f configmap-thememanagement.yaml
kubectl apply -f secret-thememanagement.yaml
kubectl apply -f deployment-thememanagement.yaml
kubectl apply -f service-thememanagement.yaml
kubectl apply -f ingress-thememanagement.yaml

# Vérifier le déploiement
kubectl get pods -n cmibills-thememanagement
kubectl get services -n cmibills-thememanagement
kubectl get ingress -n cmibills-thememanagement
```

---

## 🔧 Configuration par Environnement

### **1. Configuration Développement**
```json
{
  "App": {
    "SelfUrl": "http://localhost:44339",
    "CorsOrigins": "http://localhost:4200,http://localhost:44307",
    "EnablePII": false,
    "HealthCheckUrl": "/api/theme/health"
  },
  "AuthServer": {
    "Authority": "http://localhost:44306",
    "RequireHttpsMetadata": false,
    "SwaggerClientId": "SwaggerTestUI"
  },
  "ConnectionStrings": {
    "ThemeManagement": "Host=localhost;Port=5432;Database=ThemeManagement;User ID=postgres;Password=***REMOVED***;"
  },
  "Redis": {
    "Configuration": "localhost:6379"
  },
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "localhost"
      }
    }
  }
}
```

### **2. Configuration Staging**
```json
{
  "App": {
    "SelfUrl": "http://192.168.88.132:44340",
    "CorsOrigins": "http://192.168.88.132:44307",
    "EnablePII": false,
    "HealthCheckUrl": "/api/theme/health"
  },
  "AuthServer": {
    "Authority": "http://192.168.88.132:44306",
    "RequireHttpsMetadata": false,
    "SwaggerClientId": "SwaggerTestUI"
  },
  "ConnectionStrings": {
    "ThemeManagement": "Host=192.168.88.131;Port=5432;Database=ThemeManagement_Staging;User ID=postgres;Password=***REMOVED***;"
  },
  "Redis": {
    "Configuration": "192.168.88.132:6379"
  },
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "192.168.88.132"
      }
    }
  }
}
```

### **3. Configuration Production**
```json
{
  "App": {
    "SelfUrl": "http://192.168.88.132:44339",
    "CorsOrigins": "http://192.168.88.132:44307",
    "EnablePII": false,
    "HealthCheckUrl": "/api/theme/health"
  },
  "AuthServer": {
    "Authority": "http://192.168.88.132:44306",
    "RequireHttpsMetadata": false,
    "SwaggerClientId": "SwaggerTestUI"
  },
  "ConnectionStrings": {
    "ThemeManagement": "Host=192.168.88.131;Port=5432;Database=ThemeManagement;User ID=postgres;Password=***REMOVED***;"
  },
  "Redis": {
    "Configuration": "192.168.88.132:6379"
  },
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "192.168.88.132"
      }
    }
  },
  "ElasticSearch": {
    "IsLoggingEnabled": true,
    "Url": "http://192.168.88.132:9200"
  }
}
```

---

## 📊 Monitoring et Observabilité

### **1. Health Checks**
```bash
# Vérifier la santé du service
curl http://192.168.88.132:44339/api/theme/health

# Diagnostic complet
curl http://192.168.88.132:44339/api/theme/diagnostic

# Métriques de base
curl http://192.168.88.132:44339/api/theme/statistics
```

### **2. Logs et Tracing**
```bash
# Logs du conteneur
docker logs -f cmibills.thememanagement

# Logs Kubernetes
kubectl logs -f deployment/thememanagement -n cmibills-thememanagement

# Logs structurés (Elasticsearch)
curl "http://192.168.88.132:9200/cmibills-log-*/_search?size=10" \
  -H "Content-Type: application/json" \
  -d '{"sort": [{"@timestamp": {"order": "desc"}}]}'
```

### **3. Métriques Prometheus**
```promql
# Temps de réponse moyen
rate(http_request_duration_seconds_sum[5m]) / rate(http_request_duration_seconds_count[5m])

# Nombre de thèmes actifs
sum(cmibills_thememanagement_active_themes)

# Erreurs par endpoint
rate(http_requests_total{status=~"5.."}[5m])

# Utilisation mémoire
container_memory_usage_bytes{name=~"cmibills.thememanagement"}
```

### **4. Dashboards Grafana**
- **Disponibilité** : Uptime et status du service
- **Performance** : Temps de réponse et débit
- **Erreurs** : Taux d'erreur par endpoint
- **Ressources** : CPU, mémoire, disque
- **Métier** : Nombre de thèmes, opérations CRUD

---

## 🚨 Gestion des Incidents

### **1. Alertes Configurées**
```yaml
# Prometheus Rules
groups:
- name: thememanagement
  rules:
  - alert: ThemeManagementDown
    expr: up{job="thememanagement"} == 0
    for: 1m
    labels:
      severity: critical
    annotations:
      summary: "ThemeManagement service is down"
      description: "ThemeManagement has been down for more than 1 minute."

  - alert: HighErrorRate
    expr: rate(http_requests_total{job="thememanagement", status=~"5.."}[5m]) > 0.1
    for: 2m
    labels:
      severity: warning
    annotations:
      summary: "High error rate detected"
      description: "Error rate is above 10% for more than 2 minutes."
```

### **2. Procédure d'Incident**

#### **Niveau 1 : Service Non Réactif**
1. Vérifier les health checks
2. Consulter les logs récents
3. Redémarrer le conteneur si nécessaire
4. Vérifier les ressources système

#### **Niveau 2 : Performance Dégradée**
1. Analyser les métriques Prometheus
2. Vérifier l'utilisation des ressources
3. Examiner les logs d'erreur
4. Ajuster la configuration si nécessaire

#### **Niveau 3 : Incident Critique**
1. Escalader vers l'équipe de développement
2. Activer le plan de continuité
3. Analyser les logs détaillés
4. Implémenter la solution corrective

---

## 🔄 Mises à Jour et Rollback

### **1. Déploiement Blue-Green**
```bash
# 1. Déployer la nouvelle version (Green)
docker run -d --name thememanagement-green \
  -p 44340:80 \
  192.168.88.132:5001/cmibills.thememanagement:v2.1

# 2. Tester la nouvelle version
curl http://localhost:44340/api/theme/health

# 3. Basculer le trafic (Load Balancer)
# Modifier le load balancer pour pointer vers le port 44340

# 4. Arrêter l'ancienne version (Blue)
docker stop thememanagement-blue
docker rm thememanagement-blue
```

### **2. Rollback Procédure**
```bash
# 1. Arrêter la nouvelle version
docker stop thememanagement-green

# 2. Redémarrer l'ancienne version
docker start thememanagement-blue

# 3. Mettre à jour le load balancer
# Revenir à l'ancienne version

# 4. Nettoyer l'environnement
docker rm thememanagement-green
```

### **3. Mise à Jour Zéro Downtime**
```yaml
# Stratégie de déploiement Kubernetes
spec:
  strategy:
    type: RollingUpdate
    rollingUpdate:
      maxUnavailable: 1
      maxSurge: 1
```

---

## 🔒 Sécurité

### **1. Secrets Management**
```bash
# Utiliser Kubernetes Secrets
kubectl create secret generic thememanagement-secrets \
  --from-literal=POSTGRES_PASSWORD=***REMOVED*** \
  --from-literal=RABBITMQ_PASSWORD=***REMOVED*** \
  --namespace=cmibills-thememanagement

# Ou Docker Secrets
docker secret create thememanagement_postgres_password postgres_password.txt
```

### **2. Network Security**
```yaml
# Network Policies Kubernetes
apiVersion: networking.k8s.io/v1
kind: NetworkPolicy
metadata:
  name: thememanagement-netpol
  namespace: cmibills-thememanagement
spec:
  podSelector:
    matchLabels:
      app: thememanagement
  policyTypes:
  - Ingress
  - Egress
  ingress:
  - from:
    - podSelector:
        matchLabels:
          app: nginx-ingress
    ports:
    - protocol: TCP
      port: 80
```

### **3. Security Headers**
```csharp
// Configuration des headers de sécurité
services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(60);
});

services.AddHttpsRedirection(options =>
{
    options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
    options.HttpsPort = 443;
});
```

---

## 📋 Checklist de Déploiement

### **Pré-Déploiement**
- [ ] Tests unitaires réussis
- [ ] Tests d'intégration réussis
- [ ] Build d'image Docker
- [ ] Push vers registry
- [ ] Backup des données existantes

### **Déploiement**
- [ ] Configuration des secrets
- [ ] Déploiement des composants
- [ ] Vérification des health checks
- [ ] Tests des endpoints principaux
- [ ] Validation des logs

### **Post-Déploiement**
- [ ] Monitoring actif
- [ ] Métriques collectées
- [ ] Alertes configurées
- [ ] Documentation mise à jour
- [ ] Rollback plan testé

---

## 📞 Support et Maintenance

### **Équipe Responsable**
- **DevOps** : @cmibills-devops
- **Développement** : @theme-management-team
- **Support** : dev@cmibills.ma

### **Outils de Support**
- **Monitoring** : Prometheus + Grafana
- **Logging** : Elasticsearch + Kibana
- **Alertes** : Slack + Email
- **Documentation** : GitHub Wiki

### **Procédures d'Escalade**
1. **Niveau 1** : Monitoring automatique
2. **Niveau 2** : Équipe DevOps
3. **Niveau 3** : Équipe Développement
4. **Niveau 4** : Support Externe

---

**🎯 Déploiement réussi selon les standards ABP.IO et CMI Bills !**

**📞 Pour toute question** : Consultez les autres guides ou contactez l'équipe

*Guide mis à jour le : 2025-09-25 14:00:00 UTC*  
*Service : ThemeManagement v2.1*  
*Environnements : Development, Staging, Production*
