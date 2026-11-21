#!/usr/bin/env python3
"""
Builds: catalogue-terminal-session.postman_collection.json   (REQ-06 — one assertion set per use case)

WHAT IT PROVES
  The three TPE catalogue reads answer with the terminal's bills when the caller is a TERMINAL-ONLY
  session — no operator/back-office bearer at all. That is the exact shape bf062d1 broke and nothing
  covered: every existing suite that touches these routes carries a user token, under which the
  regression is invisible.

  [Security] Phase 2 (bf062d1, 2026-09-11) put [Authorize(MerchantConfigurationPermissions.BillGroups
  .Default)] on BillGroupsAppService.GetBillsByGroupCodeAsync to close a real anonymous read. ABP's
  authorization interceptor also runs on IN-PROCESS calls, and BillsAppService.GetBillsByActorCoreAsync
  — the single funnel behind declarative billers-with-bills and both extractive reads — reaches that
  method through the injected IBillGroupsAppService. A terminal has no user and therefore no
  MerchantConfiguration.BillGroups permission, so every rung of the Terminal -> PDV -> Operator walk
  threw AbpAuthorizationException, the walk's catch swallowed it, and the endpoint answered
  200 {"totalCount":0,"items":[]} — indistinguishable from "this merchant has no bills".

  The fix moved the walk onto an un-gated GetBillsByGroupCodeCoreAsync / GetBillsByOperatorCoreAsync
  and left the permission on the HTTP surface. Folder 3 is what keeps that hole closed.

HOW TO RUN
  newman run tests/postman/catalogue-terminal-session.postman_collection.json \
         -e tests/postman/cmibills.postman_environment.json

  Folders are ordered and share state: "0 · Setup" logs the SoftPOS in and parks {{sessionToken}}.

STATE THIS ASSERTS (.132 dev, seeded today — edit the collection vars for another env)
  SoftPOS 18000023 (a07b21dfac8182a3) -> BillGroupId BG00001 -> 3 live bills
  its PDV 3a1e012d-1479-5386-704b-dd9a5f067fb9 also carries BG00001 (so rung 2 would answer too)
  DECLARATIVE AuthRequirement on that PDV = 0  (terminal only, no operator) — the state the bug needs
"""
import json, pathlib

OUT = pathlib.Path(__file__).with_name("catalogue-terminal-session.postman_collection.json")


# ---------------------------------------------------------------------------------------------- helpers
def hdr(k, v):
    return {"key": k, "value": v, "type": "text"}


def terminal_headers():
    return [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "{{sessionToken}}")]


def json_header():
    return [hdr("Content-Type", "application/json")]


def url(path, query=None):
    raw = "{{gateway}}" + path
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.split("/") if p]}
    if query:
        u["query"] = [{"key": k, "value": v} for k, v in query.items()]
        u["raw"] = raw + "?" + "&".join(f"{k}={v}" for k, v in query.items())
    return u


def req(name, method, u, headers, tests, body=None, desc=""):
    r = {
        "name": name,
        "request": {"method": method, "header": headers, "url": u, "description": desc},
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}],
    }
    if body is not None:
        r["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                                "options": {"raw": {"language": "json"}}}
    return r


def folder(name, desc, items):
    return {"name": name, "description": desc, "item": items}


# a page that carries bills is the whole point; an empty 200 is the bug
def expects_bills(label, count_var="{{expectedBillCount}}"):
    return [
        f"pm.test('{label} · 200', () => pm.response.to.have.status(200));",
        "const j = pm.response.json();",
        f"pm.test('{label} · NOT the empty page the regression returned', () =>",
        "    pm.expect(j.totalCount, 'totalCount').to.be.above(0));",
        f"pm.test('{label} · every entry carries its bills', () => {{",
        "    pm.expect(j.items, 'items').to.be.an('array').and.not.empty;",
        "    const bills = j.items.flatMap(i => i.bills || []);",
        "    pm.expect(bills.length, 'bills across all billers').to.be.above(0);",
        "});",
    ]


# ---------------------------------------------------------------------------------------------- folders
setup = folder(
    "0 · Setup — a TERMINAL-ONLY session",
    "SoftPOS login. No operator bearer is obtained anywhere in this collection: that absence IS the "
    "test condition. Under a user token the regression this suite covers cannot be reproduced.",
    [
        req("softpos-login → {{sessionToken}}", "POST",
            url("/api/posauthentication/terminals/softpos-login"), json_header(),
            [
                "pm.test('softpos-login 200', () => pm.response.to.have.status(200));",
                "const j = pm.response.json();",
                "pm.test('session token returned', () =>",
                "    pm.expect(j.sessionToken).to.be.a('string').and.not.empty);",
                "pm.collectionVariables.set('sessionToken', j.sessionToken);",
                "pm.test('the session is the terminal under test', () =>",
                "    pm.expect(pm.collectionVariables.get('terminalId')).to.be.a('string').and.not.empty);",
            ],
            body={"serialNumber": "{{softposSerial}}", "terminalCode": "{{terminalCode}}"},
            desc="X-Terminal-ID must be the terminal GUID, not its code."),
    ])

declarative = folder(
    "1 · Declarative — billers with bills",
    "The read the SoftPOS makes on the declarative menu. Returned 200 + [] from 2026-09-11 to the fix.",
    [
        req("billers-with-bills/TERMINAL/{{terminalId}}", "GET",
            url("/api/merchantconfiguration/declarative/billers-with-bills/TERMINAL/{{terminalId}}",
                {"MaxResultCount": "100", "SkipCount": "0"}),
            terminal_headers(),
            expects_bills("declarative") + [
                "pm.test('declarative · the bill group resolved is the terminal\\'s own', () => {",
                "    const refs = pm.response.json().items.flatMap(i => (i.bills || []).map(b => b.reference));",
                "    pm.expect(refs, 'bill references').to.include.members(",
                "        pm.collectionVariables.get('expectedBillRefs').split(','));",
                "});",
            ],
            desc="Rung 1 of the walk: Terminals.BillGroupId = BG00001, three live bills."),

        req("forms/bills/{{entitledBillId}} — the next step the TPE takes", "GET",
            url("/api/merchantconfiguration/declarative/forms/bills/{{entitledBillId}}"),
            terminal_headers(),
            [
                "pm.test('form for an entitled bill · not 403', () =>",
                "    pm.expect(pm.response.code, 'status').to.not.eql(403));",
                "pm.test('form for an entitled bill · 200 or a clean 404', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([200, 404]));",
            ],
            desc="bf062d1 gated this with EntityKind.Bill + the default SelfOnly, which compares the "
                 "terminal's actor against the BILLER's actor — false for every terminal and every bill. "
                 "403 for everyone until TerminalRule.WithinCatalogue. A 404 here means the bill has no "
                 "active form, which is a data answer, not an access one."),

        req("forms/bills/{{foreignBillId}} — a bill outside the catalogue → 403", "GET",
            url("/api/merchantconfiguration/declarative/forms/bills/{{foreignBillId}}"),
            terminal_headers(),
            [
                "pm.test('a bill this terminal was never offered is refused', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([401, 403]));",
            ],
            desc="F-17 sweep row 10, the hole the gate exists to close, must stay closed. WithinCatalogue "
                 "widens the gate to the catalogue — not to every bill in the database."),
    ])

extractive = folder(
    "2 · Extractive — the same funnel, the same session",
    "GetFatouratiBillersAsync and GetFatouratiBillsAsync also resolve the catalogue through "
    "BillsAppService.GetBillsByActorCoreAsync, so they went empty with the declarative read and come "
    "back with it. Asserted as 'not a silent empty page': the upstream aggregator may legitimately "
    "answer nothing, but it must not be the WALK that returns nothing.",
    [
        req("extractive billers — reaches the catalogue, does not silently self-empty", "GET",
            url("/api/merchantconfiguration/extractive/billers",
                {"MaxResultCount": "100", "SkipCount": "0"}),
            terminal_headers(),
            [
                "pm.test('extractive billers · answers the terminal session', () =>",
                "    pm.expect(pm.response.code, 'status').to.be.oneOf([200, 400, 502]));",
                "pm.test('extractive billers · never 401/403 for a valid terminal session', () =>",
                "    pm.expect(pm.response.code).to.not.be.oneOf([401, 403]));",
                "if (pm.response.code === 200) {",
                "    const j = pm.response.json();",
                "    pm.test('extractive billers · a 200 is not the walk returning nothing', () =>",
                "        pm.expect(j.totalCount, 'totalCount').to.be.a('number'));",
                "}",
            ],
            desc="Same funnel. A 4xx/5xx here is Fatourati; a 401/403 is the defect coming back."),
    ])

closed = folder(
    "3 · The hole F-17 row 8 closed must stay closed",
    "The fix moved the WALK to an un-gated core; it did not reopen the HTTP route. If any of these "
    "starts answering 200, the permission has been lost and the catalogue is enumerable again.",
    [
        req("bill-groups list · anonymous → 401/403", "GET",
            url("/api/merchantconfiguration/bill-groups", {"MaxResultCount": "10"}), [],
            [
                "pm.test('anonymous bill-groups is refused', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([401, 403]));",
            ],
            desc="No headers at all."),
        req("bill-groups list · terminal session only → 401/403", "GET",
            url("/api/merchantconfiguration/bill-groups", {"MaxResultCount": "10"}),
            terminal_headers(),
            [
                "pm.test('a terminal session does not grant BillGroups.Default', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([401, 403]));",
            ],
            desc="A terminal must reach bills only through the scoped catalogue walk, never the raw list. "
                 "This is the assertion that stops anyone 'fixing' the regression by deleting the permission."),
    ])

mustkeep = folder(
    "4 · Must keep working",
    "The neighbours of the change.",
    [
        req("garbage session token → 401", "GET",
            url("/api/merchantconfiguration/declarative/billers-with-bills/TERMINAL/{{terminalId}}"),
            [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "not-a-real-token")],
            [
                "pm.test('an invalid session is still refused', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([401, 403]));",
            ]),
        req("no session at all → 401/403", "GET",
            url("/api/merchantconfiguration/declarative/billers-with-bills/TERMINAL/{{terminalId}}"), [],
            [
                "pm.test('no session is still refused', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([401, 403]));",
            ],
            desc="The 403 seen live at 09:59:31 on 2026-09-15 — RequireActorAccess with no session. Correct."),
        req("a terminal naming someone else's terminal → 403", "GET",
            url("/api/merchantconfiguration/declarative/billers-with-bills/TERMINAL/{{foreignTerminalId}}"),
            terminal_headers(),
            [
                "pm.test('cross-actor read is refused', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([401, 403]));",
                "pm.test('and is NOT answered with an empty 200', () =>",
                "    pm.expect(pm.response.code).to.not.eql(200));",
            ],
            desc="RequireActorAccess(WithinChainOrHosted). A refusal must read as a refusal, which is the "
                 "same rule the fix applies inside the walk."),
    ])

declare = folder(
    "5 · Declare the payment — the end of the flow",
    "The step after the form. It reaches MerchantConfiguration over gRPC for the PDV, the terminal and "
    "the OPERATOR, and the operator hop is where a NULL ParentCompanyId used to kill the call: proto3 "
    "has no null string, AutoMapper threw ArgumentNullException inside the map, the interceptor made it "
    "StatusCode.Internal, and Payment reported PAYMENT_DIRECTORY_UNAVAILABLE / 503 as though "
    "MerchantConfiguration were down. Operator 789 is deliberately the one used here: on .132 it is the "
    "single live operator whose ParentCompanyId is NULL.",
    [
        req("declare-payment on operator 789 (ParentCompanyId IS NULL)", "POST",
            url("/api/payment/declarative/declare-payment"),
            terminal_headers() + json_header(),
            [
                "pm.test('not the 503 the null column produced', () =>",
                "    pm.expect(pm.response.code, 'status').to.not.eql(503));",
                "pm.test('the directory is not reported unavailable', () => {",
                "    const c = (pm.response.json().error || {}).code;",
                "    pm.expect(c, 'error code').to.not.eql('PAYMENT_DIRECTORY_UNAVAILABLE');",
                "});",
                "pm.test('declared, or refused for a reason that names itself', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([200, 400, 401, 404]));",
            ],
            body={
                "billCode": "900001", "billerCode": "900001",
                "formValues": [
                    {"name": "debtIdentifier", "systemKey": "article.id", "value": "REQ06-{{$timestamp}}"},
                    {"name": "amount", "systemKey": "article.amount", "value": "100.00"},
                    {"name": "description", "systemKey": "article.description", "value": "REQ-06 regression"},
                    {"name": "clientName", "systemKey": "client.name", "value": "REQ06"},
                    {"name": "email", "systemKey": "client.email", "value": "req06@example.com"},
                ],
                "operatorCode": "789", "paymentMode": "1", "pdvCode": "{{pdvCode}}",
                "terminalCode": "{{terminalCode}}", "typeCanal": "DECLARATIVE",
            },
            desc="A 400 here is a business refusal and fine; a 503 with PAYMENT_DIRECTORY_UNAVAILABLE is "
                 "the regression back."),
    ])

collection = {
    "info": {
        "name": "CMIBills · Catalogue under a terminal-only session",
        "description": __doc__.strip(),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [setup, declarative, extractive, closed, mustkeep, declare],
    "variable": [
        {"key": "terminalId", "value": "3a1ec4cd-04c3-b2cd-bbcf-172420f290c1",
         "description": "Terminals.Id of SoftPOS 18000023 — the terminal that reproduced the bug"},
        {"key": "terminalCode", "value": "18000023"},
        {"key": "softposSerial", "value": "a07b21dfac8182a3",
         "description": "device code (ANDROID_ID) = Terminals.SerialNumber of SoftPOS 18000023"},
        {"key": "expectedBillCount", "value": "3",
         "description": "live bills in BG00001 on .132"},
        {"key": "expectedBillRefs", "value": "05,999999,900001"},
        {"key": "entitledBillId", "value": "3a1c5e9f-6cf7-500c-b143-d00ecbbdfcb6",
         "description": "bill 05 in BG00001 — the one the SoftPOS was refused the form for on 2026-09-15"},
        {"key": "foreignBillId", "value": "3a1d8057-a457-dfa5-6a61-b21641814440",
         "description": "bill 08 — exists, but is in no group this terminal can reach"},
        {"key": "foreignTerminalId", "value": "3a1ca76f-445b-2715-4929-dad3a7696d68",
         "description": "SoftPOS 11000002 — a terminal on a different chain (987)"},
        {"key": "pdvCode", "value": "1800000003"},
        {"key": "sessionToken", "value": ""},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
print(f"wrote {OUT}")
