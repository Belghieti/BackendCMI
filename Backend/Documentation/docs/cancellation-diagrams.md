# Transaction Cancellation - Diagrams

## Vue d'ensemble des 3 scénarios

```mermaid
flowchart TB
    subgraph Initiateurs
        TPE["TPE<br/>(Historique)"]
        BO["Backoffice<br/>(CMI Bills Web)"]
        GW["Gateway Agrégateur<br/>(Push Fatourati)"]
    end

    subgraph Backend["Backend CMI Bills"]
        S1["cancel-from-tpe"]
        S2["cancel-from-backoffice"]
        S3["cancel (push)"]
        CORE["ProcessPaymentAnnulationAsync"]
        EXEC["ExecuteAnnulationAsync"]
    end

    subgraph Fatourati
        ANNUL["SetAnnulation API"]
    end

    subgraph Terminal["TPE Monétique"]
        A2A["App2App<br/>Annulation Monétique"]
        CB["confirm-a2a-cancellation"]
    end

    TPE -->|TpeCancelRequestDto| S1
    BO -->|BackofficeCancelRequestDto| S2
    GW -->|PushCancelRequestDto| S3

    S1 --> CORE
    S2 --> CORE
    S3 --> CORE

    CORE --> EXEC
    EXEC -->|SOAP| ANNUL

    EXEC -->|CARD: RequireMonetiqueCancellation| RES{Résultat}
    EXEC -->|Non-CARD: Canceled| RES

    RES -->|Scénario 1: réponse directe| TPE
    RES -->|Scénario 2: push notification| A2A
    RES -->|Scénario 3: push notification| A2A

    A2A --> CB
    CB -->|Void/Reversal| Backend

    style CORE fill:#4a90d9,color:#fff
    style EXEC fill:#4a90d9,color:#fff
    style ANNUL fill:#e8a838,color:#fff
    style A2A fill:#d94a4a,color:#fff
```

## Flux détaillé - Scénario 1: Annulation depuis l'historique TPE

```mermaid
sequenceDiagram
    participant TPE as TPE (Terminal)
    participant API as Backend API
    participant PS as ProcessingService
    participant EX as OperationExecutor
    participant FAT as Fatourati
    participant MON as TPE Monétique

    TPE->>API: POST /cancel-from-tpe<br/>(PaymentRef, CancellationReason)
    API->>API: BuildAnnulationInputFromPayment()<br/>(CodeAutorisation ← RefTxSysPmt<br/>EmpreintPaiement ← ExtraProperties)
    API->>PS: ProcessPaymentAnnulationAsync()
    PS->>PS: Vérifier statut cancellable<br/>(Completed ou Autorized)
    PS->>PS: Résoudre PDV + TimeoutConfig
    PS->>EX: ExecuteAnnulationAsync()

    alt Créancier autorise l'annulation
        EX->>FAT: SetAnnulation SOAP
        alt Code retour 000 (Succès)
            alt Paiement CARTE
                EX->>EX: MarkAsVoid()
                EX-->>TPE: RequireMonetiqueCancellation<br/>tpeAction: CANCEL_MONETIQUE
                TPE->>MON: App2App annulation monétique
                MON-->>TPE: Résultat void/reversal
                TPE->>API: POST /confirm-a2a-cancellation
                alt Void succès
                    API->>API: MarkAsCanceled() ✅
                else Reversal succès
                    API->>API: MarkAsReversal() ✅
                else Échec
                    API->>API: Reste en Void ⚠️
                end
            else Paiement Non-CARTE
                EX->>EX: MarkAsCanceled() ✅
                EX-->>TPE: Cancelled
            end
        else Code retour ≠ 000 (Échec)
            EX->>EX: LaunchAsyncStatusConsultation()
            EX-->>TPE: Pending (poll status)
        end
    else Créancier n'autorise PAS l'annulation
        alt CARTE
            EX->>EX: LaunchSyncStatusConsultation()
            loop Boucle sync (max retries)
                EX->>FAT: ConsultTransactionStatus
                alt REGLEE
                    EX-->>TPE: Success (Completed) ✅
                else ANNULEE
                    EX-->>TPE: RequireMonetiqueCancellation
                else AUTORISEE
                    EX->>EX: Switch vers async
                    EX-->>TPE: Pending
                else EN_ATTENTE
                    EX->>EX: Retry
                end
            end
        else Non-CARTE
            EX->>EX: LaunchAsyncStatusConsultation()
            EX-->>TPE: Pending
        end
    end
```

## Flux détaillé - Scénario 2: Annulation depuis le Backoffice

```mermaid
sequenceDiagram
    participant BO as Backoffice
    participant API as Backend API
    participant PS as ProcessingService
    participant EX as OperationExecutor
    participant FAT as Fatourati
    participant PUSH as Notification Service
    participant TPE as TPE Terminal

    BO->>API: POST /cancel-from-backoffice<br/>(paymentRef, reason)
    API->>API: Trouver paiement par référence
    API->>API: Vérifier statut cancellable
    API->>API: BuildAnnulationInputFromPayment()<br/>(CodeAutorisation ← RefTxSysPmt<br/>EmpreintPaiement ← ExtraProperties)

    API->>PS: ProcessPaymentAnnulationAsync()
    PS->>EX: ExecuteAnnulationAsync()
    EX->>FAT: SetAnnulation SOAP

    alt Succès + CARTE
        EX->>EX: MarkAsVoid()
        EX-->>API: RequireMonetiqueCancellation
        API->>PUSH: PushCancellationRequestAsync()
        PUSH->>TPE: Push notification<br/>payloadType: CancellationRequest<br/>cancellationType: Void
        Note over TPE: TPE reçoit le push
        TPE->>TPE: App2App annulation monétique
        TPE->>API: POST /confirm-a2a-cancellation
        API->>API: MarkAsCanceled() ✅
    else Succès + Non-CARTE
        EX->>EX: MarkAsCanceled() ✅
        EX-->>API: Cancelled
    end

    API-->>BO: Résultat
```

## Flux détaillé - Scénario 3: Annulation depuis le Gateway Agrégateur

```mermaid
sequenceDiagram
    participant GW as Gateway Agrégateur
    participant API as Backend API
    participant PS as ProcessingService
    participant EX as OperationExecutor
    participant FAT as Fatourati
    participant PUSH as Notification Service
    participant TPE as TPE Terminal

    GW->>API: POST /cancel<br/>(PushCancelRequestDto: tokenRef, terminalId, ...)
    API->>API: FindForCancellationAsync()<br/>(tokenRef + terminalId + pdvCode + creancierId)

    alt Paiement en état Completed/Autorized
        API->>API: BuildAnnulationInputFromPayment()
        API->>PS: ProcessPaymentAnnulationAsync()
        PS->>EX: ExecuteAnnulationAsync()
        EX->>FAT: SetAnnulation SOAP

        alt Succès + CARTE
            EX->>EX: MarkAsVoid()
            EX-->>API: RequireMonetiqueCancellation
            API->>PUSH: PushCancellationRequestAsync()
            PUSH->>TPE: Push CancellationRequest
            TPE->>TPE: App2App monétique
            TPE->>API: POST /confirm-a2a-cancellation
            API->>API: MarkAsCanceled() ✅
        else Succès + Non-CARTE
            EX->>EX: MarkAsCanceled() ✅
        end

        API-->>GW: 200 OK
    else Paiement en état pré-confirmation
        API->>API: MarkAsCanceled("CanceledFromSI")
        API->>PUSH: PushCancellationToTpe()
        PUSH->>TPE: Push notification
        API-->>GW: 200 OK
    else Paiement non trouvé
        API-->>GW: 404 Not Found
    end
```

## Diagramme d'états du paiement - Annulation

```mermaid
stateDiagram-v2
    [*] --> Completed: Paiement confirmé
    [*] --> Autorized: Carte autorisée

    Completed --> Void: Annulation CARTE réussie<br/>(Fatourati 000)
    Completed --> Canceled: Annulation Non-CARTE réussie<br/>(Fatourati 000)
    Completed --> Pending: Annulation échouée<br/>(consultation async)

    Autorized --> Void: Annulation CARTE réussie
    Autorized --> Canceled: Annulation Non-CARTE réussie
    Autorized --> Pending: Annulation échouée

    Void --> Canceled: App2App void succès ✅
    Void --> Void: App2App void échec ⚠️

    Completed --> Rejected: Consultation sync → ANNULEE
    Rejected --> Reversal: App2App reversal succès ✅

    Pending --> Completed: Consultation async → REGLEE
    Pending --> Canceled: Consultation async → ANNULEE (non-carte)
    Pending --> Rejected: Consultation async → échec

    note right of Void: En attente d'annulation<br/>monétique par le TPE
    note right of Canceled: État final ✅<br/>Transaction annulée
    note right of Reversal: État final ✅<br/>Reversal monétique
    note left of Pending: Codes 908/909/910 et<br/>HTTP timeout → même<br/>traitement via retries
```

## Données nécessaires par scénario

```mermaid
flowchart LR
    subgraph "Scénario 1: TPE"
        TPE_IN["TPE envoie:<br/>• PaymentRef seulement<br/>• CancellationReason (optionnel)"]
        TPE_BUILD["Backend reconstruit:<br/>• CodeAutorisation ← RefTxSysPmt<br/>• EmpreintPaiement ← ExtraProperties<br/>• MontantTotalTTC ← Payment.TotalAmount"]
        TPE_IN --> TPE_BUILD
    end

    subgraph "Scénario 2: Backoffice"
        BO_IN["Backoffice envoie:<br/>• PaymentRef seulement"]
        BO_BUILD["Backend reconstruit:<br/>• CodeAutorisation ← RefTxSysPmt<br/>• EmpreintPaiement ← ExtraProperties<br/>• MontantTotalTTC ← Payment.TotalAmount"]
        BO_IN --> BO_BUILD
    end

    subgraph "Scénario 3: Gateway"
        GW_IN["Gateway envoie:<br/>• TokenRef<br/>• TerminalId<br/>• MerchantCode, etc."]
        GW_BUILD["Backend reconstruit:<br/>• CodeAutorisation ← RefTxSysPmt<br/>• EmpreintPaiement ← ExtraProperties<br/>• MontantTotalTTC ← Payment.TotalAmount"]
        GW_IN --> GW_BUILD
    end

    subgraph "Fatourati SetAnnulation"
        FAT["Requête SOAP:<br/>• RefTxSysPmt ✅<br/>• RefTxFatourati ✅<br/>• CodeAutorisation ✅<br/>• EmpreintPaiement ✅<br/>• MontantTotalTTC ✅<br/>• CreancierID<br/>• CreanceID<br/>• CodeReconciliation"]
    end

    TPE_BUILD --> FAT
    BO_BUILD --> FAT
    GW_BUILD --> FAT
```

## Notification Push vers TPE

```mermaid
flowchart TB
    subgraph "Types de payload push"
        P1["PaymentPush<br/>Nouveau paiement"]
        P2["PaymentStatusUpdate<br/>Mise à jour statut"]
        P3["MethodSelection<br/>Sélection méthode"]
        P4["CancellationRequest 🆕<br/>Demande d'annulation"]
    end

    P4 --> PAYLOAD["Contenu du push:<br/>payloadType: CancellationRequest<br/>paymentReference: REF_xxx<br/>paymentStatus: Void<br/>cancellationType: Void/Reversal<br/>message: Annulation demandée"]

    PAYLOAD --> TPE_ACTION["Action TPE:<br/>1. Recevoir push<br/>2. App2App annulation monétique<br/>3. POST /confirm-a2a-cancellation"]

    style P4 fill:#d94a4a,color:#fff
    style TPE_ACTION fill:#4a90d9,color:#fff
```

## Stockage des données - Zéro migration DB

```mermaid
flowchart LR
    subgraph "Pendant la confirmation (TPE envoie)"
        C1["CodeAutorisation"] -->|Stocké dans| R1["Payment.RefTxSysPmt<br/>Format: P-{NumAut}-{CodeAut}"]
        C2["EmpreintPaiement"] -->|Stocké dans| R2["Payment.ExtraProperties<br/>Clé: EmpreintPaiement"]
        C3["TicketPorteur"] -->|Stocké dans| R3["Receipt entity<br/>Template: Porteur"]
        C4["TicketCommercant"] -->|Stocké dans| R4["Receipt entity<br/>Template: Commercant"]
    end

    subgraph "Pendant l'annulation (Backend extrait)"
        R1 -->|ParseRefTxSysPmt()| E1["CodeAutorisation récupéré"]
        R2 -->|ExtraProperties.Get()| E2["EmpreintPaiement récupéré"]
    end

    style R1 fill:#2d8659,color:#fff
    style R2 fill:#2d8659,color:#fff
    style R3 fill:#2d8659,color:#fff
    style R4 fill:#2d8659,color:#fff
```
