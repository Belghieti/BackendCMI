# Aggregator Payment Cancellation Integration

## Overview

This guide explains how the Aggregator system integrates with CMIBills for payment cancellation and manages settlement/reconciliation data.

---

## 1. Aggregator Cancel Payment

### Endpoint

```
POST /api/payment/cancel-from-backoffice
Authorization: Bearer {aggregator_token}
Content-Type: application/json
```

**Note:** Aggregator uses the same back office endpoint as internal back office staff.

### Request Body

```json
{
  "paymentRef": "REF-12345",
  "cancellationReason": "Merchant requested cancellation - wrong amount entered"
}
```

### Response - Success (Non-Card)

```json
{
  "reference": "REF-12345",
  "status": "CANCELLED",
  "paymentStatus": "CANCELLED",
  "message": "Payment successfully cancelled",
  "isSuccess": true
}
```

### Response - VOID (Card Payment)

```json
{
  "reference": "REF-12345",
  "status": "VOID",
  "paymentStatus": "VOID",
  "requiresTpeAction": true,
  "tpeAction": "CANCEL_MONETIQUE",
  "message": "Payment marked as VOID - awaiting terminal reversal"
}
```

### Response - Pending

```json
{
  "reference": "REF-12345",
  "status": "PENDING",
  "paymentStatus": "PENDING",
  "message": "Cancellation in progress"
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

## 2. Aggregator Processing Flow

### Step 1: Initiate Cancellation

```javascript
async function cancelPaymentViaAggregator(paymentRef, reason) {
  try {
    const response = await fetch(
      'https://api.cmibills.local/api/payment/cancel-from-backoffice',
      {
        method: 'POST',
        headers: {
          'Authorization': `Bearer ${aggregator_token}`,
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({
          paymentRef: paymentRef,
          cancellationReason: reason
        })
      }
    );
    
    const result = await response.json();
    
    if (result.status === 'CANCELLED') {
      // Process refund immediately
      await processRefund(paymentRef, result);
      
    } else if (result.status === 'VOID') {
      // Hold refund until terminal reversal completes
      // TPE will handle terminal reversal
      // Back office will notify when reversal done
      await holdRefund(paymentRef, result);
      
    } else if (result.status === 'PENDING') {
      // Cancellation verification in progress
      // Wait for backend to determine final status
      await setReminder(paymentRef, 5 * 60); // 5 minutes
    }
    
    return result;
    
  } catch (error) {
    logError('Cancellation failed', error);
    createSupportTicket(paymentRef, error.message);
  }
}
```

### Step 2: Handle Settlement Codes

```javascript
// After successful cancellation, payment contains:
// response.codeReconciliation (from Fatourati)
// response.refReglement (from Fatourati)

async function processRefund(paymentRef, cancellationResult) {
  
  // Store settlement codes for reconciliation
  const paymentRecord = {
    paymentRef: paymentRef,
    status: 'CANCELLED',
    codeReconciliation: cancellationResult.codeReconciliation,
    refReglement: cancellationResult.refReglement,
    cancellationTime: new Date(),
    refundStatus: 'PROCESSING'
  };
  
  // Save to aggregator's database
  await paymentDatabase.update(paymentRef, paymentRecord);
  
  // Initiate refund with payment processor
  const refund = await paymentProcessor.createRefund({
    paymentRef: paymentRef,
    amount: paymentRecord.amount,
    method: paymentRecord.originalPaymentMethod,
    // Refund goes back to original source within 3-5 business days
  });
  
  return refund;
}
```

### Step 3: Settlement Reconciliation

```javascript
// Daily: Match cancellation settlements against Fatourati file

async function reconcileSettlements(date) {
  // 1. Download Fatourati settlement file for date
  const settlements = await downloadFatouratiSettlements(date);
  
  // 2. For each cancelled payment, look up settlement data
  const cancelledPayments = await paymentDatabase.getCancelled(date);
  
  for (const payment of cancelledPayments) {
    const settlement = settlements.find(s => 
      s.codeReconciliation === payment.codeReconciliation &&
      s.refReglement === payment.refReglement
    );
    
    if (settlement) {
      // Verify amount matches
      if (settlement.amount === payment.amount) {
        payment.reconciliationStatus = 'RECONCILED';
      } else {
        payment.reconciliationStatus = 'DISCREPANCY_AMOUNT';
        flagForManualReview(payment);
      }
    } else {
      payment.reconciliationStatus = 'NOT_FOUND_IN_SETTLEMENT';
      flagForManualReview(payment);
    }
  }
  
  // Generate reconciliation report
  generateReport(cancelledPayments);
}
```

---

## 3. Refund Processing Timeline

### Immediate Cancellation → Immediate Refund

```
Payment Status: CANCELLED (Non-card)
  │
  ├─ Amount: Full payment amount
  ├─ Processing: Start immediately
  ├─ Settlement: 3-5 business days
  │
  ▼
Refund Initiated
  │
  ├─ Method: Reverse to original payment source
  ├─ Timeline: 3-5 business days
  │ (bank transfer, card reversal, mobile money reversal)
  │
  ▼
Customer Account Credited
```

### Card Payment with Terminal Reversal → Delayed Refund

```
Payment Status: VOID (Card)
  │
  ├─ TPE performs terminal reversal
  ├─ Backend confirms reversal completion
  │ (Wait time: varies, typically 1-5 minutes)
  │
  ▼
Aggregator Receives Confirmation
  │
  ├─ Status changes to CANCELLED
  ├─ Settlement codes received
  │
  ▼
Refund Initiated
  │
  ├─ Method: Card reversal
  ├─ Timeline: 3-5 business days
  │
  ▼
Customer Account Credited
```

---

## 4. Error Handling & Retries

### Network Error Retry

```javascript
async function callWithRetry(fn, maxRetries = 3) {
  for (let attempt = 1; attempt <= maxRetries; attempt++) {
    try {
      return await fn();
    } catch (error) {
      if (attempt < maxRetries) {
        const delay = Math.pow(2, attempt) * 1000; // Exponential backoff
        console.log(`Attempt ${attempt} failed, retrying in ${delay}ms`);
        await new Promise(r => setTimeout(r, delay));
      } else {
        throw error;
      }
    }
  }
}

// Usage
const result = await callWithRetry(() => 
  cancelPaymentViaAggregator(paymentRef, reason)
);
```

### Timeout Handling

```javascript
async function cancelWithTimeout(paymentRef, reason, timeoutMs = 30000) {
  const timeoutPromise = new Promise((_, reject) =>
    setTimeout(() => reject(new Error('Timeout')), timeoutMs)
  );
  
  try {
    return await Promise.race([
      cancelPaymentViaAggregator(paymentRef, reason),
      timeoutPromise
    ]);
  } catch (error) {
    if (error.message === 'Timeout') {
      // Assume PENDING state
      // Set reminder to check status in 5 minutes
      await setReminder(paymentRef, 5 * 60);
      return { status: 'PENDING', message: 'Timeout - assuming in progress' };
    }
    throw error;
  }
}
```

---

## 5. Status Polling (For PENDING Cases)

### Check Payment Status

```javascript
async function checkPaymentStatus(paymentRef) {
  try {
    const response = await fetch(
      `https://api.cmibills.local/api/payment/${paymentRef}/status`,
      {
        headers: {
          'Authorization': `Bearer ${aggregator_token}`
        }
      }
    );
    
    const status = await response.json();
    
    switch(status.paymentStatus) {
      case 'CANCELLED':
        // Process refund
        await processRefund(paymentRef, status);
        break;
        
      case 'VOID':
        // Wait for terminal reversal, hold refund
        await holdRefund(paymentRef, status);
        break;
        
      case 'PENDING':
        // Still in progress, retry later
        await setReminder(paymentRef, 2 * 60);
        break;
    }
    
    return status;
    
  } catch (error) {
    logError('Status check failed', error);
  }
}
```

### Polling Strategy

```javascript
// Set automatic status checks
function setupStatusPolling(paymentRef) {
  let attempts = 0;
  const maxAttempts = 10;
  const initialDelay = 5 * 1000; // 5 seconds
  
  const poll = async () => {
    attempts++;
    
    try {
      const status = await checkPaymentStatus(paymentRef);
      
      if (status.paymentStatus !== 'PENDING') {
        // Final status reached
        clearTimeout(timeout);
        return;
      }
      
      if (attempts < maxAttempts) {
        // Schedule next check
        const delay = initialDelay * Math.pow(1.5, attempts);
        timeout = setTimeout(poll, Math.min(delay, 5 * 60 * 1000));
      } else {
        // Max retries reached
        flagForManualReview(paymentRef);
      }
    } catch (error) {
      logError('Polling failed', error);
      if (attempts < maxAttempts) {
        setTimeout(poll, 5 * 1000);
      }
    }
  };
  
  poll();
}
```

---

## 6. Data Mapping

### From CMIBills to Aggregator

```javascript
// What aggregator receives from cancellation response
const cancellationData = {
  // Payment info
  paymentRef: "REF-12345",
  amount: 1500.00,
  currency: "XOF",
  
  // Cancellation status
  status: "CANCELLED", // or VOID, PENDING
  cancellationType: "auto", // or manual
  
  // Settlement codes (for accounting/reconciliation)
  codeReconciliation: "RECON-123",    // From Fatourati
  refReglement: "REG-456",             // From Fatourati
  
  // Metadata
  timestamp: "2026-04-24T10:35:00Z",
  originalPaymentMethod: "CARD"
};

// Aggregator maps to its own system
const aggregatorRecord = {
  orderId: cancellationData.paymentRef,
  amount: cancellationData.amount,
  status: mapStatus(cancellationData.status),
  
  // For reconciliation
  settlements: {
    cmibillsReconciliation: cancellationData.codeReconciliation,
    cmibillsSettlement: cancellationData.refReglement
  },
  
  // For refund tracking
  refund: {
    amount: cancellationData.amount,
    status: 'PENDING',
    initiatedAt: cancellationData.timestamp
  }
};
```

---

## 7. Webhook Endpoint (Optional)

If CMIBills needs to push status updates to aggregator:

### Setup

```javascript
// Aggregator exposes webhook
app.post('/webhooks/cmibills/payment-status', (req, res) => {
  const signature = req.headers['x-signature'];
  const payload = req.body;
  
  // Verify signature
  if (!verifySignature(payload, signature)) {
    return res.status(401).json({ error: 'Invalid signature' });
  }
  
  handlePaymentStatusUpdate(payload);
  
  return res.status(200).json({ status: 'received' });
});

function verifySignature(payload, signature) {
  const crypto = require('crypto');
  const hash = crypto
    .createHmac('sha256', process.env.CMIBILLS_WEBHOOK_SECRET)
    .update(JSON.stringify(payload))
    .digest('hex');
  
  return hash === signature;
}

async function handlePaymentStatusUpdate(payload) {
  const { paymentRef, status, codeReconciliation, refReglement } = payload;
  
  if (status === 'CANCELLED') {
    await processRefund(paymentRef, {
      codeReconciliation,
      refReglement
    });
  } else if (status === 'VOID') {
    // Terminal reversal in progress
    await holdRefund(paymentRef);
  }
}
```

---

## 8. Integration Checklist

- [ ] Authenticate with CMIBills API (Bearer token)
- [ ] Cancel payment endpoint working
- [ ] Handle all response types (CANCELLED, VOID, PENDING)
- [ ] Process refunds for CANCELLED payments
- [ ] Hold refunds for VOID payments
- [ ] Implement status polling for PENDING
- [ ] Store settlement codes (codeReconciliation, refReglement)
- [ ] Reconcile against Fatourati daily files
- [ ] Create support tickets for discrepancies
- [ ] Handle network errors with retry logic
- [ ] Implement timeout handling
- [ ] Log all cancellation operations
- [ ] Test with multiple payment methods
- [ ] Verify settlement reconciliation

---

## 9. Monitoring & Reporting

### Metrics to Track

```javascript
{
  totalCancellations: 150,
  successfulCancellations: 145,
  failedCancellations: 5,
  pendingCancellations: 0,
  
  byPaymentMethod: {
    card: 80,
    mobileMoney: 65,
    check: 5
  },
  
  byStatus: {
    cancelled: 145,
    void: 0,
    pending: 0
  },
  
  refundStatus: {
    processed: 145,
    pending: 0,
    failed: 0
  },
  
  reconciliation: {
    matched: 145,
    discrepancies: 0,
    notFound: 0
  },
  
  averageProcessingTime: "2.3 seconds"
}
```

### Daily Report

```
Cancellation Report - 2026-04-24

Total Cancellations:      150
Successful:               145 (96.7%)
Failed:                     5 (3.3%)
Pending:                    0

Refunds Initiated:        145
Amount:               €217,500.00

Reconciliation:
- Matched:              145 (100%)
- Discrepancies:          0
- Missing:                0

Issues:
- 5 cancellations failed - check error logs
- All settlements reconciled

Status: OK ✓
```

---

## Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-04-24 | Initial release |

**Last Updated:** 2026-04-24
