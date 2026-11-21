# 🚀 Guide de Déploiement - TPE Configuration Service

## 🎯 Vue d'ensemble

Ce document décrit les procédures de déploiement du service TPE Configuration dans l'environnement CMI Bills. Le service suit l'architecture ABP.IO et utilise Docker pour le déploiement en production.

## 🏗️ Architecture de Déploiement

### **Environnements**
- **Développement** : Local (https://localhost:44337)
- **Test** : Docker local
- **Production** : Serveur distant (http://192.168.88.132:44337)

### **Infrastructure**
- **Serveur** : 192.168.88.132
- **Registry Docker** : 192.168.88.132:5001
- **Réseau Docker** : cmibills
- **Port** : 44337

## 🔧 Prérequis

### **Outils Requis**
- .NET 9.0 SDK
- ABP.IO Framework
- Docker Desktop ou Docker Engine
- PowerShell (pour scripts de déploiement)
- Accès réseau au serveur CMI Bills

### **Configurations**
- **Contexte Docker** configuré pour le serveur distant
- **Registry privé** accessible
- **Réseau Docker** `cmibills` existant

## 📦 Déploiement Local

### **1. Compilation et Test**
```bash
# Cloner le projet
cd services/tpe-configuration

# Restaurer les packages
dotnet restore CMIBills.TpeConfiguration.csproj

# Compiler en mode Release
dotnet build CMIBills.TpeConfiguration.csproj --configuration Release

# Tester localement
dotnet run --project CMIBills.TpeConfiguration.csproj
```

### **2. Vérification Locale**
```bash
# Health check
curl https://localhost:44337/api/tpe-configuration/health

# Configuration
curl https://localhost:44337/api/tpe-configuration

# Swagger UI
# Ouvrir https://localhost:44337/swagger dans le navigateur
```

**Résultat attendu :**
```json
{
  "status": "healthy",
  "service": "TPE Configuration API",
  "version": "1.0.0",
  "timestamp": "2025-09-24T14:41:00Z"
}
```

## 🐳 Déploiement Docker

### **1. Configuration du Contexte Docker**
```powershell
# Créer le contexte pour le serveur distant
docker context create cmibills-tcp --docker "host=tcp://192.168.88.132:2375"

# Utiliser le contexte distant
docker context use cmibills-tcp

# Vérifier la connexion
docker info
```

### **2. Construction de l'Image**
```bash
# Construction locale
docker build -t 192.168.88.132:5001/cmibills.tpeconfiguration:latest .

# Vérification de l'image
docker images | grep tpeconfiguration
```

### **3. Publication au Registry**
```bash
# Pousser vers le registry privé
docker push 192.168.88.132:5001/cmibills.tpeconfiguration:latest

# Vérifier la publication
curl http://192.168.88.132:5001/v2/cmibills.tpeconfiguration/tags/list
```

### **4. Déploiement du Conteneur**
```bash
# Arrêter l'ancien conteneur s'il existe
docker rm -f cmibills_tpeconfiguration

# Déployer le nouveau conteneur
docker run -d \
  --name cmibills_tpeconfiguration \
  --network cmibills \
  -p 44337:44337 \
  -e ASPNETCORE_ENVIRONMENT="Production" \
  192.168.88.132:5001/cmibills.tpeconfiguration:latest

# Vérifier le déploiement
docker ps | grep tpeconfiguration
docker logs cmibills_tpeconfiguration
```

## 🔄 Déploiement Automatisé

### **Script PowerShell**
Le script `deploy.ps1` automatise tout le processus :

```powershell
# Exécution du script de déploiement
./deploy.ps1
```

**Le script effectue automatiquement :**
1. Configuration du contexte Docker distant
2. Compilation en mode Release
3. Construction de l'image Docker
4. Publication au registry privé
5. Vérification des versions
6. Déploiement du conteneur
7. Tests de santé

### **Variables du Script**
```powershell
$serviceName = "cmibills_tpeconfiguration"
$serviceImageName = "cmibills.tpeconfiguration"
$privateRegistry = "192.168.88.132:5001"
$dockerNetwork = "cmibills"
$hostPortHttp1 = 44337
$containerPortHttp1 = 44337
```

## 🔍 Vérification du Déploiement

### **1. Tests de Santé**
```bash
# Health check de base
curl http://192.168.88.132:44337/api/tpe-configuration/health

# Diagnostic du fichier de configuration
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.status'

# Test de lecture/écriture
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d '{"status": "success", "message": "Test"}'
```

### **2. Tests Fonctionnels**
```bash
# Lecture de configuration
curl http://192.168.88.132:44337/api/tpe-configuration

# Vérification structure JSON
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data.tpe_info.terminal_id'

# Test de mise à jour
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d '{"status": "success", "data": {"tpe_info": {"terminal_id": "TPE_TEST"}}}'
```

### **3. Tests de Performance**
```bash
# Test de charge simple
for i in {1..10}; do
  curl -s http://192.168.88.132:44337/api/tpe-configuration/health > /dev/null
  echo "Request $i completed"
done

# Test avec Apache Bench
ab -n 1000 -c 10 http://192.168.88.132:44337/api/tpe-configuration/health
```

## 🔧 Configuration

### **Variables d'Environnement**
```bash
ASPNETCORE_ENVIRONMENT=Production    # Environnement d'exécution
ASPNETCORE_URLS=http://0.0.0.0:44337 # URL d'écoute
```

### **Configuration ABP.IO**
```csharp
// Dans CMIBillsTpeConfigurationModule.cs
public override void ConfigureServices(ServiceConfigurationContext context)
{
    // Configuration du service
    context.Services.AddHttpClient();

    // Configuration JSON
    Configure<JsonOptions>(options =>
    {
        options.JsonSerializerOptions.WriteIndented = true;
    });
}
```

### **Configuration Réseau**
```yaml
# Docker Compose (optionnel)
version: '3.8'
services:
  tpeconfiguration:
    image: 192.168.88.132:5001/cmibills.tpeconfiguration:latest
    container_name: cmibills_tpeconfiguration
    networks:
      - cmibills
    ports:
      - "44337:44337"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
    volumes:
      - ./Resources:/app/Resources
    restart: unless-stopped

networks:
  cmibills:
    external: true
```

## 🔄 Mise à Jour

### **Processus de Mise à Jour**
1. **Développement** : Modifications du code
2. **Test** : Validation locale
3. **Build** : Construction de l'image
4. **Deploy** : Déploiement automatique via script

### **Rollback**
```bash
# En cas de problème, revenir à la version précédente
docker run -d \
  --name cmibills_tpeconfiguration \
  --network cmibills \
  -p 44337:44337 \
  192.168.88.132:5001/cmibills.tpeconfiguration:v1
```

### **Stratégie de Déploiement**
- **Blue-Green** : Deux versions déployées simultanément
- **Rolling Update** : Mise à jour progressive
- **Immediate Rollback** : Retour instantané en cas de problème

## 🔒 Sécurité

### **Bonnes Pratiques**
- ✅ Images basées sur .NET 9.0 officiel
- ✅ Utilisateur non-root dans le conteneur
- ✅ Variables d'environnement pour la configuration
- ✅ Registry privé pour les images
- ✅ Réseau Docker isolé

### **Permissions**
```bash
# Dans le conteneur
RUN mkdir -p /app/Resources
RUN chmod 755 /app/Resources
```

### **Monitoring**
- ✅ Health checks intégrés
- ✅ Logging structuré
- ✅ Métriques de performance
- ✅ Alertes automatiques

## 🐛 Dépannage

### **Problèmes Courants**

#### **Service ne démarre pas**
```bash
# Vérifier les logs
docker logs cmibills_tpeconfiguration

# Vérifier la configuration réseau
docker network ls
docker network inspect cmibills
```

#### **Port inaccessible**
```bash
# Vérifier les ports en écoute
docker port cmibills_tpeconfiguration

# Tester la connectivité
telnet 192.168.88.132 44337
```

#### **Fichier de configuration non trouvé**
```bash
# Vérifier l'existence du fichier
docker exec cmibills_tpeconfiguration ls -la /app/Resources/

# Vérifier les permissions
docker exec cmibills_tpeconfiguration cat /app/Resources/tpe_payment_config_mock.json
```

### **Commandes de Diagnostic**
```bash
# État du conteneur
docker ps -a | grep tpeconfiguration

# Ressources utilisées
docker stats cmibills_tpeconfiguration

# Logs en temps réel
docker logs -f cmibills_tpeconfiguration

# Exécution interactive
docker exec -it cmibills_tpeconfiguration /bin/bash
```

## 📊 Monitoring

### **Métriques à Surveiller**
- **Disponibilité** : Health check toutes les 30 secondes
- **Performance** : Temps de réponse < 100ms
- **Utilisation** : CPU < 50%, Mémoire < 256MB
- **Stockage** : Espace disque disponible

### **Alertes**
- Service indisponible > 1 minute
- Temps de réponse > 500ms
- Erreurs > 5% des requêtes
- Espace disque < 100MB

### **Dashboards**
- **Grafana** : Métriques temps réel
- **Prometheus** : Collecte des métriques
- **ELK Stack** : Logs et analyse

## 📋 Checklist de Déploiement

### **Pré-déploiement**
- [ ] Code compilé sans erreur
- [ ] Tests unitaires passés
- [ ] Tests d'intégration validés
- [ ] Documentation à jour
- [ ] Variables d'environnement configurées

### **Déploiement**
- [ ] Contexte Docker configuré
- [ ] Image construite et testée
- [ ] Registry accessible
- [ ] Réseau Docker opérationnel
- [ ] Ports disponibles

### **Post-déploiement**
- [ ] Service démarré avec succès
- [ ] Health check positif
- [ ] API accessible
- [ ] Swagger UI fonctionnel
- [ ] Configuration lisible/écrivable
- [ ] Monitoring configuré

## 📞 Support

### **Contacts**
- **Équipe** : B3G
- **Email** : b.zouiri@b3gtech.com

### **Ressources**
- **Wiki** : Documentation interne
- **Monitoring** : Grafana dashboard
- **Logs** : Elasticsearch/Kibana
- **Registry** : http://192.168.88.132:5001

---

**Version** : 1.0.3
**Dernière mise à jour** : 24/09/2025
**Responsable** : Équipe CMI Bills
