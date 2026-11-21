# 📝 Documentation API POST - Configuration TPE

## 🎯 Endpoint POST

```
POST /api/tpe-configuration
```

## 📋 Description

Met à jour la configuration TPE en acceptant un DTO `TpeCompleteConfigurationDto` directement. La validation est effectuée côté serveur et la logique des menus est appliquée automatiquement.

## 🔧 Paramètres

### **Body (JSON)**
```json
{
  "status": "success",
  "message": "Configuration TPE",
  "data": {
    "tpe_info": {
      "terminal_id": "TPE_CMI_2025_001",
      "serial_number": "SN789456123",
      "mac_address": "00:1B:44:11:3A:B7",
      "model": "Nexgo N5",
      "firmware_version": "2.1.4",
      "last_config_update": "2025-01-20T10:30:00Z",
      "status": "active",
      "merchant_affiliation": {
        "merchant_id": "MERCH_001",
        "merchant_name": "SUPERMARCHÉ CENTRAL",
        "pdv_id": "PDV_001",
        "pdv_name": "Point de Vente Principal",
        "affiliation_date": "2025-01-15T08:00:00Z"
      }
    },
    "push_configuration": {
      "push_mode_active": true,
      "ntfy_config": {
        "server_url": "https://ntfy.cmibills.ma",
        "topic": "tpe_notifications",
        "access_token": "tk_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
        "priority": 3
      },
      "push_settings": {
        "auto_return_timeout": 15,
        "max_push_retry": 3,
        "push_retry_interval": 30,
        "notification_sound": true,
        "vibration": true
      },
      "push_rules": {
        "RG_PUSH_001": "Si seul le paiement par carte est actif : appel direct App2App sans affichage",
        "RG_PUSH_002": "Affichage des moyens de paiement uniquement si plusieurs actifs",
        "RG_PUSH_003": "L'écran revient automatiquement en écoute push après 15 secondes d'inactivité",
        "RG_PUSH_004": "En cas d'échec de réception de la notification push, afficher un message d'erreur avec option de relance",
        "RG_PUSH_005": "Si le terminal ne parvient pas à se connecter à ntfy, afficher un message d'erreur de connectivité",
        "RG_PUSH_006": "Log automatique en backend en cas de rejet ou absence de réception push pendant plus de 30 secondes"
      }
    },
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
    ],
    "payment_methods": {
      "enabled_methods": [
        {
          "method_id": "CARD_APP2APP",
          "method_name": "Paiement par carte bancaire via App2App",
          "method_type": "card",
          "is_active": true,
          "priority": 1,
          "app2app_config": {
            "monetic_app_package": "com.cmi.monetic",
            "monetic_app_version": "3.2.1",
            "fallback_supported": false,
            "timeout": 120
          },
          "limits": {
            "min_amount": 0.50,
            "max_amount": 50000.00,
            "daily_limit": 100000.00,
            "monthly_limit": 2000000.00
          },
          "commission": {
            "percentage": 1.2,
            "fixed_fee": 0.15
          }
        }
      ],
      "default_method": "CARD_APP2APP",
      "method_selection_rules": {
        "auto_select_single_method": true,
        "show_methods_if_multiple": true,
        "allow_method_switching": true
      }
    }
  }
}
```

## ✅ Validation Automatique

### **1. Validation du DTO**
- Vérification que le DTO n'est pas `null`
- Vérification que `data.tpe_info` est présent
- Validation des propriétés essentielles

### **2. Application de la Logique des Menus**
- Si `push_mode_active = false` → `menu_configuration = null`
- Si `push_mode_active = true` → `menu_configuration` conserve sa valeur

## 📤 Réponses

### **✅ Succès (200 OK)**
```json
{
  "status": "success",
  "message": "Configuration TPE mise à jour avec succès",
  "timestamp": "2025-01-20T10:30:00Z",
  "push_mode_active": true,
  "menu_configuration_count": 5
}
```

### **❌ Erreur de Validation (400 Bad Request)**
```json
{
  "status": "error",
  "message": "Configuration TPE requise"
}
```

```json
{
  "status": "error",
  "message": "Informations TPE manquantes"
}
```

### **❌ Erreur Serveur (500 Internal Server Error)**
```json
{
  "status": "error",
  "message": "Erreur lors de la mise à jour de la configuration TPE",
  "error": "Détails de l'erreur"
}
```

## 🧪 Exemples d'Usage

### **1. cURL**
```bash
curl -X POST "http://localhost:5000/api/tpe-configuration" \
  -H "Content-Type: application/json" \
  -d '{
    "status": "success",
    "message": "Configuration TPE",
    "data": {
      "tpe_info": {
        "terminal_id": "TPE_CMI_2025_001",
        "serial_number": "SN789456123",
        "mac_address": "00:1B:44:11:3A:B7",
        "model": "Nexgo N5",
        "firmware_version": "2.1.4",
        "last_config_update": "2025-01-20T10:30:00Z",
        "status": "active"
      },
      "push_configuration": {
        "push_mode_active": true
      },
      "menu_configuration": [
        { "show": true, "label": "payer une créance" },
        { "show": true, "label": "Declarer une créance" }
      ]
    }
  }'
```

### **2. JavaScript/Fetch**
```javascript
const configData = {
  status: "success",
  message: "Configuration TPE",
  data: {
    tpe_info: {
      terminal_id: "TPE_CMI_2025_001",
      serial_number: "SN789456123",
      // ... autres propriétés
    },
    push_configuration: {
      push_mode_active: true
    },
    menu_configuration: [
      { show: true, label: "payer une créance" },
      { show: true, label: "Declarer une créance" }
    ]
  }
};

fetch('/api/tpe-configuration', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json'
  },
  body: JSON.stringify(configData)
})
.then(response => response.json())
.then(data => {
  console.log('Configuration mise à jour:', data);
})
.catch(error => {
  console.error('Erreur:', error);
});
```

### **3. C# HttpClient**
```csharp
var configDto = new TpeCompleteConfigurationDto
{
    Status = "success",
    Message = "Configuration TPE",
    Data = new TpeConfigurationDataDto
    {
        TpeInfo = new TpeInfoDto
        {
            TerminalId = "TPE_CMI_2025_001",
            SerialNumber = "SN789456123",
            // ... autres propriétés
        },
        PushConfiguration = new PushConfigurationDto
        {
            PushModeActive = true
        },
        MenuConfiguration = new List<MenuDto>
        {
            new MenuDto { Show = true, Label = "payer une créance" },
            new MenuDto { Show = true, Label = "Declarer une créance" }
        }
    }
};

var json = JsonConvert.SerializeObject(configDto);
var content = new StringContent(json, Encoding.UTF8, "application/json");

var response = await httpClient.PostAsync("/api/tpe-configuration", content);
var result = await response.Content.ReadAsStringAsync();
```

## 🎯 Avantages de cette Approche

1. **✅ Validation Type-Safe** : Utilisation des DTOs C# avec validation
2. **✅ Logique Automatique** : Application automatique des règles de gestion
3. **✅ Sérialisation** : Conversion automatique DTO → JSON
4. **✅ Sauvegarde** : Persistance automatique dans le fichier JSON
5. **✅ Feedback** : Retour d'informations sur la mise à jour

## 🔄 Flux de Traitement

1. **Réception** : DTO `TpeCompleteConfigurationDto` reçu
2. **Validation** : Vérification des propriétés essentielles
3. **Logique** : Application des règles de gestion des menus
4. **Sérialisation** : Conversion DTO → JSON formaté
5. **Sauvegarde** : Écriture dans `tpe_payment_config_mock.json`
6. **Réponse** : Retour du statut et des informations de mise à jour

Cette approche garantit une **validation robuste** et une **logique cohérente** ! 🎯
