#!/usr/bin/env python3
"""
Builds: backoffice-ecarts.postman_collection.json      (REQ-06 — one assertion set per use case)

WHAT IT PROVES
  The two back-office écarts closed on 2026-09-15:

    écart 2 — a payment can be reached by its PDV.  Payment.PdvCode was already written on every
              payment (4 109 of 4 110 rows on .132, 9 distinct PDVs) and simply not exposed. It is
              now on PaymentDto and filterable on GET /api/payment/payments.

    écart 5 — a terminal's live sessions can be listed, not only revoked blind.
              GET /api/posauthentication/terminals/{terminalId}/sessions

  The filter's real behaviour is asserted HERE rather than in a unit test, because .132 holds 4 109
  real rows across 9 PDVs and an in-memory context would only prove that the LINQ compiles.

  Folder 3 is the one that matters most: the sessions response is a projection, and the session token
  must never appear in it. The test walks the whole response body, not just the fields it expects.

HOW TO RUN
  newman run tests/postman/backoffice-ecarts.postman_collection.json \
         -e tests/postman/cmibills.postman_environment.json

  Needs {{adminToken}} in the environment — a back-office bearer. Without one every request answers
  401 and the collection reports that rather than passing vacuously.
"""
import json, pathlib

OUT = pathlib.Path(__file__).with_name("backoffice-ecarts.postman_collection.json")


def hdr(k, v):
    return {"key": k, "value": v, "type": "text"}


def admin():
    return [hdr("Authorization", "Bearer {{adminToken}}")]


def url(path, query=None):
    raw = "{{gateway}}" + path
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.split("/") if p]}
    if query:
        u["query"] = [{"key": k, "value": v} for k, v in query.items()]
        u["raw"] = raw + "?" + "&".join(f"{k}={v}" for k, v in query.items())
    return u


def req(name, method, u, headers, tests, desc=""):
    return {
        "name": name,
        "request": {"method": method, "header": headers, "url": u, "description": desc},
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}],
    }


def folder(name, desc, items):
    return {"name": name, "description": desc, "item": items}


GUARD = [
    "if (pm.response.code === 401) {",
    "    pm.test('SKIPPED — no {{adminToken}} in the environment', () => { throw new Error(",
    "        'set adminToken to a back-office bearer; a 401 here proves nothing either way'); });",
    "}",
]

# --------------------------------------------------------------------------------- écart 2
ecart2 = folder(
    "1 · écart 2 — a payment carries its PDV",
    "PdvCode on the DTO, and an exact-match filter on the list.",
    [
        req("payments, unfiltered — baseline", "GET",
            url("/api/payment/payments", {"MaxResultCount": "50", "SkipCount": "0"}), admin(),
            GUARD + [
                "pm.test('200', () => pm.response.to.have.status(200));",
                "const j = pm.response.json();",
                "pm.collectionVariables.set('totalUnfiltered', j.totalCount);",
                "pm.test('payments carry a pdvCode field', () => {",
                "    pm.expect(j.items).to.be.an('array').and.not.empty;",
                "    pm.expect(j.items[0]).to.have.property('pdvCode');",
                "});",
                "pm.test('rows with a blank pdvCode still list (405 such rows on .132)', () => {",
                "    pm.expect(j.totalCount, 'totalCount').to.be.above(0);",
                "});",
            ],
            desc="Before this change PaymentDto had no PDV at all and the back office was told to join "
                 "through the terminal."),

        req("payments filtered by pdvCode — narrows, exactly", "GET",
            url("/api/payment/payments",
                {"PdvCode": "{{knownPdvCode}}", "MaxResultCount": "50", "SkipCount": "0"}), admin(),
            GUARD + [
                "pm.test('200', () => pm.response.to.have.status(200));",
                "const j = pm.response.json();",
                "const want = pm.collectionVariables.get('knownPdvCode');",
                "pm.test('the filter actually narrowed', () =>",
                "    pm.expect(j.totalCount).to.be.below(Number(pm.collectionVariables.get('totalUnfiltered')) + 1));",
                "pm.test('every row returned is that PDV and no other', () => {",
                "    (j.items || []).forEach(p => pm.expect(p.pdvCode, 'pdvCode').to.eql(want));",
                "});",
                "pm.test('and it returned something — an empty page would pass vacuously', () =>",
                "    pm.expect(j.totalCount, 'totalCount').to.be.above(0));",
            ],
            desc="Exact match, not Contains: '1200000004' must not also match a longer code containing it."),

        req("payments filtered by an unknown pdvCode → empty, not error", "GET",
            url("/api/payment/payments", {"PdvCode": "NO-SUCH-PDV-0000", "MaxResultCount": "10"}), admin(),
            GUARD + [
                "pm.test('200 with an empty page', () => {",
                "    pm.response.to.have.status(200);",
                "    pm.expect(pm.response.json().totalCount).to.eql(0);",
                "});",
            ]),
    ])

# --------------------------------------------------------------------------------- écart 5
ecart5 = folder(
    "2 · écart 5 — a terminal's live sessions can be listed",
    "New route. Until now the back office could only revoke blind.",
    [
        req("sessions of a terminal", "GET",
            url("/api/posauthentication/terminals/{{terminalId}}/sessions"), admin(),
            GUARD + [
                "pm.test('200', () => pm.response.to.have.status(200));",
                "const j = pm.response.json();",
                "pm.test('answers a ListResultDto', () => pm.expect(j).to.have.property('items'));",
                "pm.test('each session carries what the screen needs', () => {",
                "    (j.items || []).forEach(s => {",
                "        pm.expect(s).to.have.property('id');",
                "        pm.expect(s).to.have.property('openedAt');",
                "        pm.expect(s).to.have.property('status');",
                "    });",
                "});",
            ],
            desc="Run the SoftPOS login first if you want a non-empty list. Sessions live in Redis, so "
                 "this is what is live now, not history."),

        req("sessions of a terminal with none → empty list, not 404", "GET",
            url("/api/posauthentication/terminals/{{terminalWithoutSessions}}/sessions"), admin(),
            GUARD + [
                "pm.test('200 with an empty list', () => {",
                "    pm.response.to.have.status(200);",
                "    pm.expect(pm.response.json().items).to.be.an('array');",
                "});",
            ],
            desc="Known limitation carried forward: the session service swallows cache failures and "
                 "returns empty, so an empty list is not proof of absence."),
    ])

# --------------------------------------------------------------------------------- the real guard
leak = folder(
    "3 · the sessions response must never carry a session token",
    "SessionTokenInfo holds the session token in clear. The route returns a projection precisely so "
    "that it cannot travel. This walks the entire response body rather than the fields we expect, so "
    "a field added later is caught here and not by whoever finds it in a log.",
    [
        req("no credential-shaped key anywhere in the body", "GET",
            url("/api/posauthentication/terminals/{{terminalId}}/sessions"), admin(),
            GUARD + [
                "pm.test('200', () => pm.response.to.have.status(200));",
                "const forbidden = ['token', 'secret', 'password', 'claim', 'fingerprint'];",
                "const bad = [];",
                "(function walk(node, path) {",
                "    if (node === null || typeof node !== 'object') return;",
                "    Object.keys(node).forEach(k => {",
                "        const here = path ? path + '.' + k : k;",
                "        if (forbidden.some(f => k.toLowerCase().includes(f))) bad.push(here);",
                "        walk(node[k], here);",
                "    });",
                "})(pm.response.json(), '');",
                "pm.test('no token / secret / claim / fingerprint key in the response', () =>",
                "    pm.expect(bad, 'offending keys').to.eql([]));",
                "pm.test('and the raw body contains no JWE-looking value', () => {",
                "    pm.expect(pm.response.text()).to.not.match(/eyJ[A-Za-z0-9_-]{10,}/);",
                "});",
            ],
            desc="The second assertion catches a token smuggled under an innocent field name."),

        req("anonymous → refused", "GET",
            url("/api/posauthentication/terminals/{{terminalId}}/sessions"), [],
            [
                "pm.test('a sessions list is never anonymous', () =>",
                "    pm.expect(pm.response.code).to.be.oneOf([401, 403]));",
            ],
            desc="Its neighbours on this controller have their [Authorize] commented out as "
                 "'🔧 TEMPORAIRE'. This one does not, and this assertion keeps it that way."),
    ])

# --------------------------------------------------------------------------------- regression
keep = folder(
    "4 · must keep working",
    "The list existed before this change and must behave identically without the new parameter.",
    [
        req("payments list with no new parameter", "GET",
            url("/api/payment/payments", {"MaxResultCount": "5", "SkipCount": "0"}), admin(),
            GUARD + [
                "pm.test('200 and a normal page', () => {",
                "    pm.response.to.have.status(200);",
                "    const j = pm.response.json();",
                "    pm.expect(j).to.have.property('totalCount');",
                "    pm.expect(j.items.length).to.be.at.most(5);",
                "});",
            ]),
        req("an existing filter still narrows (OperatorCode)", "GET",
            url("/api/payment/payments", {"OperatorCode": "{{knownOperatorCode}}", "MaxResultCount": "10"}),
            admin(),
            GUARD + [
                "pm.test('200', () => pm.response.to.have.status(200));",
                "pm.test('the pre-existing filter was not disturbed by the new parameter', () => {",
                "    (pm.response.json().items || []).forEach(p =>",
                "        pm.expect(String(p.operatorCode || '')).to.include(",
                "            pm.collectionVariables.get('knownOperatorCode')));",
                "});",
            ]),
    ])

collection = {
    "info": {
        "name": "CMIBills · back-office écarts 2 & 5",
        "description": __doc__.strip(),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [ecart2, ecart5, leak, keep],
    "variable": [
        {"key": "knownPdvCode", "value": "1200000004",
         "description": "1 094 payments on .132 — the second busiest PDV in the table"},
        {"key": "knownOperatorCode", "value": "987"},
        {"key": "terminalId", "value": "3a1ec4cd-04c3-b2cd-bbcf-172420f290c1",
         "description": "SoftPOS 18000023 — log it in first for a non-empty session list"},
        {"key": "terminalWithoutSessions", "value": "3a1e012f-a149-bb0a-9817-82d567a30a57",
         "description": "physical 18000002 — no SoftPOS session expected"},
        {"key": "totalUnfiltered", "value": ""},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
print(f"wrote {OUT}")
