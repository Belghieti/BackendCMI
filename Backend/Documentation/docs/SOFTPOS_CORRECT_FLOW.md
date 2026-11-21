# Correct Soft POS Flow: APP-TO-APP Communication

## Key Concept: Backend is NOT in the Payment Flow

```
❌ WRONG:
CMI Bills App → Backend → Soft POS App

✅ CORRECT:
CMI Bills App ←→ Soft POS App (Direct)
     ↓
  Backend (only for authorization & confirmation)
```

The backend role is **management & verification**, NOT orchestration of payment.

---

## Current Hardware Terminal Flow (For Reference)

```
┌─────────────────────────────────────────────────────┐
│ CMI Bills Mobile App                                 │
└─────────────────────────────────────────────────────┘
         │
         │ (1) Session Token + TerminalCode
         ↓
┌─────────────────────────────────────────────────────┐
│ Backend (CMI Bills)                                 │
│ - Validates session                                 │
│ - Manages payment state                             │
│ - Calls Fatourati                                   │
└─────────────────────────────────────────────────────┘
         │
         │ (2) "Payment confirmed" or "Payment failed"
         ↓
┌─────────────────────────────────────────────────────┐
│ Hardware Terminal (Separate Device)                 │
│ - Card reader                                       │
│ - Processes transaction                             │
│ - Returns status                                    │
└─────────────────────────────────────────────────────┘

         │ (3) Confirmation back to backend
         ↓
┌─────────────────────────────────────────────────────┐
│ Backend                                             │
│ - Updates payment status                            │
│ - Calls Fatourati SetConfirmation                  │
└─────────────────────────────────────────────────────┘

Backend CONTROLS the whole flow
```

---

## New Soft POS Flow (APP-TO-APP)

```
┌──────────────────────────────────────────────────────────────┐
│                    CMI Bills Mobile App                       │
│                  (acts as TPE/Terminal now)                   │
└──────────────────────────────────────────────────────────────┘

Step 1: Get Merchant Config from Backend
   │
   ├─ POST /api/softpos-config (or embedded)
   │  ├─ Sends: deviceIMEI
   │  ├─ Gets: { merchantCode, posSignKeyAlias, encryptedKey, ... }
   │  └─ Stores locally
   │
   └─ Backend validates: Device IMEI matches registered terminal

Step 2: App Needs to Show Billers (indirect backend call)
   │
   ├─ POST /api/billers/get-fatourati-billers
   │  ├─ Sends: { merchantCode, deviceSerial, sessionId }
   │  └─ Gets: { billers list from Fatourati }
   │
   └─ Backend: Uses merchantCode to lookup Terminal, filters bills

Step 3: User Selects Payment Method → Payment Initiation
   │
   ├─ Backend: POST /api/payment/initiate
   │  ├─ Request: { billReference, amount, pdvCode, ... }
   │  ├─ Response: { paymentReference, status }
   │  └─ Backend creates Payment entity (status=PENDING)
   │
   └─ Backend DOES NOT call Soft POS yet

Step 4: ⭐ APP-TO-APP: CMI Bills Calls Soft POS Directly ⭐
   │
   ├─ Soft POS App on Same Device
   │  ├─ CMI Bills Android App
   │  ├─ Soft POS App (CMI Tap to Mobile)
   │  └─ Same device, local IPC/Intent
   │
   │  Mobile App computes SIGN1:
   │  ├─ posGmtTimeMs = System.currentTimeMillis()
   │  ├─ message = "{posGmtTimeMs}|{merchantCode}|0|{key}"
   │  ├─ SIGN1 = HMAC-SHA256(message, key=merchantKey)
   │  │
   │  └─ Calls Soft POS with:
   │     {
   │       merchantCode: "72169608982914982—111",
   │       posSignKeyAlias: "KEY-QUALIF",
   │       sign1: "HMAC-result",
   │       posGmtTimeMs: 1705406400000,
   │       amount: 100.00,
   │       currency: "MAD",
   │       terminalSerialNumber: "device-imei-12345"
   │     }
   │
   │  Soft POS Processes:
   │  ├─ User taps/inserts card
   │  ├─ NFC/Card reader processes
   │  ├─ Returns result to CMI Bills
   │  │
   │  └─ Result:
   │     {
   │       success: true,
   │       refTxSysPmt: "2025011500001234",
   │       empreintPaiement: "card-fingerprint",
   │       montantTotalTTC: 100.00,
   │       ...
   │     }
   │
   └─ NO BACKEND INVOLVED IN THIS STEP

Step 5: Backend Confirmation
   │
   └─ CMI Bills sends to Backend:
      │
      ├─ POST /api/payment/confirm
      │  ├─ Request: {
      │  │   paymentReference,
      │  │   success: true,
      │  │   refTxSysPmt: "from-soft-pos",
      │  │   empreintPaiement: "from-soft-pos",
      │  │   merchantCode,
      │  │   deviceSerial,
      │  │   sessionId,
      │  │   sign1 // ⭐ For validation
      │  │ }
      │  │
      │  └─ Backend:
      │     ├─ Validates SIGN1 (confirms device made request)
      │     ├─ Updates Payment: AUTHORIZED
      │     ├─ Calls Fatourati SetConfirmation (via gRPC)
      │     ├─ Gets: { codeRetour, codeReconciliation, ... }
      │     └─ Returns: { success, refReglement, ... }
      │
      └─ Response back to mobile:
         └─ { success: true, status: "COMPLETED" }

Step 6: If Card Payment → Monetique Annulation (if needed)
   │
   └─ Similar app-to-app pattern
      ├─ CMI Bills calls Card Payment app (for card reversals)
      ├─ Gets result
      └─ Sends to backend for finalization
```

---

## Comparison: TPE Hardware vs Soft POS

### Hardware TPE (Current)
```
Backend-Centric Flow:
┌──────────────┐
│ CMI Bills    │
│ Backend      │
└──────────────┘
      │
      │ Controls everything
      ├─→ Initiate on TPE hardware
      ├─→ Check status
      ├─→ Call Fatourati
      └─→ Confirm
      
┌──────────────┐
│ Hardware     │
│ TPE          │
└──────────────┘
      │ Takes commands from backend
      └─→ Show UI
      └─→ Process card
      └─→ Return status
```

### Soft POS (New)
```
App-Centric Flow:
┌──────────────────────┐
│ CMI Bills Mobile App │
│ (IS the TPE)         │
├──────────────────────┤
│ Soft POS App         │
│ (payment processor)  │
└──────────────────────┘
      │ Direct communication
      ├─→ SIGN1 validation
      ├─→ Card processing
      └─→ Result to CMI Bills
      
┌──────────────────────┐
│ CMI Bills Backend    │
│ (Confirmation only)  │
└──────────────────────┘
      │ Only receives confirmation
      └─→ Update payment state
      └─→ Call Fatourati
```

---

## Backend Responsibilities (Soft POS)

### What Backend DOES Handle

#### 1. Credential Management
```csharp
// Endpoint: POST /api/softpos-config/setup
// Called: Once during merchant onboarding
{
  merchantCode: "72169608982914982—111",
  posSignKeyAlias: "KEY-QUALIF",
  signKey: "***REMOVED***",        // Will be encrypted
  currencyCode: 504,
  currencyAlpha: "MAD",
  currencyFraction: 2,
  authorizedDevices: ["device-imei-1", "device-imei-2"]
}

Backend:
├─ Encrypts private key
├─ Stores in Terminal entity (IsSoftPos=true)
├─ Stores authorized devices
└─ Returns merchant config to mobile (without private key!)
```

#### 2. Device Authorization
```csharp
// Endpoint: POST /api/softpos-auth/authorize-device
// Called: First time device runs app, or after uninstall
{
  merchantCode: "72169608982914982—111",
  deviceIMEI: "device-imei-12345",
  deviceModel: "Samsung Galaxy Tab S9"
}

Backend:
├─ Verifies merchant exists
├─ Registers device IMEI in Terminal.SerialNumber
├─ Sets Terminal.IsAuthorized = true
└─ Allows this device to authenticate
```

#### 3. Payment Confirmation (After Soft POS completes)
```csharp
// Endpoint: POST /api/payment/confirm
// Called: After Soft POS returns result
{
  paymentReference: "REF-001",
  success: true,
  refTxSysPmt: "transaction-ref-from-softpos",
  empreintPaiement: "card-fingerprint",
  sign1: "hmac-from-device",              // ⭐ For verification
  posGmtTimeMs: 1705406400000,
  merchantCode: "72169608982914982—111",
  deviceSerial: "device-imei-12345",
  sessionId: "session-uuid"
}

Backend:
├─ Step 1: Validate SIGN1 signature
│  └─ Proves mobile app made this request
│  └─ Uses Terminal.EncryptedSignKey
│
├─ Step 2: Update Payment entity
│  ├─ Payment.Status = AUTHORIZED
│  ├─ Payment.RefTxSysPmt = refTxSysPmt
│  └─ Payment.ExtraProperties["EmpreintPaiement"] = empreintPaiement
│
├─ Step 3: Call Fatourati (SetConfirmation)
│  ├─ Same as hardware TPE
│  ├─ Gets: CodeReconciliation, RefReglement
│  └─ Updates: Payment.Status = COMPLETED
│
└─ Step 4: Return to mobile
   └─ { success: true, status: "COMPLETED" }
```

#### 4. Billers/Bills Filtering
```csharp
// Endpoint: POST /api/billers/get-fatourati-billers
// Called: When mobile needs to show billers list
{
  merchantCode: "72169608982914982—111",
  deviceSerial: "device-imei-12345",
  sessionId: "session-uuid"
}

Backend:
├─ Validates merchant + device (SIGN1 optional here, or just sessionId)
├─ Looks up Terminal by merchantCode
├─ Gets Terminal.ActorId
├─ Queries Bills for this actor
├─ Returns only bills this merchant can access
└─ (Same logic as hardware TPE)
```

### What Backend DOES NOT Handle

❌ **NOT involved in payment processing** — that's Soft POS app's job
❌ **NOT calling Soft POS** — mobile app does that directly
❌ **NOT orchestrating payment flow** — mobile app controls it
❌ **NOT reading/processing card data** — Soft POS handles that

---

## SIGN1 Validation: When & Where

### When Does Backend Validate SIGN1?

#### Option A: Always Validate (More Secure)
```csharp
// POST /api/payment/confirm - Always validate
{
  paymentReference: "...",
  success: true,
  sign1: "...",           // ⭐ Required
  posGmtTimeMs: 1705406400000,  // ⭐ Required
  merchantCode: "...",
  deviceSerial: "...",
  sessionId: "..."
}

Backend checks:
├─ SIGN1 signature is valid
├─ Timestamp is fresh (±5 min)
├─ Session is valid
└─ Device is authorized
```

#### Option B: Session-Only (Faster)
```csharp
// POST /api/payment/confirm - Use session only
{
  paymentReference: "...",
  success: true,
  sessionId: "session-uuid"  // ⭐ Already validated in init
}

Backend checks:
├─ Session is valid & not expired
├─ Session is for correct merchant/device
└─ Session matches device
```

**Recommendation: Option A** (validate SIGN1 every time)
- ✅ Stateless validation
- ✅ Protects against session hijacking
- ✅ Timestamp prevents replay
- ✅ Signature proves device has private key

---

## Mobile App Implementation (Pseudo-code)

```kotlin
// CMI Bills Mobile App

class SoftPosPaymentFlow {

    // Step 1: Get config once at app startup
    suspend fun initializeAppAsync() {
        val deviceIMEI = getDeviceIMEI()
        val config = backend.getSoftPosConfig(deviceIMEI)
        
        // Store locally (encrypted):
        secure.save("merchantCode", config.merchantCode)
        secure.save("posSignKeyAlias", config.posSignKeyAlias)
        secure.save("signKey", config.signKey)  // Private key - NEVER TRANSMITTED
    }

    // Step 2: When user initiates payment
    suspend fun initiatePaymentAsync(billReference: String, amount: Double) {
        // Call backend to create payment
        val paymentRef = backend.initiatePayment(billReference, amount)
        
        // Store for later confirmation
        currentPayment = paymentRef
    }

    // Step 3: User taps "Pay" button
    suspend fun processPaymentWithSoftPosAsync() {
        val deviceIMEI = getDeviceIMEI()
        val merchantCode = secure.load("merchantCode")
        val signKey = secure.load("signKey")
        val posSignKeyAlias = secure.load("posSignKeyAlias")
        
        // Compute SIGN1
        val posGmtTimeMs = System.currentTimeMillis()
        val message = "$posGmtTimeMs|$merchantCode|0|$signKey"
        val sign1 = hmacSha256(message, signKey)
        
        // Call Soft POS app DIRECTLY (not via backend!)
        val result = softPosApp.processPayment(
            merchantCode = merchantCode,
            posSignKeyAlias = posSignKeyAlias,
            sign1 = sign1,
            posGmtTimeMs = posGmtTimeMs,
            amount = currentPayment.amount,
            terminalSerialNumber = deviceIMEI
        )
        
        // Result from Soft POS:
        // {
        //   success: true,
        //   refTxSysPmt: "2025011500001234",
        //   empreintPaiement: "card-fingerprint",
        //   montantTotalTTC: 100.00
        // }
        
        if (result.success) {
            // Step 4: Confirm with backend
            confirmPaymentWithBackend(result)
        } else {
            showError("Payment failed")
        }
    }

    // Step 4: Send confirmation to backend
    suspend fun confirmPaymentWithBackend(softPosResult: SoftPosResult) {
        val deviceIMEI = getDeviceIMEI()
        val merchantCode = secure.load("merchantCode")
        val signKey = secure.load("signKey")
        
        // Generate fresh SIGN1 for confirmation
        val posGmtTimeMs = System.currentTimeMillis()
        val message = "$posGmtTimeMs|$merchantCode|0|$signKey"
        val sign1 = hmacSha256(message, signKey)
        
        // Send to backend
        val backendResult = backend.confirmPayment(
            paymentReference = currentPayment.reference,
            success = softPosResult.success,
            refTxSysPmt = softPosResult.refTxSysPmt,
            empreintPaiement = softPosResult.empreintPaiement,
            posGmtTimeMs = posGmtTimeMs,
            sign1 = sign1,
            merchantCode = merchantCode,
            deviceSerial = deviceIMEI,
            sessionId = currentSessionId
        )
        
        if (backendResult.success) {
            showSuccess("Payment completed")
        } else {
            showError("Confirmation failed")
        }
    }
}
```

---

## Key Points to Remember

1. **Backend does NOT call Soft POS**
   - Mobile app calls Soft POS directly
   - Backend only handles confirmation

2. **SIGN1 is between mobile and Soft POS**
   - Mobile computes it before calling Soft POS
   - Backend validates it in confirmation request

3. **Backend validates SIGN1 for security**
   - Proves the mobile app made the request
   - Not for payment processing, but for authorization
   - Prevents spoofing of confirmation requests

4. **Similar to hardware TPE + Monetique**
   - TPE talks to card payment app directly
   - Backend gets confirmation after the fact
   - Soft POS works the same way, just via app-to-app IPC

5. **Database only stores config, not active transactions**
   - Terminal table: merchant config, device IMEI
   - PosSession table: session validation
   - Payment table: same as before (updated on confirmation)

---

## Flow Diagram (Final)

```
┌─────────────────────────────────────────────────────────────────┐
│                    CMI BILLS ECOSYSTEM                           │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  ┌──────────────────────────┐         ┌─────────────────────┐   │
│  │  CMI Bills Mobile App    │         │  Soft POS App       │   │
│  │  (TPE + Payment Logic)   │         │  (Card Processing)  │   │
│  │                          │         │                     │   │
│  │ ┌─ Merchant Config       │         │ ┌─ NFC Reader       │   │
│  │ ├─ Private Key (local)   │         │ └─ Card Handler     │   │
│  │ ├─ SIGN1 Computation     │         │                     │   │
│  │ └─ Payment Flow          │         │                     │   │
│  └──────────────────────────┘         └─────────────────────┘   │
│          │                                    ↑                  │
│          │  (3) SIGN1 + Payment Details      │                  │
│          ├────────────────────────────────────┤                  │
│          │  (4) Result (refTxSysPmt, etc)    │                  │
│          └────────────────────────────────────┘                  │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Backend (CMI Bills)                                      │  │
│  │                                                            │  │
│  │  POST /api/payment/initiate                              │  │
│  │  ├─ Input: billReference, amount, pdvCode               │  │
│  │  └─ Output: paymentReference                             │  │
│  │                                                            │  │
│  │  POST /api/payment/confirm                               │  │
│  │  ├─ Input: SIGN1 (validation), Soft POS result          │  │
│  │  ├─ Validate: signature, timestamp, session             │  │
│  │  ├─ Call: Fatourati SetConfirmation                      │  │
│  │  └─ Output: { success, status }                          │  │
│  │                                                            │  │
│  │  POST /api/billers/get-fatourati-billers                 │  │
│  │  ├─ Input: merchantCode, deviceSerial, sessionId         │  │
│  │  └─ Output: filtered billers list                        │  │
│  │                                                            │  │
│  └──────────────────────────────────────────────────────────┘  │
│          ↑                                                       │
│          │ (1) Initiate + (2) SIGN1 + (5) Confirm             │
│          │                                                       │
└──────────────────────────────────────────────────────────────────┘
```

**Flows:**
- (1) Mobile → Backend: Create payment
- (2) Mobile ↔ Soft POS: Process payment (with SIGN1)
- (3) Soft POS → Mobile: Result
- (4) Mobile → Backend: Confirm (with SIGN1 validation)
- (5) Backend → Fatourati: SetConfirmation
