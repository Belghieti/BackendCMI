#!/usr/bin/env python3
"""
Builds: fatourati-modeid-parity.postman_collection.json   (REQ-06 — one assertion set per use case)

WHAT IT PROVES (ADR-002 — one payment-method vocabulary, translated only at the wire)
  Payment (/api/payment/extractive/impayes) and MerchantConfiguration (/api/merchantconfiguration/extractive/*)
  take the TPE's INTERNAL payment-method code (1 card · 2 QR · 3 cash · 4 cheque), select the Fatourati MAC key
  by that internal code, and put Fatourati's own <modeID> (1 / 2 / 4) on the SOAP wire — through ONE shared mapper.
    - card / cash / cheque on impayés AND on billers / bills: never FATOURATI_SYSTEM_KEY_NOT_FOUND, never
      PAYMENT_UNSUPPORTED_PAYMENT_METHOD — the same internal-code key row serves both services
    - QR (2) on any Fatourati SOAP path: 400 PAYMENT_UNSUPPORTED_PAYMENT_METHOD (decision Q2, fail loud)
    - a code outside 1-4: 400 validation (the ^[1-4]$ contract rule), on both services

PRECONDITIONS on the target env
  FatouratiSystemKeys rows for the merchant that owns the PDV, in INTERNAL codes: (op, 9, "1"), (op, 9, "3"), (op, 9, "4").
  Both services deployed from a build carrying B3G.CMIBills.Shared >= 0.0.4.

LOG EVIDENCE (run on the box right after the collection)
  docker logs --since 15m <payment-container> 2>&1 | grep -oE '<modeID[^>]*>[^<]*' | sort | uniq -c
  docker logs --since 15m <mc-container>      2>&1 | grep -oE '<modeID[^>]*>[^<]*' | sort | uniq -c
  Expected on BOTH services: cash requests carry >2<, card >1<, cheque >4<; no empty <modeID></modeID>; one value per method.

ENV (cmibills.postman_environment.json): gateway, operatorToken (Bearer of a logged-in operator — needed when the PDV's
  auth requirement is null / 1 / 3 = terminal + operator; when empty those cases report NOTE and skip instead of failing).
COLLECTION VARS (defaults = .132 dev SoftPOS 18000003 on PDV 1800000003): edit for another env.
"""
import json, pathlib

OUT = pathlib.Path(__file__).with_name("fatourati-modeid-parity.postman_collection.json")

# ---------------------------------------------------------------------------------------------- helpers
def hdr(k, v): return {"key": k, "value": v, "type": "text"}

def terminal_headers(): return [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "{{sessionToken}}")]
def operator_header():  return [hdr("Authorization", "Bearer {{operatorToken}}")]
def json_header():      return [hdr("Content-Type", "application/json")]
def caller():           return terminal_headers() + operator_header()

def impayes_body(mode):
    return {
        "typeCanal": "{{typeCanal}}", "operatorCode": "{{operatorCode}}", "paymentMode": mode,
        "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}", "billCode": "{{billCode}}",
        "creancierVals": [], "pdvCode": "{{pdvCode}}",
    }

def url(path, query=None):
    raw = "{{gateway}}" + path + (("?" + "&".join(f"{k}={v}" for k, v in query)) if query else "")
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.strip("/").split("/")]}
    if query: u["query"] = [{"key": k, "value": v} for k, v in query]
    return u

def billers_q(mode): return [("PaymentMode", mode), ("OperatorCode", "{{operatorCode}}"),
                             ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}")]
def bills_q(mode):   return billers_q(mode) + [("BillerCode", "{{billerCode}}")]
def forms_q(mode):   return bills_q(mode) + [("BillCode", "{{billCode}}")]

def result_log(sent):
    return f"console.log('[RESULT] paymentMode=[{sent}] -> HTTP ' + pm.response.code + '  ' + pm.info.requestName);"

def needs_operator_skip():
    # Runs terminal-only when the PDV's auth requirement allows it (0 / 2). Only a 401 WITHOUT a configured
    # operator token is reported as a NOTE and skipped — the PDV requires an operator (null / 1 / 3).
    return ["if (pm.response.code === 401 && !pm.environment.get('operatorToken')) { pm.test('NOTE: 401 — this PDV requires an operator; set {{operatorToken}} to run this case', () => true); return; }"]

# Sent only when {{operatorToken}} is set: an empty "Authorization: Bearer" header would be presented-but-invalid.
DROP_EMPTY_BEARER = ["if (!pm.environment.get('operatorToken')) { pm.request.headers.remove('Authorization'); }"]

def expect_same_key_row(name, sent):
    # The BOUNDARY is what we test: the key store must answer (internal-code row) and the method must be accepted.
    # Downstream Fatourati / test data may still answer 400 (e.g. codeRetour 902) — that is not this change.
    return [result_log(sent),
            "const body = pm.response.text();",
            f"pm.test('{name}: auth gate passed (not 401)', () => pm.expect(pm.response.code).to.not.eql(401));",
            f"pm.test('{name}: key row found for the internal code (no FATOURATI_SYSTEM_KEY_NOT_FOUND)', () => pm.expect(body).to.not.include('FATOURATI_SYSTEM_KEY_NOT_FOUND'));",
            f"pm.test('{name}: method accepted at the boundary (no PAYMENT_UNSUPPORTED_PAYMENT_METHOD)', () => pm.expect(body).to.not.include('PAYMENT_UNSUPPORTED_PAYMENT_METHOD'));",
            "if (pm.response.code !== 200) console.log('   note: non-200 here = downstream Fatourati / test data (e.g. 902), not the modeID boundary: ' + body.slice(0,200));"]

def expect_unsupported(name, sent):
    # Payment (ABP envelope) and MC (F-54 envelope) both answer { error: { code } }; the Payment flatten path answers { code }.
    return [result_log(sent),
            f"pm.test('{name}: 400', () => pm.response.to.have.status(400));",
            "const j = pm.response.json();",
            "const code = (j.error && j.error.code) || j.code;",
            f"pm.test('{name}: code PAYMENT_UNSUPPORTED_PAYMENT_METHOD (fail loud, never an empty modeID)', () => pm.expect(code).to.eql('PAYMENT_UNSUPPORTED_PAYMENT_METHOD'));"]

def expect_validation_400(name, sent):
    return [result_log(sent),
            f"pm.test('{name}: 400 validation', () => pm.response.to.have.status(400));",
            f"pm.test('{name}: PaymentMode refused by the ^[1-4]$ contract rule', () => pm.expect(pm.response.text()).to.match(/paymentMode/i));",
            f"pm.test('{name}: never reached the key store', () => pm.expect(pm.response.text()).to.not.include('FATOURATI_SYSTEM_KEY_NOT_FOUND'));"]

def req(name, method, u, headers, tests, body=None, pre=None, desc=""):
    item = {"name": name, "request": {"method": method, "header": headers, "url": u, "description": desc},
            "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}]}
    if body is not None:
        item["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                                   "options": {"raw": {"language": "json"}}}
    if any(h["key"] == "Authorization" for h in headers):
        pre = (pre or []) + DROP_EMPTY_BEARER
    if pre:
        item["event"].insert(0, {"listen": "prerequest", "script": {"type": "text/javascript", "exec": pre}})
    return item

def folder(name, desc, items): return {"name": name, "description": desc, "item": items}

def pay_impayes(name, mode, tests):
    return req(name, "POST", url("/api/payment/extractive/impayes"), caller() + json_header(), needs_operator_skip() + tests, body=impayes_body(mode))
def mc_billers(name, mode, tests):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/billers", billers_q(mode)), caller(), needs_operator_skip() + tests)
def mc_bills(name, mode, tests):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/bills", bills_q(mode)), caller(), needs_operator_skip() + tests)
def mc_forms(name, mode, tests):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/forms", forms_q(mode)), caller(), needs_operator_skip() + tests)

# ---------------------------------------------------------------------------------------------- 0 · Setup
setup = folder("0 · Setup", "SoftPOS login → {{terminalId}} (X-Terminal-ID must be the terminal GUID) + {{sessionToken}}.", [
    req("softpos-login (terminal session)", "POST",
        url("/api/posauthentication/terminals/softpos-login"), json_header(),
        [
            "pm.test('softpos-login 200', () => pm.response.to.have.status(200));",
            "const j = pm.response.json();",
            "const tid = j.id || j.terminalId || j.terminalInternalId || pm.collectionVariables.get('terminalId');",
            "pm.test('session token returned', () => pm.expect(j.sessionToken).to.be.a('string').and.not.empty);",
            "pm.test('terminal GUID resolved (from response or {{terminalId}} var)', () => pm.expect(tid, 'set {{terminalId}} if the login response carries no id').to.be.a('string').and.not.empty);",
            "pm.collectionVariables.set('sessionToken', j.sessionToken);",
            "if (tid) pm.collectionVariables.set('terminalId', tid);",
            "if (j.terminalCode) pm.collectionVariables.set('terminalCode', j.terminalCode);",
            "if (j.pdvCode) pm.collectionVariables.set('pdvCode', j.pdvCode);",
            "console.log('[SETUP] terminalId=' + tid + ' terminalCode=' + j.terminalCode + ' pdvCode=' + j.pdvCode);",
        ],
        body={"serialNumber": "{{softposSerial}}", "terminalCode": "{{terminalCode}}"},
        desc="Body: serialNumber = the device code stored in Terminals.SerialNumber (ANDROID_ID in prod)."),
])

# ---------------------------------------------------------------------------------------------- 1 · same key row
CARD, QR, CASH, CHEQUE, OUT_OF_RANGE = "1", "2", "3", "4", "9"

same_row = folder("1 · Same key row on both services  (internal codes 1 / 3 / 4)",
    "The key is selected by the INTERNAL code on both services, so one FatouratiSystemKeys row per method serves impayés AND the "
    "catalogue. Before ADR-002 cash consulted as 3 (Payment override) and confirmed as 2 (Payment mapper), while MC forwarded 3 raw.", [
    pay_impayes("Payment impayés · card (1)",   CARD,   expect_same_key_row("impayés card",   CARD)),
    pay_impayes("Payment impayés · cash (3)",   CASH,   expect_same_key_row("impayés cash",   CASH)),
    pay_impayes("Payment impayés · cheque (4)", CHEQUE, expect_same_key_row("impayés cheque", CHEQUE)),
    mc_billers ("MC billers · card (1)",        CARD,   expect_same_key_row("MC billers card",   CARD)),
    mc_billers ("MC billers · cash (3)",        CASH,   expect_same_key_row("MC billers cash",   CASH)),
    mc_billers ("MC billers · cheque (4)",      CHEQUE, expect_same_key_row("MC billers cheque", CHEQUE)),
    mc_bills   ("MC bills · card (1)",          CARD,   expect_same_key_row("MC bills card",   CARD)),
    mc_bills   ("MC bills · cash (3)",          CASH,   expect_same_key_row("MC bills cash",   CASH)),
    mc_bills   ("MC bills · cheque (4)",        CHEQUE, expect_same_key_row("MC bills cheque", CHEQUE)),
])

# ---------------------------------------------------------------------------------------------- 2 · fail loud
fail_loud = folder("2 · Fail loud  (decision Q2 + the ^[1-4]$ contract rule)",
    "QR (2) never goes to the Fatourati SOAP API: 400 PAYMENT_UNSUPPORTED_PAYMENT_METHOD on both services. A code outside 1-4 is "
    "refused by DTO validation before anything is built. Neither case may ever reach the key store or the wire.", [
    pay_impayes("Payment impayés · QR (2) → 400 PAYMENT_UNSUPPORTED_PAYMENT_METHOD", QR,           expect_unsupported("impayés QR", QR)),
    mc_billers ("MC billers · QR (2) → 400 PAYMENT_UNSUPPORTED_PAYMENT_METHOD",      QR,           expect_unsupported("MC billers QR", QR)),
    mc_bills   ("MC bills · QR (2) → 400 PAYMENT_UNSUPPORTED_PAYMENT_METHOD",        QR,           expect_unsupported("MC bills QR", QR)),
    mc_forms   ("MC forms · QR (2) → 400 PAYMENT_UNSUPPORTED_PAYMENT_METHOD",        QR,           expect_unsupported("MC forms QR", QR)),
    pay_impayes("Payment impayés · 9 → 400 validation",                              OUT_OF_RANGE, expect_validation_400("impayés 9", OUT_OF_RANGE)),
    mc_billers ("MC billers · 9 → 400 validation",                                   OUT_OF_RANGE, expect_validation_400("MC billers 9", OUT_OF_RANGE)),
    mc_bills   ("MC bills · 9 → 400 validation",                                     OUT_OF_RANGE, expect_validation_400("MC bills 9", OUT_OF_RANGE)),
])

# ---------------------------------------------------------------------------------------------- collection
collection = {
    "info": {
        "name": "CMIBills · Fatourati modeID — one vocabulary, translated at the wire (Payment × MC)",
        "description": __doc__,
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [setup, same_row, fail_loud],
    "variable": [
        {"key": "softposSerial", "value": "bb71532fc918c31c", "description": "device code (ANDROID_ID) = Terminals.SerialNumber of SoftPOS 18000003"},
        {"key": "terminalCode",  "value": "18000003",         "description": "8-digit terminal code (ExternalTerminalId); overwritten from login response"},
        {"key": "pdvCode",       "value": "1800000003",       "description": "PDV code; overwritten from login response"},
        {"key": "operatorCode",  "value": "789",              "description": "deprecated body field, ignored by the server (operator is derived from the PDV)"},
        {"key": "billerCode",    "value": "9999"},
        {"key": "billCode",      "value": "01"},
        {"key": "typeCanal",     "value": "9"},
        {"key": "terminalId",    "value": "",                 "description": "terminal GUID — set by Setup from the login response; fill manually if the response has no id"},
        {"key": "sessionToken",  "value": ""},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
n = sum(len(f["item"]) for f in collection["item"])
print(f"wrote {OUT.name}: {len(collection['item'])} folders, {n} requests")
