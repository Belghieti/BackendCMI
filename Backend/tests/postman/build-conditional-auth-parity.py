#!/usr/bin/env python3
"""
Builds: conditional-auth-null-parity.postman_collection.json   (REQ-06 — one assertion set per use case)

WHAT IT PROVES
  Payment (/api/payment/extractive/impayes) and MerchantConfiguration (/api/merchantconfiguration/extractive/*)
  apply the SAME (PDV x mode) auth rule — the shared POSAuthClient AuthRequirementEvaluator:
      terminal leg = clientType baseline (always required on shipped rules)
      operator leg = User bit;  UNCONFIGURED (null) == Both  ->  operator required
  Effective states: 0 == 2 -> terminal only ; 1 == 3 == null -> terminal + operator.

HOW TO RUN (state is set by the DB script, the collection ASSERTS it)
  On the target env box:   etc/docker/set-auth-requirement.sh APPLY=1 VALUE=NULL   ->  newman ... --folder "1 · STATE = null"
                           etc/docker/set-auth-requirement.sh APPLY=1 VALUE=0      ->  newman ... --folder "2 · STATE = 0"
                           etc/docker/set-auth-requirement.sh APPLY=1 VALUE=1      ->  newman ... --folder "3 · STATE = 1"
  "0 · Setup" (softpos-login) and "4 · Cross-cutting" run in ANY state.
  The script also clears Payment's Redis resolver cache; MC reads the view live.

ENV (cmibills.postman_environment.json): gateway, operatorToken (Bearer of a logged-in operator; leave empty to
  skip the terminal+operator cases — they will report NOTE instead of failing).
COLLECTION VARS (defaults = .132 dev SoftPOS test device on PDV 1800000002 / merchant 789): edit for another env.
"""
import json, pathlib

OUT = pathlib.Path(__file__).with_name("conditional-auth-null-parity.postman_collection.json")

# ---------------------------------------------------------------------------------------------- helpers
def hdr(k, v): return {"key": k, "value": v, "type": "text"}

def terminal_headers(): return [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "{{sessionToken}}")]
def operator_header():  return [hdr("Authorization", "Bearer {{operatorToken}}")]
def json_header():      return [hdr("Content-Type", "application/json")]

IMPAYES_BODY = {
    "typeCanal": "{{typeCanal}}", "operatorCode": "{{operatorCode}}", "paymentMode": "{{fatouratiPaymentMode}}",
    "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}", "billCode": "{{billCode}}",
    "creancierVals": [], "pdvCode": "{{pdvCode}}",
}

def url(path, query=None):
    raw = "{{gateway}}" + path + (("?" + "&".join(f"{k}={v}" for k, v in query)) if query else "")
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.strip("/").split("/")]}
    if query: u["query"] = [{"key": k, "value": v} for k, v in query]
    return u

BILLERS_Q = [("PaymentMode", "{{fatouratiPaymentMode}}"), ("OperatorCode", "{{operatorCode}}"),
             ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}")]
BILLS_Q   = BILLERS_Q + [("BillerCode", "{{billerCode}}")]

def result_log(sent):
    return f"console.log('[RESULT] sent=[{sent}] -> HTTP ' + pm.response.code + '  ' + pm.info.requestName);"

def expect_401(name, sent, why):
    return [result_log(sent),
            f"pm.test('{name}: 401 — {why}', () => pm.response.to.have.status(401));"]

def expect_gate_passed(name, sent, why):
    # The GATE is what we test. Downstream Fatourati/test-data may answer 400; only 401 means the gate refused.
    return [result_log(sent),
            f"pm.test('{name}: gate passed (not 401) — {why}', () => pm.expect(pm.response.code).to.not.eql(401));",
            "if (pm.response.code !== 200) console.log('   note: non-200 after the gate = downstream/test-data, not auth: ' + pm.response.text().slice(0,160));"]

def needs_operator_skip():
    # When no operator token is configured, report a NOTE and skip the assertion instead of failing the run.
    return ["if (!pm.environment.get('operatorToken')) { pm.test('NOTE: set {{operatorToken}} to run terminal+operator cases', () => true); return; }"]

def req(name, method, u, headers, tests, body=None, pre=None, desc=""):
    item = {"name": name, "request": {"method": method, "header": headers, "url": u, "description": desc},
            "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}]}
    if body is not None:
        item["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                                   "options": {"raw": {"language": "json"}}}
    if pre:
        item["event"].insert(0, {"listen": "prerequest", "script": {"type": "text/javascript", "exec": pre}})
    return item

def folder(name, desc, items): return {"name": name, "description": desc, "item": items}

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
        desc="Body: serialNumber = the device code stored in Terminals.SerialNumber (ANDROID_ID in prod). Same session token shape as complete-auth."),
])

# ---------------------------------------------------------------------------------------------- per-state
def mc_billers(name, headers, tests, pre=None):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/billers", BILLERS_Q), headers, tests, pre=pre)
def mc_bills(name, headers, tests, pre=None):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/bills", BILLS_Q), headers, tests, pre=pre)
def pay_impayes(name, headers, tests, pre=None):
    return req(name, "POST", url("/api/payment/extractive/impayes"), headers + json_header(), tests, body=IMPAYES_BODY, pre=pre)

T, TO = "TERMINAL", "TERMINAL+OPERATOR"

state_null = folder("1 · STATE = null  (set-auth-requirement.sh APPLY=1 VALUE=NULL)",
    "Unconfigured ≡ Both: terminal-only must be refused by BOTH services (this was the MC fail-open bug); terminal+operator passes both.", [
    mc_billers ("MC billers · terminal-only → 401  [THE FIX]", terminal_headers(), expect_401("MC billers", T, "null ≡ Both, operator missing")),
    mc_bills   ("MC bills · terminal-only → 401",              terminal_headers(), expect_401("MC bills", T, "null ≡ Both, operator missing")),
    pay_impayes("Payment impayés · terminal-only → 401",       terminal_headers(), expect_401("Payment impayés", T, "null ≡ Both, operator missing")),
    mc_billers ("MC billers · terminal+operator → passes",     terminal_headers() + operator_header(), needs_operator_skip() + expect_gate_passed("MC billers", TO, "both legs present")),
    pay_impayes("Payment impayés · terminal+operator → passes",terminal_headers() + operator_header(), needs_operator_skip() + expect_gate_passed("Payment impayés", TO, "both legs present")),
])

state_0 = folder("2 · STATE = 0  (set-auth-requirement.sh APPLY=1 VALUE=0)",
    "Explicit None ≡ terminal only: terminal-only passes BOTH services (must-keep-working cases). Same expectations hold for VALUE=2.", [
    mc_billers ("MC billers · terminal-only → passes",   terminal_headers(), expect_gate_passed("MC billers", T, "0 = no operator on top")),
    mc_bills   ("MC bills · terminal-only → passes",     terminal_headers(), expect_gate_passed("MC bills", T, "0 = no operator on top")),
    pay_impayes("Payment impayés · terminal-only → passes", terminal_headers(), expect_gate_passed("Payment impayés", T, "0 = no operator on top")),
])

state_1 = folder("3 · STATE = 1  (set-auth-requirement.sh APPLY=1 VALUE=1)",
    "Explicit User ≡ Both: identical outcome to STATE = null on both services. Same expectations hold for VALUE=3.", [
    mc_billers ("MC billers · terminal-only → 401",            terminal_headers(), expect_401("MC billers", T, "User bit set, operator missing")),
    pay_impayes("Payment impayés · terminal-only → 401",       terminal_headers(), expect_401("Payment impayés", T, "User bit set, operator missing")),
    mc_billers ("MC billers · terminal+operator → passes",     terminal_headers() + operator_header(), needs_operator_skip() + expect_gate_passed("MC billers", TO, "both legs present")),
    pay_impayes("Payment impayés · terminal+operator → passes",terminal_headers() + operator_header(), needs_operator_skip() + expect_gate_passed("Payment impayés", TO, "both legs present")),
])

cross = folder("4 · Cross-cutting  (any state)",
    "Terminal baseline + fail-closed on presented-but-invalid credentials — independent of the configured value.", [
    mc_billers ("MC billers · anonymous → 401",           [],                 expect_401("MC billers", "ANON", "terminal baseline")),
    pay_impayes("Payment impayés · anonymous → 401",      [],                 expect_401("Payment impayés", "ANON", "terminal baseline")),
    mc_billers ("MC billers · operator-only (no terminal) → 401", operator_header(), needs_operator_skip() + expect_401("MC billers", "OPERATOR", "a Bearer alone never satisfies a TPE call")),
    pay_impayes("Payment impayés · operator-only (no terminal) → 401", operator_header(), needs_operator_skip() + expect_401("Payment impayés", "OPERATOR", "a Bearer alone never satisfies a TPE call")),
    mc_billers ("MC billers · garbage session token → 401", [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "not-a-real-token")],
                expect_401("MC billers", "TERMINAL(invalid)", "presented-but-invalid credential is fail-closed")),
])

collection = {
    "info": {
        "name": "CMIBills · Conditional Auth — null ≡ Both parity (Payment × MC)",
        "description": __doc__,
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [setup, state_null, state_0, state_1, cross],
    "variable": [
        {"key": "softposSerial",       "value": "bb71532fc918c31c",  "description": "device code (ANDROID_ID) = Terminals.SerialNumber of SoftPOS 18000003"},
        {"key": "terminalCode",        "value": "18000003",     "description": "8-digit terminal code (ExternalTerminalId); overwritten from login response"},
        {"key": "pdvCode",             "value": "1800000003",   "description": "PDV code; overwritten from login response"},
        {"key": "operatorCode",        "value": "789",          "description": "merchant/operator code owning the PDV"},
        {"key": "billerCode",          "value": "9999"},
        {"key": "billCode",            "value": "01"},
        {"key": "typeCanal",           "value": "9"},
        {"key": "fatouratiPaymentMode","value": "1"},
        {"key": "terminalId",          "value": "",             "description": "terminal GUID — set by Setup from the login response; fill manually if the response has no id"},
        {"key": "sessionToken",        "value": ""},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
n = sum(len(f["item"]) for f in collection["item"])
print(f"wrote {OUT.name}: {len(collection['item'])} folders, {n} requests")
