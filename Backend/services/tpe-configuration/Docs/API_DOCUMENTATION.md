# 📋 Documentation API - TPE Configuration Service

## 🔗 Base URL
- **Production** : `http://192.168.88.132:44337`
- **Swagger UI** : `http://192.168.88.132:44337/swagger`

## 📚 Endpoints

### 1. Configuration TPE

#### `GET /api/tpe-configuration`
Récupère la configuration TPE complète au format JSON.

**Description :**
- Lit le fichier `tpe_payment_config_mock.json` depuis le système de fichiers
- Retourne le contenu brut du fichier JSON
- Aucune transformation ou validation des données

**Réponse :**
```json
{
  "status": "success",
  "message": "Configuration TPE récupérée avec succès",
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
        "show": false,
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
        },
        {
          "method_id": "MAROCPAY_APP2APP",
          "method_name": "Paiement via MarocPay Wallet via App2App",
          "method_type": "wallet",
          "is_active": true,
          "priority": 2,
          "app2app_config": {
            "monetic_app_package": "com.cmi.monetic",
            "monetic_app_version": "3.2.1",
            "fallback_supported": false,
            "timeout": 120
          },
          "limits": {
            "min_amount": 1.00,
            "max_amount": 10000.00,
            "daily_limit": 50000.00,
            "monthly_limit": 500000.00
          },
          "commission": {
            "percentage": 0.8,
            "fixed_fee": 0.10
          }
        },
        {
          "method_id": "FATOURATI_QR",
          "method_name": "Paiement via Fatourati (QR Code ou Référence)",
          "method_type": "qr_reference",
          "is_active": true,
          "priority": 3,
          "fatourati_config": {
            "api_endpoint": "https://api.fatourati.ma/v2",
            "timeout": 60,
            "retry_count": 3
          },
          "limits": {
            "min_amount": 5.00,
            "max_amount": 100000.00,
            "daily_limit": 200000.00,
            "monthly_limit": 3000000.00
          },
          "commission": {
            "percentage": 0.5,
            "fixed_fee": 0.05
          }
        },
        {
          "method_id": "CASH",
          "method_name": "Paiement en espèces",
          "method_type": "cash",
          "is_active": false,
          "priority": 4,
          "limits": {
            "min_amount": 0.50,
            "max_amount": 10000.00,
            "daily_limit": 50000.00,
            "monthly_limit": 500000.00
          },
          "commission": {
            "percentage": 0.0,
            "fixed_fee": 0.00
          }
        }
      ],
      "default_method": "CARD_APP2APP",
      "method_selection_rules": {
        "auto_select_single_method": true,
        "show_methods_if_multiple": true,
        "allow_method_switching": true
      }
    },
    "security_config": {
      "authentication": {
        "method": "cryptographic_challenge",
        "key_rotation_enabled": true,
        "last_key_rotation": "2025-01-10T12:00:00Z",
        "next_key_rotation": "2025-04-10T12:00:00Z"
      },
      "encryption": {
        "algorithm": "AES-256",
        "key_length": 256,
        "tls_version": "1.3"
      },
      "session_management": {
        "session_timeout": 3600,
        "max_concurrent_sessions": 1,
        "auto_logout": true
      }
    },
    "printing_config": {
      "ticket_template": "default",
      "logo_enabled": true,
      "merchant_info_display": true,
      "qr_code_on_ticket": true,
      "duplicate_support": true
    },
    "creditor_config": {
      "creditor_id": "CREDITOR_001",
      "creditor_name": "Office National de l'Électricité et de l'Eau Potable",
      "creditor_short_name": "ONEE",
      "logo_url": "https://logos.cmibills.ma/billers/onee_logo.png",
      "brand_colors": {
        "primary_color": "#1E40AF",
        "secondary_color": "#3B82F6",
        "accent_color": "#EF4444",
        "background_color": "#FFFFFF",
        "surface_color": "#F9FAFB",
        "text_color": "#1F2937",
        "text_secondary_color": "#6B7280",
        "border_color": "#E5E7EB",
        "success_color": "#10B981",
        "warning_color": "#F59E0B",
        "error_color": "#EF4444",
        "info_color": "#3B82F6"
      },
      "typography": {
        "font_family_primary": "Inter, sans-serif",
        "font_family_secondary": "Roboto, sans-serif",
        "font_size_title": 24,
        "font_size_subtitle": 18,
        "font_size_body": 14,
        "font_size_caption": 12,
        "font_weight_bold": 600,
        "font_weight_medium": 500,
        "font_weight_regular": 400,
        "line_height_title": 1.2,
        "line_height_body": 1.5
      },
      "ui_elements": {
        "button_radius": 8,
        "card_radius": 12,
        "border_width": 1,
        "shadow_elevation": "0 4px 6px -1px rgba(0, 0, 0, 0.1)",
        "animation_duration": 300,
        "focus_ring_color": "#3B82F6"
      },
      "display_preferences": {
        "show_logo_on_screen": true,
        "show_logo_on_ticket": true,
        "logo_position": "top_center",
        "logo_size": "medium",
        "theme_mode": "light",
        "compact_layout": false,
        "show_creditor_name": true,
        "show_amount_highlight": true,
        "enable_animations": true,
        "payment_button_style": "filled"
      }
    },
    "network_config": {
      "primary_endpoint": "https://api.cmibills.ma/v1",
      "backup_endpoint": "https://api-backup.cmibills.ma/v1",
      "heartbeat_interval": 300,
      "connection_timeout": 30,
      "retry_attempts": 3
    },
    "compliance": {
      "pci_dss_compliant": true,
      "emv_compliant": true,
      "local_regulations": ["Bank Al-Maghrib", "CMI"],
      "last_compliance_check": "2025-01-15T09:00:00Z"
    },
    "maintenance": {
      "auto_update_enabled": true,
      "update_channel": "stable",
      "last_update_check": "2025-01-20T08:00:00Z",
      "next_update_check": "2025-01-21T08:00:00Z",
      "maintenance_window": {
        "start_time": "02:00",
        "end_time": "04:00",
        "timezone": "Africa/Casablanca"
      }
    }
  },
  "metadata": {
    "response_timestamp": "2025-01-20T10:35:00Z",
    "api_version": "1.2.0",
    "request_id": "REQ_20250120_103500_001"
  }
}
```

**Codes de réponse :**
- `200` : Configuration récupérée avec succès
- `404` : Fichier de configuration non trouvé
- `500` : Erreur serveur lors de la lecture

**Gestion d'erreurs :**
```json
{
  "status": "error",
  "message": "Fichier de configuration TPE non trouvé"
}
```

```json
{
  "status": "error",
  "message": "Erreur lors de la lecture de la configuration TPE",
  "error": "Detailed error message"
}
```

#### `POST /api/tpe-configuration`
Met à jour la configuration TPE avec un nouveau contenu JSON.

**Description :**
- Accepte un objet JSON complet ou une string JSON
- Sérialise et sauvegarde dans `tpe_payment_config_mock.json`
- Utilise System.Text.Json pour une sérialisation fiable
- Formatage indenté pour lisibilité

**Corps de requête :**
```json
{
  "status": "success",
  "message": "Configuration TPE mise à jour avec succès",
  "data": {
    "tpe_info": {
      "terminal_id": "TPE_CMI_2025_002",
      "serial_number": "SN789456124",
      "mac_address": "00:1B:44:11:3A:B8",
      "model": "Nexgo N6",
      "firmware_version": "2.1.5",
      "last_config_update": "2025-01-21T10:30:00Z",
      "status": "active",
      "merchant_affiliation": {
        "merchant_id": "MERCH_002",
        "merchant_name": "SUPERMARCHÉ MODERNE",
        "pdv_id": "PDV_002",
        "pdv_name": "Point de Vente Moderne",
        "affiliation_date": "2025-01-16T08:00:00Z"
      }
    },
    "push_configuration": {
      "push_mode_active": false,
      "ntfy_config": {
        "server_url": "https://ntfy.cmibills.ma",
        "topic": "tpe_notifications",
        "access_token": "tk_yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy",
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
        "show": false,
        "label": "payer une créance"
      },
      {
        "show": false,
        "label": "Declarer une créance"
      },
      {
        "show": false,
        "label": "scanner un qr code fatourati"
      },
      {
        "show": false,
        "label": "Derniere creance en attente"
      },
      {
        "show": false,
        "label": "Verifier le paiement d une creance"
      }
    ]
  },
  "metadata": {
    "response_timestamp": "2025-01-21T10:35:00Z",
    "api_version": "1.2.0",
    "request_id": "REQ_20250121_103500_002"
  }
}
```

**Réponse :**
```json
{
  "status": "success",
  "message": "Configuration TPE mise à jour avec succès"
}
```

**Codes de réponse :**
- `200` : Configuration mise à jour avec succès
- `400` : Erreur de validation ou format JSON invalide
- `500` : Erreur serveur lors de l'écriture

**Gestion d'erreurs :**
```json
{
  "status": "error",
  "message": "Erreur lors de la mise à jour de la configuration TPE",
  "error": "Detailed error message"
}
```

### 2. Health Check

#### `GET /api/tpe-configuration/health`
Récupère les informations de santé du service.

**Description :**
- Vérifie que le service est opérationnel
- Retourne les informations de base du service
- Endpoint simple pour monitoring

**Réponse :**
```json
{
  "status": "healthy",
  "service": "TPE Configuration API",
  "version": "1.0.0",
  "timestamp": "2025-09-24T14:41:00Z"
}
```

**Codes de réponse :**
- `200` : Service opérationnel

## 🔧 Modèles de Données

### **Configuration TPE Complète**
```csharp
public class TpeCompleteConfigurationDto
{
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public TpeConfigurationDataDto? Data { get; set; }
    public TpeConfigurationMetadataDto? Metadata { get; set; }
}

public class TpeConfigurationDataDto
{
    public TpeInfoDto? TpeInfo { get; set; }
    public PushConfigurationDto? PushConfiguration { get; set; }
    public PaymentMethodsDto? PaymentMethods { get; set; }
    public SecurityConfigDto? SecurityConfig { get; set; }
    public PrintingConfigDto? PrintingConfig { get; set; }
    public CreditorConfigDto? CreditorConfig { get; set; }
    public List<MenuDto>? MenuConfiguration { get; set; }
    public NetworkConfigDto? NetworkConfig { get; set; }
    public ComplianceDto? Compliance { get; set; }
    public MaintenanceDto? Maintenance { get; set; }
}
```

### **TPE Info**
```csharp
public class TpeInfoDto
{
    public string TerminalId { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string FirmwareVersion { get; set; } = string.Empty;
    public string LastConfigUpdate { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public MerchantAffiliationDto MerchantAffiliation { get; set; } = new();
}
```

### **Configuration Push**
```csharp
public class PushConfigurationDto
{
    public bool PushModeActive { get; set; }
    public NtfyConfigDto NtfyConfig { get; set; } = new();
    public PushSettingsDto PushSettings { get; set; } = new();
    public Dictionary<string, string> PushRules { get; set; } = new();
}
```

### **Moyens de Paiement**
```csharp
public class PaymentMethodsDto
{
    public List<PaymentMethodDto> EnabledMethods { get; set; } = new();
    public string DefaultMethod { get; set; } = string.Empty;
    public MethodSelectionRulesDto MethodSelectionRules { get; set; } = new();
}
```

## ✅ Codes de Réponse

| Code | Description | Usage |
|------|-------------|-------|
| 200 | Succès | Opération réussie |
| 400 | Requête invalide | JSON malformé ou paramètres incorrects |
| 404 | Non trouvé | Fichier de configuration absent |
| 500 | Erreur interne | Erreur serveur lors du traitement |

## 🔐 Sécurité

### **Validation des Données**
- **JSON** : Validation automatique du format JSON
- **Taille** : Limitation implicite par la mémoire disponible
- **Format** : Pas de validation métier, acceptation de tout JSON valide

### **Gestion des Erreurs**
- **Messages explicites** : Description claire des erreurs
- **Logs détaillés** : Traçabilité complète des opérations
- **Pas d'authentification** : Service ouvert pour l'écosystème CMI Bills

### **Bonnes Pratiques**
- ✅ Service stateless (pas de sessions)
- ✅ Pas de données sensibles stockées
- ✅ Gestion d'erreurs robuste
- ✅ Monitoring intégré

## 🚀 Exemples d'Usage

### **Récupération de Configuration**
```bash
curl -X GET "http://192.168.88.132:44337/api/tpe-configuration" \
  -H "accept: */*"
```

### **Mise à Jour de Configuration**
```bash
curl -X POST "http://192.168.88.132:44337/api/tpe-configuration" \
  -H "Content-Type: application/json" \
  -d '{
    "status": "success",
    "data": {
      "tpe_info": {
        "terminal_id": "TPE_TEST_001"
      }
    }
  }'
```

### **Health Check**
```bash
curl -X GET "http://192.168.88.132:44337/api/tpe-configuration/health"
```

### **Test avec PowerShell**
```powershell
# Récupération
$response = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method GET
Write-Host "Terminal ID: $($response.data.tpe_info.terminal_id)"

# Mise à jour
$json = '{"status": "success", "data": {"tpe_info": {"terminal_id": "TPE_UPDATED"}}}'
$response = Invoke-RestMethod -Uri "http://192.168.88.132:44337/api/tpe-configuration" -Method POST -Body $json -ContentType "application/json"
Write-Host "Status: $($response.status)"
```

## 📊 Monitoring

### **Health Check**
```bash
curl http://192.168.88.132:44337/api/tpe-configuration/health
```

### **Métriques Disponibles**
- **Disponibilité** : Health check simple
- **Performance** : Temps de réponse < 100ms
- **Erreurs** : Codes HTTP appropriés
- **Logs** : Erreurs détaillées dans les logs du service

### **Alertes Recommandées**
- Service indisponible > 1 minute
- Erreurs 500 > 5% des requêtes
- Temps de réponse > 500ms

---

**Version API** : v1
**Dernière mise à jour** : 24/09/2025
**Documentation Swagger** : http://192.168.88.132:44337/swagger
