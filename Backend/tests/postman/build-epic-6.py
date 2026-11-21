"""Generates tests/postman/epic-6-payment-binding.postman_collection.json.

Kept in the repo next to the collection so the collection can be regenerated and diffed rather
than hand-edited as 2000 lines of JSON.
"""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "epic-6-payment-binding.postman_collection.json")

POS = "{{posAuthUrl}}"
PAY = "{{paymentUrl}}"


def url(raw):
    stripped = raw
    for var in ("{{posAuthUrl}}", "{{paymentUrl}}", "{{mcUrl}}", "{{authserver}}"):
        if stripped.startswith(var):
            host = var
            stripped = stripped[len(var):]
            break
    else:
        raise ValueError(raw)
    path = [p for p in stripped.split("?")[0].split("/") if p]
    return {"raw": raw, "host": [host], "path": path}


def req(name, method, raw_url, tests, description, body=None, auth="admin"):
    hdrs = [{"key": "Accept-Language", "value": "en"}]
    token = {
        "admin": "{{adminToken}}",
        "cmi": "{{cmiToken}}",
        "hostA": "{{e6HostASessionToken}}",
        "hostB": "{{e6HostBSessionToken}}",
        "control": "{{controlSessionToken}}",
    }.get(auth)
    if token:
        hdrs.append({"key": "Authorization", "value": "Bearer " + token})
    if body is not None:
        hdrs.append({"key": "Content-Type", "value": "application/json"})

    request = {
        "method": method,
        "header": hdrs,
        "url": url(raw_url),
        "description": description,
    }
    if body is not None:
        request["body"] = {"mode": "raw", "raw": body,
                           "options": {"raw": {"language": "json"}}}

    return {
        "name": name,
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}],
        "request": request,
        "response": [],
    }


# A shared assertion helper, injected into every folder that needs it. Postman has no imports, so
# the snippet is repeated by construction rather than by copy-paste in the source.
DENIED = [
    "function deniedWith(expectedCode) {",
    "    pm.test('refused with 4xx', function () {",
    "        pm.expect(pm.response.code, 'a 2xx here means the binding did not run').to.be.within(400, 499);",
    "    });",
    "    var body = {};",
    "    try { body = pm.response.json(); } catch (e) { body = {}; }",
    "    var code = (body.error && body.error.code) || body.code || '';",
    "    pm.test('the code is ' + expectedCode, function () { pm.expect(code).to.eql(expectedCode); });",
    "    return body;",
    "}",
]

def impayes_body(terminal, pdv):
    return json.dumps({
        "typeCanal": "9",
        "paymentMode": "1",
        "terminalCode": terminal,
        "billerCode": "{{billerCode}}",
        "billCode": "{{billCode}}",
        "pdvCode": pdv,
        "creancierVals": [{"nomChamp": "{{impayeFieldName}}", "valeurChamp": "{{impayeFieldValue}}"}],
        "params": [],
    }, indent=2)


def create_body(terminal, pdv):
    return json.dumps({
        "typeCanal": "9",
        "paymentMode": "1",
        "terminalCode": terminal,
        "billerCode": "{{billerCode}}",
        "billCode": "{{billCode}}",
        "pdvCode": pdv,
        "refTxFatourati": "{{refTxFatourati}}",
        "totalAmountTTC": 10.00,
        "codeDevise": "{{currency}}",
        "tokenRef": "{{pushTokenRef}}",
        "orderId": "{{pushOrderId}}",
        "isTotal": True,
        "params": [],
        "articles": [],
    }, indent=2)


def declare_body(terminal, pdv):
    return json.dumps({
        "typeCanal": "9",
        "paymentMode": "1",
        "terminalCode": terminal,
        "billerCode": "{{billerCode}}",
        "billCode": "{{billCode}}",
        "pdvCode": pdv,
        "formValues": "{{declarativeFormValues}}",
    }, indent=2).replace('"{{declarativeFormValues}}"', "{{declarativeFormValues}}")


def push_body(terminal, pdv, serial):
    return json.dumps({
        "merchantCode": "{{merchantCode}}",
        "store": "{{storeCode}}",
        "pdvCode": pdv,
        "terminalId": terminal,
        "cashierId": "{{cashierId}}",
        "tokenRef": "{{pushTokenRef}}",
        "qrCode": "{{pushQrCode}}",
        "totalAmount": 10.00,
        "currency": "{{currency}}",
        "serialNumber": serial,
        "paymentMethod": "1",
        "paymentMode": "TPE_PUSH",
        "orderId": "{{pushOrderId}}",
        "creancierId": "{{creancierId}}",
        "creanceId": "{{creanceId}}",
    }, indent=2)


NOT_HOSTED = "PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER"
IS_HOST = "PAYMENT_TERMINAL_IS_HOST"

# ---------------------------------------------------------------------------------------------
# 0 — bootstrap: two boxes, three merchants
# ---------------------------------------------------------------------------------------------

bootstrap = [
    {
        "name": "0.1 · POST /connect/token (backoffice) → {{adminToken}}",
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": [
            "pm.test('token issued', function () { pm.response.to.have.status(200); });",
            "var t = pm.response.json();",
            "pm.expect(t.access_token, 'no access_token').to.not.be.undefined;",
            "pm.collectionVariables.set('adminToken', t.access_token);",
            "// Run-scoped identifiers so a re-run never collides with the previous one.",
            "var run = pm.variables.replaceIn('{{$randomInt}}');",
            "pm.collectionVariables.set('e6Run', run);",
            "pm.collectionVariables.set('e6HostASerial', 'E6-BOXA-' + run);",
            "pm.collectionVariables.set('e6HostBSerial', 'E6-BOXB-' + run);",
            "pm.collectionVariables.set('e6MerchantA1Code', 'E6-A1-' + run);",
            "pm.collectionVariables.set('e6MerchantA2Code', 'E6-A2-' + run);",
            "pm.collectionVariables.set('e6MerchantB1Code', 'E6-B1-' + run);",
        ]}}],
        "request": {
            "method": "POST",
            "header": [
                {"key": "Accept-Language", "value": "en"},
                {"key": "Content-Type", "value": "application/x-www-form-urlencoded"},
            ],
            "url": url("{{authserver}}/connect/token"),
            "description": "Back-office bearer, used to provision the boxes and the merchants standing on them.",
            "body": {"mode": "urlencoded", "urlencoded": [
                {"key": "grant_type", "value": "password"},
                {"key": "username", "value": "{{adminUser}}"},
                {"key": "password", "value": "{{adminPass}}"},
                {"key": "client_id", "value": "{{client_id}}"},
                {"key": "client_secret", "value": "{{client_secret}}"},
                {"key": "scope", "value": "{{scope}}"},
            ]},
        },
        "response": [],
    },
    {
        "name": "0.2 · POST /connect/token (client_credentials, CmiPayment) → {{cmiToken}}",
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": [
            "pm.test('machine token issued', function () { pm.response.to.have.status(200); });",
            "pm.collectionVariables.set('cmiToken', pm.response.json().access_token);",
        ]}}],
        "request": {
            "method": "POST",
            "header": [
                {"key": "Accept-Language", "value": "en"},
                {"key": "Content-Type", "value": "application/x-www-form-urlencoded"},
            ],
            "url": url("{{authserver}}/connect/token"),
            "description": "PUSH (/api/payment/initiate) is [Authorize(\"CmiPayment\")] — a server-to-server call from the biller platform with NO terminal session. That is exactly why S6.3 binds it with the box's SERIAL instead.",
            "body": {"mode": "urlencoded", "urlencoded": [
                {"key": "grant_type", "value": "client_credentials"},
                {"key": "client_id", "value": "{{client_id}}"},
                {"key": "client_secret", "value": "{{client_secret}}"},
                {"key": "scope", "value": "{{cmiScope}}"},
            ]},
        },
        "response": [],
    },
    req("0.3 · GET terminals/{{terminalGuid}} — observe the standalone control terminal",
        "GET", POS + "/api/posauthentication/terminals/{{terminalGuid}}",
        [
            "pm.test('the control terminal reads', function () { pm.response.to.have.status(200); });",
            "var t = pm.response.json();",
            "pm.test('it is STANDALONE: a merchant and no host', function () {",
            "    pm.expect(t.pdvId, 'pdvId missing').to.not.be.undefined;",
            "    pm.expect(t.parentTerminalId == null, 'the control terminal must have no host').to.be.true;",
            "});",
            "pm.collectionVariables.set('observedTerminalPdvId', t.pdvId);",
        ],
        "The control for folder 6. Every check Epic 6 adds is a no-op on a row shaped like this one."),
    req("0.4 · create BOX A (role=1) → {{e6HostAId}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('box A created', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('a Host has no merchant of its own (ADR-004)', function () { pm.expect(t.pdvId == null).to.be.true; });",
            "pm.test('the box kept its real serial', function () { pm.expect(t.serialNumber).to.eql(pm.collectionVariables.get('e6HostASerial')); });",
            "pm.collectionVariables.set('e6HostAId', t.id);",
            "pm.collectionVariables.set('e6HostACode', t.externalTerminalId);",
        ],
        "role is TerminalRole: 0 Standalone, 1 Host, 2 Hosted. Created by S3.1; Epic 6 only transacts against it.",
        body=json.dumps({
            "actorName": "E6 box A {{e6Run}}",
            "actorCode": "E6-BOXA-{{e6Run}}",
            "actorDescription": "created by tests/postman/epic-6-payment-binding, safe to delete",
            "actorIsActive": True,
            "role": 1,
            "serialNumber": "{{e6HostASerial}}",
            "macAddress": "AA:BB:CC:DD:E6:01",
        }, indent=2)),
    req("0.5 · create BOX B (role=1) → {{e6HostBId}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('box B created', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.collectionVariables.set('e6HostBId', t.id);",
            "pm.collectionVariables.set('e6HostBCode', t.externalTerminalId);",
        ],
        "The second box exists so that 'another box's merchant' is expressible. Without it the adversarial folder has nothing to name.",
        body=json.dumps({
            "actorName": "E6 box B {{e6Run}}",
            "actorCode": "E6-BOXB-{{e6Run}}",
            "actorIsActive": True,
            "role": 1,
            "serialNumber": "{{e6HostBSerial}}",
            "macAddress": "AA:BB:CC:DD:E6:02",
        }, indent=2)),
    req("0.6 · merchant A1 on box A → {{e6MerchantA1Id}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('A1 is on box A', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('it names box A as its host', function () { pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e6HostAId')).toLowerCase()); });",
            "pm.test('a hosted row carries an EMPTY serial — the reason S6.3 exists', function () { pm.expect(String(t.serialNumber || '')).to.eql(''); });",
            "pm.collectionVariables.set('e6MerchantA1Id', t.id);",
        ],
        "A1 reuses the control terminal's PDV, so it resolves a real operator and a real Fatourati secret end to end.",
        body=json.dumps({
            "actorName": "E6 merchant A1 {{e6Run}}",
            "actorCode": "{{e6MerchantA1Code}}",
            "actorIsActive": True,
            "role": 2,
            "externalTerminalId": "{{e6MerchantA1Code}}",
            "parentTerminalId": "{{e6HostAId}}",
            "pdvId": "{{observedTerminalPdvId}}",
        }, indent=2)),
    req("0.7 · merchant A2 on the SAME box, under a DIFFERENT operator → {{e6MerchantA2Id}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('A2 is on box A', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('same host as A1', function () { pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e6HostAId')).toLowerCase()); });",
            "pm.collectionVariables.set('e6MerchantA2Id', t.id);",
        ],
        "SET {{secondPdvCode}} / {{secondPdvId}} to a PDV under a DIFFERENT operator than the control terminal's. Two merchants under the SAME operator would let a cross-attribution bug pass folder 2 unnoticed.",
        body=json.dumps({
            "actorName": "E6 merchant A2 {{e6Run}}",
            "actorCode": "{{e6MerchantA2Code}}",
            "actorIsActive": True,
            "role": 2,
            "externalTerminalId": "{{e6MerchantA2Code}}",
            "parentTerminalId": "{{e6HostAId}}",
            "pdvId": "{{secondPdvId}}",
        }, indent=2)),
    req("0.8 · merchant B1 on box B → {{e6MerchantB1Id}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('B1 is on box B', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('it names box B, not box A', function () {",
            "    pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e6HostBId')).toLowerCase());",
            "    pm.expect(String(t.parentTerminalId).toLowerCase()).to.not.eql(String(pm.collectionVariables.get('e6HostAId')).toLowerCase());",
            "});",
            "pm.collectionVariables.set('e6MerchantB1Id', t.id);",
        ],
        "B1 deliberately shares an OPERATOR with A2. So when box A is refused B1 in folder 1, the refusal cannot be explained away as 'that operator is out of reach' — box A reaches that operator legitimately through A2. What it cannot reach is another box's row.",
        body=json.dumps({
            "actorName": "E6 merchant B1 {{e6Run}}",
            "actorCode": "{{e6MerchantB1Code}}",
            "actorIsActive": True,
            "role": 2,
            "externalTerminalId": "{{e6MerchantB1Code}}",
            "parentTerminalId": "{{e6HostBId}}",
            "pdvId": "{{secondPdvId}}",
        }, indent=2)),
    req("0.9 · POST terminals/{{e6HostAId}}/initiate-auth → {{e6ChallengeId}}",
        "POST", POS + "/api/posauthentication/terminals/{{e6HostAId}}/initiate-auth",
        [
            "pm.test('the BOX is the thing that authenticates', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var c = pm.response.json();",
            "pm.collectionVariables.set('e6ChallengeId', c.challengeId);",
            "pm.collectionVariables.set('e6ChallengeData', c.challengeData);",
        ],
        "S4.3 / ADR: one box, one challenge, one session. No hosted terminal is ever issued a token — which is precisely why the parent link has to be checked on every request instead of at mint time.",
        body=json.dumps({
            "hardwareImprint": "{{e6HostAImprint}}",
            "challengeType": "RSA_SIGNATURE",
            "publicKey": "{{e6HostAPublicKey}}",
            "requestTimestamp": "{{$isoTimestamp}}",
        }, indent=2),
        auth="none"),
    req("0.10 · POST terminals/{{e6HostAId}}/complete-auth → {{e6HostASessionToken}}",
        "POST", POS + "/api/posauthentication/terminals/{{e6HostAId}}/complete-auth",
        [
            "pm.test('complete-auth always answers 200 (the verdict is in the body)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var r = pm.response.json();",
            "if (r.success === true) {",
            "  pm.test('a session token was issued to BOX A', function () { pm.expect(r.sessionToken).to.be.a('string').and.not.empty; });",
            "  pm.collectionVariables.set('e6HostASessionToken', r.sessionToken);",
            "} else {",
            "  pm.test('failure is the single opaque shape', function () { pm.expect(r.errorCode).to.eql('AUTHENTICATION_FAILED'); });",
            "  console.warn('No box-A session: set {{e6HostASignature}} (Postman cannot sign RSA). Folders 1-5 will report 401 until it is set.');",
            "}",
        ],
        "Postman cannot sign an RSA challenge. Sign {{e6ChallengeData}} with box A's private key out of band and put the Base64 signature in {{e6HostASignature}}.",
        body=json.dumps({
            "challengeId": "{{e6ChallengeId}}",
            "signature": "{{e6HostASignature}}",
            "responseTimestamp": "{{$isoTimestamp}}",
            "protocolVersion": "1.0",
        }, indent=2),
        auth="none"),
]

# ---------------------------------------------------------------------------------------------
# 1 — S6.1 adversarial
# ---------------------------------------------------------------------------------------------

adversarial = [
    req("1.1 · impayes: box A's session naming box B's merchant → " + NOT_HOSTED,
        "POST", PAY + "/api/payment/extractive/impayes",
        DENIED + [
            "var body = deniedWith('" + NOT_HOSTED + "');",
            "pm.test('nothing about the other box merchant leaks', function () {",
            "    pm.expect(pm.response.text()).to.not.include(pm.collectionVariables.get('e6HostBSerial'));",
            "});",
        ],
        "The attack S6.1 exists for. Box A holds a valid session; the body names a merchant standing on box B. Signed as B1's operator this would move money under a merchant identity box A has no relationship with.",
        body=impayes_body("{{e6MerchantB1Code}}", "{{secondPdvCode}}"),
        auth="hostA"),
    req("1.2 · create: box A's session naming box B's merchant → " + NOT_HOSTED,
        "POST", PAY + "/api/payment/extractive/create",
        DENIED + [
            "deniedWith('" + NOT_HOSTED + "');",
            "pm.test('no reference was issued, so nothing was banked', function () {",
            "    pm.expect(pm.response.text()).to.not.match(/REF_[0-9a-f-]{36}/);",
            "});",
        ],
        "The write path. What CreatePaymentAsync banks becomes the AquereurID of every later Fatourati call for that reference, so a refusal here has to mean no row.",
        body=create_body("{{e6MerchantB1Code}}", "{{secondPdvCode}}"),
        auth="hostA"),
    req("1.3 · declare: box A's session naming box B's merchant → " + NOT_HOSTED,
        "POST", PAY + "/api/payment/declarative/declare-payment",
        DENIED + ["deniedWith('" + NOT_HOSTED + "');"],
        "The declarative path takes the same helper, before the aggregator is asked for a token.",
        body=declare_body("{{e6MerchantB1Code}}", "{{secondPdvCode}}"),
        auth="hostA"),
    req("1.4 · PUSH with box A's serial naming box B's merchant → serial mismatch",
        "POST", PAY + "/api/payment/initiate",
        DENIED + ["deniedWith('TERMINAL_SERIAL_NUMBER_MISMATCH');"],
        "PUSH carries no terminal session, so the box is proven by the SERIAL (S6.3). The biller platform may name any merchant code it likes; it still has to know the serial of the box that merchant actually stands on.",
        body=push_body("{{e6MerchantB1Code}}", "{{secondPdvCode}}", "{{e6HostASerial}}"),
        auth="cmi"),
    req("1.5 · impayes naming a hosted merchant with NO session → fails closed",
        "POST", PAY + "/api/payment/extractive/impayes",
        DENIED + ["deniedWith('" + NOT_HOSTED + "');"],
        "Fail-closed. The TERMINAL leg of the conditional-auth enforcer is configurable per client type; a client type that does not require a terminal session must not thereby acquire the right to name any merchant on any box.",
        body=impayes_body("{{e6MerchantA1Code}}", "{{pdvCode}}"),
        auth="none"),
]

# ---------------------------------------------------------------------------------------------
# 2 — S6.1 the door that has to open
# ---------------------------------------------------------------------------------------------

allowed = [
    req("2.1 · impayes: box A naming merchant A1 → signed as A1's operator",
        "POST", PAY + "/api/payment/extractive/impayes",
        [
            "pm.test('the box may transact for the merchants standing on it', function () { pm.response.to.have.status(200); });",
            "var r = pm.response.json();",
            "pm.test('Fatourati answered, so a real secret signed the call', function () { pm.expect(r.codeRetour).to.eql('000'); });",
            "pm.collectionVariables.set('e6A1RefTx', r.refTxFatourati || '');",
        ],
        "S6.1's other half. Refusing everything would also pass folder 1; this is the request that must NOT be refused.",
        body=impayes_body("{{e6MerchantA1Code}}", "{{pdvCode}}"),
        auth="hostA"),
    req("2.2 · impayes: the SAME session naming merchant A2 → signed as A2's operator",
        "POST", PAY + "/api/payment/extractive/impayes",
        [
            "pm.test('the same box, a different merchant', function () { pm.response.to.have.status(200); });",
            "var r = pm.response.json();",
            "pm.test('Fatourati answered for the second merchant too', function () { pm.expect(r.codeRetour).to.eql('000'); });",
            "pm.test('a DIFFERENT Fatourati transaction from the A1 one', function () {",
            "    pm.expect(String(r.refTxFatourati || '')).to.not.eql(pm.collectionVariables.get('e6A1RefTx'));",
            "});",
        ],
        "One box, two merchants, two operators, one session. The merchant identity follows the TUPLE in the body, not the token.",
        body=impayes_body("{{e6MerchantA2Code}}", "{{secondPdvCode}}"),
        auth="hostA"),
    req("2.3 · create: box A naming merchant A2 → the row is keyed on the MERCHANT",
        "POST", PAY + "/api/payment/extractive/create",
        [
            "pm.test('created', function () { pm.response.to.have.status(200); });",
            "var p = pm.response.json();",
            "pm.test('the reference is the usual REF_<guid>', function () { pm.expect(p.reference).to.match(/^REF_[0-9a-f-]{36}$/i); });",
            "pm.test('the payment is attributed to the MERCHANT, not to the box', function () {",
            "    pm.expect(String(p.terminalRef)).to.eql(pm.collectionVariables.get('e6MerchantA2Code'));",
            "    pm.expect(String(p.terminalRef)).to.not.eql(pm.collectionVariables.get('e6HostACode'));",
            "});",
            "pm.collectionVariables.set('e6MerchantA2Reference', p.reference);",
        ],
        "S8.4's precondition and S6.1's outcome: the box authenticated, the merchant is what is recorded.",
        body=create_body("{{e6MerchantA2Code}}", "{{secondPdvCode}}"),
        auth="hostA"),
    req("2.4 · impayes: box B's session naming merchant A1 → " + NOT_HOSTED,
        "POST", PAY + "/api/payment/extractive/impayes",
        DENIED + ["deniedWith('" + NOT_HOSTED + "');"],
        "The mirror of 1.1, from the other box. Both directions are closed; the link is checked, not the identity of a favoured box.",
        body=impayes_body("{{e6MerchantA1Code}}", "{{pdvCode}}"),
        auth="hostB"),
]

# ---------------------------------------------------------------------------------------------
# 3 — S6.2 a host never settles
# ---------------------------------------------------------------------------------------------

hosts = [
    req("3.1 · impayes naming the BOX itself → " + IS_HOST,
        "POST", PAY + "/api/payment/extractive/impayes",
        DENIED + [
            "deniedWith('" + IS_HOST + "');",
            "pm.test('and NOT the generic hierarchy failure the null PDV would produce', function () {",
            "    pm.expect(pm.response.text()).to.not.include('PAYMENT_ACTOR_HIERARCHY_INCONSISTENT');",
            "    pm.expect(pm.response.text()).to.not.include('PAYMENT_TERMINAL_NOT_LINKED_TO_PDV');",
            "});",
        ],
        "S6.2. The box has no PDV, so without its own check it would be refused as a broken hierarchy — a message that would send an operator off to attach a PDV to the box, which is the exact mis-provisioning this rejects.",
        body=impayes_body("{{e6HostACode}}", "{{pdvCode}}"),
        auth="hostA"),
    req("3.2 · create naming the BOX itself → " + IS_HOST,
        "POST", PAY + "/api/payment/extractive/create",
        DENIED + ["deniedWith('" + IS_HOST + "');"],
        "Same decision on the write path, before anything is banked.",
        body=create_body("{{e6HostACode}}", "{{pdvCode}}"),
        auth="hostA"),
    req("3.3 · declare naming the BOX itself → " + IS_HOST,
        "POST", PAY + "/api/payment/declarative/declare-payment",
        DENIED + ["deniedWith('" + IS_HOST + "');"],
        "Same on the declarative path.",
        body=declare_body("{{e6HostACode}}", "{{pdvCode}}"),
        auth="hostA"),
    req("3.4 · PUSH naming the BOX itself, with the box's OWN correct serial → " + IS_HOST,
        "POST", PAY + "/api/payment/initiate",
        DENIED + [
            "deniedWith('" + IS_HOST + "');",
            "pm.test('the serial was right — the ROLE is what refused it', function () {",
            "    pm.expect(pm.response.text()).to.not.include('TERMINAL_SERIAL_NUMBER_MISMATCH');",
            "});",
        ],
        "The serial is correct, the mode is enabled, the PDV resolves. The only reason this is refused is the role of the row that was named.",
        body=push_body("{{e6HostACode}}", "{{pdvCode}}", "{{e6HostASerial}}"),
        auth="cmi"),
]

# ---------------------------------------------------------------------------------------------
# 4 — S6.3 the serial belongs to the box
# ---------------------------------------------------------------------------------------------

serials = [
    req("4.1 · PUSH naming merchant A1 with BOX A's serial → accepted",
        "POST", PAY + "/api/payment/initiate",
        [
            "pm.test('accepted on the serial of the BOX it stands on', function () { pm.response.to.have.status(200); });",
            "var r = pm.response.json();",
            "pm.test('a reference was issued', function () { pm.expect(r.paymentReference).to.match(/^REF_[0-9a-f-]{36}$/i); });",
            "pm.collectionVariables.set('e6PushReference', r.paymentReference);",
        ],
        "S6.3. The hosted row's own serial is empty, so the guard has to read its host's. Standalone rows keep answering for themselves — folder 6 re-runs that case.",
        body=push_body("{{e6MerchantA1Code}}", "{{pdvCode}}", "{{e6HostASerial}}"),
        auth="cmi"),
    req("4.2 · PUSH naming merchant A1 with the EMPTY serial the row itself carries → refused",
        "POST", PAY + "/api/payment/initiate",
        DENIED + ["deniedWith('TERMINAL_SERIAL_NUMBER_MISMATCH');"],
        "The regression this story is really about: if the guard still read the NAMED row, an empty body serial would match its empty registered serial and the hardware check would be gone entirely.",
        body=push_body("{{e6MerchantA1Code}}", "{{pdvCode}}", ""),
        auth="cmi"),
    req("4.3 · PUSH naming merchant A1 with BOX B's serial → refused",
        "POST", PAY + "/api/payment/initiate",
        DENIED + ["deniedWith('TERMINAL_SERIAL_NUMBER_MISMATCH');"],
        "A real serial, belonging to the wrong box.",
        body=push_body("{{e6MerchantA1Code}}", "{{pdvCode}}", "{{e6HostBSerial}}"),
        auth="cmi"),
]

# ---------------------------------------------------------------------------------------------
# 5 — S6.4 reading back what the box took
# ---------------------------------------------------------------------------------------------

scope = [
    req("5.1 · GET payment/{{e6MerchantA2Reference}} with BOX A's session → 200",
        "GET", PAY + "/api/payment/{{e6MerchantA2Reference}}",
        [
            "pm.test('the box can read back what its merchant took', function () { pm.response.to.have.status(200); });",
            "var p = pm.response.json();",
            "pm.test('and it is the merchant payment, not the box', function () {",
            "    pm.expect(p.reference).to.eql(pm.collectionVariables.get('e6MerchantA2Reference'));",
            "    pm.expect(String(p.terminalRef)).to.eql(pm.collectionVariables.get('e6MerchantA2Code'));",
            "});",
        ],
        "S6.4. The payment is keyed on the MERCHANT's terminal id, which is not in the box's own Terminal/PDV/Operator chain — without the widened scope a box could take a payment it could not then read.",
        auth="hostA"),
    req("5.2 · GET the same reference with BOX B's session → today's exact not-found",
        "GET", PAY + "/api/payment/{{e6MerchantA2Reference}}",
        DENIED + [
            "var body = deniedWith('PAYMENT_NOT_FOUND');",
            "pm.collectionVariables.set('e6OutOfScopeBody', pm.response.text());",
            "pm.collectionVariables.set('e6OutOfScopeStatus', String(pm.response.code));",
        ],
        "No new disclosure: out of scope must be indistinguishable from a reference that never existed. 5.3 compares the two responses.",
        auth="hostB"),
    req("5.3 · GET a reference that never existed with BOX B's session → byte-identical",
        "GET", PAY + "/api/payment/{{unknownReference}}",
        [
            "pm.test('same status as the out-of-scope read', function () {",
            "    pm.expect(String(pm.response.code)).to.eql(pm.collectionVariables.get('e6OutOfScopeStatus'));",
            "});",
            "pm.test('same body as the out-of-scope read', function () {",
            "    pm.expect(pm.response.text()).to.eql(pm.collectionVariables.get('e6OutOfScopeBody'));",
            "});",
        ],
        "The pair 5.2 / 5.3 is the disclosure test. If they ever diverge, the existence of another box's payments has become observable.",
        auth="hostB"),
    req("5.4 · detach merchant A2 from the box",
        "DELETE", POS + "/api/posauthentication/terminals/{{e6MerchantA2Id}}",
        ["pm.test('detached', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"],
        "The parent link is resolved per request, never carried in the token, so detaching has to bite on the very next call — 5.5, with the SAME unexpired session.",
        auth="admin"),
    req("5.5 · GET {{e6MerchantA2Reference}} again with the SAME box session → now not-found",
        "GET", PAY + "/api/payment/{{e6MerchantA2Reference}}",
        DENIED + [
            "deniedWith('PAYMENT_NOT_FOUND');",
            "pm.test('the session was never re-minted; only the data changed', function () {",
            "    pm.expect(String(pm.collectionVariables.get('e6HostASessionToken') || '')).to.not.eql('');",
            "});",
        ],
        "Revoking a hosted terminal invalidates no token. Only the per-request check stops it — and it does, immediately.",
        auth="hostA"),
]

# ---------------------------------------------------------------------------------------------
# 6 — must keep working
# ---------------------------------------------------------------------------------------------

keep = [
    req("6.1 · PUSH on the STANDALONE control terminal → unchanged",
        "POST", PAY + "/api/payment/initiate",
        [
            "pm.test('the standalone fleet is untouched', function () { pm.response.to.have.status(200); });",
            "pm.test('a reference was issued', function () { pm.expect(pm.response.json().paymentReference).to.match(/^REF_[0-9a-f-]{36}$/i); });",
        ],
        "S6.3's no-op half against the real deployment: a standalone terminal is still compared against its OWN registered serial, with no extra hop.",
        body=push_body("{{terminalCode}}", "{{pdvCode}}", "{{terminalSerial}}"),
        auth="cmi"),
    req("6.2 · PUSH on the control terminal with a WRONG serial → the same code as before",
        "POST", PAY + "/api/payment/initiate",
        DENIED + ["deniedWith('TERMINAL_SERIAL_NUMBER_MISMATCH');"],
        "The guard still bites for a standalone terminal, and with the code it always used.",
        body=push_body("{{terminalCode}}", "{{pdvCode}}", "{{e6HostASerial}}"),
        auth="cmi"),
    req("6.3 · impayes on the control terminal with its own session → 200",
        "POST", PAY + "/api/payment/extractive/impayes",
        [
            "pm.test('unchanged', function () { pm.response.to.have.status(200); });",
            "pm.test('Fatourati answered', function () { pm.expect(pm.response.json().codeRetour).to.eql('000'); });",
        ],
        "SelfOnly still works: a standalone terminal naming ITSELF under its own session is exactly what it was.",
        body=impayes_body("{{terminalCode}}", "{{pdvCode}}"),
        auth="control"),
    req("6.4 · impayes: the control terminal named under BOX A's session → still refused",
        "POST", PAY + "/api/payment/extractive/impayes",
        DENIED + ["deniedWith('PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED');"],
        "Unchanged, and re-pinned here because Epic 6 edits the very block that enforces it: the session↔terminal binding still refuses a standalone terminal that is not the caller's own. ONLY a hosted row of the caller's own box is new.",
        body=impayes_body("{{terminalCode}}", "{{pdvCode}}"),
        auth="hostA"),
    req("6.5 · create on the control terminal → persisted, derived operator",
        "POST", PAY + "/api/payment/extractive/create",
        [
            "pm.test('created', function () { pm.response.to.have.status(200); });",
            "var p = pm.response.json();",
            "pm.test('attributed to the control terminal', function () { pm.expect(String(p.terminalRef)).to.eql(pm.collectionVariables.get('terminalCode')); });",
            "pm.collectionVariables.set('e6ControlReference', p.reference);",
        ],
        "Epic 1's derivation is still in force and Epic 6 did not disturb it.",
        body=create_body("{{terminalCode}}", "{{pdvCode}}"),
        auth="control"),
    req("6.6 · declare on the control terminal → PaymentHistoryDto",
        "POST", PAY + "/api/payment/declarative/declare-payment",
        [
            "pm.test('declared', function () { pm.response.to.have.status(200); });",
            "pm.test('a reference came back', function () { pm.expect(pm.response.json().reference).to.match(/^REF_[0-9a-f-]{36}$/i); });",
        ],
        "The declarative path on a standalone terminal, unchanged.",
        body=declare_body("{{terminalCode}}", "{{pdvCode}}"),
        auth="control"),
    req("6.7 · GET payment/{{e6ControlReference}} with the control session → 200",
        "GET", PAY + "/api/payment/{{e6ControlReference}}",
        [
            "pm.test('a standalone terminal still reads its own payment', function () { pm.response.to.have.status(200); });",
            "pm.test('and it is the right one', function () { pm.expect(pm.response.json().reference).to.eql(pm.collectionVariables.get('e6ControlReference')); });",
        ],
        "S6.4's no-op half: the widened scope adds hosted children and nothing else, so a standalone terminal's scope is what it was.",
        auth="control"),
    req("6.8 · GET payment/history with the control session → NON-EMPTY",
        "GET", PAY + "/api/payment/history?SkipCount=0&MaxResultCount=10",
        [
            "pm.test('history reads', function () { pm.response.to.have.status(200); });",
            "var h = pm.response.json();",
            "pm.test('and is NOT empty — the regression to catch is 200 with []', function () {",
            "    pm.expect(h.totalCount, 'history went empty').to.be.above(0);",
            "    pm.expect(h.items).to.be.an('array').that.is.not.empty;",
            "});",
        ],
        "S0.5's canary. History reads the terminal claim directly, NOT the scope resolver Epic 6 widened, so this must be unmoved.",
        auth="control"),
]

cleanup = [
    req("7.1 · cleanup — remove merchant A1", "DELETE",
        POS + "/api/posauthentication/terminals/{{e6MerchantA1Id}}",
        ["pm.test('removed', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204, 404]); });"],
        "A2 was already detached in 5.4."),
    req("7.2 · cleanup — remove merchant B1", "DELETE",
        POS + "/api/posauthentication/terminals/{{e6MerchantB1Id}}",
        ["pm.test('removed', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204, 404]); });"],
        ""),
    req("7.3 · cleanup — remove box A", "DELETE",
        POS + "/api/posauthentication/terminals/{{e6HostAId}}",
        ["pm.test('removed', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204, 404]); });"],
        "S3.4 refuses a box that still has live children, so the merchants go first."),
    req("7.4 · cleanup — remove box B", "DELETE",
        POS + "/api/posauthentication/terminals/{{e6HostBId}}",
        ["pm.test('removed', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204, 404]); });"],
        ""),
]

collection = {
    "info": {
        "_postman_id": "cmibills-epic6-payment-binding",
        "name": "CMIBills · Epic 6 · Payment binding (multi-merchant)",
        "description": (
            "Gate for Epic 6 (S6.1 - S6.4).\n\n"
            "THE RULE. No token ever names a hosted terminal. The box authenticates and the token carries "
            "the BOX; which merchant a request acts as is named per request, in the body, and must be "
            "proven to stand on that box - on EVERY request, never once at mint time. Revoking a hosted "
            "terminal therefore invalidates no token, and folder 5 proves the per-request check is what "
            "actually stops it.\n\n"
            "S6.1 every payment entry point verifies hosted.ParentTerminalId == the caller's session\n"
            "S6.2 a payment naming a HOST is refused with its own code\n"
            "S6.3 PUSH's serial guard reads the HOST's serial - a hosted row's serial is empty\n"
            "S6.4 a box reads back the payments its merchants took, and nothing else\n\n"
            "RUN ORDER MATTERS. Folder 0 mints the tokens and builds TWO boxes: box A carrying merchants "
            "A1 and A2 under two DIFFERENT operators, and box B carrying B1 - which shares an operator "
            "with A2 on purpose, so that folder 1's refusal cannot be mistaken for 'that operator is out "
            "of reach'.\n\n"
            "SET BEFORE RUNNING: adminUser/adminPass; terminalGuid/terminalCode/terminalSerial and "
            "controlSessionToken for the standalone control terminal; pdvCode + secondPdvCode/secondPdvId "
            "for two PDVs under DIFFERENT operators; billerCode/billCode/creancierId/creanceId and the "
            "impaye field pair; and e6HostAImprint / e6HostAPublicKey / e6HostASignature - Postman cannot "
            "sign an RSA challenge, so the box's signature has to be produced out of band. Box B's session "
            "({{e6HostBSessionToken}}) is used by 2.4, 5.2 and 5.3 and must be minted the same way.\n\n"
            "NO-REGRESSION CONTRACT: the whole of folder 6 is the set of cases that must be identical to "
            "phase-0-baseline and epic-1-merchant-derivation. 6.4 and 6.8 are the two that would fail "
            "quietly: 6.4 if the session binding were widened past the parent link, 6.8 if the widened "
            "read scope had leaked into the history path, which reads the terminal claim directly."
        ),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [
        {"name": "0 · Bootstrap — tokens, two boxes, three merchants (run first)", "item": bootstrap},
        {"name": "1 · S6.1 — a session for one box may not name another box's merchant", "item": adversarial},
        {"name": "2 · S6.1 — a box transacting for the merchants that DO stand on it", "item": allowed},
        {"name": "3 · S6.2 — a host never settles", "item": hosts},
        {"name": "4 · S6.3 — the serial belongs to the box", "item": serials},
        {"name": "5 · S6.4 — reading back what the box took", "item": scope},
        {"name": "6 · Must keep working — the standalone fleet", "item": keep},
        {"name": "7 · Cleanup", "item": cleanup},
    ],
    "variable": [
        {"key": "posAuthUrl", "value": "http://192.168.88.132:44347"},
        {"key": "paymentUrl", "value": "http://192.168.88.132:44380"},
        {"key": "mcUrl", "value": "http://192.168.88.132:44301"},
        {"key": "authserver", "value": "http://192.168.88.132:44306"},
        {"key": "gateway", "value": "http://192.168.88.132:44396"},
        {"key": "client_id", "value": "CMIBills_App"},
        {"key": "client_secret", "value": "1q2w3E*"},
        {"key": "scope", "value": "openid profile roles Payment POSAuthentication MerchantConfiguration"},
        {"key": "cmiScope", "value": "CmiPayment"},
        {"key": "adminUser", "value": "admin"},
        {"key": "adminPass", "value": "<SET-ME>"},
        {"key": "adminToken", "value": ""},
        {"key": "cmiToken", "value": ""},
        # the standalone control terminal
        {"key": "terminalGuid", "value": "<SET-ME>"},
        {"key": "terminalCode", "value": "<SET-ME>"},
        {"key": "terminalSerial", "value": "<SET-ME>"},
        {"key": "controlSessionToken", "value": "<SET-ME>"},
        {"key": "observedTerminalPdvId", "value": ""},
        # two PDVs under DIFFERENT operators
        {"key": "pdvCode", "value": "<SET-ME>"},
        {"key": "secondPdvCode", "value": "<SET-ME>"},
        {"key": "secondPdvId", "value": "<SET-ME>"},
        # payment payload fixtures
        {"key": "merchantCode", "value": "<SET-ME>"},
        {"key": "storeCode", "value": "<SET-ME>"},
        {"key": "cashierId", "value": "1"},
        {"key": "billerCode", "value": "<SET-ME>"},
        {"key": "billCode", "value": "<SET-ME>"},
        {"key": "creancierId", "value": "<SET-ME>"},
        {"key": "creanceId", "value": "<SET-ME>"},
        {"key": "impayeFieldName", "value": "<SET-ME>"},
        {"key": "impayeFieldValue", "value": "<SET-ME>"},
        {"key": "declarativeFormValues", "value": "[]"},
        {"key": "currency", "value": "504"},
        {"key": "pushTokenRef", "value": "<SET-ME>"},
        {"key": "pushQrCode", "value": "<SET-ME>"},
        {"key": "pushOrderId", "value": "<SET-ME>"},
        {"key": "refTxFatourati", "value": "<SET-ME>"},
        {"key": "unknownReference", "value": "REF_00000000-0000-0000-0000-0000000000ff"},
        # run-scoped, filled in by folder 0
        {"key": "e6Run", "value": ""},
        {"key": "e6HostASerial", "value": ""},
        {"key": "e6HostBSerial", "value": ""},
        {"key": "e6HostAId", "value": ""},
        {"key": "e6HostBId", "value": ""},
        {"key": "e6HostACode", "value": ""},
        {"key": "e6HostBCode", "value": ""},
        {"key": "e6MerchantA1Code", "value": ""},
        {"key": "e6MerchantA2Code", "value": ""},
        {"key": "e6MerchantB1Code", "value": ""},
        {"key": "e6MerchantA1Id", "value": ""},
        {"key": "e6MerchantA2Id", "value": ""},
        {"key": "e6MerchantB1Id", "value": ""},
        {"key": "e6HostAImprint", "value": "<SET-ME>"},
        {"key": "e6HostAPublicKey", "value": "<SET-ME>"},
        {"key": "e6HostASignature", "value": "<SET-ME>"},
        {"key": "e6ChallengeId", "value": ""},
        {"key": "e6ChallengeData", "value": ""},
        {"key": "e6HostASessionToken", "value": ""},
        {"key": "e6HostBSessionToken", "value": "<SET-ME>"},
        {"key": "e6A1RefTx", "value": ""},
        {"key": "e6MerchantA2Reference", "value": ""},
        {"key": "e6PushReference", "value": ""},
        {"key": "e6ControlReference", "value": ""},
        {"key": "e6OutOfScopeBody", "value": ""},
        {"key": "e6OutOfScopeStatus", "value": ""},
    ],
}

with open(OUT, "w", encoding="utf-8") as handle:
    json.dump(collection, handle, indent=1, ensure_ascii=False)
    handle.write("\n")

print("wrote", OUT)
