# Mobile/TPE Payment Cancellation Integration

## Overview

This guide explains the actual cancellation flow as implemented in CMIBills for Mobile/TPE applications.

---

## 1. Cancel Payment from TPE

### Endpoint

```
POST /api/payment/cancel-from-tpe
Authorization: POSAuthorize (Bearer token)
Content-Type: application/json
```

### Request Body

```json
{
  "paymentRef": "REF-12345",
  "cancellationReason": "User requested cancellation"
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

### Response - VOID (Card Payment Needs Terminal Reversal)

```json
{
  "reference": "REF-12345",
  "status": "VOID",
  "paymentStatus": "VOID",
  "message": "Payment marked as VOID - Terminal reversal required",
  "requiresTpeAction": true,
  "tpeAction": "CANCEL_MONETIQUE",
  "isSuccess": false
}
```

### Response - Pending

```json
{
  "reference": "REF-12345",
  "status": "PENDING",
  "paymentStatus": "PENDING",
  "message": "Cancellation in progress",
  "isSuccess": false
}
```

### Response - Error

```json
{
  "error": "PAYMENT_NOT_FOUND",
  "message": "Payment REF-12345 not found",
  "code": "404"
}
```

---

## 2. TPE Actions Based on Response

### If Status = CANCELLED (Non-Card Payment)

**What it means:**
- Payment annulation fully complete
- Non-card payment (Mobile Money, etc) - no terminal action needed
- CancellationType sent to TPE = **"Reversal"**

```
✓ Close transaction screen
✓ Display "Payment Successfully Cancelled"
✓ Update local payment status
✓ Return to home screen
```

### If Status = VOID (Card Payment - Waiting for Terminal Reversal)

**What it means:**
- Payment annulation succeeded at back office
- **But card terminal MUST reverse the transaction**
- Payment Status = **VOID** (waiting)
- CancellationType = **"Void"** (push to TPE)
- Terminal must perform card reversal

```
⚠️ CRITICAL - Payment is VOID, TERMINAL REVERSAL REQUIRED

Actions:

✓ Display "Payment VOID - Terminal reversal required..."
✓ Get PaymentReference from response
✓ Initiate App2App terminal reversal call (card machine)
✓ Wait for terminal reversal completion
✓ Confirm terminal reversal succeeded
✓ Notify backend if available
✓ Then display "Terminal Reversal Complete - Transaction Cancelled"
✓ Close transaction
```

### If Status = PENDING

```
⏳ Cancellation in progress

Actions:
✓ Display "Processing cancellation..."
✓ Wait for notification from backend
✓ Implement 5-minute timeout
✓ If notification arrives: update UI accordingly
✓ If timeout: show error and suggest retry
```

### If Error Returned

```
✗ Cancellation failed

Actions:
✓ Display error message to merchant
✓ Log error for support
✓ Suggest contacting back office
✓ Keep transaction open for manual review
```

---

## 3. Incoming Notification from Backend

### Webhook Setup

TPE must expose endpoint to receive cancellation notifications:

```
Endpoint: {tpe_base_url}/api/notifications/cancellation
Method: POST
Authorization: Bearer {notification_token}
```

### Notification Payload When VOID Status Requires Terminal Reversal

```json
{
  "payloadType": "CancellationRequest",
  "paymentReference": "REF-12345",
  "paymentStatus": "VOID",
  "cancellationType": "Void",
  "message": "Annulation demandée"
}
```

### Notification Payload When Cancelled Successfully

```json
{
  "payloadType": "CancellationRequest",
  "paymentReference": "REF-12345",
  "paymentStatus": "CANCELLED",
  "cancellationType": "Reversal",
  "message": "Annulation demandée"
}
```

### TPE Action on Receiving Notification

```javascript
// Parse notification
const notification = request.body;

switch(notification.paymentStatus) {
  case 'VOID':
    // VOID requires terminal reversal
    initiateTerminalReversal(notification.paymentReference);
    break;
    
  case 'CANCELLED':
    // Payment is cancelled
    updatePaymentStatus(notification.paymentReference, 'CANCELLED');
    displaySuccessMessage();
    closeTransaction();
    break;
}

// Acknowledge receipt
return 200 { status: 'OK' };
```

---

## 4. Implementation Example (Node.js)

### Initiate Cancellation

```javascript
async function cancelPayment(paymentRef) {
  try {
    const response = await fetch('http://api.cmibills.local/api/payment/cancel-from-tpe', {
      method: 'POST',
      headers: {
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({
        paymentRef: paymentRef,
        cancellationReason: 'Merchant request'
      })
    });
    
    const result = await response.json();
    
    if (result.status === 'VOID') {
      // Initiate terminal reversal
      await initiateTerminalReversal(paymentRef);
    } else if (result.status === 'CANCELLED') {
      // Show success
      displaySuccess(result.message);
    } else if (result.status === 'PENDING') {
      // Wait for notification
      displayMessage('Processing...');
    }
    
    return result;
    
  } catch (error) {
    handleError(error);
  }
}
```

### Webhook to Receive Notifications

```javascript
app.post('/api/notifications/cancellation', (req, res) => {
  const notification = req.body;
  
  console.log('Received cancellation notification:', notification);
  
  // Handle notification
  handleCancellationNotification(notification);
  
  // Acknowledge
  return res.status(200).json({ status: 'OK' });
});

async function handleCancellationNotification(notification) {
  const { paymentReference, paymentStatus, cancellationType } = notification;
  
  if (paymentStatus === 'VOID') {
    console.log('Terminal reversal required for:', paymentReference);
    // Initiate terminal reversal
    await performTerminalReversal(paymentReference);
  } else if (paymentStatus === 'CANCELLED') {
    console.log('Payment cancelled:', paymentReference);
    // Update UI
    updatePaymentUI(paymentReference, 'CANCELLED');
  }
}
```

---

## 5. Error Codes

| Code | Message | Action |
|------|---------|--------|
| 200 | Success | Process normal flow |
| 404 | Payment not found | Verify payment reference |
| 400 | Invalid status for cancellation | Payment already settled/cancelled |
| 500 | Internal server error | Retry with backoff |

---

## 6. Cancellation Flow Diagram

```
TPE App
  │
  ├─ User clicks "Cancel Transaction"
  │
  ├─ POST /api/payment/cancel-from-tpe
  │   Body: { paymentRef: "REF-12345", cancellationReason: "..." }
  │
  ▼
Backend Payment Service
  │
  ├─ Find payment by reference
  ├─ Validate payment can be cancelled
  ├─ Build annulation request from payment data
  ├─ Call Fatourati SetAnnulation API
  │
  ┌─────────────────────────────────────┬────────────────┬──────────────┐
  │                                     │                │              │
  ▼                                     ▼                ▼              ▼
[Success: 000]                   [Failure: ≠000]    [Card Payment]  [Non-Card]
  │                                     │                │              │
  ├─ If CARD                            ├─ Queue async  ├─ Mark VOID   ├─ Mark 
  │   ├─ Mark as VOID                  │   status       │   │          │   CANCELLED
  │   └─ Return VOID response          │   consultation ├─ Push to TPE │
  │                                     │   job          │   notification
  └─ If NON-CARD                        │                │              │
      ├─ Mark as CANCELLED             └─ Return       └─ Return VOID  └─ Return
      └─ Return CANCELLED response          PENDING         response        CANCELLED
                                            response                        response
  │
  ▼
TPE Receives Response
  │
  ├─ If VOID: Initiate terminal reversal
  ├─ If CANCELLED: Close and success
  ├─ If PENDING: Wait for notification
  └─ If ERROR: Show error, log for support

  │ (Optional: Backend pushes notification via PushCancellationToTpeAsync)
  │
  ▼
TPE Receives Notification (if backend sends it)
  │
  ├─ Update payment status
  ├─ Confirm terminal reversal completed
  └─ Update UI accordingly
```

---

## 7. Testing Checklist

- [ ] Cancel non-card payment → Should receive CANCELLED
- [ ] Cancel card payment → Should receive VOID
- [ ] Verify terminal reversal is initiated for VOID
- [ ] Handle PENDING status → wait for notification
- [ ] Handle error responses gracefully
- [ ] Test webhook notification reception
- [ ] Verify local UI updates correctly
- [ ] Test offline mode (if applicable)
- [ ] Implement timeout handling (>5 min = retry or error)
- [ ] Log all cancellation requests for debugging

---

## 8. Support Contacts

- **Back Office Team:** backoffice@cmibills.local
- **Payment Support:** payments@cmibills.local  
- **Issue Tracking:** https://support.cmibills.local

---

**Last Updated:** 2026-04-24
