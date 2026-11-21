# Spécifications Fonctionnelles - CMI Bills

**Business Analyst:** Badre Zouiri  
**Référence:** SFD CMI Bills v1.0 (M. ALI OUALLA - B3G)

## Vue d'ensemble métier

CMI Bills digitalise les processus de collecte des créances pour les organismes publics marocains via une plateforme de paiement électronique multi-canal.

## Actors métier

### Créanciers supportés
- **ONEE** - Office National de l'Électricité et de l'Eau Potable
- **CNSS** - Caisse Nationale de Sécurité Sociale  
- **DGI** - Direction Générale des Impôts
- **Administration Douanes** - Droits de douane et taxes
- **Autres organismes publics** - Extensible selon besoins

### Utilisateurs finaux
- **Citoyens** - Particuliers payant leurs factures
- **Entreprises** - Professionnels payant cotisations/taxes
- **Agents PDV** - Personnels points de vente créanciers

### Opérateurs techniques
- **Admins CMI** - Administration plateforme
- **Support technique** - Assistance utilisateurs  
- **Agents créanciers** - Configuration métier

## Use Cases Principaux

### UC-001: Paiement Créance Extractible (QR Code)

**Objectif:** Permettre paiement facture via scan QR code

**Acteurs:** Citoyen, TPE, Application CMI Bills, Backend CMI Bills

**Préconditions:**
- Terminal TPE référencé et opérationnel
- Créance existante dans SI créancier
- QR code généré sur facture papier/électronique

**Flux principal:**
1. Citoyen présente facture avec QR code
2. Agent scanne QR code avec TPE
3. Système extrait référence créance du QR
4. Backend interroge SI créancier pour détails
5. Système affiche montant et détails créance
6. Citoyen confirme et sélectionne méthode paiement
7. Traitement paiement via CMI Gateway
8. Impression reçu avec thème créancier
9. Notification créancier du paiement

**Flux alternatifs:**
- **QR illisible** → Saisie manuelle référence
- **Créance inexistante** → Message erreur explicite  
- **Paiement échoué** → Retry ou méthode alternative
- **Imprimante HS** → Reçu électronique SMS/Email

**Règles métier:**
- RG-001: Montant minimum 0.01 MAD, maximum 50,000 MAD
- RG-002: Créance non payée uniquement
- RG-003: Timeout paiement 15 minutes
- RG-004: Maximum 3 tentatives par créance/jour

### UC-002: Paiement Créance Déclarative (Saisie Manuelle)

**Objectif:** Paiement sans QR code via saisie référence

**Flux principal:**
1. Agent saisit référence créance manuellement
2. Système valide format selon créancier
3. Interrogation SI créancier pour vérification
4. Affichage détails si créance trouvée
5. Suite workflow identique UC-001

**Formats référence par créancier:**
```
ONEE: ONEE_\d{12} (ex: ONEE_202501234567)
CNSS: CNSS_[A-Z]{2}\d{10} (ex: CNSS_EI1234567890)  
DGI: DGI_[A-Z]{3}\d{8} (ex: DGI_TVA12345678)
```

### UC-003: Référencement Terminal TPE

**Objectif:** Enregistrer nouveau terminal dans système

**Acteurs:** Technicien CMI, Terminal TPE, Backend

**Flux principal:**
1. Installation physique TPE chez créancier
2. Lancement application CMI Bills
3. Saisie codes PDV et identifiants sécurité
4. Génération paire clés RSA 2048 bits
5. Transmission clé publique au backend
6. Génération certificat x509 par backend
7. Configuration automatique thème créancier
8. Tests connectivité et premier paiement test
9. Activation complète terminal

**Données sécurité:**
- MAC address terminal
- Numéro série constructeur
- Code logique PDV  
- Clé publique RSA 2048 bits
- Certificat x509 généré (validité 1 an)

### UC-004: Configuration Thème Créancier

**Objectif:** Personnaliser interface TPE selon identité créancier

**Acteurs:** Admin créancier, Admin CMI, Theme Management Service

**Éléments configurables:**
- **12 couleurs** - Palette complète identité visuelle
- **Typographie** - Polices, tailles, poids, interlignes  
- **Éléments UI** - Rayons, bordures, ombres, animations
- **Logo** - Upload et positionnement
- **Préférences** - Mode sombre/clair, densité interface

**Application automatique:**
- Configuration TPE enrichie en temps réel
- Application sur tous terminaux créancier
- Cohérence cross-canal (TPE + Web + Mobile)

## Workflows Métier

### Workflow Paiement Complet
```
[Initiation] → [Extraction Créance] → [Validation] → [Méthode] → [Traitement] → [Finalisation]
     ↓              ↓                    ↓            ↓           ↓              ↓
   QR/Manuel    SI Créancier         Business     Selection   CMI Gateway    Reçu + Notif
                                     Rules        Méthode
```

### Workflow Réconciliation  
```
[Transactions Jour] → [Export Fatourati] → [Rapprochement] → [Gestion Écarts] → [Reporting]
        ↓                    ↓                  ↓               ↓               ↓
   23h59 auto          Format standard      Auto-matching    Manuel review    Dashboard
```

## Règles Métier Critiques

### Paiements
- **RG-PAY-001:** Montant 0.01 - 50,000 MAD  
- **RG-PAY-002:** Timeout session 15 minutes
- **RG-PAY-003:** Maximum 3 tentatives/jour par créance
- **RG-PAY-004:** Référence créance format validé par créancier
- **RG-PAY-005:** Paiement créance déjà payée interdit

### Sécurité
- **RG-SEC-001:** Authentication TPE par certificat x509
- **RG-SEC-002:** Chiffrement AES-256 données sensibles
- **RG-SEC-003:** Logs audit toutes opérations
- **RG-SEC-004:** Session admin timeout 30 minutes
- **RG-SEC-005:** Données carte non stockées (tokenisation)

### Configuration
- **RG-CONF-001:** Un TPE lié à un seul PDV
- **RG-CONF-002:** PDV actif requis pour paiements
- **RG-CONF-003:** Thème créancier appliqué automatiquement
- **RG-CONF-004:** Configuration TPE versionée et auditable

## Intégrations Externes

### SI Créanciers
```
Créancier → Protocol → Authentication → Data Format
├── ONEE → REST API → API Key → JSON propriétaire  
├── CNSS → SOAP → Client Certificate → XML standard
├── DGI → REST API → OAuth2 → JSON fiscal
└── Douanes → FTP/SFTP → SSH Keys → CSV propriétaire
```

### Systèmes CMI
- **Fatourati** - Réconciliation quotidienne automatique
- **CMI Gateway** - Traitement bancaire temps réel  
- **CMI Backoffice** - Administration et reporting

## Volumes et Performance

### Estimations trafic
| Créancier | Transactions/Jour | Pic/Heure | Montant Moyen |
|-----------|------------------|-----------|---------------|
| **ONEE** | 15,000 | 2,500 | 180 MAD |
| **CNSS** | 8,000 | 1,200 | 1,200 MAD |
| **DGI** | 5,000 | 800 | 850 MAD |
| **Autres** | 2,000 | 300 | 500 MAD |
| **Total** | **30,000** | **4,800** | **650 MAD** |

### SLA Métier
- **Disponibilité:** 99.9% (8h40 downtime/an max)
- **Performance:** <3s pour paiement complet
- **Réconciliation:** J+1 avant 9h00
- **Support:** 24/7 pour incidents critiques

## Conformité et Régulations

### Standards bancaires
- **PCI DSS Level 1** - Traitement données cartes
- **ISO 27001** - Management sécurité information
- **PSD2** - Réglementation services paiement EU

### Régulations locales
- **Bank Al-Maghrib** - Directives paiement électronique
- **ANRT** - Cybersécurité systèmes critiques  
- **Loi 09-08** - Protection données personnelles Maroc

### Audit et contrôles
- **Audit interne** - Trimestriel par équipe Risk CMI
- **Audit externe** - Annuel par cabinet certifié PCI  
- **Penetration testing** - Semestriel par société spécialisée

---

**Spécifications Fonctionnelles CMI Bills**  
**Base SFD:** 6009 lignes analysées et implémentées  
**Responsable Business:** Badre Zouiri




