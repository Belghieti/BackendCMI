# Card Payment Cancellation - The Three States

## The Flow

### State 1: VOID (Waiting for Terminal Reversal)

**When set:**
- Card payment annulation succeeds at Fatourati (CodeRetour = "000")
- Payment status immediately marked as VOID

**Code:**
```csharp
// PaymentOperationExecutor.cs line 134-136
if (payment.PaymentMethod == PaymentMethodCodes.CARD)
{
    payment.MarkAsVoid("Payment cancelled Waiting Void Terminal Cancellation");
    // Status = PaymentStatus.VOID
}
```

**What it means:**
- ✓ Back office annulation succeeded
- ⏳ **Waiting for TPE to perform terminal card reversal**
- Terminal must reverse the card transaction

**Push to TPE:**
```json
{
  "paymentReference": "REF-12345",
  "paymentStatus": "VOID",
  "cancellationType": "Void",
  "message": "Annulation demandée"
}
```

**TPE Action:** Initiate App2App terminal reversal

---

### State 2: REVERSAL (Terminal Reversal Completed)

**When set:**
- TPE confirms terminal reversal succeeded
- TPE sends back confirmation with `CancellationType = "Reversal"` and `CancellationSuccess = true`
- Backend receives confirmation

**Code:**
```csharp
// PaymentProcessingService.cs line 340-350
if (string.Equals(request.CancellationType, "reversal", ...))
{
    if (request.CancellationSuccess)
    {
        _logger.LogInformation("TPE confirmed successful monetique reversal for {PaymentRef}", request.PaymentRef);
        payment.MarkAsReversal(...);
        // Status = PaymentStatus.REVERSAL
    }
}
```

**What it means:**
- ✓ Back office annulation succeeded
- ✓ Terminal card reversal completed successfully
- Transaction fully cancelled from both back office AND card terminal

**Endpoint Called:**
```
POST /api/payment/confirm-monetique-cancellation
Body: {
  paymentRef: "REF-12345",
  cancellationType: "Reversal",
  cancellationSuccess: true,
  cancellationMessage: "OK"
}
```

---

### State 3: CANCELED (Void Succeeded or Non-Card)

**When set:**

**For Card - Void Type:**
- TPE confirms void succeeded (not reversal)
- TPE sends: `{ CancellationType: "Void", CancellationSuccess: true }`

```csharp
// PaymentProcessingService.cs line 362-371
else if (string.Equals(request.CancellationType, "void", ...))
{
    if (request.CancellationSuccess)
    {
        _logger.LogInformation("TPE confirmed successful monetique void for {PaymentRef}", request.PaymentRef);
        payment.MarkAsCanceled(...);
        // Status = PaymentStatus.Canceled
    }
}
```

**For Non-Card:**
- Direct cancellation (no terminal involved)
- Already set to CANCELED when annulation succeeds

```csharp
// PaymentOperationExecutor.cs line 146-152
else  // Non-card payment
{
    payment.MarkAsCanceled($"{payment.FailureReason}, Payment cancelled");
    // Status = PaymentStatus.Canceled
}
```

**What it means:**
- ✓ Payment fully cancelled
- ✓ No terminal action needed (or void succeeded)
- Final state

---

## Complete Card Cancellation State Diagram

```
┌─────────────────────────────────────┐
│  Back Office Cancels Card Payment   │
│  (POST /api/payment/cancel-...)
└──────────────┬──────────────────────┘
               │
               ▼
    ┌──────────────────────┐
    │ Calls Fatourati      │
    │ SetAnnulation API    │
    └──────────┬───────────┘
               │
               ▼
    ┌──────────────────────────────┐
    │ Fatourati Response            │
    │ CodeRetour = "000" (success)  │
    └──────────┬────────────────────┘
               │
               ▼
    ╔════════════════════════════════╗
    ║ STATUS = VOID                  ║
    ║ (Waiting for terminal action)  ║
    ╚════════════════┬═══════════════╝
                     │
                     ▼ Push to TPE
      ┌──────────────────────────────┐
      │ CancellationType = "Void"     │
      │ Message: Terminal reversal    │
      │ required                      │
      └──────────┬───────────────────┘
                 │
                 ▼ TPE receives
      ┌──────────────────────────────┐
      │ TPE Performs:                 │
      │ - App2App call to terminal    │
      │ - Terminal reverses card      │
      │ - Gets confirmation           │
      └──────────┬───────────────────┘
                 │
                 ▼ TPE sends confirmation
      ┌──────────────────────────────────────┐
      │ POST /confirm-monetique-cancellation │
      │ {                                    │
      │   cancellationType: "Reversal"       │
      │   cancellationSuccess: true          │
      │ }                                    │
      └──────────┬─────────────────────────┘
                 │
                 ▼
    ╔═════════════════════════════════╗
    ║ STATUS = REVERSAL               ║
    ║ (Terminal reversal confirmed)   ║
    ╚═════════════════════════════════╝

Alternative Path (Void instead of Reversal):

      ┌──────────────────────────────────────┐
      │ POST /confirm-monetique-cancellation │
      │ {                                    │
      │   cancellationType: "Void"           │
      │   cancellationSuccess: true          │
      │ }                                    │
      └──────────┬─────────────────────────┘
                 │
                 ▼
    ╔═════════════════════════════════╗
    ║ STATUS = CANCELED               ║
    ║ (Void completed)                ║
    ╚═════════════════════════════════╝
```

---

## Non-Card Payment (Direct)

```
┌──────────────────────────────┐
│ Back Office Cancels Payment  │
└──────────┬───────────────────┘
           │
           ▼
┌──────────────────────────────┐
│ Calls Fatourati SetAnnulation│
│ CodeRetour = "000"           │
└──────────┬───────────────────┘
           │
           ▼
╔══════════════════════════════╗
║ STATUS = CANCELED            ║
║ (Direct - no terminal)       ║
╚══════════════════════════════╝

No terminal involved - payment already cancelled
```

---

## Summary Table

| State | When Set | What Happens | TPE Action | Next State |
|-------|----------|--------------|-----------|-----------|
| **VOID** | Fatourati annulation succeeds for card | Waiting for terminal reversal | Perform App2App reversal | REVERSAL or CANCELED |
| **REVERSAL** | TPE confirms reversal succeeded | Terminal reversal complete | ✓ Done | Final |
| **CANCELED** | TPE confirms void succeeded OR non-card annulation succeeds | Payment fully cancelled | ✓ Done | Final |

---

## Where in Code

| File | Line | What |
|------|------|------|
| PaymentOperationExecutor.cs | 134-136 | `MarkAsVoid()` when card annulation succeeds |
| Payment.Extended.cs | 163-167 | `MarkAsVoid()` method (sets VOID) |
| Payment.Extended.cs | 169-173 | `MarkAsReversal()` method (sets REVERSAL) |
| PaymentProcessingService.cs | 340-350 | Sets REVERSAL when TPE confirms reversal success |
| PaymentProcessingService.cs | 362-371 | Sets CANCELED when TPE confirms void success |

---

## Key Takeaway

**Card cancellations have TWO possible end states:**
1. **REVERSAL** - Terminal reversal was performed (via App2App)
2. **CANCELED** - Void was performed at terminal (or non-card cancelled directly)

Both are "cancelled" - the difference is HOW the card machine handled it.
