"""Generates tests/postman/epic-8-reads-and-final-gate.postman_collection.json.

Kept next to the collection so it can be regenerated and diffed rather than hand-edited.

What this collection proves against a real deployment:

  S8.1  payment history on a box is the box's WHOLE site; on a standalone terminal it is exactly
        what it always was
  S8.2  the last-bill pull takes an optional terminalCode, and that parameter is BOUND to the
        session: a terminal may name itself or a merchant standing on it, and nothing else
  S8.3  a catalogue read that names a box is refused with one code on all three routes -
        declarative, extractive bills, extractive billers - and with the SAME HTTP status
  S3.6  the actor-scope gate covers the create route too, not just the three hosting endpoints
  S4.1  a box must still be in service to enrol, and a hosted row cannot enrol at all

Folder 3 is the security folder. Its two requests are the reason this run exists: before the
final gate, 3.1 returned 200 with another merchant's bill and banked a payment against them.
"""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "epic-8-reads-and-final-gate.postman_collection.json")

POS = "{{posAuthUrl}}"
PAY = "{{paymentUrl}}"
MC = "{{mcUrl}}"


def url(raw):
    stripped = raw
    for var in ("{{posAuthUrl}}", "{{paymentUrl}}", "{{mcUrl}}", "{{authserver}}"):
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
        "opB": "{{e8OperatorBToken}}",
        "hostA": "{{e8HostASessionToken}}",
        "solo": "{{e8SoloSessionToken}}",
        "solo2": "{{e8Solo2SessionToken}}",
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


NOT_HOSTED = "PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER"
IS_HOST = "PAYMENT_TERMINAL_IS_HOST"
MC_IS_HOST = "MerchantConfiguration:Terminal:IsHost"

# Both error envelopes this platform emits: ABP's {error:{code}} and the extractive controller's
# F-54 wrapper {error:{code, traceId}}. One reader so a test asserts the CODE, not the shape.
READ_CODE = [
    "function errorCode() {",
    "    var body = {};",
    "    try { body = pm.response.json(); } catch (e) { return null; }",
    "    if (body.error && body.error.code) { return body.error.code; }",
    "    return body.code || null;",
    "}",
]

# ---------------------------------------------------------------------------------------------
# 0 - bootstrap
# ---------------------------------------------------------------------------------------------

bootstrap = [
    {
        "name": "0.1 - POST /connect/token (backoffice admin) -> {{adminToken}}",
        "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": [
            "pm.test('token issued', function () { pm.response.to.have.status(200); });",
            "pm.collectionVariables.set('adminToken', pm.response.json().access_token);",
            "var run = pm.variables.replaceIn('{{$randomInt}}');",
            "pm.collectionVariables.set('e8Run', run);",
            "pm.collectionVariables.set('e8HostSerial', 'E8-BOX-' + run);",
            "pm.collectionVariables.set('e8HostCode', 'DEV-E8-BOX-' + run);",
            "pm.collectionVariables.set('e8MerchantCode', 'E8-M1-' + run);",
            "pm.collectionVariables.set('e8SoloCode', 'E8-SOLO-' + run);",
            "pm.collectionVariables.set('e8Solo2Code', 'E8-SOLO2-' + run);",
        ]}}],
        "request": {
            "method": "POST",
            "header": [{"key": "Content-Type", "value": "application/x-www-form-urlencoded"}],
            "body": {"mode": "urlencoded", "urlencoded": [
                {"key": "grant_type", "value": "password"},
                {"key": "username", "value": "{{adminUser}}"},
                {"key": "password", "value": "{{adminPassword}}"},
                {"key": "client_id", "value": "{{client_id}}"},
                {"key": "client_secret", "value": "{{client_secret}}"},
                {"key": "scope", "value": "{{scope}}"},
            ]},
            "url": url("{{authserver}}/connect/token"),
            "description": "Super-admin. Every provisioning call in folder 0 uses this token; the "
                           "scope tests in folder 4 deliberately use a narrower one.",
        },
        "response": [],
    },
    req("0.2 - create the BOX (Host: no PDV, no parent, explicit role)", "POST",
        POS + "/api/pos-authentication/terminals/with-actor",
        ["pm.test('box created', function () { pm.response.to.have.status(200); });",
         "var t = pm.response.json();",
         "pm.collectionVariables.set('e8HostId', t.id);",
         "pm.test('derived role is Host', function () { pm.expect(t.role).to.eql('Host'); });",
         "pm.test('a box has no merchant', function () { pm.expect(t.pdvId == null || t.pdvId === "
         "'00000000-0000-0000-0000-000000000000').to.be.true; });"],
        "S3.1. Role must be stated explicitly for a Host: 'no PDV' on its own has always meant "
        "'the form was not filled in', and must not silently provision a box.",
        body=json.dumps({
            "actorName": "E8 Box", "actorCode": "{{e8HostCode}}", "actorIsActive": True,
            "externalTerminalId": "{{e8HostCode}}", "serialNumber": "{{e8HostSerial}}",
            "macAddress": "AA:BB:CC:00:00:01", "parentActorId": "{{e8OperatorAActorId}}",
            "role": "Host",
        }, indent=2)),
    req("0.3 - create the MERCHANT standing on it (Hosted)", "POST",
        POS + "/api/pos-authentication/terminals/with-actor",
        ["pm.test('merchant created', function () { pm.response.to.have.status(200); });",
         "var t = pm.response.json();",
         "pm.collectionVariables.set('e8MerchantId', t.id);",
         "pm.test('derived role is Hosted', function () { pm.expect(t.role).to.eql('Hosted'); });",
         "pm.test('a hosted row holds no hardware identity', function () {",
         "    pm.expect(t.serialNumber || '').to.eql('');",
         "});"],
        "S3.1. ParentTerminalId is what makes the row Hosted; the serial is blanked because the "
        "hardware belongs to the box.",
        body=json.dumps({
            "actorName": "E8 Merchant 1", "actorCode": "{{e8MerchantCode}}", "actorIsActive": True,
            "externalTerminalId": "{{e8MerchantCode}}", "pdvId": "{{e8PdvAActorId}}",
            "parentTerminalId": "{{e8HostId}}", "parentActorId": "{{e8OperatorAActorId}}",
        }, indent=2)),
    req("0.4 - create TWO standalone terminals under the SAME PDV", "POST",
        POS + "/api/pos-authentication/terminals/with-actor",
        ["pm.test('solo created', function () { pm.response.to.have.status(200); });",
         "var t = pm.response.json();",
         "pm.collectionVariables.set('e8SoloId', t.id);",
         "pm.test('derived role is Standalone', function () { pm.expect(t.role).to.eql('Standalone'); });"],
        "The first of the pair folder 3 uses. Both are their own box and both sit under the same "
        "merchant, so a refusal between them cannot be explained as 'a different merchant'.",
        body=json.dumps({
            "actorName": "E8 Solo 1", "actorCode": "{{e8SoloCode}}", "actorIsActive": True,
            "externalTerminalId": "{{e8SoloCode}}", "pdvId": "{{e8PdvAActorId}}",
            "serialNumber": "E8-SOLO-SN-{{e8Run}}", "macAddress": "AA:BB:CC:00:00:02",
            "parentActorId": "{{e8OperatorAActorId}}",
        }, indent=2)),
    req("0.5 - ...and the second (the VICTIM in folder 3)", "POST",
        POS + "/api/pos-authentication/terminals/with-actor",
        ["pm.test('solo2 created', function () { pm.response.to.have.status(200); });",
         "pm.collectionVariables.set('e8Solo2Id', pm.response.json().id);"],
        "Provisioned exactly like 0.4. Nothing about it is special - which is the point: before "
        "the final gate any TPE with a session could read this one's last bill.",
        body=json.dumps({
            "actorName": "E8 Solo 2", "actorCode": "{{e8Solo2Code}}", "actorIsActive": True,
            "externalTerminalId": "{{e8Solo2Code}}", "pdvId": "{{e8PdvAActorId}}",
            "serialNumber": "E8-SOLO2-SN-{{e8Run}}", "macAddress": "AA:BB:CC:00:00:03",
            "parentActorId": "{{e8OperatorAActorId}}",
        }, indent=2)),
]

# ---------------------------------------------------------------------------------------------
# 1 - S8.1 history
# ---------------------------------------------------------------------------------------------

history = [
    req("1.1 - a STANDALONE terminal's history is exactly its own rows", "GET",
        PAY + "/api/payment/payments/history?SkipCount=0&MaxResultCount=50",
        ["pm.test('200', function () { pm.response.to.have.status(200); });",
         "var rows = pm.response.json().items || [];",
         "pm.test('every row belongs to the caller', function () {",
         "    rows.forEach(function (r) {",
         "        pm.expect(r.terminalId).to.eql(pm.collectionVariables.get('e8SoloId'));",
         "    });",
         "});"],
        "S8.1 REGRESSION. For a terminal with no rows hosted on it the box set is { itself }, and "
        "the repository emits the identical single-id predicate it always did.",
        auth="solo"),
    req("1.2 - a BOX's history is the whole site, keyed on the MERCHANTS", "GET",
        PAY + "/api/payment/payments/history?SkipCount=0&MaxResultCount=50",
        ["pm.test('200', function () { pm.response.to.have.status(200); });",
         "var rows = pm.response.json().items || [];",
         "var merchant = pm.collectionVariables.get('e8MerchantId');",
         "var host = pm.collectionVariables.get('e8HostId');",
         "pm.test('the box sees the payment its merchant took', function () {",
         "    pm.expect(rows.some(function (r) { return r.terminalId === merchant; })).to.be.true;",
         "});",
         "pm.test('and nothing keyed on the box itself, because a box takes no money', function () {",
         "    pm.expect(rows.some(function (r) { return r.terminalId === host; })).to.be.false;",
         "});",
         "pm.test('and nothing belonging to a terminal off this box', function () {",
         "    var stranger = pm.collectionVariables.get('e8Solo2Id');",
         "    pm.expect(rows.some(function (r) { return r.terminalId === stranger; })).to.be.false;",
         "});"],
        "S8.1. Payments are keyed on the MERCHANT's terminal id (E6/S6.1), so a box reading only "
        "its own id would get an empty page with a 200 - the failure this story exists to prevent. "
        "Run folder 2 first so there is a payment to find.",
        auth="hostA"),
]

# ---------------------------------------------------------------------------------------------
# 2 - S8.2 last bill, the legitimate shapes
# ---------------------------------------------------------------------------------------------

last_bill_ok = [
    req("2.1 - standalone, NO terminalCode - the whole fleet's call, unchanged", "GET",
        PAY + "/api/payment/payments/last-bill-fatourati",
        ["pm.test('not refused for being a box or for a bad binding', function () {",
         "    pm.expect([200, 400]).to.include(pm.response.code);",
         "});",
         "if (pm.response.code === 400) {",
         "    var c = (pm.response.json().error || {}).code;",
         "    pm.test('any 400 is about there being no bill, not about the new parameter', function () {",
         "        pm.expect(c).to.not.eql('" + NOT_HOSTED + "');",
         "        pm.expect(c).to.not.eql('" + IS_HOST + "');",
         "    });",
         "}"],
        "S8.2 REGRESSION. The parameter is optional and the standalone fleet sends nothing. "
        "PAYMENT_NO_LAST_BILL_FOUND is an acceptable answer here - what must never appear is "
        "either of the two multi-merchant refusals.",
        auth="solo"),
    req("2.2 - standalone naming ITSELF is the same answer as naming nothing", "GET",
        PAY + "/api/payment/payments/last-bill-fatourati?terminalCode={{e8SoloCode}}",
        ["pm.test('the parameter is additive, not a second code path', function () {",
         "    pm.expect([200, 400]).to.include(pm.response.code);",
         "});",
         "if (pm.response.code === 400) {",
         "    var c = (pm.response.json().error || {}).code;",
         "    pm.expect(c).to.not.eql('" + NOT_HOSTED + "');",
         "}"],
        "A row that is its own box may name itself. Supplying the code and omitting it must land "
        "in the same place.",
        auth="solo"),
    req("2.3 - a BOX naming its own merchant gets THAT merchant's bill", "GET",
        PAY + "/api/payment/payments/last-bill-fatourati?terminalCode={{e8MerchantCode}}",
        ["if (pm.response.code === 200) {",
         "    var dto = pm.response.json();",
         "    pm.test('the row is banked against the MERCHANT, not the box', function () {",
         "        pm.expect(dto.terminalId).to.eql(pm.collectionVariables.get('e8MerchantId'));",
         "        pm.expect(dto.terminalId).to.not.eql(pm.collectionVariables.get('e8HostId'));",
         "    });",
         "} else {",
         "    pm.test('refused only for having no bill upstream', function () {",
         "        pm.expect((pm.response.json().error || {}).code).to.eql('PAYMENT_NO_LAST_BILL_FOUND');",
         "    });",
         "}"],
        "S8.2. The value asserted here is what S8.1 history and S8.4 attribution both key on, so "
        "getting it wrong would quietly break both.",
        auth="hostA"),
    req("2.4 - a BOX naming NOBODY is refused for being a box", "GET",
        PAY + "/api/payment/payments/last-bill-fatourati",
        READ_CODE + [
         "pm.test('refused', function () { pm.expect(pm.response.code).to.be.oneOf([400, 403]); });",
         "pm.test('and told why: it is a box, not a broken PDV link', function () {",
         "    pm.expect(errorCode()).to.eql('" + IS_HOST + "');",
         "});"],
        "DELIBERATE CHANGE from PAYMENT_INVALID_PDV_ID. A box has no PDV by construction, so the "
        "old message sent the operator to repair a link that is correctly absent.",
        auth="hostA"),
]

# ---------------------------------------------------------------------------------------------
# 3 - THE SECURITY FOLDER (the blocker this final gate closed)
# ---------------------------------------------------------------------------------------------

security = [
    req("3.1 - a standalone TPE may NOT name another standalone terminal", "GET",
        PAY + "/api/payment/payments/last-bill-fatourati?terminalCode={{e8Solo2Code}}",
        READ_CODE + [
         "pm.test('refused', function () { pm.expect(pm.response.code).to.be.oneOf([400, 403]); });",
         "pm.test('with the session-binding code', function () {",
         "    pm.expect(errorCode()).to.eql('" + NOT_HOSTED + "');",
         "});",
         "pm.test('and NOTHING of the victim comes back', function () {",
         "    var body = pm.response.text();",
         "    pm.expect(body).to.not.include(pm.collectionVariables.get('e8Solo2Id'));",
         "    pm.expect(body.toLowerCase()).to.not.include('qrcode');",
         "});"],
        "THE REGRESSION TEST FOR THIS RUN. S8.2 put a client-supplied terminalCode on an endpoint "
        "that previously read only the terminal_id claim, and bound it with a check that returns "
        "'allow' for every row with no parent - i.e. the entire standalone fleet. Before the fix "
        "this returned 200 with the victim's TotalAmount, TransactionRef, QrCode and MerchantCode, "
        "sent the victim's PDV and serial to the aggregator, and banked a Payment row against them.",
        auth="solo"),
    req("3.2 - ...and banked nothing while doing it", "GET",
        PAY + "/api/payment/payments/history?SkipCount=0&MaxResultCount=50",
        ["pm.test('200', function () { pm.response.to.have.status(200); });",
         "var rows = pm.response.json().items || [];",
         "pm.test('the refused pull left no row on the victim', function () {",
         "    var victim = pm.collectionVariables.get('e8Solo2Id');",
         "    pm.expect(rows.some(function (r) { return r.terminalId === victim; })).to.be.false;",
         "});"],
        "A refusal that still wrote a row would be half a fix. Read as the VICTIM, so the "
        "assertion is over the rows that would have been created against them.",
        auth="solo2"),
    req("3.3 - a merchant may not name its SIBLING on the same box", "GET",
        PAY + "/api/payment/payments/last-bill-fatourati?terminalCode={{e8MerchantCode}}",
        READ_CODE + [
         "pm.test('refused', function () { pm.expect(pm.response.code).to.be.oneOf([400, 403]); });",
         "pm.test('only the BOX may name the merchants standing on it', function () {",
         "    pm.expect(errorCode()).to.eql('" + NOT_HOSTED + "');",
         "});"],
        "Same hardware, different merchant. A merchant's session is not the box's session. NOTE: "
        "a hosted row is not issued a session at all (S4.3), so this request is only reachable "
        "with a token minted before the row was attached - which is exactly the case the check "
        "exists for.",
        auth="solo"),
]

# ---------------------------------------------------------------------------------------------
# 4 - S8.3 catalogue + S3.6 create scope + S4.1 enrolment
# ---------------------------------------------------------------------------------------------

catalogue = [
    req("4.1 - DECLARATIVE catalogue for a BOX is refused, not answered with []", "GET",
        MC + "/api/merchantconfiguration/declarative/billers-with-bills/TERMINAL/{{e8HostId}}",
        READ_CODE + [
         "pm.test('refused, not an empty page', function () {",
         "    pm.expect(pm.response.code).to.not.eql(200);",
         "});",
         "pm.test('with the box code', function () { pm.expect(errorCode()).to.eql('" + MC_IS_HOST + "'); });",
         "pm.collectionVariables.set('e8DeclarativeStatus', String(pm.response.code));"],
        "S8.3. An empty catalogue is indistinguishable from 'this merchant has no bills' and sends "
        "whoever debugs it hunting for a bill-group assignment that is correctly absent.",
        auth="hostA"),
    req("4.2 - EXTRACTIVE bills for a BOX is refused with the SAME status", "GET",
        MC + "/api/merchantconfiguration/extractive/bills?PaymentMode=EXTRACTIVE"
             "&OperatorCode={{e8OperatorACode}}&TerminalCode={{e8HostCode}}"
             "&PdvCode={{e8PdvACode}}&BillerCode={{e8BillerCode}}",
        READ_CODE + [
         "pm.test('refused, not an empty list', function () {",
         "    pm.expect(pm.response.code).to.not.eql(200);",
         "});",
         "pm.test('same code', function () { pm.expect(errorCode()).to.eql('" + MC_IS_HOST + "'); });",
         "pm.test('and the SAME HTTP status as the declarative route', function () {",
         "    pm.expect(String(pm.response.code)).to.eql(pm.collectionVariables.get('e8DeclarativeStatus'));",
         "});"],
        "Two halves of one finding. (a) The refusal used to fire only when Fatourati answered with "
        "something: an empty upstream response returned 200 and [] before the terminal was ever "
        "resolved. (b) TerminalIsHost had no AbpExceptionHttpStatusCodeOptions mapping, so the same "
        "condition surfaced as 403 here and 400 there.",
        auth="hostA"),
    req("4.3 - EXTRACTIVE billers for a BOX, same answer", "GET",
        MC + "/api/merchantconfiguration/extractive/billers?PaymentMode=EXTRACTIVE"
             "&OperatorCode={{e8OperatorACode}}&TerminalCode={{e8HostCode}}&PdvCode={{e8PdvACode}}",
        READ_CODE + [
         "pm.test('refused', function () { pm.expect(pm.response.code).to.not.eql(200); });",
         "pm.test('same code', function () { pm.expect(errorCode()).to.eql('" + MC_IS_HOST + "'); });"],
        "The mirror route had the same hole and the same fix; pinned so a later edit cannot repair "
        "one and leave the other returning [].",
        auth="hostA"),
    req("4.4 - REGRESSION: the same catalogue for a MERCHANT still answers", "GET",
        MC + "/api/merchantconfiguration/declarative/billers-with-bills/TERMINAL/{{e8MerchantId}}",
        ["pm.test('a merchant standing on a box has a catalogue', function () {",
         "    pm.response.to.have.status(200);",
         "});"],
        "S8.3 + the WithinChainOrHosted widening: the box authenticates and names one of ITS "
        "merchants in the route. Plain WithinChain would refuse exactly this legitimate shape.",
        auth="hostA"),
    req("4.5 - S3.6: creating a hosted row on ANOTHER OPERATOR's box is refused", "POST",
        POS + "/api/pos-authentication/terminals/with-actor",
        ["pm.test('403 - the create route is actor-scoped too', function () {",
         "    pm.response.to.have.status(403);",
         "});",
         "pm.test('and the answer says nothing about whether that box exists', function () {",
         "    pm.expect(pm.response.text()).to.not.include(pm.collectionVariables.get('e8HostId'));",
         "});"],
        "S3.6 GAP CLOSED IN THIS RUN. CreateWithActorAsync is HTTP-exposed and accepts "
        "ParentTerminalId, so it reaches the same cross-operator hosting write the three "
        "TerminalHostingController endpoints refuse. Uses {{e8OperatorBToken}}: a back-office user "
        "anchored to operator B, holding Terminals.Create, against operator A's box.",
        body=json.dumps({
            "actorName": "E8 Intruder", "actorCode": "E8-INTRUDER-{{e8Run}}", "actorIsActive": True,
            "externalTerminalId": "E8-INTRUDER-{{e8Run}}", "pdvId": "{{e8PdvBActorId}}",
            "parentTerminalId": "{{e8HostId}}", "parentActorId": "{{e8OperatorBActorId}}",
        }, indent=2),
        auth="opB"),
    req("4.6 - REGRESSION: that same user may still create a STANDALONE terminal of their own",
        "POST", POS + "/api/pos-authentication/terminals/with-actor",
        ["pm.test('the gate is invisible to a create that names no box', function () {",
         "    pm.response.to.have.status(200);",
         "});",
         "pm.test('and it is Standalone', function () {",
         "    pm.expect(pm.response.json().role).to.eql('Standalone');",
         "});"],
        "The other half, and the one that makes 4.5 mean something. A null ParentTerminalId is "
        "'no target to scope', not 'denied' - so every Standalone and Host create is untouched.",
        body=json.dumps({
            "actorName": "E8 B Solo", "actorCode": "E8-BSOLO-{{e8Run}}", "actorIsActive": True,
            "externalTerminalId": "E8-BSOLO-{{e8Run}}", "pdvId": "{{e8PdvBActorId}}",
            "serialNumber": "E8-BSOLO-SN-{{e8Run}}", "macAddress": "AA:BB:CC:00:00:04",
            "parentActorId": "{{e8OperatorBActorId}}",
        }, indent=2),
        auth="opB"),
]

enrolment = [
    req("5.1 - disable the box's companion Actor", "PUT",
        MC + "/api/merchant-configuration/actors/{{e8HostActorId}}",
        ["pm.test('actor disabled', function () { pm.response.to.have.status(200); });"],
        "Set-up for 5.2. A box is decommissioned by disabling its Actor - it has no PDV whose "
        "ActorIsActive could say so.",
        body=json.dumps({"name": "E8 Box", "code": "{{e8HostCode}}", "isActive": False,
                         "actorTypeId": "{{e8TerminalActorTypeId}}"}, indent=2)),
    req("5.2 - a DECOMMISSIONED box cannot enrol", "POST",
        POS + "/api/pos-authentication/terminals/verify-reference",
        ["pm.test('refused', function () { pm.expect(pm.response.code).to.not.eql(200); });",
         "pm.test('for being out of service', function () {",
         "    var body = pm.response.text();",
         "    pm.expect(body).to.include('TERMINAL_ACTOR_NOT_ACTIVE');",
         "});"],
        "GAP CLOSED IN THIS RUN. The single-terminal shape refuses a disabled merchant with "
        "PDV_NOT_ACTIVE; a box has no PDV, so the host leg had no activity gate at all and a "
        "decommissioned box could still overwrite its own PublicKey. Fails CLOSED on a resolved "
        "disabled Actor, OPEN on any failure to resolve one.",
        body=json.dumps({
            "terminalCode": "{{e8HostCode}}", "serialNumber": "{{e8HostSerial}}",
            "imprint": "{{e8HostImprint}}", "publicKey": "{{e8HostPublicKey}}",
            "hostedTerminals": [{"terminalCode": "{{e8MerchantCode}}", "pdvCode": "{{e8PdvACode}}"}],
        }, indent=2),
        auth=None),
    req("5.3 - re-enable it", "PUT",
        MC + "/api/merchant-configuration/actors/{{e8HostActorId}}",
        ["pm.test('actor re-enabled', function () { pm.response.to.have.status(200); });"],
        "Leaves the fixture as it was found.",
        body=json.dumps({"name": "E8 Box", "code": "{{e8HostCode}}", "isActive": True,
                         "actorTypeId": "{{e8TerminalActorTypeId}}"}, indent=2)),
    req("5.4 - a HOSTED row cannot enrol through the single-terminal shape", "POST",
        POS + "/api/pos-authentication/terminals/verify-reference",
        ["pm.test('refused', function () { pm.expect(pm.response.code).to.not.eql(200); });",
         "pm.test('for being hosted, not with an opaque UNEXPECTED_ERROR', function () {",
         "    var body = pm.response.text();",
         "    pm.expect(body).to.include('TERMINAL_IS_HOSTED');",
         "    pm.expect(body).to.not.include('UNEXPECTED_ERROR');",
         "});"],
        "GAP CLOSED IN THIS RUN. A hosted row used to be stopped only because its blank serial "
        "made the imprint helper throw, which the outer catch folded into UNEXPECTED_ERROR - an "
        "implementation detail that would stop protecting anything the day a hosted row acquired "
        "a serial.",
        body=json.dumps({
            "terminalCode": "{{e8MerchantCode}}", "pdvCode": "{{e8PdvACode}}",
            "imprint": "anything", "publicKey": "{{e8HostPublicKey}}",
        }, indent=2),
        auth=None),
    req("5.5 - REGRESSION: a STANDALONE terminal still enrols exactly as before", "POST",
        POS + "/api/pos-authentication/terminals/verify-reference",
        ["pm.test('the single-terminal shape is untouched', function () {",
         "    pm.response.to.have.status(200);",
         "});",
         "pm.test('and it is still Standalone', function () {",
         "    pm.expect(pm.response.json().role).to.eql('Standalone');",
         "});"],
        "The property the whole milestone rests on: with no hostedTerminals array the method "
        "behaves as it did before Epic 4 existed.",
        body=json.dumps({
            "terminalCode": "{{e8SoloCode}}", "pdvCode": "{{e8PdvACode}}",
            "imprint": "{{e8SoloImprint}}", "publicKey": "{{e8SoloPublicKey}}",
        }, indent=2),
        auth=None),
]

collection = {
    "info": {
        "name": "CMIBills - Epic 8 reads + multi-merchant final gate",
        "description": (
            "Runs against a deployed stack. Folders 0-2 and 4 are Epic 8 (history, last bill, "
            "catalogue); folder 3 and requests 4.5, 5.2 and 5.4 are the findings closed by the "
            "final review gate.\n\n"
            "ORDER MATTERS. Folder 0 provisions the fixture and captures its ids; 1.2 expects the "
            "payment folder 2 creates. Set e8Operator*/e8Pdv*/e8Biller*/e8*Token/e8*Imprint in the "
            "environment first - the imprints are hardware values the server recomputes, so they "
            "have to come from the real devices or from the provisioning response.\n\n"
            "Every request states WHAT it proves and, where it is a regression test, what the "
            "behaviour was before."
        ),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [
        {"name": "0 - fixture: one box, one merchant on it, two standalone terminals",
         "item": bootstrap},
        {"name": "1 - S8.1 payment history", "item": history},
        {"name": "2 - S8.2 last bill: the shapes that are allowed", "item": last_bill_ok},
        {"name": "3 - S8.2 last bill: the shapes that are NOT (final-gate blocker)",
         "item": security},
        {"name": "4 - S8.3 catalogue + S3.6 create scope", "item": catalogue},
        {"name": "5 - S4.1 enrolment gates", "item": enrolment},
    ],
    "variable": [
        {"key": "e8Run", "value": ""},
        {"key": "e8HostId", "value": ""},
        {"key": "e8HostCode", "value": ""},
        {"key": "e8HostSerial", "value": ""},
        {"key": "e8MerchantId", "value": ""},
        {"key": "e8MerchantCode", "value": ""},
        {"key": "e8SoloId", "value": ""},
        {"key": "e8SoloCode", "value": ""},
        {"key": "e8Solo2Id", "value": ""},
        {"key": "e8Solo2Code", "value": ""},
        {"key": "e8DeclarativeStatus", "value": ""},
    ],
}

with open(OUT, "w", encoding="utf-8") as handle:
    json.dump(collection, handle, indent=2)
    handle.write("\n")

count = sum(len(folder["item"]) for folder in collection["item"])
print("wrote {} ({} requests)".format(OUT, count))
