# Back Office Payment Cancellation Integration

## Overview

This guide explains how the Back Office system cancels payments and communicates with Mobile TPE and other systems.

---

## 1. Back Office Cancel Payment

### Endpoint

```
POST /api/payment/cancel-from-backoffice
Authorization: Authorize (Payment.Payments.Default)
Content-Type: application/json
```

### Request Body

```json
{
  "paymentRef": "REF-12345",
  "cancellationReason": "Merchant dispute - duplicate payment"
}
```

### Response - Success

```json
{
  "reference": "REF-12345",
  "status": "CANCELLED",
  "paymentStatus": "CANCELLED",
  "message": "Payment successfully cancelled",
  "isSuccess": true
}
```

### Response - VOID (Card Requires Terminal Action)

```json
{
  "reference": "REF-12345",
  "status": "VOID",
  "paymentStatus": "VOID",
  "requiresTpeAction": true,
  "tpeAction": "CANCEL_MONETIQUE",
  "message": "Payment marked as VOID - awaiting TPE terminal reversal"
}
```

### Response - Error

```json
{
  "error": "PAYMENT_NOT_FOUND",
  "message": "Payment REF-12345 not found"
}
```

---

## 2. Back Office Processing Flow

### Step 1: Receive Cancellation Request

```
BackOffice UI → POST /api/payment/cancel-from-backoffice
                   { paymentRef, cancellationReason }
```

### Step 2: Backend Validates

```csharp
// 1. Find payment by reference
var payment = await _paymentRepository.FindByReferenceAsync(paymentRef);
if (payment == null) throw PAYMENT_NOT_FOUND;

// 2. Check if payment can be cancelled
if (!CanTransitionToCancelation(payment.PaymentStatus)) 
  throw INVALID_STATE_FOR_CANCELLATION;

// Valid states: AUTHORIZED, COMPLETED
```

### Step 3: Build Annulation Request

```csharp
// Build request from payment data
var annulationInput = PaymentHelpers.BuildAnnulationInputFromPayment(payment);

// This includes:
// - CodeAutorisation (from payment.ExtraProperties)
// - EmpreintPaiement (from payment)
// - MerchantBadge (defaults to "1")
// - Last4Digits (if available)
```

### Step 4: Call Fatourati SetAnnulation API

```csharp
var response = await _paymentOperationExecutor
  .ExecuteAnnulationAsync(payment, annulationInput, pdv, timeoutConfig);

// Response includes:
// - CodeRetour ("000" = success, else failure)
// - Msg (message from Fatourati)
// - CodeReconciliation (settlement code)
// - RefReglement (settlement reference)
```

### Step 5: Handle Response

#### If CodeRetour = "000" (Success)

```csharp
if (response.CodeRetour == "000") {
  
  if (payment.PaymentMethod == "CARD") {
    // Card: Mark as VOID, requires terminal reversal
    payment.MarkAsVoid("Payment cancelled");
    payment.CodeReconciliation = response.CodeReconciliation;
    payment.RefReglement = response.RefReglement;
    await _paymentRepository.UpdateAsync(payment);
    
    // Push to TPE via notification
    await PushCancellationToTpeAsync(payment, "VOID");
    
    return PaymentConfirmationResultDto.RequireMonetiqueCancellation(
      reference: payment.Reference,
      status: "VOID"
    );
  }
  else {
    // Non-card: Direct cancellation
    payment.MarkAsCanceled("Payment cancelled");
    payment.CodeReconciliation = response.CodeReconciliation;
    payment.RefReglement = response.RefReglement;
    await _paymentRepository.UpdateAsync(payment);
    
    return PaymentConfirmationResultDto.Cancelled(
      reference: payment.Reference,
      status: "CANCELLED"
    );
  }
}
```

#### If CodeRetour ≠ "000" (Failure)

```csharp
// Fatourati returned error
// Launch async status consultation
payment.MarkAsPending();
await _paymentRepository.UpdateAsync(payment);

// Queue background job to check status later
await _backgroundJobManager.EnqueueAsync(
  new PaymentStatusConsultationJobArgs { ... }
);

return PaymentConfirmationResultDto.Pending(
  reference: payment.Reference,
  status: "PENDING"
);
```

---

## 3. Push Cancellation to TPE

### When Triggered

Automatically sent when:
- Card payment receives VOID status from Fatourati
- Back office initiates cancellation of card payment

### How It Works

```csharp
private async Task PushCancellationToTpeAsync(
  Payment payment, string status)
{
  var terminalId = payment.TerminalId;
  if (terminalId == null || terminalId == Guid.Empty) 
    return; // No terminal to notify
  
  // Build notification payload
  // Key distinction:
  // - If status == "VOID" → CancellationType = "Void" (card, awaiting terminal reversal)
  // - If status != "VOID" → CancellationType = "Reversal" (non-card, already cancelled)
  var payload = new TpeCancellationPushPayload
  {
    PaymentReference = payment.Reference,
    PaymentStatus = status,
    CancellationType = status == "VOID" ? "Void" : "Reversal",
    Message = "Annulation demandée"
  };
  
  // Send via notification service
  await _notificationClient.PushCancellationRequestAsync(
    terminalId.ToString(), 
    payload
  );
}
```

### Notification Payload

```json
{
  "payloadType": "CancellationRequest",
  "paymentReference": "REF-12345",
  "paymentStatus": "VOID",
  "cancellationType": "Void",
  "message": "Annulation demandée"
}
```

### Notification Delivery

```
Backend Payment Service
  │
  ├─ Call _notificationClient.PushCancellationRequestAsync()
  │
  ▼
NotificationApiClient
  │
  ├─ Endpoint: NotificationService:BaseUrl + "/send/text"
  ├─ Title: "Cancellation request"
  ├─ Message: JSON serialized payload
  ├─ UserId: terminalId
  │
  ▼
Notification Service (CMIBills.Notification)
  │
  ├─ Receives request
  ├─ Resolves terminal's notification settings
  ├─ Sends to Ntfy via NotificationSender
  │
  ▼
Ntfy Server (http://192.168.88.131:8066)
  │
  ├─ Topic: User's configured ntfyUri or default topic
  │ └─ POST {baseUrl}/{topic}
  │
  ▼
Mobile TPE (subscribed to topic)
  │
  ├─ Receives notification
  ├─ Processes payload
  ├─ If VOID: Initiates terminal reversal
  └─ Updates UI
```

---

## 4. Settlement Data Handling

### Reconciliation Codes

After successful cancellation, payment record contains:
- **CodeReconciliation**: From Fatourati response (e.g., "RECON-123")
- **RefReglement**: From Fatourati response (e.g., "REG-456")

### How Aggregator Uses This Data

The aggregator/aggregator system:
1. Receives settlement codes from back office
2. Matches against daily Fatourati settlement files
3. Processes refund using settlement data
4. Marks payment as reconciled

### Example Settlement Data

```csharp
// After cancellation response from Fatourati
payment.CodeReconciliation = "RECON-123";  // Settlement code
payment.RefReglement = "REG-456";          // Settlement reference
payment.Status = "CANCELLED";              // Final status
```

---

## 5. Background Status Consultation

### When Launched

If Fatourati returns error (CodeRetour ≠ "000") during cancellation:

```csharp
// Queue async job to check actual status
await _backgroundJobManager.EnqueueAsync(
  new PaymentStatusConsultationJobArgs {
    PaymentId = payment.Id,
    PaymentRef = payment.Reference,
    CurrentStep = 1,
    MaxSteps = 5,
    StepDelaysSeconds = [0, 5, 10, 15, 30],
    // ... other params
  },
  delay: TimeSpan.FromSeconds(5)
);
```

### Job Behavior

```
Step 1 (delay 5s): Call Fatourati ConsultTransactionStatus API
  │
  ├─ Returns REGLEE → Mark COMPLETED
  ├─ Returns ANNULEE → Mark CANCELLED/VOID (based on type)
  ├─ Returns AUTORISEE → Switch to async mode, reschedule
  ├─ Returns EN_ATTENTE → Retry, reschedule next step
  └─ Returns Unknown → Retry

Step 2 (delay 10s): Retry consultation
Step 3 (delay 15s): Retry
Step 4 (delay 30s): Retry
Step 5 (delay 30s): Final retry

After max steps: Mark as PENDING, escalate to support
```

---

## 6. Logging & Audit Trail

### Log Entries Generated

**1. Cancellation Initiated**
```
[Info] CancelFromBackofficeAsync: Attempting to cancel payment REF-12345
```

**2. Payment Validation**
```
[Info] Payment found, status COMPLETED, can be cancelled
```

**3. Fatourati Call**
```
[Info] Calling Fatourati SetAnnulation for REF-12345
```

**4. Fatourati Response**
```
[Info] Fatourati response: CodeRetour=000, Msg=Annulation réussie
[Info] Settlement: CodeReconciliation=RECON-123, RefReglement=REG-456
```

**5. TPE Notification**
```
[Info] Pushing cancellation request to TPE {terminalId} for payment {PaymentRef}
[Info] Successfully sent cancellation notification
```

**6. Status Update**
```
[Info] Payment status updated from COMPLETED to CANCELLED
```

---

## 7. Error Handling

### Validation Errors

| Error | Cause | Handle |
|-------|-------|--------|
| PAYMENT_NOT_FOUND | Invalid payment reference | Verify payment exists |
| INVALID_STATE_FOR_CANCELLATION | Payment already settled | Cannot cancel settled payments |
| Missing CodeAutorisation | No auth code stored | Check payment data |

### Fatourati Errors

| CodeRetour | Meaning | Action |
|-----------|---------|--------|
| 000 | Success | Mark CANCELLED/VOID |
| 999 | Unknown error | Queue status consultation |
| Others | API error | Log and retry |

### Notification Errors

```csharp
try {
  await _notificationClient.PushCancellationRequestAsync(...);
}
catch (Exception ex) {
  _logger.LogError(ex, "Failed to push cancellation to TPE");
  // Continue - notification is non-critical
  // TPE will receive status on next check
}
```

---

## 8. Integration Checklist

- [ ] Endpoint `/api/payment/cancel-from-backoffice` accessible
- [ ] Proper authorization (Payment.Payments.Default) enforced
- [ ] Payment validation working (find by reference, check status)
- [ ] Fatourati API integration working
- [ ] SetAnnulation request properly formatted
- [ ] Response parsing correct (CodeRetour, settlement codes)
- [ ] VOID status returned for card payments
- [ ] CANCELLED status returned for non-card
- [ ] TPE notification pushed for VOID
- [ ] Settlement codes stored in payment record
- [ ] Background job queued on Fatourati error
- [ ] Logging at each step
- [ ] Error handling for all failure paths
- [ ] Tested with multiple payment methods

---

## 9. API Reference

```
POST /api/payment/cancel-from-backoffice
  Authorization: Authorize(Payment.Payments.Default)
  
  Request:  { paymentRef, cancellationReason }
  Response: PaymentConfirmationResultDto
            { reference, status, message, isSuccess }

POST /api/payment/cancel-from-tpe
  Authorization: POSAuthorize
  
  Request:  { paymentRef, cancellationReason }
  Response: PaymentConfirmationResultDto
```

---

## Version History

| Version | Date | Notes |
|---------|------|-------|
| 1.0 | 2026-04-24 | Initial release |

**Last Updated:** 2026-04-24
