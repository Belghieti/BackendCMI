# Payment Cancellation Terminology - VOID vs Reversal

## The Distinction

### VOID (Payment Status)

**When:** Card payment annulation is successful at **back office level**

**Meaning:** 
- Back office successfully called Fatourati SetAnnulation API
- Fatourati confirmed annulation (CodeRetour = "000")
- **But the card terminal still needs to reverse the card transaction**

**In Code:**
```csharp
// PaymentOperationExecutor.cs line 134-136
if (payment.PaymentMethod == PaymentMethodCodes.CARD)
{
    payment.MarkAsVoid("Payment cancelled Waiting Void Terminal Cancellation");
    // Payment status is now VOID
}
```

**What TPE receives:**
```json
{
  "paymentReference": "REF-12345",
  "paymentStatus": "VOID",
  "cancellationType": "Void",    // ← Type = "Void"
  "message": "Annulation demandée"
}
```

**TPE must do:** Initiate **App2App card reversal** on the payment terminal

---

### Reversal (CancellationType)

**When:** Non-card payment is cancelled

**Meaning:**
- Back office cancelled a non-card payment (Mobile Money, Check, etc)
- **No terminal action required** - payment is already fully cancelled
- Only informing TPE of the cancellation

**In Code:**
```csharp
// PaymentsAppService.Extended.cs line 914
var cancellationType = status == PaymentStatus.Void.ToString() ? "Void" : "Reversal";

// If status = "CANCELLED" (non-card)
// Then cancellationType = "Reversal"
```

**What TPE receives:**
```json
{
  "paymentReference": "REF-12345",
  "paymentStatus": "CANCELLED",
  "cancellationType": "Reversal",  // ← Type = "Reversal"
  "message": "Annulation demandée"
}
```

**TPE must do:** Just update UI - no terminal action needed

---

## Flow Diagram

```
Card Payment Cancellation
┌─────────────────────────────────────────┐
│ Back Office calls Fatourati SetAnnulation
│ Fatourati returns CodeRetour = "000"
└──────────────────┬──────────────────────┘
                   │
                   ▼
         ┌─────────────────────┐
         │ Payment Status = VOID
         │ (Waiting for terminal)
         └──────────┬──────────┘
                    │
                    ▼
         ┌──────────────────────────────┐
         │ Push to TPE:
         │ CancellationType = "Void"
         │ PaymentStatus = "VOID"
         └──────────┬───────────────────┘
                    │
                    ▼
         ┌──────────────────────────────┐
         │ TPE Receives Notification
         │ (App2App call to terminal)
         │
         │ Terminal processes:
         │ - Card reversal at machine
         │ - Confirmation returned
         └──────────┬───────────────────┘
                    │
                    ▼
         ┌──────────────────────────────┐
         │ Terminal Reversal Complete
         │ 
         │ Back office confirms
         │ Payment Status = CANCELLED
         └──────────────────────────────┘


Non-Card Payment Cancellation
┌─────────────────────────────────────────┐
│ Back Office calls Fatourati SetAnnulation
│ Fatourati returns CodeRetour = "000"
└──────────────────┬──────────────────────┘
                   │
                   ▼
      ┌────────────────────────┐
      │ Payment Status = CANCELLED
      │ (Fully cancelled)
      └──────────┬─────────────┘
                 │
                 ▼
      ┌────────────────────────────────┐
      │ Push to TPE:
      │ CancellationType = "Reversal"
      │ PaymentStatus = "CANCELLED"
      └──────────┬─────────────────────┘
                 │
                 ▼
      ┌────────────────────────────────┐
      │ TPE Receives Notification
      │ (Informational only)
      │
      │ TPE just updates UI:
      │ - Show "Payment Cancelled"
      │ - Close transaction
      │ - NO terminal action needed
      └────────────────────────────────┘
```

---

## Code Logic

### In BackOffice/TPE Cancellation

```csharp
// PaymentsAppService.Extended.cs line 905-934

private async Task PushCancellationToTpeAsync(Payment payment, string status)
{
    // The CRITICAL distinction:
    var cancellationType = status == PaymentStatus.Void.ToString() 
        ? "Void"        // ← Card payment: TPE must do terminal reversal
        : "Reversal";   // ← Non-card: TPE just updates UI
    
    var payload = new TpeCancellationPushPayload
    {
        PaymentReference = payment.Reference,
        PaymentStatus = status,
        CancellationType = cancellationType,  // ← This is the key difference
        Message = "Annulation demandée"
    };
    
    await _notificationClient.PushCancellationRequestAsync(terminalId, payload);
}
```

### Processing Steps

**Card Payment (VOID):**
```csharp
// PaymentOperationExecutor.cs line 134-143

if (payment.PaymentMethod == PaymentMethodCodes.CARD)
{
    payment.MarkAsVoid(...);  // Status = VOID
    return PaymentConfirmationResultDto.RequireMonetiqueCancellation(...);
    // ↑ Tells TPE that monetique (card machine) cancellation is required
}
```

**Non-Card (CANCELLED):**
```csharp
// PaymentOperationExecutor.cs line 146-152

payment.MarkAsCanceled(...);  // Status = CANCELLED
return PaymentConfirmationResultDto.Cancelled(...);
// ↑ Payment is fully cancelled, no terminal action needed
```

---

## Summary Table

| Aspect | VOID | Reversal |
|--------|------|----------|
| **Payment Status** | VOID | CANCELLED |
| **When Used** | Card payment after annulation | Non-card payment cancellation |
| **Back Office** | Annulation succeeded at Fatourati | Cancellation complete |
| **TPE Action** | **MUST** perform App2App terminal reversal | Just update UI, close transaction |
| **Terminal Involved** | Yes (card machine reversal needed) | No (payment already cancelled) |
| **Notification Type** | Action required | Informational |
| **CancellationType Field** | "Void" | "Reversal" |
| **Timeline** | Async (depends on terminal) | Immediate |

---

## Where in Code

| File | Line | What |
|------|------|------|
| PaymentOperationExecutor.cs | 134-143 | Card → MarkAsVoid() |
| PaymentOperationExecutor.cs | 146-152 | Non-card → MarkAsCanceled() |
| PaymentsAppService.Extended.cs | 914 | Logic: if VOID then "Void" else "Reversal" |
| PaymentsAppService.Extended.cs | 905-934 | PushCancellationToTpeAsync() sends notification |
| TpeCancellationPushPayload.cs | — | { paymentStatus, cancellationType } |

---

**Key Takeaway:**
- **VOID** = Payment status when waiting for terminal reversal (card only)
- **Reversal** = CancellationType sent to TPE when payment is already cancelled (non-card)

They work together: VOID status → push "Void" type → TPE does terminal reversal → Payment becomes fully CANCELLED
