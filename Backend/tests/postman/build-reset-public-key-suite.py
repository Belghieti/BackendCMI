# -*- coding: utf-8 -*-
"""Builds reset-public-key.postman_collection.json - the runnable proof for
POST /api/posauthentication/terminals/{terminalId}/reset-public-key.

The endpoint clears a terminal's public key after the caller confirms the key currently on file, so a
replaced or re-imaged device can enrol the key it generated itself. The reset writes the empty string,
which puts the row back on the pre-existing trust-on-first-use branch of verify-reference.

WHAT THIS RUN LEAVES BEHIND: nothing. Folder 9 puts the terminal's ORIGINAL key back through the
re-key endpoint, so a green run ends with the box exactly as it started. Folder 9 reads the key
captured in folder 0, not one produced along the way, so a mid-run failure still restores.

Run:  newman run tests/postman/reset-public-key.postman_collection.json \
           -e tests/postman/cmibills.postman_environment.json \
           --env-var resetTerminalGuid=<a terminal GUID that HAS a public key>
"""
import json
import os

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   "reset-public-key.postman_collection.json")

RESET = "{{posAuthUrl}}/api/posauthentication/terminals/{{resetTerminalGuid}}/reset-public-key"
REKEY = "{{posAuthUrl}}/api/posauthentication/terminals/{{resetTerminalGuid}}/public-key"
GET1 = "{{posAuthUrl}}/api/posauthentication/terminals/{{resetTerminalGuid}}"


def url(raw):
    trimmed = raw.split("}}/", 1)[1] if "}}/" in raw else raw
    path, _, query = trimmed.partition("?")
    u = {"raw": raw, "host": [raw.split("/")[0]], "path": [p for p in path.split("/") if p]}
    if query:
        u["query"] = [{"key": k, "value": v} for k, _, v in
                      (q.partition("=") for q in query.split("&"))]
    return u


def req(method, raw, body=None, auth=True, desc=""):
    headers = [{"key": "Accept-Language", "value": "en"}]
    if auth:
        headers.append({"key": "Authorization", "value": "Bearer {{adminToken}}"})
    if body is not None:
        headers.append({"key": "Content-Type", "value": "application/json"})
    r = {"method": method, "header": headers, "url": url(raw), "description": desc}
    if body is not None:
        r["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                     "options": {"raw": {"language": "json"}}}
    return r


def item(name, request, tests):
    return {"name": name, "request": request,
            "event": [{"listen": "test",
                       "script": {"type": "text/javascript", "exec": tests}}]}


items = []

# --------------------------------------------------------------- 0 - bootstrap
items.append({
    "name": "0 · Bootstrap — token, and the key we must be able to put back",
    "description":
        "Captures the terminal's CURRENT public key before anything touches it. Every later folder "
        "reads it from here, including the restore at the end - so a failed run still restores.",
    "item": [
        item("0.1 · POST /connect/token (backoffice) → {{adminToken}}",
             {"method": "POST",
              "header": [{"key": "Accept-Language", "value": "en"},
                         {"key": "Content-Type", "value": "application/x-www-form-urlencoded"}],
              "url": url("{{authserver}}/connect/token"),
              "description": "The reset is a back-office action: permission Terminals.Edit plus the "
                             "caller's own actor scope. There is no anonymous way in.",
              "body": {"mode": "urlencoded", "urlencoded": [
                  {"key": "grant_type", "value": "password"},
                  {"key": "username", "value": "{{adminUser}}"},
                  {"key": "password", "value": "{{adminPass}}"},
                  {"key": "client_id", "value": "{{client_id}}"},
                  {"key": "client_secret", "value": "{{client_secret}}"},
                  {"key": "scope", "value": "{{scope}}"}]}},
             ["pm.test('token issued', function () { pm.response.to.have.status(200); });",
              "var t = pm.response.json();",
              "pm.expect(t.access_token, 'no access_token').to.not.be.undefined;",
              "pm.collectionVariables.set('adminToken', t.access_token);"]),

        item("0.2 · GET the terminal — record the key on file",
             req("GET", GET1, desc="The key is PUBLIC: any back-office reader can see it. That is "
                                   "why echoing it back is an interlock against resetting the wrong "
                                   "terminal, not an authentication factor."),
             ["pm.test('terminal readable', function () { pm.response.to.have.status(200); });",
              "var t = pm.response.json();",
              "pm.collectionVariables.set('originalPublicKey', t.publicKey || '');",
              "pm.collectionVariables.set('resetTerminalCode', t.externalTerminalId || '');",
              "pm.test('this terminal HAS a key to reset (else pick another one)', function () {",
              "    pm.expect((t.publicKey || '').trim(), 'publicKey is empty - nothing to prove')",
              "      .to.not.equal('');",
              "});",
              "// An armour-only variant of the same key material, for the normalisation case in 2.1.",
              "var bare = (t.publicKey || '').replace(/-----[A-Z ]+-----/g, '').replace(/\\s+/g, '');",
              "pm.collectionVariables.set('sameKeyReArmoured',",
              "    '-----BEGIN PUBLIC KEY-----\\n' + bare + '\\n-----END PUBLIC KEY-----');"]),
    ]})

# --------------------------------------------------------------- 1 - the gates
items.append({
    "name": "1 · The gates on the door",
    "description": "Permission, scope and a body the server actually validates. These run BEFORE the "
                   "successful reset so a failure here cannot be masked by an already-cleared key.",
    "item": [
        item("1.1 · no bearer → 401, not a reset",
             req("POST", RESET, {"currentPublicKey": "{{originalPublicKey}}"}, auth=False,
                 desc="The controller is [Authorize]'d at class level."),
             ["pm.test('401', function () { pm.response.to.have.status(401); });"]),

        item("1.2 · empty confirmation → 400, not a reset",
             req("POST", RESET, {"currentPublicKey": ""},
                 desc="[Required] on the DTO. A blank body must never be read as 'no key expected'."),
             ["pm.test('400', function () { pm.response.to.have.status(400); });"]),

        item("1.3 · WRONG key → 409 TERMINAL_PUBLIC_KEY_MISMATCH",
             req("POST", RESET,
                 {"currentPublicKey":
                  "-----BEGIN PUBLIC KEY-----\nNOT-THE-KEY-ON-FILE\n-----END PUBLIC KEY-----"},
                 desc="409 and not 403 is the point: a back office must be able to tell 'you may not "
                      "do this' from 'that is not the key on file'. POSAuth had no status map at all "
                      "before this change, so every business code answered ABP's default 403."),
             ["pm.test('409 Conflict', function () { pm.response.to.have.status(409); });",
              "pm.test('names the code', function () {",
              "    pm.expect(pm.response.text()).to.include('TERMINAL_PUBLIC_KEY_MISMATCH');",
              "});",
              "pm.test('NOT 403 - that would read as a permission failure', function () {",
              "    pm.expect(pm.response.code).to.not.equal(403);",
              "});"]),

        item("1.4 · and the key is still on file after the refusal",
             req("GET", GET1, desc="The refusal must change nothing at all."),
             ["pm.test('200', function () { pm.response.to.have.status(200); });",
              "pm.test('key untouched', function () {",
              "    pm.expect(pm.response.json().publicKey)",
              "      .to.equal(pm.collectionVariables.get('originalPublicKey'));",
              "});"]),
    ]})

# --------------------------------------------------------------- 2 - the reset
items.append({
    "name": "2 · The reset itself",
    "description": "The right key clears the column. Idempotent, because a retry after a dropped "
                   "response must not come back as a mismatch.",
    "item": [
        item("2.1 · the SAME key, re-armoured → 200 (material is compared, not formatting)",
             req("POST", RESET, {"currentPublicKey": "{{sameKeyReArmoured}}"},
                 desc="The estate holds the same key stored both bare and PEM-armoured. Comparing "
                      "raw text would refuse a legitimate reset on spelling alone, so the "
                      "confirmation goes through IsTheSamePublicKey."),
             ["pm.test('200', function () { pm.response.to.have.status(200); });",
              "pm.test('the response already shows it cleared', function () {",
              "    pm.expect((pm.response.json().publicKey || '').trim()).to.equal('');",
              "});"]),

        item("2.2 · GET — the column really is empty",
             req("GET", GET1),
             ["pm.test('200', function () { pm.response.to.have.status(200); });",
              "pm.test('cleared', function () {",
              "    pm.expect((pm.response.json().publicKey || '').trim()).to.equal('');",
              "});"]),

        item("2.3 · reset again → 200, still fine (idempotent)",
             req("POST", RESET, {"currentPublicKey": "{{originalPublicKey}}"},
                 desc="Already unbound: the terminal is waiting to enrol. A second call is a no-op, "
                      "NOT a mismatch - otherwise a dropped response leaves the operator stuck."),
             ["pm.test('200 not 409', function () { pm.response.to.have.status(200); });"]),
    ]})

# --------------------------------------------------------------- 9 - restore
items.append({
    "name": "9 · Restore — put the original key back",
    "description": "Leaves the dev terminal exactly as the run found it. Uses the authenticated "
                   "re-key endpoint, the sibling door this reset was built next to.",
    "item": [
        item("9.1 · re-key back to the ORIGINAL key",
             req("POST", REKEY, {"publicKey": "{{originalPublicKey}}"},
                 desc="Restores the device's own key so the box keeps authenticating."),
             ["pm.test('200', function () { pm.response.to.have.status(200); });"]),

        item("9.2 · GET — back to where we started",
             req("GET", GET1),
             ["pm.test('200', function () { pm.response.to.have.status(200); });",
              "pm.test('original key restored', function () {",
              "    pm.expect(pm.response.json().publicKey)",
              "      .to.equal(pm.collectionVariables.get('originalPublicKey'));",
              "});"]),
    ]})

collection = {
    "info": {
        "name": "CMIBills — Terminal public-key RESET",
        "description":
            "POST /api/posauthentication/terminals/{terminalId}/reset-public-key.\n\n"
            "Clears a terminal's public key after the caller confirms the key currently on file, so a "
            "replaced device can enrol the key it generated itself. The back office cannot supply the "
            "new key - the private half never leaves the device - so the action is an UNBIND, not a "
            "write.\n\n"
            "Set resetTerminalGuid to a terminal that currently HAS a key. The run restores that key "
            "at the end.",
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": items,
    "variable": [
        {"key": "resetTerminalGuid", "value": "",
         "description": "REQUIRED - a terminal GUID that currently has a public key."},
        {"key": "originalPublicKey", "value": ""},
        {"key": "sameKeyReArmoured", "value": ""},
        {"key": "resetTerminalCode", "value": ""},
        {"key": "adminToken", "value": ""},
    ],
}

with open(OUT, "w", encoding="utf-8") as fh:
    json.dump(collection, fh, indent=2, ensure_ascii=False)

n = sum(len(f["item"]) for f in items)
print("wrote %s (%d folders, %d requests)" % (OUT, len(items), n))
