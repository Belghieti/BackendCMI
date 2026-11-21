# -*- coding: utf-8 -*-
"""
Builds tests/postman/epic-4-enrolment.postman_collection.json.

Epic 4 gate: S4.1 (dual-shape verify-reference), S4.2 (all-or-nothing binding), S4.3
(authentication unchanged, and no token for a hosted terminal).

Why a builder rather than hand-edited JSON: every assertion here is a one-line JS string inside a
deeply nested object, and the collection is only useful if the assertions stay readable. Same
approach as build-epic-5/6/7.py.

WHAT MAKES THIS COLLECTION SELF-CONTAINED: the back-office create computes the hardware imprint
server-side and returns it on the TerminalDto, so the bootstrap reads `imprint` straight off the
create response instead of asking the operator to reproduce a salted SHA-256 by hand. The only
values a human must supply are the admin password and two real, ACTIVE PDVs (code + actor id).

    python build-epic-4.py
"""

import io
import json

POSAUTH = "{{posAuthUrl}}/api/posauthentication/terminals"


def url(raw):
    """Postman wants the parsed url as well as the raw one, query string separated out."""
    path_part, _, query_part = raw.partition("?")
    head, _, tail = path_part.partition("}}/")

    parsed = {"raw": raw, "host": [head + "}}"], "path": tail.split("/")}

    if query_part:
        parsed["query"] = [
            {"key": pair.partition("=")[0], "value": pair.partition("=")[2]}
            for pair in query_part.split("&")
        ]

    return parsed


def req(name, method, raw_url, body=None, tests=None, description="", auth=True, prereq=None):
    item = {"name": name, "event": [], "request": {"method": method, "header": []}, "response": []}

    if prereq:
        item["event"].append({"listen": "prerequest",
                              "script": {"type": "text/javascript", "exec": prereq}})
    if tests:
        item["event"].append({"listen": "test",
                              "script": {"type": "text/javascript", "exec": tests}})

    item["request"]["header"].append({"key": "Accept-Language", "value": "en"})

    if body is not None:
        item["request"]["header"].append({"key": "Content-Type", "value": "application/json"})
        item["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2)}

    if auth:
        item["request"]["header"].append({"key": "Authorization", "value": "Bearer {{adminToken}}"})

    item["request"]["url"] = url(raw_url)
    item["request"]["description"] = description
    return item


def verify_reference(name, body, tests, description, prereq=None):
    """verify-reference is ANONYMOUS - no bearer, deliberately."""
    return req(name, "POST", POSAUTH + "/verify-reference", body, tests, description,
               auth=False, prereq=prereq)


# ---------------------------------------------------------------------------------------------
# 0 - bootstrap
# ---------------------------------------------------------------------------------------------

bootstrap = [
    req(
        "0.1 · POST /connect/token (backoffice) → {{adminToken}}",
        "POST", "{{authserver}}/connect/token", None,
        [
            "pm.test('token issued', function () { pm.response.to.have.status(200); });",
            "var t = pm.response.json();",
            "pm.expect(t.access_token, 'no access_token').to.not.be.undefined;",
            "pm.collectionVariables.set('adminToken', t.access_token);",
            "var run = pm.variables.replaceIn('{{$randomInt}}');",
            "pm.collectionVariables.set('e4Run', run);",
            "pm.collectionVariables.set('e4HostSerial', 'E4-BOX-' + run);",
            "pm.collectionVariables.set('e4MerchantACode', 'E4-M1-' + run);",
            "pm.collectionVariables.set('e4MerchantBCode', 'E4-M2-' + run);",
            "pm.collectionVariables.set('e4StandaloneCode', 'E4-SA-' + run);",
        ],
        "Back-office bearer used to PROVISION the fixtures. Enrolment itself (verify-reference) is "
        "anonymous and every request in sections 1-3 is sent with no Authorization header, which is "
        "itself part of the contract.",
        auth=False,
    ),
]
bootstrap[0]["request"]["header"] = [
    {"key": "Accept-Language", "value": "en"},
    {"key": "Content-Type", "value": "application/x-www-form-urlencoded"},
]
bootstrap[0]["request"]["body"] = {
    "mode": "urlencoded",
    "urlencoded": [
        {"key": "grant_type", "value": "password"},
        {"key": "username", "value": "{{adminUser}}"},
        {"key": "password", "value": "{{adminPass}}"},
        {"key": "client_id", "value": "{{client_id}}"},
        {"key": "client_secret", "value": "{{client_secret}}"},
        {"key": "scope", "value": "{{scope}}"},
    ],
}

bootstrap += [
    req(
        "0.2 · create a STANDALONE terminal → the control for 'nothing changed'",
        "POST", POSAUTH + "/with-actor",
        {
            "actorName": "E4 standalone {{e4Run}}",
            "actorCode": "{{e4StandaloneCode}}",
            "actorDescription": "created by tests/postman/epic-4-enrolment, safe to delete",
            "actorIsActive": True,
            "externalTerminalId": "{{e4StandaloneCode}}",
            "serialNumber": "E4-SA-SN-{{e4Run}}",
            "macAddress": "AA:BB:CC:DD:EE:41",
            "pdvId": "{{e4PdvAId}}",
        },
        [
            "pm.test('standalone created (200)', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.collectionVariables.set('e4StandaloneId', String(t.id));",
            "// The server computes the imprint at create and returns it, so the collection never",
            "// has to reproduce a salted SHA-256 of its own.",
            "pm.test('the create response carries the server-computed imprint', function () { pm.expect(t.imprint).to.be.a('string').and.not.empty; });",
            "pm.collectionVariables.set('e4StandaloneImprint', String(t.imprint));",
            "pm.test('role is Standalone', function () { pm.expect(pm.roleIs(t.role, 0, 'Standalone')).to.be.true; });",
        ],
        "The row every enrolment in production is today. Section 1 sends it through the OLD request "
        "shape and asserts the answer is the pre-Epic-4 one.",
    ),
    req(
        "0.3 · create the HOST (role=1, no PDV) → {{e4HostId}} + its imprint",
        "POST", POSAUTH + "/with-actor",
        {
            "actorName": "E4 host {{e4Run}}",
            "actorCode": "E4-BOX-{{e4Run}}",
            "actorDescription": "created by tests/postman/epic-4-enrolment, safe to delete",
            "actorIsActive": True,
            "role": 1,
            "serialNumber": "{{e4HostSerial}}",
            "macAddress": "AA:BB:CC:DD:EE:42",
        },
        [
            "pm.test('host created (200)', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.collectionVariables.set('e4HostId', String(t.id));",
            "pm.collectionVariables.set('e4HostImprint', String(t.imprint));",
            "pm.collectionVariables.set('e4HostCode', String(t.externalTerminalId));",
            "pm.test('role is Host', function () { pm.expect(pm.roleIs(t.role, 1, 'Host')).to.be.true; });",
            "pm.test('a host has no CMI code of its own - it gets DEV-{serial}', function () { pm.expect(t.externalTerminalId).to.eql('DEV-' + pm.collectionVariables.get('e4HostSerial')); });",
            "pm.test('the host owns the hardware identity', function () { pm.expect(t.serialNumber).to.eql(pm.collectionVariables.get('e4HostSerial')); });",
        ],
        "The box. Note what it does NOT have: a merchant. That is exactly why it cannot enrol through "
        "the single-terminal shape, and why S4.1 adds the array.",
    ),
    req(
        "0.4 · create merchant A on the box",
        "POST", POSAUTH + "/with-actor",
        {
            "actorName": "E4 merchant A {{e4Run}}",
            "actorCode": "{{e4MerchantACode}}",
            "actorIsActive": True,
            "externalTerminalId": "{{e4MerchantACode}}",
            "parentTerminalId": "{{e4HostId}}",
            "pdvId": "{{e4PdvAId}}",
        },
        [
            "pm.test('merchant A created', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.collectionVariables.set('e4MerchantAId', String(t.id));",
            "pm.test('role is Hosted', function () { pm.expect(pm.roleIs(t.role, 2, 'Hosted')).to.be.true; });",
            "pm.test('the hardware belongs to the host, not to the merchant', function () { pm.expect(t.serialNumber || '').to.eql(''); });",
        ],
        "Binding is a BACK-OFFICE action. Enrolment never creates this row - it only verifies it.",
    ),
    req(
        "0.5 · create merchant B on the box",
        "POST", POSAUTH + "/with-actor",
        {
            "actorName": "E4 merchant B {{e4Run}}",
            "actorCode": "{{e4MerchantBCode}}",
            "actorIsActive": True,
            "externalTerminalId": "{{e4MerchantBCode}}",
            "parentTerminalId": "{{e4HostId}}",
            "pdvId": "{{e4PdvBId}}",
        },
        [
            "pm.test('merchant B created', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.collectionVariables.set('e4MerchantBId', String(t.id));",
            "pm.test('role is Hosted', function () { pm.expect(pm.roleIs(t.role, 2, 'Hosted')).to.be.true; });",
        ],
        "A second merchant, so the array has something to be all-or-nothing about.",
    ),
]

# ---------------------------------------------------------------------------------------------
# 1 - S4.1 the single-terminal shape is untouched
# ---------------------------------------------------------------------------------------------

section1 = [
    verify_reference(
        "1.1 · no array → the single-terminal shape, unchanged",
        {
            "terminalCode": "{{e4StandaloneCode}}",
            "pdvCode": "{{e4PdvACode}}",
            "imprint": "{{e4StandaloneImprint}}",
            "publicKey": "E4-STANDALONE-KEY-{{e4Run}}",
        },
        [
            "pm.test('accepted (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('the terminal under test was resolved', function () { pm.expect(String(t.id).toLowerCase()).to.eql(String(pm.collectionVariables.get('e4StandaloneId')).toLowerCase()); });",
            "pm.test('the submitted public key was written', function () { pm.expect(t.publicKey).to.eql('E4-STANDALONE-KEY-' + pm.collectionVariables.get('e4Run')); });",
            "pm.test('no hosted list on a standalone answer', function () { pm.expect(t.hostedTerminals || []).to.be.an('array').that.is.empty; });",
        ],
        "THE safety property of S4.1. With hostedTerminals absent this request must behave exactly as "
        "it did before Epic 4 - same lookup, same PDV check, same imprint check, same single write.",
    ),
    verify_reference(
        "1.2 · no array, wrong PDV → INVALID_PDV_ASSOCIATION (old code, unchanged)",
        {
            "terminalCode": "{{e4StandaloneCode}}",
            "pdvCode": "{{e4PdvBCode}}",
            "imprint": "{{e4StandaloneImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
        },
        ["pm.expectBusinessCode('INVALID_PDV_ASSOCIATION');"],
        "The pre-Epic-4 refusal, still spelled the same way. The HOSTED_* family is deliberately a "
        "different set of codes so a client can tell which leg refused it.",
    ),
    verify_reference(
        "1.3 · a HOST sent through the OLD shape → refused, because a host has no merchant",
        {
            "terminalCode": "{{e4HostCode}}",
            "pdvCode": "{{e4PdvACode}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
        },
        ["pm.expectBusinessCode('INVALID_PDV_ASSOCIATION');"],
        "The land mine, as a fact. terminal.PdvId is NULL on a host, so the old comparison can never "
        "succeed for one. The array is not a convenience for a box - it is the only shape a box has.",
    ),
]

# ---------------------------------------------------------------------------------------------
# 2 - S4.1 the box shape
# ---------------------------------------------------------------------------------------------

section2 = [
    verify_reference(
        "2.1 · box shape, empty array → a provisioned but unsold box enrols",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-BOX-KEY-A-{{e4Run}}",
            "hostedTerminals": [],
        },
        [
            "pm.test('accepted (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('the host was resolved', function () { pm.expect(String(t.id).toLowerCase()).to.eql(String(pm.collectionVariables.get('e4HostId')).toLowerCase()); });",
            "pm.test('role is Host', function () { pm.expect(pm.roleIs(t.role, 1, 'Host')).to.be.true; });",
            "pm.test('no merchants declared, none returned', function () { pm.expect(t.hostedTerminals).to.be.an('array').that.is.empty; });",
            "pm.test('the box key was written', function () { pm.expect(t.publicKey).to.eql('E4-BOX-KEY-A-' + pm.collectionVariables.get('e4Run')); });",
        ],
        "An EMPTY array is not the same as no array: it is a box explicitly declaring it carries no "
        "merchant yet. Note there is no pdvCode in this body at all - a host has none.",
    ),
    verify_reference(
        "2.2 · box shape, both merchants → host plus the hosted list, in declared order",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-BOX-KEY-B-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantBCode}}", "pdvCode": "{{e4PdvBCode}}"},
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        [
            "pm.test('accepted (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('the answer is the HOST', function () { pm.expect(String(t.id).toLowerCase()).to.eql(String(pm.collectionVariables.get('e4HostId')).toLowerCase()); });",
            "pm.test('both merchants came back', function () { pm.expect(t.hostedTerminals).to.have.lengthOf(2); });",
            "pm.test('in the order they were declared, B then A', function () {",
            "    pm.expect(t.hostedTerminals[0].externalTerminalId).to.eql(pm.collectionVariables.get('e4MerchantBCode'));",
            "    pm.expect(t.hostedTerminals[1].externalTerminalId).to.eql(pm.collectionVariables.get('e4MerchantACode'));",
            "});",
            "pm.test('every entry is Hosted', function () { t.hostedTerminals.forEach(function (h) { pm.expect(pm.roleIs(h.role, 2, 'Hosted')).to.be.true; }); });",
            "pm.test('the box key was written', function () { pm.expect(t.publicKey).to.eql('E4-BOX-KEY-B-' + pm.collectionVariables.get('e4Run')); });",
        ],
        "The happy path. One write - the host's public key - and a verified list of who is standing on "
        "the box.",
    ),
    verify_reference(
        "2.3 · box shape identifies the box by SERIAL, not by terminalCode (D0)",
        {
            "terminalCode": "{{e4StandaloneCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-BOX-KEY-C-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        [
            "pm.test('accepted (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('the SERIAL won: the host was resolved, not the terminalCode row', function () {",
            "    pm.expect(String(t.id).toLowerCase()).to.eql(String(pm.collectionVariables.get('e4HostId')).toLowerCase());",
            "    pm.expect(String(t.id).toLowerCase()).to.not.eql(String(pm.collectionVariables.get('e4StandaloneId')).toLowerCase());",
            "});",
        ],
        "terminalCode deliberately points at a DIFFERENT existing terminal. app2app reports the serial "
        "(D0) and a host has no CMI code of its own, so the serial is the identifier that matters.",
    ),
    verify_reference(
        "2.4 · box shape, unknown serial → TERMINAL_NOT_FOUND",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "E4-NO-SUCH-BOX-{{e4Run}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
            "hostedTerminals": [],
        },
        [
            "pm.expectBusinessCode('TERMINAL_NOT_FOUND');",
            "pm.test('the refusal names the serial it could not find', function () { pm.expect(pm.response.text()).to.include('E4-NO-SUCH-BOX-' + pm.collectionVariables.get('e4Run')); });",
        ],
        "And it does NOT silently fall back to terminalCode: an explicit serial that resolves to nothing "
        "is an error, not a hint.",
    ),
    verify_reference(
        "2.5 · box shape on a STANDALONE terminal → TERMINAL_IS_NOT_A_HOST",
        {
            "terminalCode": "{{e4StandaloneCode}}",
            "serialNumber": "E4-SA-SN-{{e4Run}}",
            "imprint": "{{e4StandaloneImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        ["pm.expectBusinessCode('TERMINAL_IS_NOT_A_HOST');"],
        "A row with a merchant of its own cannot claim to be a box carrying other people's merchants, "
        "even with a perfectly good imprint.",
    ),
    verify_reference(
        "2.6 · box shape, wrong imprint → refused before any merchant is resolved",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "not-the-imprint-of-this-box",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        [
            "pm.expectBusinessCode('INVALID_TERMINAL_IMPRINT');",
            "pm.test('the refusal leaks nothing about who is on the box', function () {",
            "    pm.expect(pm.response.text()).to.not.include(pm.collectionVariables.get('e4MerchantACode'));",
            "    pm.expect(pm.response.text()).to.not.include(pm.collectionVariables.get('e4PdvACode'));",
            "});",
        ],
        "The box proves it is the box BEFORE it is told anything, so the endpoint cannot be used to "
        "enumerate a site's bindings.",
    ),
]

# ---------------------------------------------------------------------------------------------
# 3 - S4.2 all-or-nothing
# ---------------------------------------------------------------------------------------------

section3 = [
    verify_reference(
        "3.1 · an unknown terminal code in the array → HOSTED_TERMINAL_NOT_FOUND",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "E4-GHOST-{{e4Run}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        ["pm.expectBusinessCode('HOSTED_TERMINAL_NOT_FOUND');"],
        "Refusal 1 of 4.",
    ),
    verify_reference(
        "3.2 · a STANDALONE terminal named in the array → HOSTED_TERMINAL_ON_ANOTHER_HOST",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4StandaloneCode}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        [
            "pm.expectBusinessCode('HOSTED_TERMINAL_ON_ANOTHER_HOST');",
            "pm.test('the refusal says what the row actually is', function () { pm.expect(pm.response.text()).to.include('Standalone'); });",
        ],
        "Refusal 2 of 4, and the one carrying the security weight: without the ParentTerminalId check "
        "any box could name any terminal in the country.",
    ),
    verify_reference(
        "3.3 · the wrong PDV for a real merchant → HOSTED_INVALID_PDV_ASSOCIATION",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvBCode}}"},
            ],
        },
        ["pm.expectBusinessCode('HOSTED_INVALID_PDV_ASSOCIATION');"],
        "Refusal 3 of 4. Merchant A really is on this box, but not for THAT PDV - the same check the "
        "single-terminal shape has always made, not a weakened version of it.",
    ),
    verify_reference(
        "3.4 · an unresolvable PDV code → HOSTED_PDV_NOT_FOUND",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-SHOULD-NOT-LAND-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "E4-NO-SUCH-PDV-{{e4Run}}"},
            ],
        },
        [
            "pm.test('refused', function () { pm.expect(pm.response.code).to.be.within(400, 499); });",
            "pm.test('a HOSTED_PDV_* code, distinct from the single-terminal family', function () {",
            "    pm.expect(pm.response.text()).to.match(/HOSTED_PDV_(NOT_FOUND|RESOLUTION_ERROR)/);",
            "});",
        ],
        "Refusal 4 of 4 (inactive PDV shares the shape - HOSTED_PDV_NOT_ACTIVE - and needs a disabled "
        "PDV to exercise, which this collection does not create). Whether MerchantConfiguration answers "
        "'no such PDV' or throws decides between NOT_FOUND and RESOLUTION_ERROR; both are box-shape "
        "codes and neither writes anything.",
    ),
    verify_reference(
        "3.5 · one bad entry among good ones → the WHOLE request is refused",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-MUST-NOT-BE-WRITTEN-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvACode}}"},
                {"terminalCode": "{{e4MerchantBCode}}", "pdvCode": "{{e4PdvBCode}}"},
                {"terminalCode": "E4-GHOST-{{e4Run}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        ["pm.expectBusinessCode('HOSTED_TERMINAL_NOT_FOUND');"],
        "Entries 1 and 2 validate perfectly. Entry 3 does not. Request 3.6 is the half that matters: "
        "the database must be untouched.",
    ),
    req(
        "3.6 · the box still holds its PREVIOUS key → zero writes, asserted on the row",
        "GET", POSAUTH + "/{{e4HostId}}", None,
        [
            "pm.test('host readable (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('the failed enrolment wrote NOTHING', function () {",
            "    pm.expect(t.publicKey).to.not.eql('E4-MUST-NOT-BE-WRITTEN-' + pm.collectionVariables.get('e4Run'));",
            "});",
            "pm.test('it still holds the key from the last SUCCESSFUL enrolment (2.3)', function () {",
            "    pm.expect(t.publicKey).to.eql('E4-BOX-KEY-C-' + pm.collectionVariables.get('e4Run'));",
            "});",
        ],
        "THE S4.2 assertion, made against the stored row rather than against the response of the "
        "request that failed. The last enrolment that succeeded was 2.3, and that is still the state.",
    ),
    req(
        "3.7 · merchant B is still bound → a failed enrolment unbinds nothing either",
        "GET", POSAUTH + "/{{e4MerchantBId}}", None,
        [
            "pm.test('merchant B readable (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('still on the box', function () { pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e4HostId')).toLowerCase()); });",
            "pm.test('still Hosted', function () { pm.expect(pm.roleIs(t.role, 2, 'Hosted')).to.be.true; });",
        ],
        "",
    ),
    verify_reference(
        "3.8 · re-enrolling with the same array is idempotent",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-BOX-KEY-D-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvACode}}"},
                {"terminalCode": "{{e4MerchantBCode}}", "pdvCode": "{{e4PdvBCode}}"},
            ],
        },
        [
            "pm.test('accepted (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('same two merchants, same order', function () {",
            "    pm.expect(t.hostedTerminals.map(function (h) { return h.externalTerminalId; }))",
            "      .to.eql([pm.collectionVariables.get('e4MerchantACode'), pm.collectionVariables.get('e4MerchantBCode')]);",
            "});",
            "pm.collectionVariables.set('e4HostedCountAfterFull', String(t.hostedTerminals.length));",
        ],
        "Run this request twice by hand if you like - enrolment writes only the key, so the second run "
        "lands in exactly the same state as the first.",
    ),
    verify_reference(
        "3.9 · dropping merchant B from the array does NOT unbind it",
        {
            "terminalCode": "{{e4HostCode}}",
            "serialNumber": "{{e4HostSerial}}",
            "imprint": "{{e4HostImprint}}",
            "publicKey": "E4-BOX-KEY-E-{{e4Run}}",
            "hostedTerminals": [
                {"terminalCode": "{{e4MerchantACode}}", "pdvCode": "{{e4PdvACode}}"},
            ],
        },
        [
            "pm.test('accepted (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var t = pm.response.json();",
            "pm.test('the answer lists only what was declared', function () { pm.expect(t.hostedTerminals).to.have.lengthOf(1); });",
        ],
        "Unbinding is a back-office action (S3.6). Enrolment is a declaration to VERIFY, not a binding "
        "to write - request 3.10 proves B survived.",
    ),
    req(
        "3.10 · GET {{e4HostId}}/hosted → the box still carries BOTH merchants",
        "GET", POSAUTH + "/{{e4HostId}}/hosted", None,
        [
            "pm.test('readable (200)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var list = pm.response.json();",
            "var items = Array.isArray(list) ? list : (list.items || []);",
            "pm.test('both merchants are still on the box', function () { pm.expect(items).to.have.lengthOf(2); });",
            "pm.test('merchant B, left out of 3.9, is still there', function () {",
            "    pm.expect(items.map(function (h) { return h.externalTerminalId; }))",
            "      .to.include(pm.collectionVariables.get('e4MerchantBCode'));",
            "});",
        ],
        "The authoritative per-box read, and the answer that makes 3.9 safe.",
    ),
]

# ---------------------------------------------------------------------------------------------
# 4 - S4.3 authentication
# ---------------------------------------------------------------------------------------------

section4 = [
    req(
        "4.1 · initiate-auth on a HOSTED terminal → refused, no challenge, no token",
        "POST", POSAUTH + "/{{e4MerchantAId}}/initiate-auth",
        {
            "challengeType": "RSA_SIGNATURE",
            "hardwareImprint": "{{e4HostImprint}}",
            "publicKey": "E4-NOT-A-REAL-KEY",
            "requestTimestamp": "2026-01-01T00:00:00Z",
        },
        [
            "pm.test('not a 200 - a hosted terminal never gets a challenge', function () { pm.expect(pm.response.code).to.not.eql(200); });",
            "pm.test('and certainly no session token', function () { pm.expect(pm.response.text()).to.not.match(/sessionToken/i); });",
            "pm.test('the refusal names the rule', function () { pm.expect(pm.response.text()).to.include('TERMINAL_IS_HOSTED'); });",
        ],
        "S4.3. A hosted row is one merchant on someone else's box: no hardware identity, no key pair, "
        "no session. The host authenticates once for all of them. Even the host's own imprint, offered "
        "here, does not help - the refusal is about the ROLE.",
        auth=False,
    ),
    req(
        "4.2 · initiate-auth on the HOST → reaches the key check, not the role check",
        "POST", POSAUTH + "/{{e4HostId}}/initiate-auth",
        {
            "challengeType": "RSA_SIGNATURE",
            "hardwareImprint": "{{e4HostImprint}}",
            "publicKey": "E4-NOT-A-REAL-KEY",
            "requestTimestamp": "2026-01-01T00:00:00Z",
        },
        [
            "pm.test('the HOST is never refused for being hosted', function () { pm.expect(pm.response.text()).to.not.include('TERMINAL_IS_HOSTED'); });",
            "pm.test('it got past the imprint check to the public-key check', function () {",
            "    pm.expect(pm.response.text()).to.not.include('INVALID_HARDWARE_IMPRINT');",
            "});",
        ],
        "A box authenticates like any other box; its null PdvId is not in the way, because the login "
        "path has never looked at the merchant. This stops at the public-key check because the "
        "collection has no RSA private key - completing the challenge needs a real terminal.",
        auth=False,
    ),
]

# ---------------------------------------------------------------------------------------------
# 5 - teardown
# ---------------------------------------------------------------------------------------------

section5 = [
    req("5.1 · delete merchant A", "DELETE", POSAUTH + "/with-actor/{{e4MerchantAId}}?deleteActor=true", None,
        ["pm.test('deleted', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"],
        "Teardown. A box that still carries merchants cannot be deleted (S3.4), so the merchants go first."),
    req("5.2 · delete merchant B", "DELETE", POSAUTH + "/with-actor/{{e4MerchantBId}}?deleteActor=true", None,
        ["pm.test('deleted', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"], ""),
    req("5.3 · delete the host", "DELETE", POSAUTH + "/with-actor/{{e4HostId}}?deleteActor=true", None,
        ["pm.test('deleted', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"], ""),
    req("5.4 · delete the standalone control", "DELETE", POSAUTH + "/with-actor/{{e4StandaloneId}}?deleteActor=true", None,
        ["pm.test('deleted', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"], ""),
]

collection = {
    "info": {
        "_postman_id": "cmibills-epic4-enrolment",
        "name": "CMIBills · Epic 4 · Enrolment (dual-shape verify-reference)",
        "description": (
            "Gate for Epic 4 (S4.1 - S4.3).\n\n"
            "S4.1 gives POST terminals/verify-reference a second shape. With no `hostedTerminals` "
            "array it is the request it has always been. With the array, the top level is a HOST - "
            "identified by the hardware serial app2app reports (D0) - and the array is the merchants "
            "standing on it, each a (terminalCode, pdvCode) pair.\n\n"
            "S4.2: one failing entry refuses the whole request and writes nothing, which sections 3.5 "
            "to 3.7 assert against the stored row rather than against the failed response. Enrolment "
            "never binds anything, so it is idempotent and an entry left out of a later array keeps "
            "its merchant (3.8 - 3.10).\n\n"
            "S4.3: a hosted terminal is never issued a session token (4.1); the host authenticates for "
            "the whole box (4.2).\n\n"
            "SET BEFORE RUNNING: adminPass, and two real ACTIVE PDVs as (e4PdvACode, e4PdvAId) and "
            "(e4PdvBCode, e4PdvBId) - the id is the PDV's ACTOR id, which is what Terminals.PdvId "
            "stores. Everything else, imprints included, is derived at run time: the back-office "
            "create computes the hardware imprint and returns it on the TerminalDto.\n\n"
            "Run the folders in order; section 5 deletes everything it created."
        ),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "event": [
        {
            "listen": "prerequest",
            "script": {
                "type": "text/javascript",
                "exec": [
                    "// Shared helpers.",
                    "// role is an enum: System.Text.Json emits it as a NUMBER unless a string converter",
                    "// is registered, so every assertion accepts both spellings.",
                    "pm.roleIs = function (value, expectedNumber, expectedName) {",
                    "    return String(value) === String(expectedNumber) || String(value) === expectedName;",
                    "};",
                    "pm.expectBusinessCode = function (expected) {",
                    "    pm.test('refused with ' + expected, function () {",
                    "        pm.expect(pm.response.code, 'expected a 4xx').to.be.within(400, 499);",
                    "        pm.expect(pm.response.text(), 'error code not found in body').to.include(expected);",
                    "    });",
                    "    pm.test('no public key was handed back', function () {",
                    "        pm.expect(pm.response.text()).to.not.include('E4-SHOULD-NOT-LAND');",
                    "        pm.expect(pm.response.text()).to.not.include('E4-MUST-NOT-BE-WRITTEN');",
                    "    });",
                    "};",
                ],
            },
        }
    ],
    "item": [
        {"name": "0 · Bootstrap — token and the fixtures (run first)", "item": bootstrap},
        {"name": "1 · S4.1 — with no array, nothing changed", "item": section1},
        {"name": "2 · S4.1 — the box shape", "item": section2},
        {"name": "3 · S4.2 — all-or-nothing, idempotent, never unbinding", "item": section3},
        {"name": "4 · S4.3 — authentication unchanged, and no token for a merchant", "item": section4},
        {"name": "5 · Teardown", "item": section5},
    ],
    "variable": [
        {"key": "posAuthUrl", "value": "http://192.168.88.132:44347"},
        {"key": "authserver", "value": "http://192.168.88.132:44306"},
        {"key": "client_id", "value": "CMIBills_App"},
        {"key": "client_secret", "value": "1q2w3E*"},
        {"key": "scope", "value": "openid profile roles POSAuthentication MerchantConfiguration"},
        {"key": "adminUser", "value": "admin"},
        {"key": "adminPass", "value": "<SET-ME>"},
        {"key": "adminToken", "value": ""},
        {"key": "e4PdvACode", "value": "<SET-ME: code of a real ACTIVE PDV>"},
        {"key": "e4PdvAId", "value": "<SET-ME: that PDV's ACTOR id>"},
        {"key": "e4PdvBCode", "value": "<SET-ME: code of a SECOND real ACTIVE PDV>"},
        {"key": "e4PdvBId", "value": "<SET-ME: that PDV's ACTOR id>"},
        {"key": "e4Run", "value": ""},
        {"key": "e4HostSerial", "value": ""},
        {"key": "e4HostId", "value": ""},
        {"key": "e4HostCode", "value": ""},
        {"key": "e4HostImprint", "value": ""},
        {"key": "e4MerchantACode", "value": ""},
        {"key": "e4MerchantAId", "value": ""},
        {"key": "e4MerchantBCode", "value": ""},
        {"key": "e4MerchantBId", "value": ""},
        {"key": "e4StandaloneCode", "value": ""},
        {"key": "e4StandaloneId", "value": ""},
        {"key": "e4StandaloneImprint", "value": ""},
        {"key": "e4HostedCountAfterFull", "value": ""},
    ],
}

with io.open("epic-4-enrolment.postman_collection.json", "w", encoding="utf-8") as fh:
    json.dump(collection, fh, indent=1, ensure_ascii=False)
    fh.write("\n")

count = sum(len(folder["item"]) for folder in collection["item"])
print("wrote epic-4-enrolment.postman_collection.json - %d requests" % count)
