#!/usr/bin/env python3
"""
Builds: cmibills-error-contract.postman_collection.json   (REQ-06 — one assertion set per use case)

WHAT IT PROVES (change 2026-09-09-error-contract-audit)
  Every refusal names itself. The collection asserts the CODE of a refusal, not only its status,
  because the status was never the thing that was missing.

  The four properties below are asserted on EVERY response in the collection, by a collection-level
  test script, so they hold for requests added later too. They need no particular data, which is the
  point: they are true of a correct deployment and false of the one that produced the incident.

    R1  a refusal carries a non-null, non-empty code
    R2  no response body contains a stringified RpcException  (`Status(StatusCode=`)
    R3  no response body contains a doubly-encoded error envelope  (`\\"Code\\":`)
    R4  F-19 holds: no stack frame, no connection string, no "Il n'y a pas d'entité … avec id ="

  R2 and R3 are the exact shape CMI's client logged on 2026-09-09:
      {"error":{"code":null,"message":"Status(StatusCode=\\"Internal\\", Detail=\\"{\\"Code\\":null, …
  If either fires, the gRPC hop is re-wrapping instead of translating and the change has regressed.

  Then the per-folder cases:
    1  a refusal whose row does not exist answers a NotFound-shaped code, never Internal
    2  a malformed identifier is told apart from an absent one
    3  the PDV-owner chain — the incident — answers 400 PAYMENT_PDV_OWNER_NOT_RESOLVED, not 500
    4  contract guards: unmapped codes do not silently answer 403

PRECONDITIONS on the target env
  Payment + MerchantConfiguration + POSAuthentication + Notification all deployed from a build
  carrying this change. A mixed deploy is safe (the trailer is additive both ways) but folder 3
  needs the MerchantConfiguration side new, or the peer still answers Internal.

ENV (cmibills.postman_environment.json): gateway. operatorToken only for the authenticated cases —
  where it is empty those report NOTE and skip rather than fail.
COLLECTION VARS (defaults = .132 dev SoftPOS 18000003 on PDV 1800000003): edit for another env.
"""
import json
import pathlib

OUT = pathlib.Path(__file__).with_name("cmibills-error-contract.postman_collection.json")


# ---------------------------------------------------------------------------------------- helpers
def hdr(k, v):
    return {"key": k, "value": v, "type": "text"}


def terminal_headers():
    return [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "{{sessionToken}}")]


def operator_header():
    return [hdr("Authorization", "Bearer {{operatorToken}}")]


def json_header():
    return [hdr("Content-Type", "application/json")]


def caller():
    return terminal_headers() + operator_header()


def url(path, query=None):
    raw = "{{gateway}}" + path + (("?" + "&".join(f"{k}={v}" for k, v in query)) if query else "")
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.strip("/").split("/")]}
    if query:
        u["query"] = [{"key": k, "value": v} for k, v in query]
    return u


DROP_EMPTY_BEARER = [
    "if (!pm.environment.get('operatorToken')) { pm.request.headers.remove('Authorization'); }"
]

SKIP_IF_NO_OPERATOR = [
    "if (pm.response.code === 401 && !pm.environment.get('operatorToken')) {",
    "  pm.test('NOTE: 401 — this PDV requires an operator; set {{operatorToken}} to run this case',"
    " () => true); return; }",
]


def req(name, method, u, headers, tests, body=None, pre=None, desc=""):
    item = {
        "name": name,
        "request": {"method": method, "header": headers, "url": u, "description": desc},
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}],
    }
    if body is not None:
        item["request"]["body"] = {
            "mode": "raw",
            "raw": json.dumps(body, indent=2),
            "options": {"raw": {"language": "json"}},
        }
    if any(h["key"] == "Authorization" for h in headers):
        pre = (pre or []) + DROP_EMPTY_BEARER
    if pre:
        item["event"].insert(0, {"listen": "prerequest",
                                 "script": {"type": "text/javascript", "exec": pre}})
    return item


def folder(name, desc, items):
    return {"name": name, "description": desc, "item": items}


# ------------------------------------------------------------------- R1-R4, asserted on everything
# Runs after every request in the collection. Written defensively: a non-JSON body (an HTML error
# page from the gateway, an empty 204) must not throw here and turn a real result into a script
# error, so every read is guarded.
COLLECTION_TESTS = [
    "const body = pm.response.text() || '';",
    "const status = pm.response.code;",
    "let j = null; try { j = pm.response.json(); } catch (e) { j = null; }",
    "",
    "// R2 — the exact shape CMI's client logged: an RpcException stringified into a message.",
    "pm.test('R2 no stringified RpcException in the body', function () {",
    "    pm.expect(body).to.not.include('Status(StatusCode=');",
    "    pm.expect(body).to.not.include('RpcException');",
    "});",
    "",
    "// R3 — an error envelope serialized INTO another error envelope.",
    "pm.test('R3 no doubly-encoded error envelope', function () {",
    "    pm.expect(body).to.not.include('\\\\\"Code\\\\\":');",
    "    pm.expect(body).to.not.include('\\\\\"Message\\\\\":');",
    "});",
    "",
    "// R4 — F-19 must not have regressed while adding codes.",
    "pm.test('R4 no internals leaked to the client', function () {",
    "    pm.expect(body).to.not.include('   at ');",
    "    pm.expect(body).to.not.match(/Password=|User Id=|Data Source=/i);",
    "    pm.expect(body).to.not.match(/Il n'y a pas d'entit/i);",
    "    pm.expect(body).to.not.include('An internal error occurred during your request!');",
    "});",
    "",
    "// R1 — a refusal names itself. 401 from the auth layer is excluded: it is answered before any",
    "// business code exists, and it is not what this change is about.",
    "if (status >= 400 && status !== 401 && j) {",
    "    const code = (j.error && j.error.code) || j.code || null;",
    "    pm.test('R1 refusal carries a code (HTTP ' + status + ')', function () {",
    "        pm.expect(code, 'code was null — this is the defect this change removes').to.not.be.null;",
    "        pm.expect(String(code || '')).to.not.eql('');",
    "    });",
    "    console.log('[CODE] HTTP ' + status + '  ' + code + '   ' + pm.info.requestName);",
    "} else {",
    "    console.log('[RESULT] HTTP ' + status + '   ' + pm.info.requestName);",
    "}",
]


# --------------------------------------------------------------------------------- 0 · Setup
setup = folder(
    "0 · Setup",
    "SoftPOS login → {{terminalId}} (X-Terminal-ID must be the terminal GUID) + {{sessionToken}}. "
    "If this fails, every folder below reports 401 and skips; fix the terminal row first "
    "(etc/docker/inspect-terminals.sh).",
    [
        req("softpos-login (terminal session)", "POST",
            url("/api/posauthentication/terminals/softpos-login"), json_header(),
            [
                "pm.test('softpos-login 200', () => pm.response.to.have.status(200));",
                "const j = pm.response.json();",
                "const tid = j.id || j.terminalId || j.terminalInternalId"
                " || pm.collectionVariables.get('terminalId');",
                "pm.test('session token returned',"
                " () => pm.expect(j.sessionToken).to.be.a('string').and.not.empty);",
                "pm.collectionVariables.set('sessionToken', j.sessionToken);",
                "if (tid) pm.collectionVariables.set('terminalId', tid);",
                "if (j.terminalCode) pm.collectionVariables.set('terminalCode', j.terminalCode);",
                "if (j.pdvCode) pm.collectionVariables.set('pdvCode', j.pdvCode);",
            ],
            body={"serialNumber": "{{softposSerial}}", "terminalCode": "{{terminalCode}}"},
            desc="serialNumber = the device code in Terminals.SerialNumber (ANDROID_ID in prod)."),
    ])


# ------------------------------------------------- 1 · a missing row is NotFound-shaped, not Internal
def proxies_fatourati(name):
    # The extractive billers/bills routes PROXY Fatourati and answer 200 with the full list; they do
    # not filter by a code and cannot produce a "row does not exist" refusal. Measured on .132,
    # 2026-09-11 — the original premise here was wrong. Kept as a request because the four
    # collection-level invariants (R1-R4) still run on the response, and those are the regression
    # guard that matters: a 200 must not contain a stringified RpcException either.
    return SKIP_IF_NO_OPERATOR + [
        f"pm.test('{name}: answers without a server fault',"
        " () => pm.expect(pm.response.code).to.be.below(500));",
    ]


def not_internal(name):
    return SKIP_IF_NO_OPERATOR + [
        f"pm.test('{name}: not reported as a server fault', function () {{",
        "    pm.expect(pm.response.code, 'a row that does not exist is an ANSWER, not a crash')"
        ".to.be.below(500);",
        "});",
        "const j = pm.response.json();",
        "const code = (j.error && j.error.code) || j.code;",
        f"pm.test('{name}: the code names the condition', function () {{",
        "    pm.expect(code).to.be.a('string').and.not.empty;",
        "    pm.expect(code).to.not.eql('PAYMENT_DIRECTORY_UNAVAILABLE');",
        "});",
    ]


missing_rows = folder(
    "1 · A row that does not exist is an answer, not a crash",
    "Each request names something real in shape but absent in data. Before this change these crossed "
    "gRPC, the interceptor rewrote the handler's NotFound to Internal, and the caller re-threw the raw "
    "RpcException — so the client saw HTTP 500 with code null. Now: a 4xx that names itself.",
    [
        req("biller catalogue read (proxies Fatourati, does not filter)", "GET",
            url("/api/merchantconfiguration/extractive/billers",
                [("PaymentMode", "1"), ("OperatorCode", "{{operatorCode}}"),
                 ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}"),
                 ("BillerCode", "{{absentBillerCode}}")]),
            caller(), proxies_fatourati("absent biller")),

        req("bill catalogue read (proxies Fatourati, does not filter)", "GET",
            url("/api/merchantconfiguration/extractive/bills",
                [("PaymentMode", "1"), ("OperatorCode", "{{operatorCode}}"),
                 ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}"),
                 ("BillerCode", "{{billerCode}}"), ("BillCode", "{{absentBillCode}}")]),
            caller(), proxies_fatourati("absent bill")),

        req("terminal configuration for a terminal that does not exist", "GET",
            url("/api/merchantconfiguration/terminals/{{absentTerminalGuid}}/tpe-configuration"),
            caller(), not_internal("absent terminal")),
    ])


# ------------------------------------------- 2 · malformed is told apart from absent
malformed = folder(
    "2 · Malformed is not the same answer as absent",
    "A caller that sent a broken id and a caller that named a row nobody has need different fixes, so "
    "they get different codes. Both used to arrive as Internal.",
    [
        req("terminal id that is not a GUID", "GET",
            url("/api/merchantconfiguration/terminals/not-a-guid/tpe-configuration"),
            caller(),
            SKIP_IF_NO_OPERATOR + [
                "pm.test('malformed id: 4xx, never 5xx',"
                " () => pm.expect(pm.response.code).to.be.within(400, 499));",
                "const j = pm.response.json();",
                "const code = (j.error && j.error.code) || j.code;",
                "pm.test('malformed id: carries a code',"
                " () => pm.expect(code).to.be.a('string').and.not.empty);",
            ]),

        req("payment method outside 1-4 (the ADR-002 contract rule)", "POST",
            url("/api/payment/extractive/impayes"), caller() + json_header(),
            SKIP_IF_NO_OPERATOR + [
                "pm.test('out-of-range paymentMode: 400',"
                " () => pm.response.to.have.status(400));",
                "pm.test('and it is refused by the contract rule, not by Fatourati',"
                " () => pm.expect(pm.response.text())"
                ".to.not.include('FATOURATI_SYSTEM_KEY_NOT_FOUND'));",
            ],
            body={"typeCanal": "{{typeCanal}}", "operatorCode": "{{operatorCode}}",
                  "paymentMode": "9", "terminalCode": "{{terminalCode}}",
                  "billerCode": "{{billerCode}}", "billCode": "{{billCode}}",
                  "creancierVals": [], "pdvCode": "{{pdvCode}}"}),
    ])


# ------------------------------------------- 3 · the incident path
incident = folder(
    "3 · The incident of 2026-09-09 — a PDV whose owner does not exist",
    "QA PDV 1488000001 carried ParentActorId 3fa85f64-5717-4562-b3fc-2c963f66afa6, Swagger's default "
    "example GUID, which names no operator. POST /api/payment/initiate answered HTTP 500 with code "
    "null and a doubly-nested stringified RpcException, and that is what reached CMI's own client. "
    "It must now answer 400 PAYMENT_PDV_OWNER_NOT_RESOLVED. "
    "PRECONDITION: {{danglingParentTerminalCode}} must name a terminal whose PDV has a dangling "
    "ParentActorId. Where no such row exists the request reports NOTE and skips — it does not pass "
    "by accident.",
    [
        req("initiate on a terminal whose PDV has a dangling owner", "POST",
            url("/api/payment/initiate"), caller() + json_header(),
            SKIP_IF_NO_OPERATOR + [
                "const j = pm.response.json();",
                "const code = (j.error && j.error.code) || j.code;",
                "if (!pm.collectionVariables.get('danglingParentTerminalCode')) {",
                "  pm.test('NOTE: no {{danglingParentTerminalCode}} configured — case skipped',"
                " () => true); return; }",
                "",
                "pm.test('the incident: never a 500 again', function () {",
                "    pm.expect(pm.response.code,"
                " 'a mis-provisioned PDV is a bad row, not a server fault').to.not.eql(500);",
                "});",
                "pm.test('the incident: the code names the condition', function () {",
                "    pm.expect(code).to.eql('PAYMENT_PDV_OWNER_NOT_RESOLVED');",
                "});",
                "pm.test('the incident: 400', () => pm.response.to.have.status(400));",
            ],
            body={"terminalCode": "{{danglingParentTerminalCode}}",
                  "pdvCode": "{{danglingParentPdvCode}}",
                  "paymentMode": "1", "typeCanal": "{{typeCanal}}"}),
    ])


# ------------------------------------------- 4 · contract guards
guards = folder(
    "4 · Contract guards — the failures this change must not reintroduce",
    "These assert the properties rather than a scenario. They are the ones to keep running after "
    "later changes.",
    [
        req("a refused call never answers 403 unless it is an authorization verdict", "GET",
            url("/api/merchantconfiguration/extractive/billers",
                [("PaymentMode", "1"), ("OperatorCode", "{{operatorCode}}"),
                 ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}"),
                 ("BillerCode", "{{absentBillerCode}}")]),
            caller(),
            SKIP_IF_NO_OPERATOR + [
                "// ABP answers 403 for any business code absent from the service's status map. A row",
                "// that does not exist is not an authorization verdict, so a 403 here means the code",
                "// was never added to the map — the silent half of this defect class.",
                "pm.test('absent biller is not reported as forbidden', function () {",
                "    pm.expect(pm.response.code,"
                " 'a 403 here means the code is missing from the HTTP status map').to.not.eql(403);",
                "});",
            ]),

        req("an unauthenticated call is still refused, and still says nothing extra", "GET",
            url("/api/merchantconfiguration/extractive/billers",
                [("PaymentMode", "1"), ("OperatorCode", "{{operatorCode}}"),
                 ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}")]),
            json_header(),
            [
                "pm.test('no session → 401', () => pm.response.to.have.status(401));",
                "pm.test('and the body carries no internals',"
                " () => pm.expect(pm.response.text()).to.not.match(/at CMIBills\\./));",
            ],
            desc="Deliberately sends no terminal headers. F-19 guard on the unauthenticated path."),
    ])


# ---------------------------------------------------------------------------------------- assemble
collection = {
    "info": {
        "name": "CMIBills — error contract (2026-09-09 audit)",
        "description": __doc__.strip(),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [setup, missing_rows, malformed, incident, guards],
    "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": COLLECTION_TESTS}}],
    "variable": [
        {"key": "terminalCode", "value": "18000003"},
        {"key": "softposSerial", "value": "06e2ab6a934d214f"},  # verified in Terminals on .132, 2026-09-09 (AGENTS.md's value is stale)
        {"key": "terminalId", "value": ""},
        {"key": "sessionToken", "value": ""},
        {"key": "pdvCode", "value": "1800000003"},
        {"key": "operatorCode", "value": "789"},
        {"key": "typeCanal", "value": "9"},
        {"key": "billerCode", "value": "1006"},
        {"key": "billCode", "value": "01"},
        {"key": "absentBillerCode", "value": "ZZ-NO-SUCH-BILLER"},
        {"key": "absentBillCode", "value": "ZZ-NO-SUCH-BILL"},
        {"key": "absentTerminalGuid", "value": "3fa85f64-5717-4562-b3fc-2c963f66afa6"},
        {"key": "danglingParentTerminalCode", "value": ""},
        {"key": "danglingParentPdvCode", "value": ""},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
n = sum(len(f["item"]) for f in collection["item"])
print(f"wrote {OUT.name}  —  {len(collection['item'])} folders, {n} requests, "
      f"4 collection-level assertions on every response")
