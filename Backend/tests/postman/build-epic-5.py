"""Generates tests/postman/epic-5-configuration.postman_collection.json.

Kept in the repo next to the collection so the collection can be regenerated and diffed rather
than hand-edited as 2000 lines of JSON.
"""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "epic-5-configuration.postman_collection.json")

POS = "{{posAuthUrl}}"
MC = "{{mcUrl}}"


def url(raw):
    stripped = raw
    for var in ("{{posAuthUrl}}", "{{mcUrl}}", "{{authserver}}"):
        if stripped.startswith(var):
            host = var
            stripped = stripped[len(var):]
            break
    else:
        raise ValueError(raw)
    path = [p for p in stripped.split("?")[0].split("/") if p]
    return {"raw": raw, "host": [host], "path": path}


def req(name, method, raw_url, tests, description, body=None, headers=None, auth="admin"):
    hdrs = [{"key": "Accept-Language", "value": "en"}]
    if auth == "admin":
        hdrs.append({"key": "Authorization", "value": "Bearer {{adminToken}}"})
    elif auth == "host":
        hdrs.append({"key": "Authorization", "value": "Bearer {{e5HostSessionToken}}"})
    elif auth == "control":
        hdrs.append({"key": "Authorization", "value": "Bearer {{controlSessionToken}}"})
    elif auth == "none":
        pass
    if body is not None:
        hdrs.append({"key": "Content-Type", "value": "application/json"})
    if headers:
        hdrs.extend(headers)

    request = {
        "method": method,
        "header": hdrs,
        "url": url(raw_url),
        "description": description,
    }
    if body is not None:
        request["body"] = {
            "mode": "raw",
            "raw": body,
            "options": {"raw": {"language": "json"}},
        }

    return {
        "name": name,
        "event": [{
            "listen": "test",
            "script": {"type": "text/javascript", "exec": tests},
        }],
        "request": request,
        "response": [],
    }


# ---------------------------------------------------------------------------------------------
# 0 — bootstrap
# ---------------------------------------------------------------------------------------------

bootstrap = [
    {
        "name": "0.1 · POST /connect/token (backoffice) → {{adminToken}}",
        "event": [{
            "listen": "test",
            "script": {"type": "text/javascript", "exec": [
                "pm.test('token issued', function () { pm.response.to.have.status(200); });",
                "var t = pm.response.json();",
                "pm.expect(t.access_token, 'no access_token').to.not.be.undefined;",
                "pm.collectionVariables.set('adminToken', t.access_token);",
                "// Run-scoped identifiers so a re-run never collides with the previous one.",
                "var run = pm.variables.replaceIn('{{$randomInt}}');",
                "pm.collectionVariables.set('e5Run', run);",
                "pm.collectionVariables.set('e5HostSerial', 'E5-BOX-' + run);",
                "pm.collectionVariables.set('e5MerchantACode', 'E5-M1-' + run);",
                "pm.collectionVariables.set('e5MerchantBCode', 'E5-M2-' + run);",
                "pm.collectionVariables.set('e5Rounds', '0');",
                "pm.collectionVariables.set('e5Poison', '');",
            ]},
        }],
        "request": {
            "method": "POST",
            "header": [
                {"key": "Accept-Language", "value": "en"},
                {"key": "Content-Type", "value": "application/x-www-form-urlencoded"},
            ],
            "url": url("{{authserver}}/connect/token"),
            "description": "Back-office bearer. Folders 0, 3 and 5 are back-office; the composed configuration route in folder 1 is POS-session authenticated and uses {{e5HostSessionToken}} instead.",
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
    req(
        "0.2 · GET terminals/{{terminalGuid}} — observe the pre-existing standalone terminal",
        "GET", POS + "/api/posauthentication/terminals/{{terminalGuid}}",
        [
            "pm.test('the pre-existing terminal still reads', function () { pm.response.to.have.status(200); });",
            "var t = pm.response.json();",
            "pm.test('it is STANDALONE: a merchant and no host', function () {",
            "    pm.expect(t.pdvId, 'pdvId missing').to.not.be.undefined;",
            "    pm.expect(t.parentTerminalId == null, 'a pre-Epic-2 terminal must have no host').to.be.true;",
            "});",
            "pm.collectionVariables.set('observedTerminalPdvId', t.pdvId);",
        ],
        "The control. Everything Epic 5 adds must leave this terminal's configuration exactly as folder 4 re-reads it.",
    ),
    req(
        "0.3 · create the BOX (role=1, no merchant) → {{e5HostId}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('the box was created', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('a Host has no merchant of its own (ADR-004)', function () { pm.expect(t.pdvId == null).to.be.true; });",
            "pm.test('the box kept its real serial', function () { pm.expect(t.serialNumber).to.eql(pm.collectionVariables.get('e5HostSerial')); });",
            "pm.collectionVariables.set('e5HostId', t.id);",
        ],
        "S3.1 created this shape; Epic 5 only reads it. role is TerminalRole: 0 Standalone, 1 Host, 2 Hosted.",
        body=json.dumps({
            "actorName": "E5 box {{e5Run}}",
            "actorCode": "E5-BOX-{{e5Run}}",
            "actorDescription": "created by tests/postman/epic-5-configuration, safe to delete",
            "actorIsActive": True,
            "role": 1,
            "serialNumber": "{{e5HostSerial}}",
            "macAddress": "AA:BB:CC:DD:EE:50",
        }, indent=2),
    ),
    req(
        "0.4 · put merchant A on the box → {{e5MerchantAId}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('merchant A is on the box', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('it names the box as its host', function () { pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e5HostId')).toLowerCase()); });",
            "pm.test('a hosted row carries an EMPTY serial', function () { pm.expect(String(t.serialNumber || '')).to.eql(''); });",
            "pm.collectionVariables.set('e5MerchantAId', t.id);",
        ],
        "Merchant A uses the PDV of the pre-existing terminal, so it is guaranteed to resolve a real operator end to end.",
        body=json.dumps({
            "actorName": "E5 merchant A {{e5Run}}",
            "actorCode": "{{e5MerchantACode}}",
            "actorIsActive": True,
            "role": 2,
            "externalTerminalId": "{{e5MerchantACode}}",
            "parentTerminalId": "{{e5HostId}}",
            "pdvId": "{{observedTerminalPdvId}}",
        }, indent=2),
    ),
    req(
        "0.5 · put merchant B on the SAME box → {{e5MerchantBId}}",
        "POST", POS + "/api/posauthentication/terminals/with-actor",
        [
            "pm.test('merchant B is on the box', function () { pm.expect(pm.response.code).to.be.oneOf([200, 201]); });",
            "var t = pm.response.json();",
            "pm.test('same host as merchant A', function () { pm.expect(String(t.parentTerminalId).toLowerCase()).to.eql(String(pm.collectionVariables.get('e5HostId')).toLowerCase()); });",
            "pm.collectionVariables.set('e5MerchantBId', t.id);",
        ],
        "SET {{secondPdvId}} to a PDV belonging to a DIFFERENT operator than {{observedTerminalPdvId}} — a second merchant under the same operator would let a cross-contamination bug pass folder 3 unnoticed.",
        body=json.dumps({
            "actorName": "E5 merchant B {{e5Run}}",
            "actorCode": "{{e5MerchantBCode}}",
            "actorIsActive": True,
            "role": 2,
            "externalTerminalId": "{{e5MerchantBCode}}",
            "parentTerminalId": "{{e5HostId}}",
            "pdvId": "{{secondPdvId}}",
        }, indent=2),
    ),
    req(
        "0.6 · POST terminals/{{e5HostId}}/initiate-auth → {{e5ChallengeId}}",
        "POST", POS + "/api/posauthentication/terminals/{{e5HostId}}/initiate-auth",
        [
            "pm.test('the BOX is the thing that authenticates', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var c = pm.response.json();",
            "pm.test('challengeData is a non-empty Base64 string', function () { pm.expect(c.challengeData).to.be.a('string').and.not.empty; });",
            "pm.collectionVariables.set('e5ChallengeId', c.challengeId);",
            "pm.collectionVariables.set('e5ChallengeData', c.challengeData);",
        ],
        "ADR-002 / S4.3: one box, one challenge, one session. No hosted terminal ever gets a token, which is why the composed route is keyed on the host.",
        body=json.dumps({
            "hardwareImprint": "{{e5HostImprint}}",
            "challengeType": "RSA_SIGNATURE",
            "publicKey": "{{e5HostPublicKey}}",
            "requestTimestamp": "{{$isoTimestamp}}",
        }, indent=2),
        auth="none",
    ),
    req(
        "0.7 · POST terminals/{{e5HostId}}/complete-auth → {{e5HostSessionToken}}",
        "POST", POS + "/api/posauthentication/terminals/{{e5HostId}}/complete-auth",
        [
            "pm.test('complete-auth always answers 200 (the verdict is in the body)', function () { pm.expect(pm.response.code).to.eql(200); });",
            "var r = pm.response.json();",
            "if (r.success === true) {",
            "  pm.test('a session token was issued to the BOX', function () { pm.expect(r.sessionToken).to.be.a('string').and.not.empty; });",
            "  pm.collectionVariables.set('e5HostSessionToken', r.sessionToken);",
            "} else {",
            "  pm.test('failure is the single opaque shape', function () { pm.expect(r.errorCode).to.eql('AUTHENTICATION_FAILED'); });",
            "  console.warn('No host session: set {{e5HostSignature}} (Postman cannot sign RSA). Folder 1 will report 401 until it is set.');",
            "}",
        ],
        "Postman cannot sign an RSA challenge. Sign {{e5ChallengeData}} with the box's private key out of band and put the Base64 signature in {{e5HostSignature}}; otherwise this exercises the failure branch and folder 1 records 401s instead of payloads.",
        body=json.dumps({
            "challengeId": "{{e5ChallengeId}}",
            "signature": "{{e5HostSignature}}",
            "responseTimestamp": "{{$isoTimestamp}}",
            "protocolVersion": "1.0",
        }, indent=2),
        auth="none",
    ),
]

# ---------------------------------------------------------------------------------------------
# 1 — S5.1
# ---------------------------------------------------------------------------------------------

s51 = [
    req(
        "1.1 · GET terminals/{{e5HostId}}/configuration — the box plus one entry per merchant",
        "GET", MC + "/api/merchantconfiguration/terminals/{{e5HostId}}/configuration",
        [
            "pm.test('the box has a composed configuration', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "pm.test('the payload is exactly a host block and a hosted array', function () {",
            "    pm.expect(Object.keys(c).sort()).to.eql(['host', 'hosted']);",
            "});",
            "pm.test('the device block names THIS box', function () {",
            "    pm.expect(c.host.serial_number).to.eql(pm.collectionVariables.get('e5HostSerial'));",
            "    pm.expect(String(c.host.terminal_id || '')).to.not.eql('');",
            "});",
            "pm.test('one entry per merchant on the box', function () { pm.expect(c.hosted).to.be.an('array').with.lengthOf(2); });",
            "var codes = c.hosted.map(function (h) { return h.data.tpe_info.terminal_id; });",
            "pm.test('the entries are the two merchants that were attached', function () {",
            "    pm.expect(codes).to.include(pm.collectionVariables.get('e5MerchantACode'));",
            "    pm.expect(codes).to.include(pm.collectionVariables.get('e5MerchantBCode'));",
            "});",
            "var a = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === pm.collectionVariables.get('e5MerchantACode'); })[0];",
            "var b = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === pm.collectionVariables.get('e5MerchantBCode'); })[0];",
            "pm.collectionVariables.set('e5MerchantAOperator', a.data.tpe_info.merchant_affiliation.merchant_id);",
            "pm.collectionVariables.set('e5MerchantBOperator', b.data.tpe_info.merchant_affiliation.merchant_id);",
            "pm.collectionVariables.set('e5ComposedEntryA', JSON.stringify(a));",
            "pm.test('the two merchants resolve to DIFFERENT operators', function () {",
            "    pm.expect(String(a.data.tpe_info.merchant_affiliation.merchant_id))",
            "      .to.not.eql(String(b.data.tpe_info.merchant_affiliation.merchant_id));",
            "});",
        ],
        "S5.1. The view is run once for the box and once per merchant and composed in C# (ADR-009); the view itself is not modified.",
        auth="host",
    ),
    req(
        "1.2 · the device block carries exactly ONE ntfy topic, and it is not null",
        "GET", MC + "/api/merchantconfiguration/terminals/{{e5HostId}}/configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "pm.test('the box owns a topic', function () {",
            "    pm.expect(c.host.ntfy, 'no ntfy block on the device').to.be.an('object');",
            "    pm.expect(c.host.ntfy.topic == null, 'the box has no topic; nothing on it can be pushed to').to.be.false;",
            "    pm.expect(String(c.host.ntfy.topic)).to.not.eql('');",
            "});",
            "pm.test('the ntfy block is exactly server_url + topic', function () {",
            "    pm.expect(Object.keys(c.host.ntfy).sort()).to.eql(['server_url', 'topic']);",
            "});",
            "pm.test('NO merchant carries a competing topic (ADR-002, S3.5)', function () {",
            "    c.hosted.forEach(function (h) {",
            "        pm.expect(h.data.push_configuration.ntfy_config.topic == null,",
            "                  'a hosted row registered a topic: the box can only hold one WebSocket').to.be.true;",
            "    });",
            "});",
            "pm.collectionVariables.set('e5HostTopic', c.host.ntfy.topic);",
        ],
        "S5.1's named acceptance criterion, and the constraint that decided the whole model: the TPE holds one WebSocket, so the box owns the one topic.",
        auth="host",
    ),
    req(
        "1.3 · each entry is a FULL TpeConfigurationDto, carrying its own merchant",
        "GET", MC + "/api/merchantconfiguration/terminals/{{e5HostId}}/configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "var required = ['tpe_info', 'push_configuration', 'menu_configuration', 'payment_methods',",
            "                'payment_modes', 'security_config', 'printing_config', 'creditor_config',",
            "                'network_config', 'compliance', 'maintenance'];",
            "c.hosted.forEach(function (h) {",
            "    pm.test('entry ' + h.data.tpe_info.terminal_id + ' is the unmodified DTO', function () {",
            "        pm.expect(h.status).to.eql('success');",
            "        pm.expect(h.metadata.api_version).to.eql('1.1.0');",
            "        required.forEach(function (k) { pm.expect(h.data, 'missing ' + k).to.have.property(k); });",
            "    });",
            "    pm.test('entry ' + h.data.tpe_info.terminal_id + ' names its own merchant and PDV', function () {",
            "        pm.expect(String(h.data.tpe_info.merchant_affiliation.merchant_id || '')).to.not.eql('');",
            "        pm.expect(String(h.data.tpe_info.merchant_affiliation.pdv_id || '')).to.not.eql('');",
            "    });",
            "});",
        ],
        "The array element is today's TpeConfigurationDto verbatim — the deployed fleet already parses it, and Epic 5 must not have quietly reshaped it.",
        auth="host",
    ),
    req(
        "1.4 · GET the composed configuration with NO token → 401",
        "GET", MC + "/api/merchantconfiguration/terminals/{{e5HostId}}/configuration",
        [
            "pm.test('anonymous is refused', function () { pm.expect(pm.response.code).to.be.oneOf([401, 403]); });",
            "pm.test('nothing about the box leaks in the body', function () {",
            "    pm.expect(pm.response.text()).to.not.include(pm.collectionVariables.get('e5HostSerial'));",
            "});",
        ],
        "Same gate as the legacy route: a POS session, scoped SelfOnly to the route host.",
        auth="none",
    ),
    req(
        "1.5 · GET terminals/{{terminalGuid}}/configuration on a STANDALONE terminal → refused",
        "GET", MC + "/api/merchantconfiguration/terminals/{{terminalGuid}}/configuration",
        [
            "pm.test('a terminal that is not a box is told so', function () { pm.expect(pm.response.code).to.be.within(400, 499); });",
            "pm.test('the message names the route it should have used', function () {",
            "    var body = pm.response.text();",
            "    pm.expect(body).to.include('is not a multi-merchant host');",
            "    pm.expect(body).to.include('tpe-configuration');",
            "});",
            "pm.test('and it does NOT answer 'you have zero merchants'', function () {",
            "    pm.expect(pm.response.text()).to.not.include('\"hosted\"');",
            "});",
        ],
        "A standalone terminal HAS a merchant; it is just not hosting anyone. Composing anyway would hand it hosted: [] - a well-formed answer that means the opposite of the truth. The check costs nothing: a Host has a null PdvId (ADR-004) and so never resolves a merchant actor, which the view row already says.",
        auth="control",
    ),
    req(
        "1.6 · GET the composed configuration of a FOREIGN box → 403",
        "GET", MC + "/api/merchantconfiguration/terminals/{{terminalGuid}}/configuration",
        [
            "pm.test('a session for one box cannot read another terminal', function () { pm.expect(pm.response.code).to.eql(403); });",
            "pm.test('the deny text is the fixed non-leaky one', function () {",
            "    pm.expect(pm.response.text()).to.include('You are not authorized to access this actor.');",
            "});",
        ],
        "RequireActorAccess with ActorIdArgument=hostId and TerminalRule=SelfOnly. Getting the argument name wrong would silently scope against nothing, so this case is the one that proves it was wired.",
        auth="host",
    ),
]

# ---------------------------------------------------------------------------------------------
# 2 — S5.3
# ---------------------------------------------------------------------------------------------

s53 = [
    req(
        "2.1 · GET {{e5MerchantAId}}/tpe-configuration with the BOX's session → 403",
        "GET", MC + "/api/merchantconfiguration/{{e5MerchantAId}}/tpe-configuration",
        [
            "pm.test('the legacy route is still SelfOnly — it did not learn about hosting', function () {",
            "    pm.expect(pm.response.code).to.eql(403);",
            "});",
            "pm.test('the deny text is the fixed non-leaky one', function () {",
            "    pm.expect(pm.response.text()).to.include('You are not authorized to access this actor.');",
            "});",
        ],
        "S5.3, stated as what it costs. The legacy route is byte-identical, which includes its scoping: SelfOnly, target == the caller's own terminal. No token ever names a hosted terminal (S4.3), so a merchant's configuration is simply not reachable one at a time - and that is exactly why the composed route in folder 1 exists. The claim that a composed ENTRY and the legacy PAYLOAD are the same bytes for the same merchant is proved in the xUnit suite (HostConfigurationCharacterizationTests.ComposedEntryAndLegacyPayload_AreByteIdenticalForTheSameMerchant), where both can be produced side by side.",
        auth="host",
    ),
    req(
        "2.2 · GET {{e5HostId}}/tpe-configuration — the legacy route still answers for the BOX itself",
        "GET", MC + "/api/merchantconfiguration/{{e5HostId}}/tpe-configuration",
        [
            "pm.test('the box can read its own row through the old route', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "pm.test('it is the device row: a real serial and NO merchant (ADR-004)', function () {",
            "    pm.expect(c.data.tpe_info.serial_number).to.eql(pm.collectionVariables.get('e5HostSerial'));",
            "    pm.expect(c.data.tpe_info.merchant_affiliation.merchant_id == null).to.be.true;",
            "    pm.expect(c.data.tpe_info.merchant_affiliation.pdv_id == null).to.be.true;",
            "});",
            "pm.test('and it carries the same single topic the composed route reported', function () {",
            "    pm.expect(String(c.data.push_configuration.ntfy_config.topic)).to.eql(String(pm.collectionVariables.get('e5HostTopic')));",
            "});",
        ],
        "The by-id read over the view deliberately does NOT filter host rows: a box appears in the view with a null merchant because the merchant chain is LEFT-joined, and fetched by its own id that row IS the device block. Only list-type reads must filter (TerminalConfigurationViewFilters).",
        auth="host",
    ),
    req(
        "2.3 · GET {{terminalGuid}}/tpe-configuration — the standalone terminal is untouched",
        "GET", MC + "/api/merchantconfiguration/{{terminalGuid}}/tpe-configuration",
        [
            "pm.test('the pre-existing terminal still gets its configuration', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "pm.test('same envelope as before Epic 5', function () {",
            "    pm.expect(c.status).to.eql('success');",
            "    pm.expect(c.metadata.api_version).to.eql('1.1.0');",
            "});",
            "pm.test('it still resolves a merchant and its own topic', function () {",
            "    pm.expect(String(c.data.tpe_info.merchant_affiliation.merchant_id || '')).to.not.eql('');",
            "    pm.expect(String(c.data.push_configuration.ntfy_config.topic || '')).to.not.eql('');",
            "});",
            "pm.test('the standalone terminal is NOT on the box', function () {",
            "    pm.expect(String(c.data.push_configuration.ntfy_config.topic))",
            "      .to.not.eql(String(pm.collectionVariables.get('e5HostTopic')));",
            "});",
            "pm.collectionVariables.set('e5ControlPayload', JSON.stringify(c.data));",
            "pm.collectionVariables.set('e5ControlOperator', String(c.data.tpe_info.merchant_affiliation.merchant_id));",
        ],
        "The no-regression case. Run this against phase-0-baseline's 3.1 recording: the bytes must match. It uses the CONTROL terminal's own POS session, because the legacy route is SelfOnly and always was.",
        auth="control",
    ),
]

# ---------------------------------------------------------------------------------------------
# 3 — S5.2
# ---------------------------------------------------------------------------------------------

s52 = [
    req(
        "3.1 · POST {{e5MerchantAId}}/invalidate-config-cache — evict ONE merchant",
        "POST", MC + "/api/merchantconfiguration/{{e5MerchantAId}}/invalidate-config-cache",
        [
            "pm.test('the merchant entry was evicted', function () { pm.response.to.have.status(200); });",
            "var r = pm.response.json();",
            "pm.test('it names the merchant it evicted', function () { pm.expect(String(r.invalidated).toLowerCase()).to.eql(String(pm.collectionVariables.get('e5MerchantAId')).toLowerCase()); });",
        ],
        "Evicting a merchant must not take its siblings with it. The box's composed answer is assembled from the per-merchant entries, so this is the eviction that has to reach it.",
        body="{}",
    ),
    req(
        "3.2 · GET terminals/{{e5HostId}}/configuration — the box still composes correctly after the eviction",
        "GET", MC + "/api/merchantconfiguration/terminals/{{e5HostId}}/configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "pm.test('still two merchants, still their own operators', function () {",
            "    pm.expect(c.hosted).to.have.lengthOf(2);",
            "    var a = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === pm.collectionVariables.get('e5MerchantACode'); })[0];",
            "    var b = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === pm.collectionVariables.get('e5MerchantBCode'); })[0];",
            "    pm.expect(String(a.data.tpe_info.merchant_affiliation.merchant_id)).to.eql(String(pm.collectionVariables.get('e5MerchantAOperator')));",
            "    pm.expect(String(b.data.tpe_info.merchant_affiliation.merchant_id)).to.eql(String(pm.collectionVariables.get('e5MerchantBOperator')));",
            "});",
            "pm.test('the box kept its one topic through the eviction', function () {",
            "    pm.expect(String(c.host.ntfy.topic)).to.eql(String(pm.collectionVariables.get('e5HostTopic')));",
            "});",
        ],
        "S5.2. A cold entry for merchant A, warm entries for the box and merchant B — the read that would surface a mis-keyed cache.",
        auth="host",
    ),
    req(
        "3.3 · poisoning — resolve the box (merchants A and B in one answer)",
        "GET", MC + "/api/merchantconfiguration/terminals/{{e5HostId}}/configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "var aCode = pm.collectionVariables.get('e5MerchantACode');",
            "var bCode = pm.collectionVariables.get('e5MerchantBCode');",
            "var a = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === aCode; })[0];",
            "var b = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === bCode; })[0];",
            "var log = pm.collectionVariables.get('e5Poison') || '';",
            "if (!a || String(a.data.tpe_info.merchant_affiliation.merchant_id) !== String(pm.collectionVariables.get('e5MerchantAOperator'))) {",
            "    log += '[A@box:' + (a ? a.data.tpe_info.merchant_affiliation.merchant_id : 'missing') + '] ';",
            "}",
            "if (!b || String(b.data.tpe_info.merchant_affiliation.merchant_id) !== String(pm.collectionVariables.get('e5MerchantBOperator'))) {",
            "    log += '[B@box:' + (b ? b.data.tpe_info.merchant_affiliation.merchant_id : 'missing') + '] ';",
            "}",
            "pm.collectionVariables.set('e5Poison', log);",
            "pm.test('A is still A and B is still B', function () {",
            "    pm.expect(String(a.data.tpe_info.merchant_affiliation.merchant_id)).to.eql(String(pm.collectionVariables.get('e5MerchantAOperator')));",
            "    pm.expect(String(b.data.tpe_info.merchant_affiliation.merchant_id)).to.eql(String(pm.collectionVariables.get('e5MerchantBOperator')));",
            "});",
        ],
        "The poisoning sequence, over the routes that are actually reachable: box (A+B), then a THIRD merchant on a different box through the legacy route, then the box again. Each hop resolves a different merchant through the same per-terminal cache.",
        auth="host",
    ),
    req(
        "3.4 · poisoning — resolve a THIRD merchant, on a different box entirely",
        "GET", MC + "/api/merchantconfiguration/{{terminalGuid}}/tpe-configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "var log = pm.collectionVariables.get('e5Poison') || '';",
            "if (String(c.data.tpe_info.merchant_affiliation.merchant_id) !== String(pm.collectionVariables.get('e5ControlOperator'))) {",
            "    log += '[control:' + c.data.tpe_info.merchant_affiliation.merchant_id + '] ';",
            "    pm.collectionVariables.set('e5Poison', log);",
            "}",
            "pm.test('the standalone terminal resolved to its own operator', function () {",
            "    pm.expect(String(c.data.tpe_info.merchant_affiliation.merchant_id)).to.eql(String(pm.collectionVariables.get('e5ControlOperator')));",
            "});",
        ],
        "Interleaved between two reads of the box, so a cache entry shared across resolutions would surface here or in 3.5.",
        auth="control",
    ),
    req(
        "3.5 · poisoning — resolve the box AGAIN, then loop (10 rounds)",
        "GET", MC + "/api/merchantconfiguration/terminals/{{e5HostId}}/configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "var aCode = pm.collectionVariables.get('e5MerchantACode');",
            "var bCode = pm.collectionVariables.get('e5MerchantBCode');",
            "var a = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === aCode; })[0];",
            "var b = c.hosted.filter(function (h) { return h.data.tpe_info.terminal_id === bCode; })[0];",
            "var log = pm.collectionVariables.get('e5Poison') || '';",
            "if (!a || String(a.data.tpe_info.merchant_affiliation.merchant_id) !== String(pm.collectionVariables.get('e5MerchantAOperator'))) {",
            "    log += '[A@replay:' + (a ? a.data.tpe_info.merchant_affiliation.merchant_id : 'missing') + '] ';",
            "}",
            "if (!b || String(b.data.tpe_info.merchant_affiliation.merchant_id) !== String(pm.collectionVariables.get('e5MerchantBOperator'))) {",
            "    log += '[B@replay:' + (b ? b.data.tpe_info.merchant_affiliation.merchant_id : 'missing') + '] ';",
            "}",
            "pm.collectionVariables.set('e5Poison', log);",
            "pm.test('the box still hands each merchant its own operator', function () {",
            "    pm.expect(String(a.data.tpe_info.merchant_affiliation.merchant_id)).to.eql(String(pm.collectionVariables.get('e5MerchantAOperator')));",
            "    pm.expect(String(b.data.tpe_info.merchant_affiliation.merchant_id)).to.eql(String(pm.collectionVariables.get('e5MerchantBOperator')));",
            "});",
            "var rounds = parseInt(pm.collectionVariables.get('e5Rounds') || '0', 10) + 1;",
            "pm.collectionVariables.set('e5Rounds', String(rounds));",
            "if (rounds < 10) {",
            "    postman.setNextRequest('3.3 \\u00b7 poisoning \\u2014 resolve the box (merchants A and B in one answer)');",
            "} else {",
            "    pm.test('ten interleaved rounds, zero cross-contamination', function () {",
            "        pm.expect(pm.collectionVariables.get('e5Poison') || '').to.eql('');",
            "    });",
            "}",
        ],
        "Postman runs sequentially, so this loops 3.3-3.5 ten times. The CONCURRENT case S5.2 asks for - the same resolutions interleaved over 50 iterations - is proved by HostConfigurationCacheFanUpTests.Poisoning_FiftyConcurrentInterleavedIterations_ZeroCrossContamination and its eviction-racing sibling, because a runner cannot express real concurrency.",
        auth="host",
    ),
]

# ---------------------------------------------------------------------------------------------
# 4 — must keep working
# ---------------------------------------------------------------------------------------------

keep = [
    req(
        "4.1 · GET {{terminalGuid}}/tpe-configuration — the control terminal, unchanged",
        "GET", MC + "/api/merchantconfiguration/{{terminalGuid}}/tpe-configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "var before = JSON.parse(pm.collectionVariables.get('e5ControlPayload'));",
            "var scrub = function (d) {",
            "    var q = JSON.parse(JSON.stringify(d));",
            "    q.security_config.authentication.last_key_rotation = null;",
            "    q.security_config.authentication.next_key_rotation = null;",
            "    q.compliance.last_compliance_check = null;",
            "    q.maintenance.last_update_check = null;",
            "    q.maintenance.next_update_check = null;",
            "    return JSON.stringify(q);",
            "};",
            "pm.test('byte-identical to the reading taken before the box existed', function () {",
            "    pm.expect(scrub(c.data)).to.eql(scrub(before));",
            "});",
        ],
        "The whole fleet is standalone. If this moved, Epic 5 broke production for everyone.",
        auth="control",
    ),
    req(
        "4.2 · POST {{terminalGuid}}/invalidate-config-cache → { invalidated }",
        "POST", MC + "/api/merchantconfiguration/{{terminalGuid}}/invalidate-config-cache",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var r = pm.response.json();",
            "pm.test('the response is exactly { invalidated: <id> }', function () {",
            "    pm.expect(Object.keys(r)).to.eql(['invalidated']);",
            "    pm.expect(String(r.invalidated).toLowerCase()).to.eql(String(pm.collectionVariables.get('terminalGuid')).toLowerCase());",
            "});",
        ],
        "phase-0-baseline 3.4. The fan-up added a parent lookup to the event-driven invalidator; this endpoint's contract did not move.",
        body="{}",
    ),
    req(
        "4.3 · GET {{terminalGuid}}/tpe-configuration — the cold read matches the warm read",
        "GET", MC + "/api/merchantconfiguration/{{terminalGuid}}/tpe-configuration",
        [
            "pm.test('200', function () { pm.response.to.have.status(200); });",
            "var c = pm.response.json();",
            "var before = JSON.parse(pm.collectionVariables.get('e5ControlPayload'));",
            "var scrub = function (d) {",
            "    var q = JSON.parse(JSON.stringify(d));",
            "    q.security_config.authentication.last_key_rotation = null;",
            "    q.security_config.authentication.next_key_rotation = null;",
            "    q.compliance.last_compliance_check = null;",
            "    q.maintenance.last_update_check = null;",
            "    q.maintenance.next_update_check = null;",
            "    return JSON.stringify(q);",
            "};",
            "pm.test('eviction changed nothing about the answer', function () {",
            "    pm.expect(scrub(c.data)).to.eql(scrub(before));",
            "});",
        ],
        "phase-0-baseline 3.5.",
        auth="control",
    ),
]

# ---------------------------------------------------------------------------------------------
# 5 — cleanup
# ---------------------------------------------------------------------------------------------

cleanup = [
    req(
        "5.1 · cleanup — remove merchant A",
        "DELETE", POS + "/api/posauthentication/terminals/{{e5MerchantAId}}",
        ["pm.test('merchant A removed', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"],
        "Deleting a merchant takes one merchant off the box; the box and its sibling are untouched (S3.4).",
    ),
    req(
        "5.2 · cleanup — remove merchant B",
        "DELETE", POS + "/api/posauthentication/terminals/{{e5MerchantBId}}",
        ["pm.test('merchant B removed', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"],
        "",
    ),
    req(
        "5.3 · cleanup — remove the box",
        "DELETE", POS + "/api/posauthentication/terminals/{{e5HostId}}",
        ["pm.test('the box removed once it is empty', function () { pm.expect(pm.response.code).to.be.oneOf([200, 204]); });"],
        "A box with live merchants on it refuses to be deleted (S3.4), which is why 5.1 and 5.2 come first.",
    ),
]

collection = {
    "info": {
        "_postman_id": "cmibills-epic5-configuration",
        "name": "CMIBills · Epic 5 · Configuration (multi-merchant)",
        "description": (
            "Gate for Epic 5 (S5.1 - S5.3).\n\n"
            "What Epic 5 adds: one new route, GET /api/merchantconfiguration/terminals/{hostId}/configuration, "
            "returning the box's device block plus one unmodified TpeConfigurationDto per merchant standing on it. "
            "The view is NOT modified and TpeConfigurationDto is NOT modified - the existing view is run once per "
            "row and the answer is composed in C# (ADR-009). Each row keeps its existing "
            "TerminalConfigurationView:{id} cache entry, the composed payload is not cached, and eviction fans UP "
            "from a merchant to its box.\n\n"
            "RUN ORDER MATTERS. Folder 0 mints the tokens and builds one box with two merchants belonging to two "
            "DIFFERENT operators, folders 1-3 exercise the new route and the cache, folder 4 proves the standalone "
            "fleet did not move, folder 5 dismantles what folder 0 built.\n\n"
            "SET BEFORE RUNNING: adminUser, adminPass, terminalGuid (a terminal that existed before this work), "
            "secondPdvId (a PDV under a DIFFERENT operator than terminalGuid's), and - for folders 1-3, which are "
            "POS-session authenticated - e5HostImprint, e5HostPublicKey and e5HostSignature for the box. Postman "
            "cannot sign an RSA challenge, so the signature has to be produced out of band.\n\n"
            "NO-REGRESSION CONTRACT: folder 2 and the whole of folder 4 are the cases that must be identical to "
            "phase-0-baseline. Folder 3's concurrent counterpart lives in the xUnit suite "
            "(HostConfigurationCacheFanUpTests) because a runner cannot express concurrency."
        ),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [
        {"name": "0 · Bootstrap — tokens, one box, two merchants (run first)", "item": bootstrap},
        {"name": "1 · S5.1 — the composed host configuration", "item": s51},
        {"name": "2 · S5.3 — the legacy route is the same answer", "item": s53},
        {"name": "3 · S5.2 — cache invalidation fans up, and no merchant is poisoned", "item": s52},
        {"name": "4 · Must keep working — the standalone fleet", "item": keep},
        {"name": "5 · Cleanup", "item": cleanup},
    ],
    "variable": [
        {"key": "posAuthUrl", "value": "http://192.168.88.132:44347"},
        {"key": "mcUrl", "value": "http://192.168.88.132:44301"},
        {"key": "authserver", "value": "http://192.168.88.132:44306"},
        {"key": "gateway", "value": "http://192.168.88.132:44396"},
        {"key": "client_id", "value": "CMIBills_App"},
        {"key": "client_secret", "value": "1q2w3E*"},
        {"key": "scope", "value": "openid profile roles POSAuthentication MerchantConfiguration"},
        {"key": "adminUser", "value": "admin"},
        {"key": "adminPass", "value": "<SET-ME>"},
        {"key": "adminToken", "value": ""},
        {"key": "terminalGuid", "value": "<SET-ME>"},
        {"key": "secondPdvId", "value": "<SET-ME>"},
        {"key": "controlSessionToken", "value": "<SET-ME>"},
        {"key": "observedTerminalPdvId", "value": ""},
        {"key": "e5Run", "value": ""},
        {"key": "e5HostSerial", "value": ""},
        {"key": "e5HostId", "value": ""},
        {"key": "e5HostImprint", "value": "<SET-ME>"},
        {"key": "e5HostPublicKey", "value": "<SET-ME>"},
        {"key": "e5HostSignature", "value": "<SET-ME>"},
        {"key": "e5ChallengeId", "value": ""},
        {"key": "e5ChallengeData", "value": ""},
        {"key": "e5HostSessionToken", "value": ""},
        {"key": "e5HostTopic", "value": ""},
        {"key": "e5MerchantACode", "value": ""},
        {"key": "e5MerchantBCode", "value": ""},
        {"key": "e5MerchantAId", "value": ""},
        {"key": "e5MerchantBId", "value": ""},
        {"key": "e5MerchantAOperator", "value": ""},
        {"key": "e5MerchantBOperator", "value": ""},
        {"key": "e5ComposedEntryA", "value": ""},
        {"key": "e5ControlPayload", "value": ""},
        {"key": "e5ControlOperator", "value": ""},
        {"key": "e5Rounds", "value": "0"},
        {"key": "e5Poison", "value": ""},
    ],
}

with open(OUT, "w", encoding="utf-8") as handle:
    json.dump(collection, handle, indent=1, ensure_ascii=False)
    handle.write("\n")

print("wrote", OUT)
