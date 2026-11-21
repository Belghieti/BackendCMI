# 👥 Guide Utilisateur - TPE Configuration Service

## 🎯 Vue d'ensemble

Le **Service TPE Configuration** permet de gérer de manière centralisée les configurations des terminaux de paiement électronique (TPE) dans l'écosystème CMI Bills. Ce guide explique comment utiliser le service pour les administrateurs et les équipes techniques.

## 👤 Public Cible

### **Administrateurs Système**
- Gestion des configurations TPE
- Déploiement de nouvelles configurations
- Surveillance de l'état des services

### **Équipes de Développement**
- Intégration dans les applications
- Tests et validation
- Débogage des configurations

### **Support Technique**
- Diagnostic des problèmes
- Analyse des logs
- Résolution d'incidents

## 🚀 Utilisation Quotidienne

### **1. Vérification de l'État du Service**

#### **Health Check**
```bash
# Vérifier que le service fonctionne
curl http://192.168.88.132:44337/api/tpe-configuration/health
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

#### **Diagnostic Rapide**
```bash
# Vérifier l'accès au fichier de configuration
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.status'
```

**Résultat attendu :** `"success"`

### **2. Consultation des Configurations**

#### **Affichage Complet**
```bash
# Récupérer toute la configuration
curl http://192.168.88.132:44337/api/tpe-configuration
```

#### **Extraction d'Informations Spécifiques**
```bash
# Terminal ID uniquement
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data.tpe_info.terminal_id'

# État des moyens de paiement
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data.payment_methods.enabled_methods[] | {method_id: .method_id, is_active: .is_active}'

# Configuration push
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data.push_configuration.push_mode_active'
```

### **3. Mise à Jour des Configurations**

#### **Mise à Jour Complète**
```bash
# Envoyer une nouvelle configuration complète
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d '{
    "status": "success",
    "message": "Configuration mise à jour",
    "data": {
      "tpe_info": {
        "terminal_id": "TPE_UPDATED_001",
        "status": "active"
      }
    },
    "metadata": {
      "response_timestamp": "2025-09-24T14:41:00Z"
    }
  }'
```

**Résultat attendu :**
```json
{
  "status": "success",
  "message": "Configuration TPE mise à jour avec succès"
}
```

#### **Mise à Jour Partielle**
```bash
# Modifier seulement certaines parties
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d '{
    "data": {
      "menu_configuration": [
        {
          "show": true,
          "label": "Nouveau menu"
        }
      ]
    }
  }'
```

## 🛠️ Outils et Interfaces

### **1. Swagger UI**
- **URL** : http://192.168.88.132:44337/swagger
- **Usage** : Interface web pour tester les endpoints
- **Fonctionnalités** :
  - Test interactif des API
  - Documentation intégrée
  - Exemples de requêtes

### **2. PowerShell (Recommandé)**
```powershell
# Script de vérification rapide
$response = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration/health"
Write-Host "Service Status: $($response.status)"

# Script de mise à jour
$json = '{"status": "success", "data": {"tpe_info": {"terminal_id": "TPE_TEST"}}}'
$response = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method POST -Body $json -ContentType "application/json"
Write-Host "Update Status: $($response.status)"
```

### **3. curl (Ligne de Commande)**
```bash
# Vérification santé
curl http://192.168.88.132:44337/api/tpe-configuration/health

# Lecture configuration
curl http://192.168.88.132:44337/api/tpe-configuration

# Mise à jour
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d '{"status": "success", "data": {"tpe_info": {"terminal_id": "TPE_TEST"}}}'
```

## 📊 Monitoring et Diagnostics

### **1. Surveillance Continue**

#### **Tableau de Bord Simple**
```bash
# Créer un script de monitoring
#!/bin/bash
while true; do
    status=$(curl -s http://192.168.88.132:44337/api/tpe-configuration/health | jq -r '.status')
    echo "$(date): Service $status"
    sleep 30
done
```

#### **Métriques Clés à Surveiller**
- **Disponibilité** : Status du health check
- **Performance** : Temps de réponse < 100ms
- **Erreurs** : Codes HTTP 500
- **Accès fichier** : Existence du fichier de configuration

### **2. Diagnostics Avancés**

#### **Vérification de l'Intégrité**
```bash
# Vérifier la structure JSON
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data | keys'

# Vérifier la présence des sections critiques
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data.tpe_info.terminal_id, .data.push_configuration.push_mode_active'
```

#### **Analyse des Logs**
```bash
# Consulter les logs du conteneur
docker logs cmibills_tpeconfiguration

# Filtrer les erreurs
docker logs cmibills_tpeconfiguration | grep -i error

# Logs récents
docker logs --tail 50 cmibills_tpeconfiguration
```

### **3. Tests de Performance**

#### **Test de Charge**
```bash
# Test avec Apache Bench
ab -n 1000 -c 10 http://192.168.88.132:44337/api/tpe-configuration/health

# Résultats attendus :
# Requests per second:    >= 1000 [#/sec]
# Time per request:       <= 100 [ms]
# Failed requests:        0
```

#### **Test de Stress**
```bash
# Test simultané
for i in {1..50}; do
  curl -s http://192.168.88.132:44337/api/tpe-configuration/health > /dev/null &
done
wait
echo "50 requêtes simultanées terminées"
```

## 🔧 Maintenance et Support

### **1. Opérations Courantes**

#### **Sauvegarde de Configuration**
```bash
# Créer une sauvegarde
cp /app/Resources/tpe_payment_config_mock.json /app/Resources/tpe_payment_config_mock.json.backup.$(date +%Y%m%d_%H%M%S)

# Lister les sauvegardes
ls -la /app/Resources/tpe_payment_config_mock.json.backup.*
```

#### **Restauration**
```bash
# Restaurer depuis une sauvegarde
cp /app/Resources/tpe_payment_config_mock.json.backup.20250924_144100 /app/Resources/tpe_payment_config_mock.json
```

#### **Vérification du Fichier**
```bash
# Vérifier la taille
ls -lh /app/Resources/tpe_payment_config_mock.json

# Vérifier le contenu
head -20 /app/Resources/tpe_payment_config_mock.json
```

### **2. Résolution de Problèmes**

#### **Problème : Service Indisponible**
```bash
# Diagnostic
curl http://192.168.88.132:44337/api/tpe-configuration/health

# Si erreur, vérifier le conteneur
docker ps | grep tpeconfiguration

# Redémarrer si nécessaire
docker restart cmibills_tpeconfiguration
```

#### **Problème : Configuration Invalide**
```bash
# Vérifier le format JSON
curl http://192.168.88.132:44337/api/tpe-configuration | jq .

# Restaurer depuis sauvegarde si nécessaire
cp /app/Resources/tpe_payment_config_mock.json.backup.latest /app/Resources/tpe_payment_config_mock.json
```

#### **Problème : Performance Dégradée**
```bash
# Vérifier les ressources
docker stats cmibills_tpeconfiguration

# Vérifier les logs
docker logs cmibills_tpeconfiguration | tail -20
```

## 📚 Exemples Pratiques

### **1. Déploiement d'une Nouvelle Configuration**

#### **Scénario** : Changement de Terminal ID
```bash
# 1. Sauvegarder l'ancienne configuration
cp /app/Resources/tpe_payment_config_mock.json /app/Resources/tpe_payment_config_mock.json.backup

# 2. Récupérer la configuration actuelle
curl http://192.168.88.132:44337/api/tpe-configuration > current_config.json

# 3. Modifier le terminal ID dans le fichier
jq '.data.tpe_info.terminal_id = "TPE_NEW_001"' current_config.json > updated_config.json

# 4. Déployer la nouvelle configuration
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d @updated_config.json

# 5. Vérifier la mise à jour
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data.tpe_info.terminal_id'
```

### **2. Activation/Désactivation Push Mode**

#### **Désactiver le Mode Push**
```bash
# Récupérer la configuration actuelle
curl http://192.168.88.132:44337/api/tpe-configuration > config.json

# Modifier le mode push
jq '.data.push_configuration.push_mode_active = false' config.json > config_updated.json

# Appliquer la modification
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d @config_updated.json

# Vérifier
curl http://192.168.88.132:44337/api/tpe-configuration | jq '.data.push_configuration.push_mode_active'
```

### **3. Modification des Menus**

#### **Ajouter un Nouveau Menu**
```bash
# Récupérer et modifier
curl http://192.168.88.132:44337/api/tpe-configuration | \
jq '.data.menu_configuration += [{"show": true, "label": "Nouveau Service"}]' > config.json

# Appliquer
curl -X POST http://192.168.88.132:44337/api/tpe-configuration \
  -H "Content-Type: application/json" \
  -d @config.json
```

## 🚨 Gestion des Incidents

### **1. Procédure d'Escalade**

#### **Niveau 1 : Auto-Diagnostic**
1. Vérifier le health check
2. Consulter les logs récents
3. Tester les endpoints principaux

#### **Niveau 2 : Diagnostic Avancé**
1. Vérifier les ressources système
2. Analyser les logs détaillés
3. Tester avec différents clients

#### **Niveau 3 : Intervention Technique**
1. Redémarrage du service
2. Restauration depuis sauvegarde
3. Escalade vers l'équipe DevOps

### **2. Outils de Diagnostic**

#### **Script de Diagnostic Complet**
```bash
#!/bin/bash
echo "=== DIAGNOSTIC TPE CONFIGURATION ==="
echo "Date: $(date)"
echo ""

# Health check
echo "1. Health Check:"
curl -s http://192.168.88.132:44337/api/tpe-configuration/health | jq '.status'
echo ""

# Configuration accessible
echo "2. Configuration Access:"
response=$(curl -s -w "%{http_code}" -o /dev/null http://192.168.88.132:44337/api/tpe-configuration)
echo "HTTP Code: $response"
echo ""

# Taille du fichier
echo "3. Configuration File:"
docker exec cmibills_tpeconfiguration ls -lh /app/Resources/tpe_payment_config_mock.json
echo ""

# Dernière modification
echo "4. Last Modified:"
docker exec cmibills_tpeconfiguration stat /app/Resources/tpe_payment_config_mock.json | grep Modify
```

#### **Monitoring Continu**
```bash
# Script de monitoring
while true; do
    status=$(curl -s http://192.168.88.132:44337/api/tpe-configuration/health | jq -r '.status')
    if [ "$status" != "healthy" ]; then
        echo "$(date): SERVICE DOWN!" | tee -a alert.log
        # Envoyer alerte
    fi
    sleep 60
done
```

## 📞 Support et Aide

### **Contacts**
- **Support Technique** : support@cmibills.ma
- **Équipe Développement** : dev@cmibills.ma
- **DevOps** : devops@cmibills.ma

### **Ressources**
- **Documentation** : /Docs/
- **Logs** : docker logs cmibills_tpeconfiguration
- **Métriques** : Health checks intégrés
- **Sauvegardes** : /app/Resources/*.backup.*

## 🔄 Procédures de Maintenance

### **Maintenance Planifiée**
1. **Quotidienne** : Vérification health check
2. **Hebdomadaire** : Test complet des fonctionnalités
3. **Mensuelle** : Nettoyage des logs et sauvegardes
4. **Trimestrielle** : Révision des performances

### **Maintenance d'Urgence**
1. **Diagnostic rapide** : Health check + logs
2. **Sauvegarde** : Créer backup avant intervention
3. **Intervention** : Redémarrage ou restauration
4. **Validation** : Tests post-intervention

---

**Version** : 1.0.3
**Dernière mise à jour** : 24/09/2025
**Support** : 
- **Équipe** : B3G
- **Email** : b.zouiri@b3gtech.com
