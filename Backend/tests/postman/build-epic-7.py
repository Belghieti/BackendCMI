"""Generates tests/postman/epic-7-notification.postman_collection.json.

Kept in the repo next to the collection so the collection can be regenerated and diffed rather
than hand-edited as 1500 lines of JSON.

What this collection proves, end to end against a real deployment:

  S7.1  the four push envelopes carry (terminalCode, pdvCode) and NO merchant/operator code
  S7.2  every push for a merchant standing on a box is addressed to the BOX's ntfy topic
  S7.3  both merchants' messages arrive on that ONE topic, correctly attributed, interleaved;
        and neither hosted row has a notification-settings row of its own
  S7.4  a returned terminalCode is compared with the payment's row and the parent link is
        re-checked before anything happens; a wrong one changes nothing

The subscriber is real: ntfy's own `GET /{topic}/json?poll=1&since=...` is what the TPE's socket
reads, so folder 2 subscribes exactly as the device does rather than trusting a server-side log.
"""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "epic-7-notification.postman_collection.json")

POS = "{{posAuthUrl}}"
PAY = "{{paymentUrl}}"
NOTIF = "{{notificationUrl}}"
NTFY = "{{ntfyUrl}}"


def url(raw):
    stripped = raw
    for var in ("{{posAuthUrl}}", "{{paymentUrl}}", "{{mcUrl}}", "{{authserver}}",
                "{{notificationUrl}}", "{{ntfyUrl}}"):
        if stripped.startswith(var):
            host = var
            stripped = stripped[len(var):]
            break
    else:
        raise ValueError(raw)

    without_query = stripped.split("?")[0]
    path = [p for p in without_query.split("/") if p]
    built = {"raw": raw, "host": [host], "path": path}

    if "?" in stripped:
        query = []
        for pair in stripped.split("?", 1)[1].split("&"):
            key, _, value = pair.partition("=")
            query.append({"key": key, "value": value})
        built["query"] = query

    return built


def req(name, method, raw_url, tests, description, body=None, auth="admin"):
    hdrs = [{"key": "Accept-Language", "value": "en"}]
    token = {
        "admin": "{{adminToken}}",
        "cmi": "{{cmiToken}}",
        "hostA": "{{e7HostASessionToken}}",
        "hostB": "{{e7HostBSessionToken}}",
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


MISMATCH = "PAYMENT_RETURNED_TERMINAL_MISMATCH"
NOT_HOSTED = "PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER"

# The envelope reader every subscriber folder uses. ntfy's poll endpoint returns one JSON object
# per line; the push envelope is the `message` field, itself JSON.
READ_ENVELOPES = [
    "function envelopes() {",
    "    var out = [];",
    "    var lines = String(pm.response.text() || '').split('\\n');",
    "    for (var i = 0; i < lines.length; i++) {",
    "        if (!lines[i].trim()) { continue; }",
    "        var event = {};",
    "        try { event = JSON.parse(lines[i]); } catch (e) { continue; }",
    "        if (event.event && event.event !== 'message') { continue; }",
    "        try { out.push(JSON.parse(event.message)); } catch (e) { /* not one of ours */ }",
    "    }",
    "    return out;",
    "}",
    "function forTerminal(list, code) {",
    "    return list.filter(function (e) { return e.terminalCode === code; });",
    "}",
]

# S7.1 on the wire, applied to whatever the subscriber actually received.
NO_MERCHANT_CODE = [
    "function carriesNoMerchantCode(envelope) {",
    "    var banned = ['merchant', 'operatorcode', 'acquirer', 'aquereur', 'actorcode'];",
    "    Object.keys(envelope).forEach(function (key) {",
    "        var lowered = key.toLowerCase();",
    "        banned.forEach(function (b) {",
    "            pm.expect(lowered.indexOf(b), 'ADR-003: ' + key + ' names the merchant outright').to.eql(-1);",
    "        });",
    "    });",
    "}",
]

# ---------------------------------------------------------------------------------------------
# 0 — bootstrap: one box, two merchants under two different operators
# ---------------------------------------------------------------------------------------------

bootstrap = [
    {
        "name": "0.1 · POST /connect/token (backoffice) → {{adminToken}}",
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": [
            "pm.test('token issued', function () { pm.response.to.have.status(200); });",
            "pm.collectionVariables.set('adminToken', pm.response.json().access_token);",
            "var run = pm.variables.replaceIn('{{$randomInt}}');",
            "pm.collectionVariables.set('e7Run', run);",
            "pm.collectionVariables.set('e7HostASerial', 'E7-BOXA-' + run);",
            "pm.collectionVariables.set('e7MerchantA1Code', 'E7-A1-' + run);",
            "pm.collectionVariables.set('e7MerchantA2Code', 'E7-A2-' + run);",
            "// The subscriber only wants messages produced by THIS run.",
            "pm.collectionVariables.set('e7Since', String(Math.floor(Date.now() / 1000) - 1));",
        ]}}],
        "request": {
            "method": "POST",
            "header": [
                {"key": "Accept-Language", "value": "en"},
                {"key": "Content-Type", "value": "application/x-www-form-urlencoded"},
            ],
            "url": url("{{authserver}}/connect/token"),
            "description": "Back-office bearer, used to provision the box and the two merchants standing on it.",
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
            "description": "PUSH (/api/payment/initiate) is the biller platform's server-to-server call and is what produces PaymentPush and MethodSelection.",
            "body": {"mode": "urlencoded", "urlencoded": [
                {"key": "grant_type", "value": "client_credentials"},
                {"key": "client_id", "value": "{{client_id}}"},
                {"key": "client_secret", "value": "{{client_secret}}"},
                {"key": "scope", "value": "{{cmiScope}}"},
            ]},
        },
        "response": [],
    },
    req("0.3 · GET terminals/{{terminalGuid}} — the standalone control terminal",
        "GET", POS + "/api/posauthentication/terminals/{{terminalGuid}}",
        [
            "pm.test('the control terminal reads', function () { pm.response.to.have.status(200); });",
            "var t = pm.response.json();",
            "pm.test('it is STANDALONE — a merchant and no host', function () {",
            "    pm.expect(t.pdvId, 'pdvId missing').to.not.be.undefined;",
            "    pm.expect(t.parentTerminalId == null).to.be.true;",
            "});",
            "pm.collectionVariables.set('observedTerminalPdvId', t.pdvId);",
            "pm.collectionVariables.set('controlActorId', t.actorId || t.id);",
        ],
        "The control for folder 4: a standalone terminal is its own box, so every push for it is addressed exactly where it always was."),
    req("0.4 · create BOX A (role=1) → {{e7HostAId}} — and its topic",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('box A created', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('a Host has no merchant of its own (ADR-004)', function () { pm.expect(t.pdvId == null).to.be.true; });",
            "pm.collectionVariables.set('e7HostAId', t.id);",
            "pm.collectionVariables.set('e7HostACode', t.externalTerminalId);",
            "// ADR-002: the ntfy topic IS the box's Actor id. Everything folder 2 polls hangs off this.",
            "pm.collectionVariables.set('e7HostAActorId', t.actorId || t.id);",
        ],
        "role is TerminalRole: 0 Standalone, 1 Host, 2 Hosted.",
        body=json.dumps({
            "actorName": "E7 box A {{e7Run}}",
            "actorCode": "E7-BOXA-{{e7Run}}",
            "actorDescription": "created by tests/postman/epic-7-notification, safe to delete",
            "actorIsActive": True,
            "role": 1,
            "serialNumber": "{{e7HostASerial}}",
            "macAddress": "AA:BB:CC:DD:E7:01",
        }, indent=2)),
    req("0.5 · merchant A1 on box A → {{e7MerchantA1Id}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('A1 is on box A', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e7HostAId')).toLowerCase());",
            "pm.collectionVariables.set('e7MerchantA1Id', t.id);",
            "pm.collectionVariables.set('e7MerchantA1ActorId', t.actorId || t.id);",
        ],
        "A1 reuses the control terminal's PDV, so it resolves a real operator end to end.",
        body=json.dumps({
            "actorName": "E7 merchant A1 {{e7Run}}",
            "actorCode": "{{e7MerchantA1Code}}",
            "actorIsActive": True,
            "role": 2,
            "externalTerminalId": "{{e7MerchantA1Code}}",
            "parentTerminalId": "{{e7HostAId}}",
            "pdvId": "{{observedTerminalPdvId}}",
        }, indent=2)),
    req("0.6 · merchant A2 on the SAME box, under a DIFFERENT operator → {{e7MerchantA2Id}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('A2 is on box A', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e7HostAId')).toLowerCase());",
            "pm.collectionVariables.set('e7MerchantA2Id', t.id);",
            "pm.collectionVariables.set('e7MerchantA2ActorId', t.actorId || t.id);",
        ],
        "SET {{secondPdvCode}} / {{secondPdvId}} to a PDV under a DIFFERENT operator than the control terminal's. Two merchants under the same operator would let a cross-attribution bug pass folder 2 unnoticed.",
        body=json.dumps({
            "actorName": "E7 merchant A2 {{e7Run}}",
            "actorCode": "{{e7MerchantA2Code}}",
            "actorIsActive": True,
            "role": 2,
            "externalTerminalId": "{{e7MerchantA2Code}}",
            "parentTerminalId": "{{e7HostAId}}",
            "pdvId": "{{secondPdvId}}",
        }, indent=2)),
]

# ---------------------------------------------------------------------------------------------
# 1 — S7.3, the provisioning half: one topic per box
# ---------------------------------------------------------------------------------------------

topics = [
    req("1.1 · GET notifications/settings?Filter={{e7HostAActorId}} — the BOX owns a topic",
        "GET", NOTIF + "/api/notifications/settings?Filter={{e7HostAActorId}}",
        [
            "pm.test('settings read', function () { pm.response.to.have.status(200); });",
            "var page = pm.response.json();",
            "var rows = page.items || page.Items || [];",
            "pm.test('the box has exactly one topic', function () { pm.expect(rows.length).to.eql(1); });",
            "pm.test('and it is registered under the BOX actor', function () {",
            "    pm.expect(String(rows[0].userId).toLowerCase())",
            "      .to.eql(String(pm.collectionVariables.get('e7HostAActorId')).toLowerCase());",
            "});",
        ],
        "ADR-002. A TPE holds exactly one WebSocket, so the box registers the one topic and every merchant on it is served through that topic."),
    req("1.2 · GET notifications/settings?Filter={{e7MerchantA1ActorId}} — merchant A1 owns NONE",
        "GET", NOTIF + "/api/notifications/settings?Filter={{e7MerchantA1ActorId}}",
        [
            "pm.test('settings read', function () { pm.response.to.have.status(200); });",
            "var rows = pm.response.json().items || [];",
            "pm.test('a hosted row has no topic of its own', function () { pm.expect(rows.length).to.eql(0); });",
        ],
        "A topic for a hosted row would be a topic nothing subscribes to: the device is already holding the box's socket. Registering one fails silently in both directions, which is why it is asserted rather than assumed."),
    req("1.3 · GET notifications/settings?Filter={{e7MerchantA2ActorId}} — merchant A2 owns NONE",
        "GET", NOTIF + "/api/notifications/settings?Filter={{e7MerchantA2ActorId}}",
        [
            "var rows = pm.response.json().items || [];",
            "pm.test('the second merchant has no topic either', function () { pm.expect(rows.length).to.eql(0); });",
        ],
        "Stated for both merchants, because 'the box carries N merchants and holds one topic' is the invariant Epic 7 actually depends on."),
    req("1.4 · GET notifications/settings?Filter={{controlActorId}} — the standalone control still owns one",
        "GET", NOTIF + "/api/notifications/settings?Filter={{controlActorId}}",
        [
            "var rows = pm.response.json().items || [];",
            "pm.test('a standalone terminal IS its box, so it keeps its topic', function () { pm.expect(rows.length).to.be.at.least(1); });",
        ],
        "The no-regression half of ADR-002: nothing about the existing fleet changes."),
]

# ---------------------------------------------------------------------------------------------
# 2 — S7.2 / S7.3 / S7.1: both merchants, one socket, interleaved
# ---------------------------------------------------------------------------------------------


def push_body(terminal, pdv, order_suffix):
    return json.dumps({
        "merchantCode": "{{merchantCode}}",
        "store": "{{storeCode}}",
        "pdvCode": pdv,
        "terminalId": terminal,
        "cashierId": "{{cashierId}}",
        "tokenRef": "{{pushTokenRef}}-" + order_suffix,
        "qrCode": "{{pushQrCode}}",
        "totalAmount": 10.00,
        "currency": "{{currency}}",
        # S6.3: the serial belongs to the BOX, and a hosted row's serial is empty.
        "serialNumber": "{{e7HostASerial}}",
        "paymentMethod": "2",
        "paymentMode": "TPE_PUSH",
        "orderId": "{{pushOrderId}}-" + order_suffix,
        "creancierId": "{{creancierId}}",
        "creanceId": "{{creanceId}}",
    }, indent=2)


interleaved = [
    req("2.1 · POST payment/initiate for MERCHANT A1 (round 1)",
        "POST", PAY + "/api/payment/initiate",
        [
            "pm.test('accepted', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "pm.collectionVariables.set('e7A1Reference', pm.response.json().paymentReference);",
        ],
        "Merchant A1 takes a payment on box A. The PaymentPush this produces must reach the BOX's topic, not A1's actor id.",
        body=push_body("{{e7MerchantA1Code}}", "{{pdvCode}}", "a1r1"), auth="cmi"),
    req("2.2 · POST payment/initiate for MERCHANT A2 (round 1)",
        "POST", PAY + "/api/payment/initiate",
        [
            "pm.test('accepted', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "pm.collectionVariables.set('e7A2Reference', pm.response.json().paymentReference);",
        ],
        "The other merchant on the SAME box, under a different operator. Interleaved on purpose: anything that caches the last-resolved merchant shows up here.",
        body=push_body("{{e7MerchantA2Code}}", "{{secondPdvCode}}", "a2r1"), auth="cmi"),
    req("2.3 · POST payment/initiate for MERCHANT A1 (round 2)",
        "POST", PAY + "/api/payment/initiate",
        ["pm.test('accepted', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });"],
        "Back to A1. A1, A2, A1 is the smallest sequence that catches a stale cache in either direction.",
        body=push_body("{{e7MerchantA1Code}}", "{{pdvCode}}", "a1r2"), auth="cmi"),
    req("2.4 · GET {{ntfyUrl}}/{{e7HostAActorId}}/json?poll=1 — subscribe as the device does",
        "GET", NTFY + "/{{e7HostAActorId}}/json?poll=1&since={{e7Since}}",
        READ_ENVELOPES + NO_MERCHANT_CODE + [
            "pm.test('the topic answered', function () { pm.response.to.have.status(200); });",
            "var all = envelopes();",
            "",
            "pm.test('all three pushes arrived on the ONE box topic', function () {",
            "    pm.expect(all.length, 'the box heard nothing — check RemoteServices:NotificationService and ntfyUrl').to.be.at.least(3);",
            "});",
            "",
            "var a1 = forTerminal(all, pm.collectionVariables.get('e7MerchantA1Code'));",
            "var a2 = forTerminal(all, pm.collectionVariables.get('e7MerchantA2Code'));",
            "",
            "pm.test('both merchants were served on the same socket', function () {",
            "    pm.expect(a1.length, 'nothing for A1').to.be.at.least(2);",
            "    pm.expect(a2.length, 'nothing for A2').to.be.at.least(1);",
            "});",
            "",
            "pm.test('ZERO cross-attribution: each message carries the PDV of the merchant it names', function () {",
            "    a1.forEach(function (e) { pm.expect(e.pdvCode).to.eql(pm.collectionVariables.get('pdvCode')); });",
            "    a2.forEach(function (e) { pm.expect(e.pdvCode).to.eql(pm.collectionVariables.get('secondPdvCode')); });",
            "});",
            "",
            "pm.test('S7.1 — nothing on the wire names the merchant outright', function () {",
            "    all.forEach(carriesNoMerchantCode);",
            "});",
            "",
            "pm.test('every envelope carries the full tuple', function () {",
            "    all.forEach(function (e) {",
            "        pm.expect(e.terminalCode, 'terminalCode missing: the topic no longer says who this is for').to.be.a('string');",
            "        pm.expect(e.pdvCode, 'pdvCode missing').to.be.a('string');",
            "    });",
            "});",
        ],
        "THE SUBSCRIBER. ntfy's poll endpoint is the same stream the TPE's WebSocket reads, so this folder observes exactly what the device would. A message for a hosted merchant that never arrives here is the failure mode Epic 7 exists to prevent.",
        auth="none"),
    req("2.5 · GET {{ntfyUrl}}/{{e7MerchantA1ActorId}}/json?poll=1 — the merchant's own id is silent",
        "GET", NTFY + "/{{e7MerchantA1ActorId}}/json?poll=1&since={{e7Since}}",
        READ_ENVELOPES + [
            "pm.test('the merchant topic answered (it exists, it is just unused)', function () { pm.response.to.have.status(200); });",
            "pm.test('nothing was ever addressed to a hosted row', function () {",
            "    pm.expect(envelopes().length, 'a push went to a topic no device is listening on').to.eql(0);",
            "});",
        ],
        "The negative half of S7.2. If pushes were still addressed to payment.TerminalId they would land HERE — on a topic no device holds — and the merchant would simply never be served.",
        auth="none"),
]

# ---------------------------------------------------------------------------------------------
# 3 — S7.4: the return paths
# ---------------------------------------------------------------------------------------------

returns = [
    req("3.1 · GET {{e7A1Reference}}/details/1?terminalCode=<A2> — answering for the sibling is refused",
        "GET", PAY + "/api/payment/{{e7A1Reference}}/details/1?terminalCode={{e7MerchantA2Code}}",
        [
            "pm.test('refused with 4xx', function () { pm.expect(pm.response.code).to.be.within(400, 499); });",
            "var body = {}; try { body = pm.response.json(); } catch (e) {}",
            "var code = (body.error && body.error.code) || body.code || '';",
            "pm.test('the code is " + MISMATCH + "', function () { pm.expect(code).to.eql('" + MISMATCH + "'); });",
        ],
        "A2 stands on the same box, so the parent link alone would let this through. The payment's own row is what refuses it: the echoed code is compared, never used to look anything up.",
        auth="hostA"),
    req("3.2 · GET {{e7A1Reference}}/details/1?terminalCode=<A1> from BOX B — refused on the parent link",
        "GET", PAY + "/api/payment/{{e7A1Reference}}/details/1?terminalCode={{e7MerchantA1Code}}",
        [
            "pm.test('refused with 4xx', function () { pm.expect(pm.response.code).to.be.within(400, 499); });",
            "var body = {}; try { body = pm.response.json(); } catch (e) {}",
            "var code = (body.error && body.error.code) || body.code || '';",
            "pm.test('the code is " + NOT_HOSTED + "', function () { pm.expect(code).to.eql('" + NOT_HOSTED + "'); });",
        ],
        "The echo is CORRECT here — it is the payment's own terminal. The caller is the problem. No token ever named the hosted terminal, so the link is re-checked at the moment the device acts, not once at mint time.",
        auth="hostB"),
    req("3.3 · GET {{e7A1Reference}}/details/1?terminalCode=<A1> from BOX A — accepted",
        "GET", PAY + "/api/payment/{{e7A1Reference}}/details/1?terminalCode={{e7MerchantA1Code}}",
        [
            "pm.test('the right answer from the right box proceeds', function () { pm.response.to.have.status(200); });",
            "var r = pm.response.json();",
            "pm.test('and returns the payment’s own impayés', function () { pm.expect(r.codeRetour).to.eql('000'); });",
        ],
        "The positive case. The merchant that gets signed for comes from the PAYMENT row, not from the echoed code — S7.4's whole point is that the echo can only be refused, never used.",
        auth="hostA"),
    req("3.4 · GET {{e7A1Reference}}/details/1 with NO terminalCode — pre-Epic-7 clients unchanged",
        "GET", PAY + "/api/payment/{{e7A1Reference}}/details/1",
        [
            "pm.test('the two-segment route still works exactly as before', function () { pm.response.to.have.status(200); });",
        ],
        "Additive. Every device in the field today sends two route segments and nothing else; a standalone terminal has no reason to start.",
        auth="hostA"),
    req("3.5 · POST payment/cancel-from-tpe with the SIBLING's terminalCode — cancels nothing",
        "POST", PAY + "/api/payment/cancel-from-tpe",
        [
            "pm.test('refused with 4xx', function () { pm.expect(pm.response.code).to.be.within(400, 499); });",
            "var body = {}; try { body = pm.response.json(); } catch (e) {}",
            "var code = (body.error && body.error.code) || body.code || '';",
            "pm.test('the code is " + MISMATCH + "', function () { pm.expect(code).to.eql('" + MISMATCH + "'); });",
        ],
        "Checked BEFORE the state transition. 3.6 then reads the payment back to prove nothing moved — 'refused' has to mean 'nothing happened', not 'an error was reported afterwards'.",
        body=json.dumps({
            "paymentRef": "{{e7A2Reference}}",
            "terminalCode": "{{e7MerchantA1Code}}",
            "cancellationReason": "epic-7 negative case",
        }, indent=2),
        auth="hostA"),
    req("3.6 · GET {{e7A2Reference}}/status — the refused cancellation moved nothing",
        "GET", PAY + "/api/payment/{{e7A2Reference}}/status",
        [
            "pm.test('the payment reads', function () { pm.response.to.have.status(200); });",
            "var s = pm.response.json();",
            "pm.test('it was NOT cancelled by the refused request', function () {",
            "    pm.expect(String(s.status)).to.not.be.oneOf(['Canceled', 'Cancelled', 'Void', 'Reversal']);",
            "});",
        ],
        "The assertion that makes 3.5 worth having.",
        auth="hostA"),
]

# ---------------------------------------------------------------------------------------------
# 4 — must keep working: the standalone fleet
# ---------------------------------------------------------------------------------------------

keep = [
    req("4.1 · POST payment/initiate for the STANDALONE control terminal",
        "POST", PAY + "/api/payment/initiate",
        [
            "pm.test('accepted, exactly as before Epic 7', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "pm.collectionVariables.set('e7ControlReference', pm.response.json().paymentReference);",
        ],
        "The whole fleet today. For a standalone terminal the box and the merchant are the same row, so the push is addressed where it always was and the payload simply describes that terminal.",
        body=json.dumps({
            "merchantCode": "{{merchantCode}}",
            "store": "{{storeCode}}",
            "pdvCode": "{{pdvCode}}",
            "terminalId": "{{terminalCode}}",
            "cashierId": "{{cashierId}}",
            "tokenRef": "{{pushTokenRef}}-ctl",
            "qrCode": "{{pushQrCode}}",
            "totalAmount": 10.00,
            "currency": "{{currency}}",
            "serialNumber": "{{terminalSerial}}",
            "paymentMethod": "2",
            "paymentMode": "TPE_PUSH",
            "orderId": "{{pushOrderId}}-ctl",
            "creancierId": "{{creancierId}}",
            "creanceId": "{{creanceId}}",
        }, indent=2),
        auth="cmi"),
    req("4.2 · GET {{ntfyUrl}}/{{controlActorId}}/json?poll=1 — its own topic, its own codes",
        "GET", NTFY + "/{{controlActorId}}/json?poll=1&since={{e7Since}}",
        READ_ENVELOPES + NO_MERCHANT_CODE + [
            "var all = envelopes();",
            "pm.test('the standalone terminal was served on its own topic', function () { pm.expect(all.length).to.be.at.least(1); });",
            "pm.test('the tuple describes the terminal itself', function () {",
            "    all.forEach(function (e) {",
            "        pm.expect(e.terminalCode).to.eql(pm.collectionVariables.get('terminalCode'));",
            "        pm.expect(e.pdvCode).to.eql(pm.collectionVariables.get('pdvCode'));",
            "    });",
            "});",
            "pm.test('and still names no merchant', function () { all.forEach(carriesNoMerchantCode); });",
        ],
        "One payload shape for both worlds: the device parses the same envelope whether it carries one merchant or five.",
        auth="none"),
    req("4.3 · GET {{e7ControlReference}}/details/1 — the legacy MethodSelection return path",
        "GET", PAY + "/api/payment/{{e7ControlReference}}/details/1",
        [
            "pm.test('unchanged for the existing fleet', function () { pm.response.to.have.status(200); });",
        ],
        "No terminalCode, no new behaviour. This is the case that must be byte-identical to phase-0-baseline.",
        auth="control"),
]

collection = {
    "info": {
        "_postman_id": "cmibills-epic7-notification",
        "name": "CMIBills · Epic 7 · Notification (one socket, several merchants)",
        "description": (
            "Gate for Epic 7 (S7.1 - S7.4).\n\n"
            "THE CONSTRAINT. A TPE holds exactly ONE ntfy WebSocket. So a multi-merchant box gets ONE "
            "topic - the host's (ADR-002) - and the topic stops implying which merchant a message is "
            "for. The discriminator moves into the payload as (terminalCode, pdvCode) and nothing else "
            "(ADR-003): the merchant is derivable from that pair and already in the device's config, and "
            "on the two RETURN paths an explicit merchant code would look authoritative while being "
            "worth nothing.\n\n"
            "S7.1 the four envelopes carry the tuple and no merchant/operator code\n"
            "S7.2 every push is addressed to the BOX's topic; the caller resolves it, not the client\n"
            "S7.3 both merchants arrive on the one topic, correctly attributed, interleaved\n"
            "S7.4 a returned terminalCode is compared with the payment's row and the parent link "
            "re-checked BEFORE anything happens\n\n"
            "THE SUBSCRIBER IS REAL. Folder 2 reads ntfy's own poll endpoint - the same stream the TPE's "
            "socket reads - rather than trusting a server-side log. Folder 2.5 is the negative half: the "
            "merchant's own actor id must stay silent, because a push addressed there lands on a topic no "
            "device holds and the merchant is simply never served.\n\n"
            "SET BEFORE RUNNING: adminUser/adminPass; ntfyUrl and notificationUrl; terminalGuid/"
            "terminalCode/terminalSerial and controlSessionToken for the standalone control terminal; "
            "pdvCode + secondPdvCode/secondPdvId for two PDVs under DIFFERENT operators; the payment "
            "payload fixtures; and e7HostASessionToken / e7HostBSessionToken - Postman cannot sign an RSA "
            "challenge, so both box sessions have to be minted out of band (see epic-6 folder 0).\n\n"
            "NO-REGRESSION CONTRACT: folder 4 is the set of cases that must be identical to "
            "phase-0-baseline. 4.2 is the one that would fail quietly - if the address resolution "
            "regressed for a standalone terminal, the payment would still succeed and only the device "
            "would go silent."
        ),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [
        {"name": "0 · Bootstrap — tokens, one box, two merchants (run first)", "item": bootstrap},
        {"name": "1 · S7.3 — one ntfy topic per box, and it is the box's", "item": topics},
        {"name": "2 · S7.2 / S7.3 / S7.1 — one socket, both merchants, interleaved", "item": interleaved},
        {"name": "3 · S7.4 — the return paths are re-verified, never trusted", "item": returns},
        {"name": "4 · Must keep working — the standalone fleet", "item": keep},
    ],
    "variable": [
        {"key": "authserver", "value": "https://localhost:44306"},
        {"key": "posAuthUrl", "value": "https://localhost:44396"},
        {"key": "paymentUrl", "value": "https://localhost:44396"},
        {"key": "mcUrl", "value": "https://localhost:44396"},
        {"key": "notificationUrl", "value": "https://localhost:44396"},
        {"key": "ntfyUrl", "value": "<SET-ME>"},
        {"key": "client_id", "value": "CMIBills_App"},
        {"key": "client_secret", "value": "1q2w3E*"},
        {"key": "scope", "value": "openid profile roles Payment POSAuthentication MerchantConfiguration Notification"},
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
        {"key": "controlActorId", "value": ""},
        {"key": "observedTerminalPdvId", "value": ""},
        # two PDVs under DIFFERENT operators
        {"key": "pdvCode", "value": "<SET-ME>"},
        {"key": "secondPdvCode", "value": "<SET-ME>"},
        {"key": "secondPdvId", "value": "<SET-ME>"},
        # payment payload fixtures
        {"key": "merchantCode", "value": "<SET-ME>"},
        {"key": "storeCode", "value": "<SET-ME>"},
        {"key": "cashierId", "value": "1"},
        {"key": "creancierId", "value": "<SET-ME>"},
        {"key": "creanceId", "value": "<SET-ME>"},
        {"key": "currency", "value": "504"},
        {"key": "pushTokenRef", "value": "<SET-ME>"},
        {"key": "pushQrCode", "value": "<SET-ME>"},
        {"key": "pushOrderId", "value": "<SET-ME>"},
        # run-scoped, filled in by folder 0
        {"key": "e7Run", "value": ""},
        {"key": "e7Since", "value": ""},
        {"key": "e7HostASerial", "value": ""},
        {"key": "e7HostAId", "value": ""},
        {"key": "e7HostACode", "value": ""},
        {"key": "e7HostAActorId", "value": ""},
        {"key": "e7MerchantA1Code", "value": ""},
        {"key": "e7MerchantA2Code", "value": ""},
        {"key": "e7MerchantA1Id", "value": ""},
        {"key": "e7MerchantA2Id", "value": ""},
        {"key": "e7MerchantA1ActorId", "value": ""},
        {"key": "e7MerchantA2ActorId", "value": ""},
        {"key": "e7HostASessionToken", "value": "<SET-ME>"},
        {"key": "e7HostBSessionToken", "value": "<SET-ME>"},
        {"key": "e7A1Reference", "value": ""},
        {"key": "e7A2Reference", "value": ""},
        {"key": "e7ControlReference", "value": ""},
    ],
}

with open(OUT, "w", encoding="utf-8") as handle:
    json.dump(collection, handle, indent=1, ensure_ascii=False)
    handle.write("\n")

print("wrote", OUT)
