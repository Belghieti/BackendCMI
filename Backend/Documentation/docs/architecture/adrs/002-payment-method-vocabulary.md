# ADR-002 : Un seul vocabulaire de méthode de paiement, traduit uniquement aux frontières

**Status:** Accepté
**Date:** 2026-09-08
**Auteur:** Ibrahim Lamrabet (B3G — backend lead CMIBills)
**Reviewers:** équipe TPE (contrat last-bill), propriétaire des clés Fatourati CMI (lignes `FatouratiSystemKeys`)
**Dossier de changement :** `docs/sdlc/changes/2026-09-08-fatourati-modeid-boundary/` (intent → spec → plan)

## Contexte

La méthode de paiement circule sous **trois vocabulaires** :

| Vocabulaire | Valeurs | Où il est légitime |
|---|---|---|
| Interne (plateforme) | `1` carte · `2` QR/Fatourati · `3` espèces · `4` chèque | `Payment.PaymentMethod`, `ActorPaymentMethods.Code`, contrats TPE |
| Fil Fatourati (`<modeID>` SOAP) | `1` carte · `2` espèces · `4` chèque | l'enveloppe SOAP et le hachage MAC, rien d'autre |
| Agrégateur CMI | `PAYMENT_CARD` / `QR_CODE_FATOURATI` (entrant) ; `TPE` / `CASH` / `EXTERNAL` / `MULTI_CANAL` (sortant) | les échanges REST avec l'agrégateur |

Avant cette décision, le même chemin de requête produisait le `modeID` selon **trois conventions** : les mappers du service
Payment traduisaient vers le code Fatourati (`3→2`, QR `2→""`, inconnu `→""`), le flux push **écrasait** ensuite la valeur
avec le code interne brut (`request.ModeID = methodCode;`), et le service MerchantConfiguration **transmettait le code interne
brut** sans traduction. Chaque MAC helper sélectionnait la clé secrète avec `request.ModeID` *tel qu'assigné en dernier* : un
même paiement espèces consultait Fatourati avec la clé `(op, 9, "3")` puis se confirmait avec la clé `(op, 9, "2")`. La carte
vaut `1` dans les deux vocabulaires — c'est pourquoi les campagnes carte n'ont jamais révélé la dérive. Symptômes observés sur
CMI TEST : `FATOURATI_SYSTEM_KEY_NOT_FOUND (987/9/X)` et refus MAC (`PAYMENT_FATOURATI_ERROR`) sur toute méthode non carte ;
contournement dangereux : créer des lignes de clés dans les deux conventions.

## Décision

1. **Le code interne est canonique partout dans la plateforme** : colonne `Payment.PaymentMethod`, `ActorPaymentMethods.Code`,
   toutes les requêtes et réponses TPE (y compris `LastBillResponseDto.PaymentMethod`), **et `FatouratiSystemKeys.ModeID`**.
   Le back-office et la table de clés parlent le vocabulaire de la plateforme.
2. **La traduction n'existe qu'à deux frontières**, par **un seul mapper partagé** —
   `CMIBills.Shared.Payments.PaymentMethodCodeMapper` (paquet `B3G.CMIBills.Shared` ≥ 0.0.4), consommé par Payment et
   MerchantConfiguration :
   - frontière SOAP Fatourati : `ToFatouratiWire` (`1→1`, `3→2`, `4→4`) ;
   - frontière agrégateur : `FromAggregatorMethod` (entrant, initiate / last-token) et `ToAggregatorMode` (sortant, requête de token).
3. **Deux champs sur les requêtes Fatourati** (`FatouratiBaseRequest` des deux services) : `ModeID` = code fil, écrit sur
   l'enveloppe et couvert par le hachage ; `InternalPaymentMethod` = code interne, utilisé **uniquement** pour sélectionner la
   clé MAC. Le MAC helper *résout la clé par le code interne et hache le code fil*. Un seul champ ne peut plus faire les deux.
4. **Échec bruyant** : tout code inconnu ou intraduisible lève `UnsupportedPaymentMethodException`
   (`PAYMENT_UNSUPPORTED_PAYMENT_METHOD`), mappé HTTP 400 dans les deux services. Plus jamais `""` sur le fil. La méthode QR
   (`2`) est refusée à la frontière SOAP : la plateforme n'appelle jamais l'API SOAP Fatourati pour un paiement QR.
5. **Validation de contrat** : les DTO TPE (`GetFatouratiImpayesRequest`, `CreatePaymentRequest`, `DeclarePaymentRequest`,
   `GetBillers/GetBills/FormsRequest`) valident `PaymentMode` avec `^[1-4]$`.
6. **Suppression** du mapper par service (`CMIBills.Payment.Helpers.PaymentMethodMapper`) et des constantes
   `Fatourati*` / `External*` de `PaymentConsts` (dont `FatouratiPaymentByFatouratiMethod = "1"`, jamais câblée et fausse).

## Conséquences

- **Données** : une ligne `FatouratiSystemKeys` par acquéreur et par méthode en codes internes — `1`, `3`, `4` (`2` inutile).
  Sur `.132` : `987/9/1` et `987/9/3` existent, `987/9/4` à ajouter. Sur CMI TEST / QA / PROD : à créer par le propriétaire des
  clés **avant** la promotion de l'image. Les lignes en convention fil (ex. `987/9/2`) deviennent inutiles une fois la nouvelle
  image en service ; ne rien supprimer avant.
- **`LastBillResponseDto.PaymentMethod`** passe des noms agrégateur (`PAYMENT_CARD`, `QR_CODE_FATOURATI` pour la carte et le QR ;
  chiffre brut pour les espèces et le chèque — deux vocabulaires dans un seul champ) au code interne.
  **Correction du 2026-09-09 :** cet endpoint (`POST /api/payment/last-bill`) porte `[Authorize("CmiPayment")]`, le scope
  serveur-à-serveur de l'**agrégateur CMI**, et non `[POSAuthorize]` ; son guide d'intégration (`PaymentEndpoints.md`,
  « pour intégration avec le Gateway Agrégateur ») documente `paymentMethod` comme *string, optionnel*, sans vocabulaire promis.
  Le last-bill réellement destiné au TPE est `GET /api/payment/last-bill-fatourati` (`[POSAuthorize]` → `PaymentHistoryDto`),
  qui mappe la colonne de l'entité et a **toujours** renvoyé le code interne. Le changement met donc les deux endpoints
  d'accord ; la confirmation est due à l'intégration **agrégateur**, pas à l'équipe TPE. Aucune documentation ne promettait
  `PAYMENT_CARD` / `QR_CODE_FATOURATI` à un TPE.
- **Comportement** : un paiement QR atteignant `SetConfirmation` / `SetAnnulation` SOAP est refusé avec un code (auparavant :
  `<modeID>` vide → clé `(op, 9, "")` introuvable). **Confirmé par le demandeur le 2026-09-09 : aucun flux de production ne
  confirme un paiement QR par SOAP** — le TPE affiche le QR, l'application le paie, et l'agrégateur notifie via
  `notify-status`. Le refus est donc purement défensif ; il reste utile car la route est atteignable
  (`CanTransitionToConfirmation` admet `PushedWaitingFatourati`, l'état d'attente du QR, et le corps de `confirm` ne porte
  pas la méthode). Les écritures qui précèdent le refus appartiennent à l'unité de travail de la requête, abandonnée par
  l'exception : rien n'est persisté. Un `PaymentMode` hors `1-4` répond 400 validation au lieu d'atteindre Fatourati.
- **Tests** : `CMIBills.Shared.Tests` (matrice complète du mapper), `Payment.Tests` (même triplet de clé sur les trois requêtes
  d'un paiement espèces, hachage du code fil et non du champ de sélection, refus QR, tests de dérive Contracts ↔ Shared),
  `MerchantConfiguration.MenuTests` (catalogue), collection Postman `tests/postman/fatourati-modeid-parity`.
- **Déploiement** : Payment + MerchantConfiguration ensemble (une seule image set), après publication de `B3G.CMIBills.Shared 0.0.4`.

## Alternatives considérées

### 1. Canonique = code fil Fatourati (clés en `1/2/4`)
Rejeté : le back-office et la table de clés doivent rester dans le vocabulaire de la plateforme ; c'est aussi ce que l'équipe
a décidé explicitement.

### 2. Supprimer les deux overrides et faire mapper MC, en gardant `ModeID` bi-fonction
Rejeté : la sélection de clé resterait dans le vocabulaire fil et le sens du champ resterait ambigu — précisément l'origine
des trois conventions.

### 3. Copier le mapper de Payment dans MerchantConfiguration
Rejeté : troisième copie manuscrite d'une règle ; même schéma d'échec que la divergence des deux enforceurs d'authentification
conditionnelle corrigée la semaine précédente (`null ≡ Both`).

### 4. Valeur par défaut silencieuse vers la carte (`"1"`)
Rejeté : signature fausse, refus MAC côté Fatourati sans aucune indication de cause. Échouer bruyamment.

### 5. Placer le mapper dans `POSAuthClient`
Rejeté : concept de paiement / Fatourati, pas d'authentification ; `Shared` héberge déjà le protecteur de clés Fatourati
utilisé par les deux services.

## Références

- `services/shared/CMIBills.Shared/Payments/{PaymentMethodVocabulary,PaymentMethodCodeMapper,UnsupportedPaymentMethodException}.cs`
- `services/payment/CMIBills.Payment/HttpCommunications/Fatourati/Helpers/{FatouratiRequestMapper,FatouratiMacHelper}.cs`
- `services/merchantconfiguration/CMIBills.MerchantConfiguration/HttpCommunications/Fatourati/Helpers/{FatouratiRequestMapper,FatouratiMacHelper}.cs`
- Trace complète des champs Fatourati : artefact « Fatourati Field Trace » (session du 2026-09-08)
- ADR-001 : architecture microservices
