# 📱 Guide Développeur Mobile - Configuration Menus TPE

## 🎯 Vue d'ensemble

La configuration des menus TPE a été **ultra-simplifiée** pour faciliter l'intégration côté mobile. Utilisez la **liste des menus** avec `show: true` pour savoir quels menus afficher.

## 🔗 API Endpoint

```
GET /api/tpe-configuration/menu-configuration
```

## 📋 Structure Ultra-Simplifiée

### **Réponse Push Activé (`push_mode_active: true`)**

```json
{
  "status": "success",
  "data": {
    "menu_configuration": [
      {
        "show": true,
        "label": "payer une créance"
      },
      {
        "show": true,
        "label": "Declarer une créance"
      },
      {
        "show": true,
        "label": "scanner un qr code fatourati"
      },
      {
        "show": false,
        "label": "Dérniere créance en attente"
      },
      {
        "show": true,
        "label": "Vérifier le paiement d'une créance"
      }
    ]
  }
}
```

### **Réponse Push Désactivé (`push_mode_active: false`)**

```json
{
  "status": "success",
  "data": {
    "menu_configuration": null  // ← NULL si push désactivé
  }
}
```

## 🎯 Logique d'Affichage des Menus

### **1. Vérifier la Liste des Menus**

```javascript
// Exemple JavaScript/TypeScript
const config = await fetch('/api/tpe-configuration/menu-configuration');
const menuConfig = config.data;

// Vérifier si des menus sont disponibles
if (menuConfig.menu_configuration && menuConfig.menu_configuration.length > 0) {
    // Afficher seulement les menus avec show: true
    const visibleMenus = menuConfig.menu_configuration.filter(menu => menu.show);
    
    visibleMenus.forEach(menu => {
        // Afficher le menu avec son label
        showMenu(menu.label);
    });
} else {
    // Pas de menus disponibles (push désactivé)
    showNoMenusMessage();
}
```

### **2. Exemple d'Affichage Simple**

```javascript
// Affichage ultra-simple des menus
function displayMenus(menuConfiguration) {
    if (!menuConfiguration) {
        console.log("Aucun menu disponible");
        return;
    }
    
    menuConfiguration.forEach(menu => {
        if (menu.show) {
            console.log(`✅ ${menu.label}`);
            // Afficher le bouton de menu
            createMenuButton(menu.label);
        } else {
            console.log(`❌ ${menu.label} (masqué)`);
        }
    });
}
```

## 📱 Exemples d'Implémentation Mobile

### **React Native / Flutter**

```dart
// Exemple Flutter
class TpeMenuController {
  Future<void> loadMenuConfiguration() async {
    final response = await http.get('/api/tpe-configuration/menu-configuration');
    final config = json.decode(response.body);
    
    if (config['data']['menu_configuration'] != null) {
      final menus = config['data']['menu_configuration'] as List;
      final visibleMenus = menus.where((menu) => menu['show'] == true).toList();
      
      for (var menu in visibleMenus) {
        showMenu(menu['label']);
      }
    } else {
      showNoMenusMessage();
    }
  }
}
```

### **Android (Kotlin)**

```kotlin
// Exemple Android
class TpeMenuManager {
    fun loadMenuConfiguration() {
        // Appel API
        val config = apiService.getMenuConfiguration()
        
        if (config.menuConfiguration != null) {
            val visibleMenus = config.menuConfiguration.filter { it.show }
            visibleMenus.forEach { menu ->
                showMenu(menu.label)
            }
        } else {
            showNoMenusMessage()
        }
    }
}
```

### **iOS (Swift)**

```swift
// Exemple iOS
class TpeMenuViewController {
    func loadMenuConfiguration() {
        // Appel API
        let config = apiService.getMenuConfiguration()
        
        if let menuConfiguration = config.menuConfiguration {
            let visibleMenus = menuConfiguration.filter { $0.show }
            for menu in visibleMenus {
                showMenu(menu.label)
            }
        } else {
            showNoMenusMessage()
        }
    }
}
```

## 🎯 Règles de Gestion Ultra-Simplifiées

| État Push | Menus Disponibles | Action |
|-----------|------------------|---------|
| ✅ **Activé** | Liste des menus avec `show: true` | Afficher les menus visibles |
| ❌ **Désactivé** | `menus: null` | Aucun menu à afficher |

## 🔧 Cas d'Usage

### **Cas 1 : Push Activé**
```json
{
  "menu_configuration": [
    { "show": true, "label": "payer une créance" },
    { "show": true, "label": "Declarer une créance" },
    { "show": true, "label": "scanner un qr code fatourati" },
    { "show": false, "label": "Dérniere créance en attente" },
    { "show": true, "label": "Vérifier le paiement d'une créance" }
  ]
}
```
**Action** : Afficher 4 menus (payer, déclarer, scanner, vérifier)

### **Cas 2 : Push Désactivé**
```json
{
  "menu_configuration": null
}
```
**Action** : Aucun menu à afficher

## 🚀 Avantages de cette Approche

1. **✅ Ultra-Simple** : Liste de menus avec `show: true/false`
2. **✅ Efficace** : Filtrage simple côté mobile
3. **✅ Flexible** : Facile à ajouter/modifier des menus
4. **✅ Performant** : Structure JSON ultra-légère
5. **✅ Maintenable** : Logique centralisée côté serveur
6. **✅ Intuitif** : Les développeurs comprennent immédiatement

## 📞 Support

Pour toute question sur l'intégration mobile, contactez l'équipe de développement TPE Configuration.
