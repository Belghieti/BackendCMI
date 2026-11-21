# Transaction Cancellation - Flow Scenarios

## Scenario 1: Cancel from TPE History

### 1A. CARD Payment - Annulation Allowed - Success
```
TPE                          Backend                      Fatourati              TPE (monetique)
 |                              |                            |                       |
 |-- POST cancel-from-tpe ---->|                            |                       |
 |   (TpeCancelRequestDto)     |                            |                       |
 |                              | BuildAnnulationInputFromPayment()                  |
 |                              |-- SetAnnulationAsync ----->|                       |
 |                              |<--- CodeRetour: 000 ------|                       |
 |                              |                            |                       |
 |                              | payment.MarkAsVoid()       |                       |
 |                              |                            |                       |
 |<-- RequireMonetiqueCancellation                           |                       |
 |    tpeAction: CANCEL_MONETIQUE                            |                       |
 |    paymentStatus: Void       |                            |                       |
 |                              |                            |                       |
 |--- App2App void ----------->|                            |                       |
 |                              |                            |                       |
 |-- POST confirm-a2a-cancellation -->|                      |                       |
 |   cancellationType: Void    |                            |                       |
 |   cancellationSuccess: true  |                            |                       |
 |                              | payment.MarkAsCanceled()   |                       |
 |<--------- OK ---------------|                            |                       |
```

### 1B. CARD Payment - Annulation Allowed - Fatourati Failure
```
TPE                          Backend                      Fatourati
 |                              |                            |
 |-- POST cancel-from-tpe ---->|                            |
 |                              |-- SetAnnulationAsync ----->|
 |                              |<--- CodeRetour: 999 ------|
 |                              |                            |
 |                              | LaunchAsyncStatusConsultation()
 |                              | payment.MarkAsPending()    |
 |                              |                            |
 |<-- Pending ------------------|                            |
 |    tpeAction: CONSULT_STATUS |                            |
 |                              |                            |
 |-- GET /{ref}/status -------->|  (poll until final state)  |
```

### 1C. CARD Payment - Annulation NOT Allowed
```
TPE                          Backend                      Fatourati Status API
 |                              |                            |
 |-- POST cancel-from-tpe ---->|                            |
 |                              |                            |
 |                              | creditorAllowsAnnulation = false
 |                              | LaunchSyncStatusConsultation()
 |                              |                            |
 |                              |-- ConsultStatus ---------->|
 |                              |<--- REGLEE (paid) ---------|  -> MarkAsCompleted
 |                              |                    OR      |
 |                              |<--- ANNULEE (cancelled) ---|  -> RequireMonetiqueCancellation
 |                              |                    OR      |
 |                              |<--- AUTORISEE -------------|  -> switch to async
 |                              |                            |
 |<-- result (depends on status)|                            |
```

### 1D. Non-CARD Payment - Success
```
TPE                          Backend                      Fatourati
 |                              |                            |
 |-- POST cancel-from-tpe ---->|                            |
 |                              |-- SetAnnulationAsync ----->|
 |                              |<--- CodeRetour: 000 ------|
 |                              |                            |
 |                              | payment.MarkAsCanceled()   |
 |                              |                            |
 |<-- Cancelled ----------------|                            |
 |    paymentStatus: Canceled   |                            |
```

### 1E. Fatourati Timeout
```
TPE                          Backend                      Fatourati
 |                              |                            |
 |-- POST cancel-from-tpe ---->|                            |
 |                              |-- SetAnnulationAsync ----->|
 |                              |<--- TIMEOUT ---------------|
 |                              |                            |
 |                              | HandleFatouratiTimeout()   |
 |                              | (retry / async consult)    |
 |                              |                            |
 |<-- Pending or result --------|                            |
```

---

## Scenario 2: Cancel from Backoffice

### 2A. CARD Payment - Success (with TPE Push)
```
Backoffice                   Backend                      Fatourati        TPE (via push)
 |                              |                            |                |
 |-- POST cancel-from-backoffice -->|                        |                |
 |   (paymentRef only)          |                            |                |
 |                              | BuildAnnulationInputFromPayment()           |
 |                              |                            |                |
 |                              |-- SetAnnulationAsync ----->|                |
 |                              |<--- CodeRetour: 000 ------|                |
 |                              |                            |                |
 |                              | payment.MarkAsVoid()       |                |
 |                              |                            |                |
 |                              |-- PushCancellationRequest -------->|        |
 |                              |   payloadType: CancellationRequest |        |
 |                              |   cancellationType: Void          |        |
 |                              |                            |                |
 |<-- RequireMonetiqueCancellation                           |                |
 |                              |                            |                |
 |                              |                            |     TPE receives push
 |                              |                            |     does app2app void
 |                              |                            |                |
 |                              |<--- POST confirm-a2a-cancellation ---------|
 |                              |     cancellationType: Void                 |
 |                              |     cancellationSuccess: true              |
 |                              |                            |                |
 |                              | payment.MarkAsCanceled()   |                |
```

### 2B. Non-CARD Payment - Success (no TPE Push needed)
```
Backoffice                   Backend                      Fatourati
 |                              |                            |
 |-- POST cancel-from-backoffice -->|                        |
 |                              |                            |
 |                              | BuildAnnulationInputFromPayment()
 |                              |-- SetAnnulationAsync ----->|
 |                              |<--- CodeRetour: 000 ------|
 |                              |                            |
 |                              | payment.MarkAsCanceled()   |
 |                              |                            |
 |<-- Cancelled (final) --------|                            |
```

### 2C. Non-cancellable Status
```
Backoffice                   Backend
 |                              |
 |-- POST cancel-from-backoffice -->|
 |                              |
 |                              | status = Pending (not Completed/Autorized)
 |                              |
 |<-- 400 PAYMENT_INVALID_STATE_FOR_CANCELLATION
```

---

## Scenario 3: Cancel from Gateway Aggregator

### 3A. Completed CARD Payment - Full Annulation + TPE Push
```
Gateway                      Backend                      Fatourati        TPE (via push)
 |                              |                            |                |
 |-- POST /cancel ------------->|                            |                |
 |   (PushCancelRequestDto)     |                            |                |
 |                              | CanTransitionToCancelation = true           |
 |                              | BuildAnnulationInputFromPayment()           |
 |                              |                            |                |
 |                              |-- SetAnnulationAsync ----->|                |
 |                              |<--- CodeRetour: 000 ------|                |
 |                              |                            |                |
 |                              | payment.MarkAsVoid()       |                |
 |                              |                            |                |
 |                              |-- PushCancellationRequest -------->|        |
 |                              |   payloadType: CancellationRequest |        |
 |                              |                            |                |
 |<-- 200 OK -------------------|                            |                |
 |                              |                            |     TPE receives push
 |                              |                            |     does app2app void
 |                              |                            |                |
 |                              |<--- POST confirm-a2a-cancellation ---------|
 |                              | payment.MarkAsCanceled()   |                |
```

### 3B. Completed Non-CARD Payment
```
Gateway                      Backend                      Fatourati
 |                              |                            |
 |-- POST /cancel ------------->|                            |
 |                              | CanTransitionToCancelation = true
 |                              |-- SetAnnulationAsync ----->|
 |                              |<--- CodeRetour: 000 ------|
 |                              | payment.MarkAsCanceled()   |
 |<-- 200 OK -------------------|                            |
```

### 3C. Pre-confirmation Payment (Initiated/PushedWaiting)
```
Gateway                      Backend                     TPE (via push)
 |                              |                            |
 |-- POST /cancel ------------->|                            |
 |                              |                            |
 |                              | CanTransitionToCancelation = false
 |                              | (no Fatourati annulation needed)
 |                              | payment.MarkAsCanceled("CanceledFromSI")
 |                              |                            |
 |                              |-- PushCancellationToTpe -->|
 |                              |                            |
 |<-- 200 OK -------------------|                            |
```

### 3D. Payment Not Found
```
Gateway                      Backend
 |                              |
 |-- POST /cancel ------------->|
 |                              |
 |                              | FindByTokenRefAndTerminal = null
 |                              |
 |<-- 404 Not Found ------------|
```

---

## Common: Creditor Error & Timeout Handling

### Confirmation timeout (codes 908/909/910 or HTTP TimeoutException)
Handled via `HandleFatouratiTimeout` → `PaymentTimeoutHandler` → retries SetConfirmation:

```
TPE                          Backend                      Fatourati        Timeout Handler
 |                              |                            |                |
 |-- POST /confirm ------------>|                            |                |
 |                              |-- SetConfirmation -------->|                |
 |                              |<-- 908/909/910 or TIMEOUT -|                |
 |                              |                            |                |
 |                              |-- HandleFatouratiTimeout ------------>|     |
 |                              |                            |                |
 |                              |   CARD: sync retries -> annulation         |
 |                              |   Non-CARD: sync retries -> async consult  |
 |                              |                            |                |
 |<-- result (Pending or final) |                            |                |
```

### Annulation timeout (HTTP TimeoutException on SetAnnulation)
Handled differently — launches **async status consultation** to check if Fatourati processed the annulation:

```
Caller                       Backend                      Fatourati
 |                              |                            |
 |-- cancel request ----------->|                            |
 |                              |-- SetAnnulation ---------->|
 |                              |         TIMEOUT            |
 |                              |<--- TimeoutException ------|
 |                              |                            |
 |                              | LaunchAsyncStatusConsultation()
 |                              | (background job checks transaction status)
 |                              | payment.MarkAsPending()
 |                              |                            |
 |<-- Pending (poll status) ----|                            |
```

Note: Annulation timeout does NOT retry SetConfirmation (that would be wrong). It checks the transaction status to determine if the annulation went through or not.
