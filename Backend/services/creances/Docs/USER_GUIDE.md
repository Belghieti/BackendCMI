# 👥 Guide Utilisateur - Créances Service

## 🎯 Introduction

Ce guide explique comment utiliser le service de créances pour gérer les factures et créances du système CMI Bills. Ce service fournit une interface complète pour la création, modification, suivi et paramétrage des créances.

## 🚀 Accès au Service

### **Interface Web**
- **URL** : http://localhost:44360/swagger
- **Utilisation** : Interface graphique pour tester les API et consulter la documentation

### **API REST**
- **Base URL** : http://localhost:44360/api/creances
- **Format** : JSON
- **Méthodes** : GET, POST, PUT, DELETE
- **Authentification** : JWT Bearer Token requis

## 📝 Exemples d'Usage

### **Exemple 1 : Création d'une Créance**

#### **Créer une nouvelle créance**
```bash
curl -X POST "http://localhost:44360/api/creances/bills" \
  -H "Authorization: Bearer <your-jwt-token>" \
  -H "Content-Type: application/json" \
  -d '{
    "billerId": "guid",
    "reference": "CRE-2025-001",
    "externalReference": "EXT-REF-001",
    "name": "Facture Electricité",
    "description": "Facture mensuelle d'électricité",
    "category": "Utilities",
    "currency": "MAD",
    "priority": "Normal",
    "status": "Active",
    "ftouratiId": "FT-001",
    "syncDate": "2025-09-08T10:30:00Z",
    "isActive": true,
    "notes": "Créance mensuelle récurrente"
  }'
```

#### **Réponse attendue :**
```json
{
  "id": "123e4567-e89b-12d3-a456-426614174000",
  "billerId": "guid",
  "reference": "CRE-2025-001",
  "externalReference": "EXT-REF-001",
  "name": "Facture Electricité",
  "description": "Facture mensuelle d'électricité",
  "category": "Utilities",
  "currency": "MAD",
  "priority": "Normal",
  "status": "Active",
  "ftouratiId": "FT-001",
  "syncDate": "2025-09-08T10:30:00Z",
  "isActive": true,
  "notes": "Créance mensuelle récurrente",
  "creationTime": "2025-09-08T10:30:00Z"
}
```

### **Exemple 2 : Consultation des Créances**

#### **Récupérer la liste des créances**
```bash
curl -X GET "http://localhost:44360/api/creances/bills?page=1&pageSize=10&status=Active" \
  -H "Authorization: Bearer <your-jwt-token>"
```

#### **Réponse attendue :**
```json
{
  "items": [
    {
      "id": "123e4567-e89b-12d3-a456-426614174000",
      "billerId": "guid",
      "reference": "CRE-2025-001",
      "externalReference": "EXT-REF-001",
      "name": "Facture Electricité",
      "description": "Facture mensuelle d'électricité",
      "category": "Utilities",
      "currency": "MAD",
      "priority": "Normal",
      "status": "Active",
      "ftouratiId": "FT-001",
      "syncDate": "2025-09-08T10:30:00Z",
      "isActive": true,
      "notes": "Créance mensuelle récurrente"
    }
  ],
  "totalCount": 100,
  "pageSize": 10,
  "currentPage": 1
}
```

### **Exemple 3 : Synchronisation avec Fatourati**

#### **Synchroniser les créances avec Fatourati**
```bash
curl -X POST "http://localhost:44360/api/creances/bills/sync-fatourati" \
  -H "Authorization: Bearer <your-jwt-token>" \
  -H "Content-Type: application/json" \
  -d '{
    "billIds": ["guid1", "guid2", "guid3"],
    "forceSync": false
  }'
```

#### **Réponse attendue :**
```json
{
  "syncId": "sync-guid",
  "status": "InProgress",
  "totalBills": 3,
  "syncedBills": 0,
  "failedBills": 0,
  "startTime": "2025-09-08T10:30:00Z"
}
```

### **Exemple 4 : Paramétrage des Créances Autorisées**

#### **Récupérer les créances autorisées pour un créancier**
```bash
curl -X GET "http://localhost:44360/api/creances/bills/authorized?billerId=guid" \
  -H "Authorization: Bearer <your-jwt-token>"
```

#### **Réponse attendue :**
```json
{
  "billerId": "guid",
  "authorizedBills": [
    {
      "id": "guid",
      "reference": "CRE-2025-001",
      "name": "Facture Electricité",
      "isActive": true,
      "authorizedAt": "2025-09-08T10:30:00Z"
    }
  ],
  "totalCount": 5
}
```

## 🔍 Cas d'Usage Spécifiques

### **UC-BO-008 : Gestion des Créances**

#### **1. Création d'une Créance**
- Se connecter au backoffice CMI BILLS
- Naviguer vers le module "Gestion des Créances"
- Cliquer sur "Créer une créance"
- Remplir le formulaire avec les informations requises :
  - Code de la créance
  - Description
  - Montant
  - Créancier associé
  - Type de créance
- Valider et sauvegarder

#### **2. Modification d'une Créance**
- Sélectionner une créance existante
- Cliquer sur "Modifier"
- Mettre à jour les informations nécessaires
- Sauvegarder les modifications

#### **3. Association avec un Créancier**
- Sélectionner "Association créancier"
- Choisir le créancier dans la liste
- Confirmer l'association

#### **4. Configuration des Échéances**
- Sélectionner "Configuration échéances"
- Définir les dates d'échéance
- Configurer les pénalités de retard
- Sauvegarder la configuration

### **UC-BO-031 : Paramétrage des Créances Autorisées**

#### **1. Activation/Désactivation des Créances**
- Accéder au module de paramétrage
- Consulter les créances associées au créancier
- Activer ou désactiver les créances selon les besoins

#### **2. Configuration des Seuils de Paiement**
- Sélectionner "Seuils de paiement"
- Définir les montants minimum et maximum
- Configurer les méthodes de paiement acceptées

#### **3. Personnalisation des Messages**
- Accéder à "Messages de paiement"
- Personnaliser les messages selon les besoins
- Sauvegarder les modifications

## 📊 Types de Créances Disponibles

### **Créances par Catégorie**
- **Utilities** : Factures d'électricité, eau, gaz
- **Taxes** : Impôts et taxes diverses
- **Services** : Services professionnels
- **Abonnements** : Abonnements récurrents
- **Autres** : Créances diverses

### **Créances par Priorité**
- **Haute** : Créances urgentes
- **Normale** : Créances standard
- **Basse** : Créances non urgentes

### **Créances par Statut**
- **Active** : Créances en cours
- **Inactive** : Créances suspendues
- **Archived** : Créances archivées

## 🔐 Sécurité et Permissions

### **Permissions Requises**
- **Creances.Bills.Read** : Consultation des créances
- **Creances.Bills.Create** : Création de créances
- **Creances.Bills.Update** : Modification de créances
- **Creances.Bills.Delete** : Suppression de créances
- **Creances.Bills.Sync** : Synchronisation avec Fatourati
- **Creances.Bills.Export** : Export des créances

### **Données Sensibles**
- Les montants sont chiffrés en base de données
- Les informations de paiement sont protégées
- Rétention configurable des données
- Audit trail complet des modifications

## 📈 Monitoring et Alertes

### **Métriques Disponibles**
- Nombre total de créances par période
- Taux de synchronisation avec Fatourati
- Temps de réponse des opérations
- Utilisation des ressources

### **Alertes Configurées**
- Échecs de synchronisation Fatourati
- Créances en retard de paiement
- Surcharge du système
- Erreurs de validation

## 🛠️ Dépannage

### **Problèmes Courants**

#### **Erreur 401 - Non autorisé**
- Vérifier la validité du token JWT
- S'assurer d'avoir les permissions requises
- Contacter l'administrateur système

#### **Erreur 404 - Créance non trouvée**
- Vérifier l'ID de la créance
- S'assurer que la créance existe
- Vérifier les filtres de recherche

#### **Erreur 409 - Conflit de données**
- Vérifier les références uniques
- S'assurer qu'aucune duplication n'existe
- Contacter l'équipe technique

#### **Erreur 500 - Erreur serveur**
- Consulter les logs du service
- Vérifier la connectivité à la base de données
- Vérifier la connectivité Fatourati
- Contacter l'équipe technique

### **Logs de Diagnostic**
- Consulter les logs dans `Logs/logs.txt`
- Vérifier les métriques Prometheus
- Utiliser l'endpoint de health check

## 📞 Support

### **Contact Technique**
- **Email** : support@cmibills.ma
- **Téléphone** : +212 5XX XXX XXX
- **Horaires** : 8h00 - 18h00 (Lun-Ven)

### **Documentation Supplémentaire**
- **API Documentation** : http://localhost:44360/swagger
- **Guide Technique** : [TECHNICAL_SPECS.md](TECHNICAL_SPECS.md)
- **Guide d'Intégration** : [INTEGRATION_GUIDE.md](INTEGRATION_GUIDE.md)

---

**🔄 Dernière mise à jour** : 08/09/2025  
**👥 Public cible** : Utilisateurs métier, Administrateurs  
**📧 Contact** : support@cmibills.ma
