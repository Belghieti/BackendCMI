#!/usr/bin/env python3
"""
Builds: which-auth-factor.postman_collection.json   (REQ-06 - one assertion set per caller state)

WHAT IT PROVES
  A conditional-auth refusal now says WHICH factor to obtain, so the TPE can recover instead of
  guessing. Three caller states, three codes, ONE status:

    caller state                                 code                                status
    ------------------------------------------- ----------------------------------- ------
    terminal id present, session live, no user   *_USER_AUTH_REQUIRED                 401
    terminal id present, session EXPIRED         *_TERMINAL_SESSION_EXPIRED           401
    no terminal identity at all (anonymous)      *_AUTH_REQUIREMENT_NOT_SATISFIED     401

  Payment answers PAYMENT_*; MerchantConfiguration answers MerchantConfiguration:Auth:* - a service
  never leaks another's namespace. Both are asserted because both gate the same TPE flows, and the
  point of putting the decision in the shared evaluator is that they cannot disagree.

  WHY THE STATUS MUST NOT MOVE: the refinement is additive. A deployed TPE that knows none of these
  codes has to keep seeing exactly the 401 it saw before, so every assertion checks 401 AND the code.

  THE DISCLOSURE GATE is asserted too: an anonymous caller keeps the opaque code. Naming the missing
  factor to a caller that never presented a terminal identity would describe how the endpoint is
  protected to anyone who asks.

HOW TO RUN
  Folders 1 and 4 need no DB state. Folder 2 (operator required) asserts what a terminal-only session
  gets when the row demands an operator:
      etc/docker/set-auth-requirement.sh APPLY=1 VALUE=1
  Folder 3 (expired session) needs a token that has aged out - see the folder description; it reports
  a NOTE and skips rather than failing when {{expiredSessionToken}} is not set.

      newman run which-auth-factor.postman_collection.json -e cmibills.postman_environment.json

DEFAULTS: .132 dev SoftPOS 18000003 on PDV 1800000003 (merchant 789).
"""
import json
import pathlib

OUT = pathlib.Path(__file__).with_name("which-auth-factor.postman_collection.json")

PAY_OPAQUE = "PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED"
PAY_USER = "PAYMENT_USER_AUTH_REQUIRED"
PAY_EXPIRED = "PAYMENT_TERMINAL_SESSION_EXPIRED"
MC_OPAQUE = "MerchantConfiguration:Auth:RequirementNotSatisfied"
MC_USER = "MerchantConfiguration:Auth:UserAuthRequired"
MC_EXPIRED = "MerchantConfiguration:Auth:TerminalSessionExpired"


def hdr(k, v):
    return {"key": k, "value": v, "type": "text"}


def json_header():
    return [hdr("Content-Type", "application/json")]


def terminal_headers(token="{{sessionToken}}"):
    return [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", token)]


def url(path, query=None):
    raw = "{{gateway}}" + path + (("?" + "&".join(k + "=" + v for k, v in query)) if query else "")
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.strip("/").split("/")]}
    if query:
        u["query"] = [{"key": k, "value": v} for k, v in query]
    return u


IMPAYES_BODY = {
    "typeCanal": "{{typeCanal}}",
    "operatorCode": "{{operatorCode}}",
    "paymentMode": "{{fatouratiPaymentMode}}",
    "terminalCode": "{{terminalCode}}",
    "billerCode": "{{billerCode}}",
    "billCode": "{{billCode}}",
    # CreancierVal is {NomChamp, ValeurChamp}, both [Required]: a wrong shape is rejected by model
    # validation BEFORE the auth gate, and the request would prove nothing.
    "creancierVals": [{"nomChamp": "{{billCode}}", "valeurChamp": "123456"}],
    "pdvCode": "{{pdvCode}}",
}

BILLERS_Q = [("PaymentMode", "{{fatouratiPaymentMode}}"), ("OperatorCode", "{{operatorCode}}"),
             ("TerminalCode", "{{terminalCode}}"), ("PdvCode", "{{pdvCode}}")]


def expect(name, code, why):
    """401 AND the code: the status is the backward-compatibility half, the code is the new half."""
    return [
        "console.log('[RESULT] " + name + " -> HTTP ' + pm.response.code);",
        "pm.test('" + name + ": 401 (unchanged - the refinement is additive)', "
        "() => pm.response.to.have.status(401));",
        "const body = (() => { try { return pm.response.json(); } catch (e) { return {}; } })();",
        "const actual = (body.error && body.error.code) || body.code || '(none)';",
        "pm.test('" + name + ": code is " + code + " - " + why + "', "
        "() => pm.expect(actual).to.eql('" + code + "'));",
        "if (body.error && body.error.message) console.log('   message: ' + body.error.message);",
    ]


def skip_unless(var, note):
    return ["if (!pm.collectionVariables.get('" + var + "') && !pm.environment.get('" + var + "')) "
            "{ pm.test('NOTE: " + note + "', () => true); return; }"]


def req(name, method, u, headers, tests, body=None, desc=""):
    item = {"name": name,
            "request": {"method": method, "header": headers, "url": u, "description": desc},
            "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}]}
    if body is not None:
        item["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                                   "options": {"raw": {"language": "json"}}}
    return item


def folder(name, desc, items):
    return {"name": name, "description": desc, "item": items}


def pay(name, headers, tests):
    return req(name, "POST", url("/api/payment/extractive/impayes"),
               json_header() + headers, tests, body=IMPAYES_BODY)


def mc(name, headers, tests):
    return req(name, "GET", url("/api/merchantconfiguration/extractive/billers", BILLERS_Q),
               headers, tests)


setup = folder(
    "0 - Setup",
    "SoftPOS login -> {{terminalId}} + {{sessionToken}}.",
    [req("softpos-login", "POST", url("/api/posauthentication/terminals/softpos-login"),
         json_header(),
         ["pm.test('softpos-login 200', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('session token returned', "
          "() => pm.expect(j.sessionToken).to.be.a('string').and.not.empty);",
          "pm.collectionVariables.set('sessionToken', j.sessionToken);",
          "if (j.id) pm.collectionVariables.set('terminalId', j.id);"],
         body={"serialNumber": "{{softposSerial}}"})])

anon = folder(
    "1 - Anonymous caller stays opaque",
    "THE DISCLOSURE GATE. No terminal identity was presented, so the refusal must NOT name the "
    "missing factor. This is also the code every already-deployed TPE keeps receiving, which is what "
    "makes the change additive.",
    [pay("Payment impayes - no credentials -> opaque", [],
         expect("Payment/anonymous", PAY_OPAQUE, "an anonymous caller is told nothing")),
     mc("MC billers - no credentials -> opaque", [],
        expect("MC/anonymous", MC_OPAQUE, "an anonymous caller is told nothing"))])

user_missing = folder(
    "2 - Live device, operator missing",
    "Run with the row demanding an operator:  etc/docker/set-auth-requirement.sh APPLY=1 VALUE=1\n"
    "This is what the TPE already does today; the difference is that it is now TOLD to, instead of "
    "guessing right by luck.",
    [pay("Payment impayes - terminal only -> USER_AUTH_REQUIRED", terminal_headers(),
         expect("Payment/user-missing", PAY_USER, "prompt operator login, then retry")),
     mc("MC billers - terminal only -> UserAuthRequired", terminal_headers(),
        expect("MC/user-missing", MC_USER, "prompt operator login, then retry"))])

expired = folder(
    "3 - Provisioned device, session expired",
    "THE CASE THAT MOTIVATED THE CHANGE. Before, this was indistinguishable from 'operator missing', "
    "so the TPE prompted for a login that could not possibly fix it: the operator signs in, is "
    "refused again, and there is no path out.\n\n"
    "Set {{expiredSessionToken}} to a session token that has aged past its expiry (take one, wait out "
    "the TTL, paste it). Without it these report a NOTE and skip rather than failing the run.",
    [pay("Payment impayes - expired session -> TERMINAL_SESSION_EXPIRED",
         terminal_headers("{{expiredSessionToken}}"),
         skip_unless("expiredSessionToken",
                     "set {{expiredSessionToken}} to run the expired-session cases")
         + expect("Payment/expired", PAY_EXPIRED,
                  "re-run terminal login silently, do NOT prompt the operator")),
     mc("MC billers - expired session -> TerminalSessionExpired",
        terminal_headers("{{expiredSessionToken}}"),
        skip_unless("expiredSessionToken",
                    "set {{expiredSessionToken}} to run the expired-session cases")
        + expect("MC/expired", MC_EXPIRED,
                 "re-run terminal login silently, do NOT prompt the operator"))])

unchanged = folder(
    "4 - Must keep working",
    "The refinement must not have moved the status or broken the satisfied path. A TPE that knows "
    "none of the new codes has to behave exactly as it did.",
    [pay("Payment impayes - garbage session token -> still 401", terminal_headers("not-a-real-token"),
         ["pm.test('a presented-but-invalid credential is still refused 401', "
          "() => pm.response.to.have.status(401));"]),
     mc("MC billers - terminal + operator -> gate passes",
        terminal_headers() + [hdr("Authorization", "Bearer {{operatorToken}}")],
        ["if (!pm.environment.get('operatorToken')) { pm.test('NOTE: set {{operatorToken}} to run "
         "the satisfied case', () => true); return; }",
         "pm.test('gate passed (not 401)', () => pm.expect(pm.response.code).to.not.eql(401));",
         "if (pm.response.code !== 200) console.log('   note: non-200 after the gate is downstream, "
         "not auth: ' + pm.response.text().slice(0, 160));"])])

collection = {
    "info": {
        "name": "CMIBills - Which auth factor (a refusal the TPE can act on)",
        "description": __doc__,
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [setup, anon, user_missing, expired, unchanged],
    "variable": [
        {"key": "softposSerial", "value": "06e2ab6a934d214f",
         "description": "device code (ANDROID_ID) = Terminals.SerialNumber of SoftPOS 18000003 on .132"},
        {"key": "terminalCode", "value": "18000003"},
        {"key": "pdvCode", "value": "1800000003"},
        {"key": "operatorCode", "value": "789"},
        {"key": "billerCode", "value": "1006"},
        {"key": "billCode", "value": "01"},
        {"key": "typeCanal", "value": "1"},
        {"key": "fatouratiPaymentMode", "value": "1"},
        {"key": "terminalId", "value": ""},
        {"key": "sessionToken", "value": ""},
        {"key": "expiredSessionToken", "value": "",
         "description": "a session token past its expiry; leave empty to skip folder 3"},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
print("wrote %s: %d folders, %d requests"
      % (OUT.name, len(collection["item"]), sum(len(f["item"]) for f in collection["item"])))
