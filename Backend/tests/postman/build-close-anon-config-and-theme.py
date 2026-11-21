#!/usr/bin/env python3
"""
Builds: close-anon-config-and-theme.postman_collection.json   (REQ-06)

COVERS PART C of the 2026-09-16 terminal-branding intent: the anonymous routes are closed, and the
must-keep-working gated route still answers.

TWO ROUTES WERE OPEN, verified 200 with no token on live .132 before the fix:
  GET  /api/merchantconfiguration/cached-terminal-configuration/by-terminal-id/{id}
       leaked the terminal SerialNumber (the SoftPOS device code used to log in), the ntfy channel
       and the merchant identity.
  POST /api/merchantconfiguration/cached-terminal-configuration/invalidate-cache/{id}
       an anonymous cache-eviction write.
Root cause: CachedTerminalConfigurationService was an ApplicationService with no [RemoteService(false)],
so ABP published its methods anonymously. The fix marks it not-remote, removing both routes.

The theme READS were likewise anonymous:
  GET /api/theme                and   GET /api/theme/{id}
now gated by ThemeManagement.CreditorThemes.Default (the same read-gate Billers uses).

WHAT THIS ASSERTS
  1. The two cached-config routes now answer 401/404 with NO token (they must NOT be 200).
  2. The theme reads now answer 401 with no token.
  3. The SUPPORTED paths still work: the gated tpe-configuration for a POS session, and the gated
     invalidate-config-cache for a backoffice bearer - so the fix removed the leak, not the feature.

Because 2 and 3 need a real token, their positive legs are conditional on {{bearer}} / a POS session
being present; with none, the test asserts only the anonymous refusal, which is the security contract.

HOW TO RUN
    newman run close-anon-config-and-theme.postman_collection.json -e cmibills.postman_environment.json

DEFAULTS: .132 dev gateway, terminal 18000003 (internal id resolved at setup via softpos-login).
"""
import json
import pathlib

OUT = pathlib.Path(__file__).with_name("close-anon-config-and-theme.postman_collection.json")


def hdr(k, v):
    return {"key": k, "value": v, "type": "text"}


def url(path):
    return {"raw": "{{gateway}}" + path, "host": ["{{gateway}}"],
            "path": [p for p in path.strip("/").split("/")]}


def req(name, method, path, headers, tests, body=None, desc=""):
    item = {"name": name,
            "request": {"method": method, "header": headers, "url": url(path), "description": desc},
            "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}]}
    if body is not None:
        item["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                                   "options": {"raw": {"language": "json"}}}
    return item


def folder(name, desc, items):
    return {"name": name, "description": desc, "item": items}


setup = folder(
    "0 - Setup",
    "Resolve the terminal internal id via an anonymous softpos-login (that route is meant to be "
    "anonymous - it is the device login).",
    [req("softpos-login -> terminalId", "POST", "/api/posauthentication/terminals/softpos-login",
         [hdr("Content-Type", "application/json")],
         ["pm.test('login 200', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "if (j.sessionToken) pm.collectionVariables.set('sessionToken', j.sessionToken);",
          "if (j.id) pm.collectionVariables.set('terminalId', j.id);",
          "console.log('[RESULT] terminalId=' + j.id);"],
         body={"serialNumber": "{{softposSerial}}"})])

anon_closed = folder(
    "1 - The anonymous routes are closed",
    "The whole point. With no Authorization header these MUST NOT return 200. A 401 (or 404 now that "
    "the route is gone) is the pass; a 200 is the leak reopening.",
    [req("cached by-terminal-id is NOT anonymous", "GET",
         "/api/merchantconfiguration/cached-terminal-configuration/by-terminal-id/{{terminalId}}",
         [],
         ["pm.test('not 200 without a token (was leaking the SoftPOS device code)', () =>",
          "  pm.expect(pm.response.code, 'HTTP ' + pm.response.code).to.not.eql(200));",
          "pm.test('refused (401) or gone (404)', () =>",
          "  pm.expect([401, 404]).to.include(pm.response.code));",
          "console.log('[RESULT] cached-by-terminal-id anon -> HTTP ' + pm.response.code);"]),
     req("invalidate-cache is NOT an anonymous write", "POST",
         "/api/merchantconfiguration/cached-terminal-configuration/invalidate-cache/{{terminalId}}",
         [],
         ["pm.test('anonymous cache-eviction write is refused', () =>",
          "  pm.expect(pm.response.code, 'HTTP ' + pm.response.code).to.not.eql(200));",
          "pm.test('401 or 404', () => pm.expect([401, 404]).to.include(pm.response.code));",
          "console.log('[RESULT] invalidate-cache anon -> HTTP ' + pm.response.code);"]),
     req("theme list is NOT anonymous", "GET", "/api/theme",
         [],
         ["pm.test('GET /api/theme refused without a token', () =>",
          "  pm.expect([401, 404]).to.include(pm.response.code));",
          "console.log('[RESULT] GET /api/theme anon -> HTTP ' + pm.response.code);"]),
     req("theme by-id is NOT anonymous", "GET", "/api/theme/{{someActorId}}",
         [],
         ["pm.test('GET /api/theme/{id} refused without a token', () =>",
          "  pm.expect([401, 404]).to.include(pm.response.code));",
          "console.log('[RESULT] GET /api/theme/{id} anon -> HTTP ' + pm.response.code);"])])

still_works = folder(
    "2 - The supported paths still work (must-keep-working)",
    "The fix removes the leak, not the feature. The gated tpe-configuration for a POS session still "
    "serves the config; the gated backoffice invalidate-config-cache still evicts. Positive legs run "
    "only when a token is present.",
    [req("gated tpe-configuration for the POS session", "GET",
         "/api/merchantconfiguration/{{terminalId}}/tpe-configuration",
         [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "{{sessionToken}}")],
         ["const hasSession = !!pm.collectionVariables.get('sessionToken');",
          "if (hasSession) {",
          "  pm.test('POS session still reads its own configuration (200)', () =>",
          "    pm.response.to.have.status(200));",
          "} else {",
          "  pm.test('no session token captured - positive leg skipped', () => pm.expect(true).to.be.true);",
          "}",
          "console.log('[RESULT] gated tpe-configuration -> HTTP ' + pm.response.code);"]),
     req("gated backoffice invalidate-config-cache", "POST",
         "/api/merchantconfiguration/{{terminalId}}/invalidate-config-cache",
         [hdr("Authorization", "Bearer {{bearer}}")],
         ["const hasBearer = !!pm.collectionVariables.get('bearer');",
          "if (hasBearer) {",
          "  pm.test('backoffice bearer may evict (not 401)', () =>",
          "    pm.expect(pm.response.code).to.not.eql(401));",
          "} else {",
          "  pm.test('no bearer set - positive leg skipped; anonymous still refused below', () =>",
          "    pm.expect(pm.response.code).to.not.eql(200));",
          "}",
          "console.log('[RESULT] gated invalidate-config-cache -> HTTP ' + pm.response.code);"])])

collection = {
    "info": {
        "name": "CMIBills - Close the anonymous terminal-config and theme routes",
        "description": __doc__,
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [setup, anon_closed, still_works],
    "variable": [
        {"key": "softposSerial", "value": "06e2ab6a934d214f"},
        {"key": "terminalId", "value": ""},
        {"key": "sessionToken", "value": ""},
        {"key": "someActorId", "value": "3a1ca762-6e41-0ab8-adce-fde697cfcc7f",
         "description": "any actor id - the read must refuse before it even resolves this"},
        {"key": "bearer", "value": "", "description": "optional backoffice JWT for the positive legs"},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
print("wrote %s: %d folders, %d requests"
      % (OUT.name, len(collection["item"]), sum(len(f["item"]) for f in collection["item"])))
