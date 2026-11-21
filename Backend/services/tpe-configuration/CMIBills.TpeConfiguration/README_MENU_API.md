# 🎯 API TPE Configuration - Gestion des Menus

## 📋 Vue d'ensemble

L'API TPE Configuration a été enrichie pour gérer la configuration des menus selon les règles de gestion définies dans la documentation. La logique principale est : **`menu_items` est `null` si `push_mode_active: false`**.

## 🔗 Endpoints Disponibles

### 1. **Configuration Complète**
```
GET /api/tpe-configuration
```
Retourne la configuration TPE complète avec la logique des menus appliquée.

**Réponse :**
```json
{
  "status": "success",
  "message": "Configuration TPE récupérée avec succès",
  "data": {
    "push_configuration": {
      "push_mode_active": true
    },
    "menu_configuration": {
      "push_mode_menus": { ... },
      "menu_items": { ... },  // null si push_mode_active = false
      "menu_rules": { ... }
    }
  }
}
```

### 2. **Configuration des Menus**
```
GET /api/tpe-configuration/menu-configuration
```
Retourne uniquement la configuration des menus.

**Réponse :**
```json
{
  "status": "success",
  "message": "Configuration des menus récupérée avec succès",
  "data": {
    "push_mode_menus": { ... },
    "menu_items": { ... },  // null si push_mode_active = false
    "menu_rules": { ... }
  },
  "push_mode_active": true
}
```

### 3. **Test de la Logique des Menus**
```
GET /api/tpe-configuration/test-menu-logic?pushModeActive=true
GET /api/tpe-configuration/test-menu-logic?pushModeActive=false
```
Teste la logique des menus selon l'état push.

**Paramètres :**
- `pushModeActive` (bool, optionnel) : Simuler l'état push (défaut: true)

**Réponse Push Activé :**
```json
{
  "status": "success",
  "message": "Test de la logique des menus - Push Mode: ACTIVÉ",
  "push_mode_active": true,
  "menu_items_is_null": false,
  "explanation": "Push activé → MenuItems contient les éléments des menus"
}
```

**Réponse Push Désactivé :**
```json
{
  "status": "success",
  "message": "Test de la logique des menus - Push Mode: DÉSACTIVÉ",
  "push_mode_active": false,
  "menu_items_is_null": true,
  "explanation": "Push désactivé → MenuItems est null (pas de menus à afficher)"
}
```

## 🎯 Règles de Gestion Implémentées

### **RG-MENU-001** : Push Activé + 1 seul moyen actif
- `display_menu: false`
- `action: "direct_app2app_call"`
- Pas d'affichage de menu

### **RG-MENU-002** : Push Activé + Plusieurs moyens actifs
- `display_menu: true`
- `menu_type: "payment_method_selection"`
- `timeout_seconds: 15`

### **RG-MENU-003** : Push Désactivé
- `menu_items: null`
- Pas de menus à afficher
- Mode manuel obligatoire

## 🔧 Structure des DTOs

### **TpeCompleteConfigurationDto**
- Configuration complète du TPE
- Inclut la section `menu_configuration`

### **TpeMenuConfigurationDto**
- Configuration des menus
- `PushModeMenus` : Règles d'affichage
- `MenuItems` : Éléments des menus (null si push désactivé)
- `MenuRules` : Règles de gestion

### **MenuItemsDto**
- `PaymentMethodSelection` : Menu de sélection des moyens
- `PushListening` : Menu d'écoute des notifications
- `ErrorWithRetry` : Menu d'erreur avec retry
- `ConnectivityError` : Menu d'erreur de connexion

## 🚀 Utilisation

### Test avec Push Activé
```bash
curl -X GET "https://localhost:44307/api/tpe-configuration/test-menu-logic?pushModeActive=true"
```

### Test avec Push Désactivé
```bash
curl -X GET "https://localhost:44307/api/tpe-configuration/test-menu-logic?pushModeActive=false"
```

### Configuration Complète
```bash
curl -X GET "https://localhost:44307/api/tpe-configuration"
```

## 📝 Notes Importantes

1. **Logique Principale** : `menu_items` est automatiquement mis à `null` si `push_mode_active: false`
2. **Rétrocompatibilité** : L'API existante continue de fonctionner
3. **Validation** : Les DTOs incluent toutes les propriétés nécessaires
4. **Test** : L'endpoint de test permet de vérifier la logique sans modifier le fichier JSON

## 🔍 Exemples de Réponse

### Push Activé (menu_items présent)
```json
{
  "menu_configuration": {
    "menu_items": {
      "payment_method_selection": {
        "title": "Sélectionnez votre moyen de paiement",
        "items": [...]
      }
    }
  }
}
```

### Push Désactivé (menu_items null)
```json
{
  "menu_configuration": {
    "menu_items": null
  }
}
```
