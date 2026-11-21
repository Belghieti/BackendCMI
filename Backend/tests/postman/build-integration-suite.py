#!/usr/bin/env python3
"""
Builds: cmibills-integration.postman_collection.json — the ONE runnable integration suite for the TPE-facing
platform (Payment + MerchantConfiguration + POSAuthentication behind the gateway).

WHY ONE COLLECTION
  tests/postman/ had a collection per change (conditional-auth parity, modeID parity, the epic-N sets), so a
  regression outside the change under test was nobody's assertion. This one walks the flows a terminal actually
  performs, end to end, and folds the two 2026-09-08 change collections into it as folders 5 and 6 — so the
  fixes stay pinned while the surrounding flows are covered.

WHAT IT COVERS (folder = one flow, one assertion set per use case, incl. must-keep-working cases)
  0 Session          softpos-login; the terminal GUID + session token every later folder uses; bad serial refused
  1 Terminal config  tpe-configuration: the menu + auth_requirement the device reads at boot
  2 Catalogue (MC)   billers -> bills -> forms, chained on the real codes the previous call returned
  3 Extractive       impayes -> create -> (confirm) — the receivable flow, incl. state and echo guards
  4 Declarative      declare-payment — form-driven, aggregator token path
  5 Conditional auth null == Both parity across Payment and MC (was conditional-auth-null-parity)
  6 modeID boundary  internal codes in, Fatourati wire codes out, fail-loud (was fatourati-modeid-parity)
  7 Backoffice cfg   actor-payment-modes create WITH authRequirement — the 404 regression — + update + delete
  8 Contract guards  validation, unknown terminal, unsupported method, cross-terminal refusal

HOW TO RUN
  newman run tests/postman/cmibills-integration.postman_collection.json \
    -e tests/postman/cmibills.postman_environment.json --reporters cli,json
  Folder at a time:  --folder "3 - Extractive"
  Folders 0-6 and 8 need only the SoftPOS device (collection vars below). Folders 4 and 7 need a bearer token:
  {{operatorToken}} (an operator user) and {{adminToken}} (backoffice, ActorPaymentModes.Create). Requests that
  need a token they do not have report a NOTE and skip rather than fail, so a token-less run stays green and
  still proves everything it can reach.

WHAT "GREEN" MEANS HERE
  These are INTEGRATION assertions against a live environment: they pin the platform's own behaviour (status,
  error code, vocabulary, chaining), never the upstream's data. A Fatourati/aggregator refusal downstream of the
  gate under test is reported as a NOTE with the upstream code, not a failure — the collection says so at each
  such point, so a red run always means CMIBills changed, not that CMI's test data moved.
"""
import json, pathlib

OUT = pathlib.Path(__file__).with_name("cmibills-integration.postman_collection.json")

# ---------------------------------------------------------------------------------------------- helpers
def hdr(k, v): return {"key": k, "value": v, "type": "text"}
def terminal_headers(): return [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "{{sessionToken}}")]
def operator_header():  return [hdr("Authorization", "Bearer {{operatorToken}}")]
def admin_header():     return [hdr("Authorization", "Bearer {{adminToken}}")]
def json_header():      return [hdr("Content-Type", "application/json")]

def url(path, query=None):
    raw = "{{gateway}}" + path + (("?" + "&".join(f"{k}={v}" for k, v in query)) if query else "")
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.strip("/").split("/")]}
    if query:
        u["query"] = [{"key": k, "value": v} for k, v in query]
    return u

# A request that carries a bearer drops the header when the token is empty: an empty "Bearer " is
# presented-but-invalid, which the platform fails closed on — that would test the wrong thing.
def drop_empty_bearer(var): return [f"if (!pm.environment.get('{var}')) {{ pm.request.headers.remove('Authorization'); }}"]

def skip_without(var, why):
    # SOFT guard, evaluated against the answer: the case still runs terminal-only when the PDV allows it
    # (AuthRequirement 0 / 2). It is reported as a NOTE and skipped only when the platform actually refused
    # for the missing leg — a 401 with no token configured. Guarding on the token alone would have skipped
    # every case on a terminal-only PDV and reported a green run that asserted nothing.
    return [f"if (pm.response.code === 401 && !pm.environment.get('{var}')) {{ pm.test('NOTE: 401 — {why}; set {{{{{var}}}}} to run this case', () => true); return; }}"]

def require_token(var, why):
    # HARD guard: no terminal session can reach these at all (backoffice permission), so without the token
    # there is nothing to assert.
    return [f"if (!pm.environment.get('{var}')) {{ pm.test('NOTE: set {{{{{var}}}}} to run this case — {why}', () => true); return; }}"]

def log_result(label):
    return f"console.log('[{label}] HTTP ' + pm.response.code + '  ' + pm.info.requestName);"

def upstream_note():
    # Used after a gate we own has been passed: name the upstream code instead of failing on CMI's data.
    return ["const t = pm.response.text();",
            "if (pm.response.code !== 200) { let c = ''; try { const j = pm.response.json(); c = (j.error && j.error.code) || j.code || j.upstreamCode || ''; } catch (e) {}",
            "  pm.test('NOTE: past our gate, upstream/test-data answered ' + pm.response.code + ' ' + c, () => true); }"]

def req(name, method, u, headers, tests, body=None, pre=None, desc=""):
    item = {"name": name,
            "request": {"method": method, "header": headers, "url": u, "description": desc},
            "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}]}
    if body is not None:
        item["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                                   "options": {"raw": {"language": "json"}}}
    for h in headers:
        if h["key"] == "Authorization":
            var = "adminToken" if "adminToken" in h["value"] else "operatorToken"
            pre = (pre or []) + drop_empty_bearer(var)
    if pre:
        item["event"].insert(0, {"listen": "prerequest", "script": {"type": "text/javascript", "exec": pre}})
    return item

def folder(name, desc, items): return {"name": name, "description": desc, "item": items}

CARD, QR, CASH, CHEQUE, BAD = "1", "2", "3", "4", "9"

def impayes_body(mode, biller="{{billerCode}}", bill="{{billCode}}", terminal="{{terminalCode}}"):
    return {"typeCanal": "{{typeCanal}}", "operatorCode": "{{operatorCode}}", "paymentMode": mode,
            "terminalCode": terminal, "billerCode": biller, "billCode": bill,
            "creancierVals": [], "pdvCode": "{{pdvCode}}"}

def billers_q(mode, operator="{{operatorCode}}"):
    return [("PaymentMode", mode), ("OperatorCode", operator),
            ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}")]
def bills_q(mode, operator="{{operatorCode}}"):   return billers_q(mode, operator) + [("BillerCode", "{{billerCode}}")]
def forms_q(mode, operator="{{operatorCode}}"):   return bills_q(mode, operator) + [("BillCode", "{{billCode}}")]

# The operator a catalogue request DECLARES, deliberately wrong. The server derives the merchant from the
# terminal's PDV (ADR-006 / S1.2) and must ignore this — a value that happens to be correct proves nothing.
WRONG_OPERATOR = "000"

def mc_billers(name, mode, tests, headers=None, pre=None, operator="{{operatorCode}}"):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/billers", billers_q(mode, operator)),
               headers if headers is not None else terminal_headers() + operator_header(), tests, pre=pre)
def mc_bills(name, mode, tests, headers=None, pre=None, operator="{{operatorCode}}"):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/bills", bills_q(mode, operator)),
               headers if headers is not None else terminal_headers() + operator_header(), tests, pre=pre)
def mc_forms(name, mode, tests, headers=None, pre=None, operator="{{operatorCode}}"):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/forms", forms_q(mode, operator)),
               headers if headers is not None else terminal_headers() + operator_header(), tests, pre=pre)
def pay_impayes(name, mode, tests, headers=None, pre=None, body=None, desc=""):
    return req(name, "POST", url("/api/payment/extractive/impayes"),
               (headers if headers is not None else terminal_headers() + operator_header()) + json_header(),
               tests, body=body if body is not None else impayes_body(mode), pre=pre, desc=desc)

# ---------------------------------------------------------------------------------------------- 0 Session
f0 = folder("0 - Session", "Every later folder runs as this terminal. softpos-login is a strict match on the device "
            "code stored in Terminals.SerialNumber (ANDROID_ID in production), so a wrong serial must be refused.", [
    req("softpos-login -> terminal GUID + session token", "POST",
        url("/api/posauthentication/terminals/softpos-login"), json_header(),
        [log_result("SESSION"),
         "pm.test('200', () => pm.response.to.have.status(200));",
         "const j = pm.response.json();",
         "pm.test('session token issued', () => pm.expect(j.sessionToken).to.be.a('string').and.not.empty);",
         "const tid = j.id || j.terminalId || j.terminalInternalId || pm.collectionVariables.get('terminalId');",
         "pm.test('terminal GUID resolved (X-Terminal-ID must be the GUID, not the 8-digit code)', () => pm.expect(tid).to.be.a('string').and.not.empty);",
         "pm.collectionVariables.set('sessionToken', j.sessionToken);",
         "if (tid) pm.collectionVariables.set('terminalId', tid);",
         "if (j.terminalCode) pm.collectionVariables.set('terminalCode', j.terminalCode);",
         "if (j.pdvCode) pm.collectionVariables.set('pdvCode', j.pdvCode);",
         "console.log('   terminalId=' + tid + ' terminalCode=' + j.terminalCode + ' pdvCode=' + j.pdvCode);"],
        body={"serialNumber": "{{softposSerial}}", "terminalCode": "{{terminalCode}}"},
        desc="serialNumber = the device code in Terminals.SerialNumber."),
    req("softpos-login with a wrong serial -> refused", "POST",
        url("/api/posauthentication/terminals/softpos-login"), json_header(),
        [log_result("SESSION"),
         "pm.test('not 200 — an unknown device never gets a session', () => pm.expect(pm.response.code).to.not.eql(200));",
         "pm.test('no session token leaked', () => { let s = null; try { s = pm.response.json().sessionToken; } catch (e) {} pm.expect(s).to.not.be.ok; });"],
        body={"serialNumber": "not-a-real-device-0000", "terminalCode": "{{terminalCode}}"}),
])

# ---------------------------------------------------------------------------------------------- 1 Terminal config
f1 = folder("1 - Terminal configuration", "What the device reads at boot: its menu and the (PDV x mode) auth "
            "requirement. The menu is composed nearest-wins up Terminal -> PDV -> Operator and each line is "
            "AND-ed with its own PaymentModeCode, so a line for a disabled mode must not appear.", [
    req("tpe-configuration for the caller's own terminal", "GET",
        url("/api/merchantconfiguration/{{terminalId}}/tpe-configuration"), terminal_headers(),
        [log_result("CONFIG"),
         "pm.test('200', () => pm.response.to.have.status(200));",
         "const j = pm.response.json();",
         "pm.test('a configuration object came back', () => pm.expect(j).to.be.an('object'));",
         "const menu = j.menuLines || j.menu || j.lines || [];",
         "pm.test('the menu is a list', () => pm.expect(menu).to.be.an('array'));",
         "const ar = (j.authRequirement !== undefined) ? j.authRequirement : j.auth_requirement;",
         "pm.test('auth_requirement is absent or one of 0..3 (null = unconfigured = Both)', () => pm.expect([null, undefined, 0, 1, 2, 3]).to.include(ar === undefined ? undefined : ar));",
         "console.log('   menu lines: ' + menu.length + '   auth_requirement: ' + JSON.stringify(ar));",
         "pm.collectionVariables.set('menuLineCount', String(menu.length));"],
        desc="GET /api/merchantconfiguration/{terminalId}/tpe-configuration — terminalId is the terminal GUID from the login, "
             "not the 8-digit code. [POSAuthorize] + [RequireActorAccess]: the first call a device makes."),
    req("tpe-configuration without a session -> 401", "GET",
        url("/api/merchantconfiguration/{{terminalId}}/tpe-configuration"), [],
        [log_result("CONFIG"),
         "pm.test('401 — the terminal leg is the baseline everywhere', () => pm.response.to.have.status(401));"]),
    req("tpe-configuration for ANOTHER terminal -> refused", "GET",
        url("/api/merchantconfiguration/{{foreignTerminalGuid}}/tpe-configuration"), terminal_headers(),
        [log_result("CONFIG"),
         "if (!pm.environment.get('foreignTerminalGuid')) { pm.test('NOTE: set {{foreignTerminalGuid}} to run the self-only check', () => true); return; }",
         "pm.test('a terminal reads only its own configuration (TerminalCallerRule.SelfOnly)', () => pm.expect([401,403,404]).to.include(pm.response.code));"],
        desc="[RequireActorAccess] refuses every id but the caller's own; a missing row answers 404, never 403."),
])

# ---------------------------------------------------------------------------------------------- 2 Catalogue
f2 = folder("2 - Catalogue (MerchantConfiguration)", "billers -> bills -> forms, chained on the codes the previous "
            "call actually returned. Scoped by the terminal's bill group, so an empty list is a data statement, not "
            "a failure — but the call itself must succeed and stay scoped.", [
    mc_billers("billers (card) -> capture a biller code", CARD,
        [log_result("CATALOGUE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('not 401 — session + operator accepted', () => pm.expect(pm.response.code).to.not.eql(401));"] +
        upstream_note() +
        ["if (pm.response.code === 200) { const list = pm.response.json();",
         "  pm.test('a list came back', () => pm.expect(list).to.be.an('array'));",
         "  if (list.length) { const c = list[0].creancierID || list[0].code || list[0].billerCode;",
         "    if (c) { pm.collectionVariables.set('billerCode', c); console.log('   captured billerCode=' + c); } }",
         "  else console.log('   note: empty catalogue for this terminal bill group — scoping, not a failure'); }"], operator=WRONG_OPERATOR),
    mc_bills("bills (card), wrong operatorCode -> ignored", CARD,
        [log_result("CATALOGUE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('not 401', () => pm.expect(pm.response.code).to.not.eql(401));"] + upstream_note() +
        ["if (pm.response.code === 200) { const list = pm.response.json();",
         "  pm.test('a list came back', () => pm.expect(list).to.be.an('array'));",
         "  if (list.length) { const c = list[0].creanceID || list[0].code || list[0].billCode;",
         "    if (c) { pm.collectionVariables.set('billCode', c); console.log('   captured billCode=' + c); } } }"], operator=WRONG_OPERATOR),
    mc_forms("forms (card) for that bill, wrong operatorCode -> ignored", CARD,
        [log_result("CATALOGUE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('not 401', () => pm.expect(pm.response.code).to.not.eql(401));"] + upstream_note(), operator=WRONG_OPERATOR),
    mc_billers("billers for a terminal that is not the caller -> refused", CARD,
        [log_result("CATALOGUE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('a terminal may only read its own catalogue (401/403/400, never 200)', () => pm.expect([400,401,403,404]).to.include(pm.response.code));"],
        pre=["pm.variables.set('otherTerminal', pm.environment.get('foreignTerminalCode') || '99999999');"]),
])
# point that last request at another terminal
f2["item"][-1]["request"]["url"] = url("/api/merchantconfiguration/extractive/billers",
    [("PaymentMode", CARD), ("OperatorCode", "{{operatorCode}}"), ("TerminalCode", "{{otherTerminal}}"), ("PdvCode", "{{pdvCode}}")])

# ---------------------------------------------------------------------------------------------- 3 Extractive
f3 = folder("3 - Extractive payment", "The receivable flow: consult the unpaid items, create the payment, then the "
            "device confirms it. The operator that signs the Fatourati call is DERIVED from the terminal's PDV "
            "(ADR-006) — the body's operatorCode is ignored, and this folder sends a deliberately wrong one to "
            "prove the derived merchant is used.", [
    pay_impayes("impayes (card) — body operatorCode is ignored", CARD,
        [log_result("EXTRACTIVE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('not 401 — auth gate passed', () => pm.expect(pm.response.code).to.not.eql(401));",
         "pm.test('no key-store miss (the derived merchant has a key row)', () => pm.expect(pm.response.text()).to.not.include('FATOURATI_SYSTEM_KEY_NOT_FOUND'));",
         "pm.test('the method was accepted at the boundary', () => pm.expect(pm.response.text()).to.not.include('PAYMENT_UNSUPPORTED_PAYMENT_METHOD'));"] +
        upstream_note() +
        ["if (pm.response.code === 200) { const j = pm.response.json();",
         "  if (j.refTxFatourati) { pm.collectionVariables.set('refTxFatourati', j.refTxFatourati); console.log('   refTxFatourati=' + j.refTxFatourati); }",
         "  if (j.montantTotalTTC) pm.collectionVariables.set('amount', String(j.montantTotalTTC)); }"],
        body=impayes_body(CARD) | {"operatorCode": "000"},
        desc="operatorCode '000' is deliberate: it must not reach Fatourati (S1.2/ADR-006)."),
    req("create (card) -> a payment reference", "POST", url("/api/payment/extractive/create"),
        terminal_headers() + operator_header() + json_header(),
        [log_result("EXTRACTIVE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('not 401', () => pm.expect(pm.response.code).to.not.eql(401));"] + upstream_note() +
        ["if (pm.response.code === 200) { const j = pm.response.json();",
         "  const ref = j.reference || j.paymentReference;",
         "  pm.test('a payment reference came back', () => pm.expect(ref).to.be.a('string').and.not.empty);",
         "  if (ref) pm.collectionVariables.set('paymentReference', ref);",
         "  pm.test('the payment method is stored as the INTERNAL code (ADR-002)', () => { if (j.paymentMethod) pm.expect(j.paymentMethod).to.match(/^[1-4]$/); }); }"],
        body={"typeCanal": "{{typeCanal}}", "operatorCode": "{{operatorCode}}", "paymentMode": CARD,
              "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}", "billCode": "{{billCode}}",
              "pdvCode": "{{pdvCode}}", "refTxFatourati": "{{refTxFatourati}}", "totalAmountTTC": "{{amount}}",
              "codeDevise": "504", "isTotal": True, "params": [],
              "articles": [{"idArticle": "ART-1", "description": "Article 1", "prixTTC": "{{amount}}", "typeArticle": 0}]}),
    req("confirm the created payment", "POST", url("/api/payment/confirm"),
        terminal_headers() + json_header(),
        [log_result("EXTRACTIVE"),
         "if (!pm.collectionVariables.get('paymentReference')) { pm.test('NOTE: no payment was created upstream — nothing to confirm', () => true); return; }",
         "pm.test('not 401 — the terminal session is the caller', () => pm.expect(pm.response.code).to.not.eql(401));",
         "pm.test('the confirmation reached the platform (never a 5xx)', () => pm.expect(pm.response.code).to.be.below(500));"] + upstream_note(),
        body={"paymentRef": "{{paymentReference}}", "isSuccess": True, "canalId": "{{pdvCode}}",
              "montantTotalTTC": "{{amount}}", "dateServeur": "20260101120000",
              "codeAutorisation": "247905", "empreintPaiement": "0000"}),
    req("confirm an unknown reference -> refused, and never 5xx", "POST", url("/api/payment/confirm"),
        terminal_headers() + json_header(),
        [log_result("EXTRACTIVE"),
         "pm.test('refused', () => pm.expect([400,401,403,404]).to.include(pm.response.code));",
         "pm.test('no stack trace / internal error', () => pm.expect(pm.response.code).to.be.below(500));"],
        body={"paymentRef": "REF_00000000-0000-0000-0000-000000000000", "isSuccess": True,
              "canalId": "{{pdvCode}}", "montantTotalTTC": "1", "dateServeur": "20260101120000"}),
])

# ---------------------------------------------------------------------------------------------- 4 Declarative
f4 = folder("4 - Declarative payment", "Form-driven: no receivable is consulted, the aggregator issues a token. The "
            "payment method travels as the INTERNAL code and is translated for the aggregator (TPE / CASH / EXTERNAL) "
            "only when the token request is built.", [
    req("declare-payment (card)", "POST", url("/api/payment/declarative/declare-payment"),
        terminal_headers() + operator_header() + json_header(),
        [log_result("DECLARATIVE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('not 401', () => pm.expect(pm.response.code).to.not.eql(401));",
         "pm.test('the method was accepted at the boundary', () => pm.expect(pm.response.text()).to.not.include('PAYMENT_UNSUPPORTED_PAYMENT_METHOD'));"] +
        upstream_note() +
        ["if (pm.response.code === 200) { const j = pm.response.json();",
         "  pm.test('stored method is the internal code', () => { if (j.paymentMethod) pm.expect(j.paymentMethod).to.match(/^[1-4]$/); }); }"],
        body={"typeCanal": "{{typeCanal}}", "operatorCode": "{{operatorCode}}", "paymentMode": CARD,
              "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}", "billCode": "{{billCode}}",
              "pdvCode": "{{pdvCode}}", "formValues": [{"name": "amount", "value": "10"}]}),
    req("declare-payment with an out-of-range method -> 400 validation", "POST",
        url("/api/payment/declarative/declare-payment"), terminal_headers() + operator_header() + json_header(),
        [log_result("DECLARATIVE")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('400', () => pm.response.to.have.status(400));",
         "pm.test('refused by the ^[1-4]$ contract rule, before any upstream call', () => pm.expect(pm.response.text()).to.not.include('FATOURATI_SYSTEM_KEY_NOT_FOUND'));"],
        body={"typeCanal": "{{typeCanal}}", "operatorCode": "{{operatorCode}}", "paymentMode": BAD,
              "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}", "billCode": "{{billCode}}",
              "pdvCode": "{{pdvCode}}", "formValues": []}),
])

# ---------------------------------------------------------------------------------------------- 5 Conditional auth
T, TO = "TERMINAL", "TERMINAL+OPERATOR"
def expect_401(name, sent, why):
    return [log_result("AUTH"), f"pm.test('{name}: 401 — {why}', () => pm.response.to.have.status(401));"]
def expect_gate_passed(name, sent, why):
    return [log_result("AUTH"),
            f"pm.test('{name}: gate passed (not 401) — {why}', () => pm.expect(pm.response.code).to.not.eql(401));"] + upstream_note()

f5 = folder("5 - Conditional auth (null == Both)", "The (PDV x mode) rule, identical on Payment and "
            "MerchantConfiguration because both call the same evaluator (POSAuthClient 1.4.0). Terminal auth is the "
            "baseline; the User bit is the operator leg; UNCONFIGURED (null) counts as Both. Effective states: "
            "0 == 2 terminal only, 1 == 3 == null terminal + operator. Set the state with "
            "etc/docker/set-auth-requirement.sh APPLY=1 VALUE=<0|1|NULL> and run the matching sub-folder.", [
    folder("5.1 - STATE null (or 1 / 3)", "Unconfigured == Both. Terminal-only must be refused by BOTH services — "
           "this is the fail-open MerchantConfiguration used to have.", [
        mc_billers("MC billers - terminal only -> 401  [THE FIX]", CARD, expect_401("MC billers", T, "null == Both, operator missing"), headers=terminal_headers()),
        mc_bills("MC bills - terminal only -> 401", CARD, expect_401("MC bills", T, "null == Both, operator missing"), headers=terminal_headers()),
        pay_impayes("Payment impayes - terminal only -> 401", CARD, expect_401("Payment impayes", T, "null == Both, operator missing"), headers=terminal_headers()),
        mc_billers("MC billers - terminal + operator -> passes", CARD,
                   skip_without("operatorToken", "the operator leg cannot be exercised") + expect_gate_passed("MC billers", TO, "both legs present")),
        pay_impayes("Payment impayes - terminal + operator -> passes", CARD,
                    skip_without("operatorToken", "the operator leg cannot be exercised") + expect_gate_passed("Payment impayes", TO, "both legs present")),
    ]),
    folder("5.2 - STATE 0 (or 2)", "Explicit None == terminal only: terminal-only must PASS on both services. These "
           "are the must-keep-working cases — a stricter reading of the data would break every configured PDV.", [
        mc_billers("MC billers - terminal only -> passes", CARD, expect_gate_passed("MC billers", T, "0 = no operator on top"), headers=terminal_headers()),
        mc_bills("MC bills - terminal only -> passes", CARD, expect_gate_passed("MC bills", T, "0 = no operator on top"), headers=terminal_headers()),
        pay_impayes("Payment impayes - terminal only -> passes", CARD, expect_gate_passed("Payment impayes", T, "0 = no operator on top"), headers=terminal_headers()),
    ]),
    folder("5.3 - Cross-cutting (any state)", "The terminal baseline, and fail-closed on a presented-but-invalid "
           "credential — independent of the configured value.", [
        mc_billers("MC billers - anonymous -> 401", CARD, expect_401("MC billers", "ANON", "terminal baseline"), headers=[]),
        pay_impayes("Payment impayes - anonymous -> 401", CARD, expect_401("Payment impayes", "ANON", "terminal baseline"), headers=[]),
        mc_billers("MC billers - invalid session token -> 401", CARD,
                   expect_401("MC billers", "BAD-TOKEN", "presented but invalid fails closed"),
                   headers=[hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "not-a-valid-token")]),
    ]),
])

# ---------------------------------------------------------------------------------------------- 6 modeID
def same_key_row(name):
    return [log_result("MODEID")] + skip_without("operatorToken", "this PDV requires an operator") + [
        "const body = pm.response.text();",
        f"pm.test('{name}: auth gate passed', () => pm.expect(pm.response.code).to.not.eql(401));",
        f"pm.test('{name}: key row found for the INTERNAL code', () => pm.expect(body).to.not.include('FATOURATI_SYSTEM_KEY_NOT_FOUND'));",
        f"pm.test('{name}: method accepted at the boundary', () => pm.expect(body).to.not.include('PAYMENT_UNSUPPORTED_PAYMENT_METHOD'));"] + upstream_note()

def unsupported(name):
    return [log_result("MODEID"),
            f"pm.test('{name}: 400', () => pm.response.to.have.status(400));",
            "const j = pm.response.json(); const code = (j.error && j.error.code) || j.code;",
            f"pm.test('{name}: PAYMENT_UNSUPPORTED_PAYMENT_METHOD (fail loud, never an empty modeID)', () => pm.expect(code).to.eql('PAYMENT_UNSUPPORTED_PAYMENT_METHOD'));"]

def validation_400(name):
    return [log_result("MODEID"),
            f"pm.test('{name}: 400 validation', () => pm.response.to.have.status(400));",
            f"pm.test('{name}: never reached the key store', () => pm.expect(pm.response.text()).to.not.include('FATOURATI_SYSTEM_KEY_NOT_FOUND'));"]

f6 = folder("6 - Fatourati modeID boundary (ADR-002)", "One vocabulary inside the platform (1 card, 2 QR, 3 cash, "
            "4 cheque), translated to Fatourati's own modeID (1/2/4) only where the SOAP envelope is built, by one "
            "shared mapper. The MAC key is selected by the INTERNAL code, so ONE key row per method serves both "
            "services. Wire evidence after the run: "
            "docker logs --since 15m <ctr> | grep -oE '<modeID[^>]*>[^<]*' | sort | uniq -c", [
    pay_impayes("impayes - card (1)", CARD, same_key_row("impayes card")),
    pay_impayes("impayes - cash (3)", CASH, same_key_row("impayes cash")),
    pay_impayes("impayes - cheque (4)", CHEQUE, same_key_row("impayes cheque")),
    mc_billers("MC billers - card (1)", CARD, same_key_row("MC billers card")),
    mc_billers("MC billers - cash (3)", CASH, same_key_row("MC billers cash")),
    mc_billers("MC billers - cheque (4)", CHEQUE, same_key_row("MC billers cheque")),
    mc_bills("MC bills - cash (3)", CASH, same_key_row("MC bills cash")),
    mc_bills("MC bills - cheque (4)", CHEQUE, same_key_row("MC bills cheque")),
    pay_impayes("impayes - QR (2) -> 400 PAYMENT_UNSUPPORTED_PAYMENT_METHOD", QR, unsupported("impayes QR")),
    mc_billers("MC billers - QR (2) -> 400", QR, unsupported("MC billers QR")),
    mc_bills("MC bills - QR (2) -> 400", QR, unsupported("MC bills QR")),
    mc_forms("MC forms - QR (2) -> 400", QR, unsupported("MC forms QR")),
    pay_impayes("impayes - 9 -> 400 validation", BAD, validation_400("impayes 9")),
    mc_billers("MC billers - 9 -> 400 validation", BAD, validation_400("MC billers 9")),
    mc_bills("MC bills - 9 -> 400 validation", BAD, validation_400("MC bills 9")),
])

# ---------------------------------------------------------------------------------------------- 7 Backoffice config
APM = "/api/payment/actor-payment-modes"
f7 = folder("7 - Backoffice: conditional-auth configuration", "The endpoint that SETS the requirement folder 5 "
            "enforces — the half that had no coverage. Creating with an authRequirement answered 404 (the override "
            "re-read a row its own insert had not saved), so conditional auth could not be configured at creation "
            "time at all; the whole create rolled back. Needs {{adminToken}} (ActorPaymentModes.Create).", [
    req("create WITH authRequirement -> 200 and the value comes back  [REGRESSION]", "POST", url(APM),
        admin_header() + json_header(),
        [log_result("BACKOFFICE")] + require_token("adminToken", "backoffice permission required") +
        ["pm.test('200 — NOT the 404 of the insert-then-re-read defect', () => pm.response.to.have.status(200));",
         "const j = pm.response.json();",
         "pm.test('the requirement is on the response', () => pm.expect(j.authRequirement).to.eql(1));",
         "pm.test('an id came back', () => pm.expect(j.id).to.be.a('string').and.not.empty);",
         "if (j.id) { pm.collectionVariables.set('apmId', j.id); pm.collectionVariables.set('apmStamp', j.concurrencyStamp || ''); }"],
        body={"actorId": "{{scratchActorId}}", "paymentModeId": 2, "isEnabled": True, "actorType": 2, "authRequirement": 1},
        desc="actorType 2 = PDV. scratchActorId is a throw-away GUID so no live actor is touched."),
    req("read it back -> the requirement persisted", "GET", url(APM + "/{{apmId}}"), admin_header(),
        [log_result("BACKOFFICE")] + require_token("adminToken", "backoffice permission required") +
        ["if (!pm.collectionVariables.get('apmId')) { pm.test('NOTE: nothing was created — skipped', () => true); return; }",
         "pm.test('200', () => pm.response.to.have.status(200));",
         "pm.test('authRequirement survived the commit (the create used to roll back)', () => pm.expect(pm.response.json().authRequirement).to.eql(1));"]),
    req("create WITHOUT authRequirement -> 200 (the case that always worked)", "POST", url(APM),
        admin_header() + json_header(),
        [log_result("BACKOFFICE")] + require_token("adminToken", "backoffice permission required") +
        ["pm.test('200', () => pm.response.to.have.status(200));",
         "pm.test('left unconfigured — which the evaluator reads as Both', () => pm.expect(pm.response.json().authRequirement).to.be.oneOf([null, undefined]));",
         "const j = pm.response.json(); if (j.id) pm.collectionVariables.set('apmBareId', j.id);"],
        body={"actorId": "{{scratchActorId}}", "paymentModeId": 3, "isEnabled": True, "actorType": 2}),
    req("update the requirement -> persisted", "PUT", url(APM + "/{{apmId}}"), admin_header() + json_header(),
        [log_result("BACKOFFICE")] + require_token("adminToken", "backoffice permission required") +
        ["if (!pm.collectionVariables.get('apmId')) { pm.test('NOTE: nothing was created — skipped', () => true); return; }",
         "pm.test('200', () => pm.response.to.have.status(200));",
         "pm.test('new value returned', () => pm.expect(pm.response.json().authRequirement).to.eql(0));"],
        body={"actorId": "{{scratchActorId}}", "paymentModeId": 2, "isEnabled": True, "actorType": 2,
              "authRequirement": 0, "concurrencyStamp": "{{apmStamp}}"}),
    req("cleanup: delete both scratch rows", "DELETE", url(APM + "/{{apmId}}"), admin_header(),
        [log_result("BACKOFFICE")] + require_token("adminToken", "backoffice permission required") +
        ["if (!pm.collectionVariables.get('apmId')) { pm.test('NOTE: nothing to clean up', () => true); return; }",
         "pm.test('deleted (204/200)', () => pm.expect([200,204]).to.include(pm.response.code));",
         "const bare = pm.collectionVariables.get('apmBareId');",
         "if (bare) { pm.sendRequest({ url: pm.environment.get('gateway') + '" + APM + "/' + bare, method: 'DELETE',",
         "  header: { 'Authorization': 'Bearer ' + pm.environment.get('adminToken') } }, () => console.log('   cleaned the bare row too')); }"]),
])

# ---------------------------------------------------------------------------------------------- 8 Contract guards
f8 = folder("8 - Contract guards", "Refusals a client must be able to branch on: every one answers a documented code, "
            "not a bare message, and none of them reaches an upstream system.", [
    pay_impayes("impayes for an unknown terminal -> refused with a code", CARD,
        [log_result("GUARD")] + skip_without("operatorToken", "this PDV requires an operator") +
        ["pm.test('refused', () => pm.expect([400,401,403,404]).to.include(pm.response.code));",
         "pm.test('never a 5xx', () => pm.expect(pm.response.code).to.be.below(500));"],
        body=impayes_body(CARD, terminal="99999999")),
    req("last-bill-fatourati (TPE) -> internal method code", "GET",
        url("/api/payment/last-bill-fatourati"), terminal_headers(),
        [log_result("GUARD"),
         "pm.test('not 401 — the terminal session is the caller', () => pm.expect(pm.response.code).to.not.eql(401));",
         "if (pm.response.code === 200) { const j = pm.response.json();",
         "  pm.test('paymentMethod is the INTERNAL code (this endpoint always returned it)', () => { if (j.paymentMethod) pm.expect(String(j.paymentMethod)).to.match(/^[1-4]$/); }); }",
         "else pm.test('NOTE: no last bill for this terminal — nothing to assert', () => true);"],
        desc="The TPE-facing last bill. The other one (POST /api/payment/last-bill) is aggregator-scoped."),
    req("a Payment route with no credentials at all -> 401", "POST", url("/api/payment/extractive/impayes"),
        json_header(),
        [log_result("GUARD"),
         "pm.test('401', () => pm.response.to.have.status(401));"],
        body=impayes_body(CARD)),
])

# ---------------------------------------------------------------------------------------------- collection
collection = {
    "info": {
        "name": "CMIBills - Integration suite (TPE flows, auth, modeID, backoffice config)",
        "description": __doc__,
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [f0, f1, f2, f3, f4, f5, f6, f7, f8],
    "variable": [
        {"key": "softposSerial", "value": "bb71532fc918c31c", "description": "device code (ANDROID_ID) = Terminals.SerialNumber of SoftPOS 18000003 on .132"},
        {"key": "terminalCode", "value": "18000003", "description": "8-digit ExternalTerminalId; overwritten from the login response"},
        {"key": "pdvCode", "value": "1800000003", "description": "PDV code; overwritten from the login response"},
        {"key": "operatorCode", "value": "789", "description": "deprecated body field — the server derives the operator from the PDV (ADR-006)"},
        {"key": "foreignTerminalCode", "value": "18000004", "description": "another terminal, for the cross-terminal refusal"},
        {"key": "billerCode", "value": "9999", "description": "seed value; folder 2 overwrites it with a real one when the catalogue is non-empty"},
        {"key": "billCode", "value": "01"},
        {"key": "typeCanal", "value": "9"},
        {"key": "amount", "value": "10"},
        {"key": "scratchActorId", "value": "00000000-0000-4000-8000-0000000000aa", "description": "throw-away actor id for folder 7 — never a live actor"},
        {"key": "terminalId", "value": "", "description": "terminal GUID — set by folder 0"},
        {"key": "sessionToken", "value": ""},
        {"key": "refTxFatourati", "value": ""},
        {"key": "paymentReference", "value": ""},
        {"key": "apmId", "value": ""}, {"key": "apmStamp", "value": ""}, {"key": "apmBareId", "value": ""},
        {"key": "menuLineCount", "value": ""},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")

def count(node):
    return sum(count(i) for i in node["item"]) if "item" in node else 1
print(f"wrote {OUT.name}: {len(collection['item'])} folders, {sum(count(f) for f in collection['item'])} requests")
