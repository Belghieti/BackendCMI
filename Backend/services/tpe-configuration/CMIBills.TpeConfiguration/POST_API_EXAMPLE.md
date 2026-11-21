# 🧪 Exemple d'Usage API POST - Configuration TPE

## 🎯 Test de l'Endpoint POST

### **1. Test avec Push Activé**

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
            "priority": 1
          }
        ],
        "default_method": "CARD_APP2APP"
      }
    }
  }'
```

**Réponse Attendue :**
```json
{
  "status": "success",
  "message": "Configuration TPE mise à jour avec succès",
  "timestamp": "2025-01-20T10:30:00Z",
  "push_mode_active": true,
  "menu_configuration_count": 5
}
```

### **2. Test avec Push Désactivé**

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
        "push_mode_active": false
      },
      "menu_configuration": [
        {
          "show": true,
          "label": "payer une créance"
        },
        {
          "show": true,
          "label": "Declarer une créance"
        }
      ]
    }
  }'
```

**Réponse Attendue :**
```json
{
  "status": "success",
  "message": "Configuration TPE mise à jour avec succès",
  "timestamp": "2025-01-20T10:30:00Z",
  "push_mode_active": false,
  "menu_configuration_count": 0
}
```

**Note** : La logique automatique a mis `menu_configuration` à `null` car `push_mode_active = false`.

## 📱 Exemples d'Implémentation

### **JavaScript/Fetch**
```javascript
async function updateTpeConfiguration(configData) {
  try {
    const response = await fetch('/api/tpe-configuration', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json'
      },
      body: JSON.stringify(configData)
    });
    
    const result = await response.json();
    
    if (result.status === 'success') {
      console.log('✅ Configuration mise à jour:', result);
      console.log(`Push Mode: ${result.push_mode_active ? 'ACTIVÉ' : 'DÉSACTIVÉ'}`);
      console.log(`Menus disponibles: ${result.menu_configuration_count}`);
    } else {
      console.error('❌ Erreur:', result.message);
    }
  } catch (error) {
    console.error('❌ Erreur réseau:', error);
  }
}

// Exemple d'usage
const configData = {
  status: "success",
  message: "Configuration TPE",
  data: {
    tpe_info: {
      terminal_id: "TPE_CMI_2025_001",
      serial_number: "SN789456123",
      mac_address: "00:1B:44:11:3A:B7",
      model: "Nexgo N5",
      firmware_version: "2.1.4",
      last_config_update: "2025-01-20T10:30:00Z",
      status: "active"
    },
    push_configuration: {
      push_mode_active: true
    },
    menu_configuration: [
      { show: true, label: "payer une créance" },
      { show: true, label: "Declarer une créance" },
      { show: true, label: "scanner un qr code fatourati" },
      { show: false, label: "Dérniere créance en attente" },
      { show: true, label: "Vérifier le paiement d'une créance" }
    ]
  }
};

updateTpeConfiguration(configData);
```

### **C# HttpClient**
```csharp
public class TpeConfigurationService
{
    private readonly HttpClient _httpClient;
    
    public TpeConfigurationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    
    public async Task<bool> UpdateConfigurationAsync(TpeCompleteConfigurationDto config)
    {
        try
        {
            var json = JsonConvert.SerializeObject(config);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("/api/tpe-configuration", content);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadAsStringAsync();
                var updateResult = JsonConvert.DeserializeObject<dynamic>(result);
                
                Console.WriteLine($"✅ Configuration mise à jour: {updateResult.message}");
                Console.WriteLine($"Push Mode: {(updateResult.push_mode_active ? "ACTIVÉ" : "DÉSACTIVÉ")}");
                Console.WriteLine($"Menus disponibles: {updateResult.menu_configuration_count}");
                
                return true;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"❌ Erreur: {error}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur: {ex.Message}");
            return false;
        }
    }
}

// Exemple d'usage
var config = new TpeCompleteConfigurationDto
{
    Status = "success",
    Message = "Configuration TPE",
    Data = new TpeConfigurationDataDto
    {
        TpeInfo = new TpeInfoDto
        {
            TerminalId = "TPE_CMI_2025_001",
            SerialNumber = "SN789456123",
            MacAddress = "00:1B:44:11:3A:B7",
            Model = "Nexgo N5",
            FirmwareVersion = "2.1.4",
            LastConfigUpdate = "2025-01-20T10:30:00Z",
            Status = "active"
        },
        PushConfiguration = new PushConfigurationDto
        {
            PushModeActive = true
        },
        MenuConfiguration = new List<MenuDto>
        {
            new MenuDto { Show = true, Label = "payer une créance" },
            new MenuDto { Show = true, Label = "Declarer une créance" },
            new MenuDto { Show = true, Label = "scanner un qr code fatourati" },
            new MenuDto { Show = false, Label = "Dérniere créance en attente" },
            new MenuDto { Show = true, Label = "Vérifier le paiement d'une créance" }
        }
    }
};

var service = new TpeConfigurationService(httpClient);
await service.UpdateConfigurationAsync(config);
```

## 🧪 Tests de Validation

### **1. Test avec DTO Null**
```bash
curl -X POST "http://localhost:5000/api/tpe-configuration" \
  -H "Content-Type: application/json" \
  -d 'null'
```

**Réponse Attendue :**
```json
{
  "status": "error",
  "message": "Configuration TPE requise"
}
```

### **2. Test avec TpeInfo Manquant**
```bash
curl -X POST "http://localhost:5000/api/tpe-configuration" \
  -H "Content-Type: application/json" \
  -d '{
    "status": "success",
    "message": "Configuration TPE",
    "data": {
      "push_configuration": {
        "push_mode_active": true
      }
    }
  }'
```

**Réponse Attendue :**
```json
{
  "status": "error",
  "message": "Informations TPE manquantes"
}
```

## 🎯 Vérification de la Sauvegarde

Après une mise à jour réussie, vérifiez que le fichier `tpe_payment_config_mock.json` a été mis à jour :

```bash
# Lire le fichier pour vérifier
cat services/tpe-configuration/CMIBills.TpeConfiguration/Resources/tpe_payment_config_mock.json
```

Le fichier doit contenir la nouvelle configuration avec la logique des menus appliquée automatiquement.

## 🚀 Avantages de cette Approche

1. **✅ Validation Type-Safe** : Utilisation des DTOs C# avec validation
2. **✅ Logique Automatique** : Application automatique des règles de gestion
3. **✅ Sérialisation** : Conversion automatique DTO → JSON
4. **✅ Sauvegarde** : Persistance automatique dans le fichier JSON
5. **✅ Feedback** : Retour d'informations sur la mise à jour
6. **✅ Robustesse** : Gestion d'erreurs complète

Cette approche garantit une **API robuste et fiable** ! 🎯
