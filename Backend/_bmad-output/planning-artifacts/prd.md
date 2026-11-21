---
stepsCompleted:
  - step-01-init
  - step-02-discovery
  - advanced-elicitation-1-security-audit
  - advanced-elicitation-2-architecture-decisions
inputDocuments:
  - docs/index.md
  - docs/microservices-architecture.md
  - docs/service-dependencies.md
  - docs/docker-compose-analysis.md
projectType: brownfield
workflowType: prd
classification:
  projectType: api_backend
  domain: fintech
  complexity: high
  projectContext: brownfield
problems:
  - id: authorization-hardcoding
    title: "Conditional Authorization - Hardcoded Rules Block SoftPOS"
    context: "POSAuthorize and RequireDualAuth reject SoftPOS because authorization rules are hardcoded in attributes and can't vary by client type or PDV"
    securityConcerns: |
      - Hardcoded rules = predictable attack surface
      - No per-PDV policy enforcement = can't demonstrate compliance
      - SoftPOS rejection reveals client type = information leakage
  - id: terminal-validation-resilience
    title: "Resilience of Terminal Validation - Single Point of Failure"
    context: "Every POSAuthorize call hits POSAuth (which depends on Redis), causing platform-wide payment failure if POSAuth/Redis degrades"
    riskAssessment: |
      - DDoS vulnerability: Flood POSAuth → Redis exhaustion → all payments fail
      - No documented fallback = unpredictable system behavior
      - No local validation = 100% dependency on external service
---

# Product Requirements Document - CMIBills Payment Authorization & Resilience

**Author:** Ssi Ibrahime  
**Date:** 2026-04-29  
**Project:** CMIBills Backend Microservices  
**Scope:** Payment Authorization Architecture & Terminal Validation Resilience  
**Status:** In Discovery (Advanced Elicitation Complete)

---

## Executive Summary

This PRD addresses two critical, **blocking architectural issues** in the CMIBills Payment Service that prevent platform scaling and resilience:

### Problem 1: Hardcoded Authorization Rules
- **Impact:** SoftPOS and future client types cannot reuse Payment endpoints
- **Root Cause:** `[POSAuthorize]` and `[RequireDualAuth]` attributes hardcode rules in code
- **Scope:** Affects all services (Payment, POSAuth, AuthServer, Merchant Configuration)
- **Security Risk:** Hardcoded rules = predictable attack surface, information leakage

### Problem 2: Single-Point-of-Failure Terminal Validation
- **Impact:** Platform-wide payment failure if POSAuth or Redis degrades
- **Root Cause:** Every authorization call depends on POSAuth → Redis with no fallback
- **Scope:** All payment processing blocked when dependency fails
- **Resilience Risk:** DDoS vulnerability; system has no graceful degradation

---

## Solution Architecture

### Core Principle
**Data-Driven Authorization with Graceful Degradation**

Authorization rules are moved from code attributes → configurable per PDV/operator, with a 4-layer resilience strategy that degrades gracefully instead of failing the platform.

### Architectural Model: Hybrid Pragmatist (4-Layer Resilience)

```
Payment Request
  ↓
Layer 1: Local Signature Validation
├─ Algorithm-based (no service call)
├─ Cost: Minimal | Latency: <1ms | Risk: None
└─ Success rate: ~90% of requests
  ↓ [Valid]
Layer 2: Cache Layer (Primary)
├─ Merchant Configuration rules (60s TTL)
├─ Cached authorization decisions
├─ Cost: Moderate | Latency: <5ms | Hit rate: ~95%
└─ Fallback: Query online if miss
  ↓ [Cache hit]
Layer 3: Online Validation (Normal Path)
├─ POSAuth for terminal session validation
├─ Merchant Configuration service for PDV rules
├─ Cost: High | Latency: 10-50ms
└─ Success rate: 99.9% (normal conditions)
  ↓ [POSAuth unavailable]
Layer 4: Fallback (Explicit, Documented)
├─ AuthServer token introspection
├─ Validate against previous known state
├─ Cost: Moderate | Latency: 50-100ms
└─ Behavior: Explicit audit flag, not blind fail-open
  ↓ [All layers fail]
Rejection (Safe Failure)
└─ Logged with full context for forensics
```

### Per-PDV Authorization Configuration

**Stored:** Merchant Configuration Service (durable)  
**Cached:** Redis with 60s TTL (performance)  
**Format:**
```json
{
  "pdvId": "PDV-001",
  "operator": "merchant-abc",
  "clientTypes": {
    "ClassicPOS": { "requireDualAuth": true, "maxAmount": 10000 },
    "SoftPOS": { "requireDualAuth": false, "maxAmount": 5000 },
    "WebGateway": { "requireDualAuth": false, "maxAmount": 0 }
  },
  "fallbackPolicy": "introspection_with_audit",
  "cacheMaxAge": 60
}
```

### Security & Compliance Requirements (From Security Audit)

**Data-Driven Authorization:**
- ✅ Rules in database, not code (harder to reverse-engineer)
- ✅ Exportable policies for audit and compliance review
- ✅ Per-PDV rules enforced consistently

**Resilience Layers:**
- ✅ Local signature validation (offline capability)
- ✅ Cache with TTL (reduces dependency load)
- ✅ Explicit fallback behavior (no guessing)
- ✅ Circuit breaker on POSAuth (prevents cascading failure)

**Audit & Forensics:**
- ✅ Every authorization decision logged with context
- ✅ Fallback triggers flagged for analysis
- ✅ No fail-open; all rejections logged
- ✅ Audit trail supports compliance investigations

**Attack Prevention:**
- ✅ No information leakage in error codes (don't reveal auth strategy)
- ✅ Rate limiting on validation endpoints
- ✅ DDoS protection via local validation + cache
- ✅ No hardcoded rules to exploit

---

## Architectural Decision Records

| Aspect | Requirement | Decision | Rationale | Trade-offs |
|--------|-------------|----------|-----------|-----------|
| Authorization Model | Data-driven per PDV | Store in Merchant Config + cache | Flexible, auditable, not hardcoded | Consistency window: 60s TTL |
| Fallback Strategy | Graceful degradation | 4-layer: signature→cache→POSAuth→AuthServer | Resilient without fail-open | Complexity: 3 moving parts |
| Cache Layer | Performance + resilience | Redis 60s TTL on rules | 95% cache hit rate in steady state | Stale rules during TTL window |
| Audit Trail | Compliance requirement | Log every decision + fallback trigger | Forensics + audit readiness | Performance overhead: <1% |
| Single Points of Failure | Eliminate hardcoding | Move rules to data layer | POSAuth failure doesn't break platform | Requires Merchant Config service availability |
| Error Codes | Security requirement | Explicit fallback, no info leakage | DDoS prevention | Clients can't distinguish fallback state |

---

## Constraints & Scope

- **User Identity Authority:** AuthServer (unchanged, trusted)
- **Terminal Session Authority:** POSAuth (unchanged, trusted)
- **New:** PDV/Operator Authorization Authority: Merchant Configuration (data-driven)
- **Services Affected:** Payment, POSAuth, AuthServer, Merchant Configuration, Notification (event updates)
- **Backward Compatibility:** Must support existing ClassicPOS hardcoded rules during transition

---

*Document continues in next section...*

