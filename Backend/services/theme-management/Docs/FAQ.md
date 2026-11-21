# ❓ FAQ - Questions Fréquentes - ThemeManagement

## 🎯 Vue d'ensemble

Cette FAQ répond aux **questions les plus fréquentes** sur le service ThemeManagement v2.1.

---

## 🚀 Questions Générales

### **1. Qu'est-ce que ThemeManagement ?**
**ThemeManagement** est un service ABP.IO qui gère les thèmes visuels des créanciers dans l'écosystème CMI Bills. Il permet de personnaliser complètement l'identité visuelle de chaque créancier sur les terminaux TPE (couleurs, typographie, éléments UI, préférences d'affichage).

### **2. Comment accéder au service ?**
```bash
# URL de production
http://192.168.88.132:44339

# Health check
curl http://192.168.88.132:44339/api/theme/health

# Interface Swagger
http://192.168.88.132:44339/swagger
```

### **3. Quels sont les prérequis pour utiliser ThemeManagement ?**
- **Authentification JWT** valide avec les permissions appropriées
- **Accès réseau** au service (port 44339)
- **Permissions** : ThemeManagement.View, ThemeManagement.Create, etc.

### **4. Comment obtenir un token d'authentification ?**
```bash
curl -X POST "http://192.168.88.132:44306/connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=client_credentials&client_id=ThemeManagement&client_secret=your-secret&scope=ThemeManagement"
```

---

## 📊 Questions sur les Données

### **5. Quelles sont les données gérées par ThemeManagement ?**
Le service gère 4 catégories de données par créancier :
- **Couleurs** : 12 couleurs (primaire, secondaire, accent, etc.)
- **Typographie** : 11 propriétés (polices, tailles, poids, interlignage)
- **Éléments UI** : 6 propriétés (rayons, ombres, animations)
- **Préférences d'affichage** : 10 options (logo, mode sombre, etc.)

### **6. Comment sont stockées les données ?**
```json
{
  "creditorId": "CREDITOR_002",
  "creditorName": "Caisse Nationale de Sécurité Sociale",
  "brandColors": {
    "primaryColor": "#2563EB",
    "secondaryColor": "#60A5FA",
    "accentColor": "#F59E0B"
  },
  "typography": {
    "fontFamilyPrimary": "Roboto, sans-serif",
    "fontSizeTitle": 26
  },
  "uiElements": {
    "buttonRadius": 6,
    "cardRadius": 10
  },
  "displayPreferences": {
    "showLogoOnScreen": true,
    "themeMode": "Light"
  }
}
```

### **7. Combien de thèmes peut-on créer ?**
- **Limite théorique** : Aucune limite technique
- **Limite recommandée** : 1 thème par créancier (meilleure pratique)
- **Stockage** : Base de données PostgreSQL avec optimisation

### **8. Les données sont-elles chiffrées ?**
Oui, les données sensibles sont chiffrées :
- **Données de configuration** : Chiffrées au repos (TDE)
- **Communications** : HTTPS avec certificats TLS
- **Authentification** : JWT avec clés sécurisées

---

## 🔧 Questions Techniques

### **9. Comment créer un nouveau thème ?**
```bash
curl -X POST "http://192.168.88.132:44339/api/theme" \
  -H "Authorization: Bearer ***REMOVED***" \
  -H "Content-Type: application/json" \
  -d '{
    "creditorId": "NOUVEL_CREDITOR",
    "creditorName": "Nouveau Créancier",
    "creditorShortName": "Nouveau",
    "brandColors": {
      "primaryColor": "#1E40AF",
      "secondaryColor": "#3B82F6"
    }
  }'
```

### **10. Comment récupérer un thème existant ?**
```bash
curl -X GET "http://192.168.88.132:44339/api/theme/CREDITOR_002" \
  -H "Authorization: Bearer ***REMOVED***"
```

### **11. Comment lister tous les thèmes ?**
```bash
curl -X GET "http://192.168.88.132:44339/api/theme" \
  -H "Authorization: Bearer ***REMOVED***"
```

### **12. Comment mettre à jour un thème ?**
```bash
curl -X PUT "http://192.168.88.132:44339/api/theme/CREDITOR_002" \
  -H "Authorization: Bearer ***REMOVED***" \
  -H "Content-Type: application/json" \
  -d '{
    "creditorName": "Créancier Mis à Jour",
    "brandColors": {
      "primaryColor": "#123456"
    }
  }'
```

### **13. Comment supprimer un thème ?**
```bash
curl -X DELETE "http://192.168.88.132:44339/api/theme/CREDITOR_002" \
  -H "Authorization: Bearer ***REMOVED***"
```

---

## 🎨 Questions sur la Personnalisation

### **14. Quelles couleurs puis-je personnaliser ?**
12 couleurs disponibles par thème :
- **PrimaryColor** : Couleur principale
- **SecondaryColor** : Couleur secondaire
- **AccentColor** : Couleur d'accent
- **BackgroundColor** : Couleur de fond
- **SurfaceColor** : Couleur de surface
- **TextColor** : Couleur du texte
- **TextSecondaryColor** : Couleur du texte secondaire
- **BorderColor** : Couleur des bordures
- **SuccessColor** : Couleur de succès
- **WarningColor** : Couleur d'avertissement
- **ErrorColor** : Couleur d'erreur
- **InfoColor** : Couleur d'information

### **15. Quelles propriétés de typographie ?**
11 propriétés typographiques :
- **FontFamilyPrimary** : Police principale
- **FontFamilySecondary** : Police secondaire
- **FontSizeTitle** : Taille des titres
- **FontSizeSubtitle** : Taille des sous-titres
- **FontSizeBody** : Taille du corps
- **FontSizeCaption** : Taille des légendes
- **FontWeightBold** : Poids gras
- **FontWeightMedium** : Poids moyen
- **FontWeightRegular** : Poids normal
- **LineHeightTitle** : Interligne des titres
- **LineHeightBody** : Interligne du corps

### **16. Quels éléments UI peuvent être personnalisés ?**
6 éléments d'interface :
- **ButtonRadius** : Rayon des boutons
- **CardRadius** : Rayon des cartes
- **BorderWidth** : Épaisseur des bordures
- **ShadowElevation** : Élévation des ombres
- **AnimationDuration** : Durée des animations
- **FocusRingColor** : Couleur du focus

### **17. Quelles préférences d'affichage ?**
10 préférences d'affichage :
- **ShowLogoOnScreen** : Afficher logo à l'écran
- **ShowLogoOnTicket** : Afficher logo sur ticket
- **LogoPosition** : Position du logo
- **LogoSize** : Taille du logo
- **ThemeMode** : Mode sombre/clair
- **CompactLayout** : Mise en page compacte
- **ShowCreditorName** : Afficher nom créancier
- **ShowAmountHighlight** : Mettre en valeur le montant
- **EnableAnimations** : Activer les animations
- **PaymentButtonStyle** : Style du bouton paiement

---

## 🔐 Questions sur la Sécurité

### **18. Comment s'authentifier ?**
Utilisez un **token JWT Bearer** :
```bash
curl -H "Authorization: Bearer ***REMOVED***" \
  "http://192.168.88.132:44339/api/theme/CREDITOR_002"
```

### **19. Quelles permissions sont requises ?**
- **ThemeManagement.View** : Consulter les thèmes
- **ThemeManagement.Create** : Créer de nouveaux thèmes
- **ThemeManagement.Update** : Modifier les thèmes existants
- **ThemeManagement.Delete** : Supprimer des thèmes
- **ThemeManagement.Manage** : Gestion complète

### **20. Les données sont-elles sécurisées ?**
Oui, sécurité multi-couches :
- **Chiffrement** : Données chiffrées au repos (TDE)
- **Authentification** : JWT avec validation stricte
- **Autorisation** : RBAC au niveau entité
- **Audit** : Traçabilité complète des actions
- **Rate Limiting** : Protection contre les abus

### **21. Qui peut accéder aux thèmes ?**
- **Propriétaire** : Utilisateur qui a créé le thème
- **Administrateur** : Utilisateurs avec permissions Manage
- **Opérateur Créancier** : Utilisateurs autorisés pour ce créancier
- **Système** : Services internes autorisés

---

## 🐛 Questions sur le Dépannage

### **22. Le service ne répond pas ?**
Vérifiez :
```bash
# 1. Health check
curl http://192.168.88.132:44339/api/theme/health

# 2. Logs du service
docker logs cmibills.thememanagement

# 3. Ressources système
docker stats cmibills.thememanagement
```

### **23. Erreur d'authentification ?**
Vérifiez :
```bash
# 1. Token valide
curl -H "Authorization: Bearer ***REMOVED***" "http://192.168.88.132:44339/api/theme/health"

# 2. Permissions utilisateur
# Vérifier dans l'interface d'administration

# 3. Expiration du token
# Obtenir un nouveau token si nécessaire
```

### **24. Erreur de base de données ?**
Vérifiez :
```bash
# 1. Connexion PostgreSQL
psql -h 192.168.88.131 -p 5432 -U postgres -d ThemeManagement -c "SELECT 1;"

# 2. Logs d'erreur
tail -f /var/log/postgresql/postgresql-15-main.log

# 3. Espace disque
df -h /var/lib/postgresql
```

### **25. Performance dégradée ?**
Vérifiez :
```bash
# 1. Métriques Prometheus
curl http://monitoring.cmibills.ma:9090/metrics | grep thememanagement

# 2. Ressources système
docker stats

# 3. Requêtes lentes
curl http://192.168.88.132:44339/api/theme/diagnostic
```

---

## 📈 Questions sur le Monitoring

### **26. Comment surveiller le service ?**
```bash
# Health check
curl http://192.168.88.132:44339/api/theme/health

# Diagnostic complet
curl http://192.168.88.132:44339/api/theme/diagnostic

# Métriques
curl http://monitoring.cmibills.ma:9090/metrics | grep thememanagement

# Dashboards Grafana
http://monitoring.cmibills.ma:3000/d/thememanagement-overview
```

### **27. Quelles métriques sont disponibles ?**
- **Disponibilité** : Uptime du service
- **Performance** : Temps de réponse moyen
- **Erreurs** : Taux d'erreur par endpoint
- **Métier** : Nombre de thèmes actifs
- **Ressources** : CPU, mémoire, disque

### **28. Comment configurer les alertes ?**
Les alertes sont configurées dans Prometheus :
- **Disponibilité** : Service down > 1 minute
- **Performance** : Latence > 2 secondes
- **Erreurs** : Taux d'erreur > 10%
- **Ressources** : Mémoire > 90%

---

## 🚀 Questions sur le Déploiement

### **29. Comment déployer en production ?**
```bash
# 1. Build de l'image
docker build -t 192.168.88.132:5001/cmibills.thememanagement:latest .

# 2. Push vers registry
docker push 192.168.88.132:5001/cmibills.thememanagement:latest

# 3. Déploiement
kubectl apply -f k8s-deployment.yml

# 4. Vérification
kubectl get pods -n cmibills-thememanagement
```

### **30. Quels sont les environnements disponibles ?**
- **Development** : localhost:44339 (développement)
- **Staging** : 192.168.88.132:44340 (tests)
- **Production** : 192.168.88.132:44339 (production)

### **31. Comment faire un rollback ?**
```bash
# 1. Identifier l'ancienne version
docker tag 192.168.88.132:5001/cmibills.thememanagement:v2.0 192.168.88.132:5001/cmibills.thememanagement:rollback

# 2. Redéployer l'ancienne version
kubectl set image deployment/thememanagement thememanagement=192.168.88.132:5001/cmibills.thememanagement:rollback

# 3. Vérifier le rollback
kubectl rollout status deployment/thememanagement
```

### **32. Comment mettre à jour le service ?**
```bash
# 1. Nouvelle version
docker build -t 192.168.88.132:5001/cmibills.thememanagement:v2.2 .

# 2. Déploiement rolling update
kubectl set image deployment/thememanagement thememanagement=192.168.88.132:5001/cmibills.thememanagement:v2.2

# 3. Surveillance du déploiement
kubectl rollout status deployment/thememanagement
```

---

## 🤝 Questions sur la Contribution

### **33. Comment contribuer au projet ?**
Voir le guide complet : **[CONTRIBUTING.md](CONTRIBUTING.md)**

### **34. Comment signaler un bug ?**
1. Vérifier les issues existantes sur GitHub
2. Créer une nouvelle issue avec le template
3. Inclure les logs et étapes de reproduction

### **35. Comment demander une nouvelle fonctionnalité ?**
1. Discuter sur GitHub Discussions
2. Créer une issue avec spécifications détaillées
3. Fournir des cas d'usage concrets

---

## 📞 Support et Contact

### **36. Comment obtenir de l'aide ?**
- **Documentation** : Consultez tous les guides dans /Docs
- **Issues GitHub** : Pour les bugs et fonctionnalités
- **Email** : dev@cmibills.ma (support urgent)
- **Chat** : Slack #thememanagement-support

### **37. Qui contacter pour quoi ?**
- **🐛 Bugs** : Équipe de développement
- **📚 Documentation** : Équipe technique
- **🔒 Sécurité** : Équipe sécurité
- **🚀 Déploiement** : Équipe DevOps

### **38. Horaires de support ?**
- **Support Normal** : 9h00 - 18h00 (GMT+1)
- **Support Urgent** : 24/7 via email
- **Maintenance** : Dimanche 2h00 - 6h00

---

## 📋 Questions Diverses

### **39. Quelle est la version actuelle ?**
- **Service** : ThemeManagement v2.1
- **Framework** : ABP.IO 9.2.0
- **.NET** : 9.0
- **Base de données** : PostgreSQL 15

### **40. Quelles sont les technologies utilisées ?**
- **Backend** : ASP.NET Core 9.0
- **Framework** : ABP.IO 9.2.0
- **Base de données** : PostgreSQL 15
- **Cache** : Redis 7
- **Monitoring** : Prometheus + Grafana
- **Logging** : Serilog + Elasticsearch

### **41. Comment exporter les données ?**
```bash
curl http://192.168.88.132:44339/api/theme/export \
  -H "Authorization: Bearer ***REMOVED***"
```

### **42. Y a-t-il une API de test ?**
Oui, endpoints de démonstration :
```bash
# Test simple (public)
curl http://192.168.88.132:44339/api/theme/demo/hello

# Test avec authentification
curl http://192.168.88.132:44339/api/theme/demo/hello-authorized \
  -H "Authorization: Bearer ***REMOVED***"
```

---

**❓ Cette FAQ couvre les questions les plus fréquentes sur ThemeManagement !**

**📚 Pour plus de détails** : Consultez les autres guides dans /Docs
**📞 Besoin d'aide** : Contactez l'équipe support

*FAQ mise à jour le : 2025-09-25 16:30:00 UTC*  
*Service : ThemeManagement v2.1*  
*Questions : 42 réponses détaillées*
