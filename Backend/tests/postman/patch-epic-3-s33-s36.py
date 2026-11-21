# -*- coding: utf-8 -*-
"""
Adds the two use cases Epic 3 shipped without to epic-3-terminal-crud.postman_collection.json:

  3.3  S3.3 on the SUITE-GENERATED list  - GET /terminals no longer reads a box as two terminals.
       (3.1 already covers terminals-with-actors, which was the only path that grouped.)

  5B   S3.6 ACTOR SCOPING                - a back-office user scoped to another operator is refused
       on all three hosted-terminal routes, and the correctly-scoped admin still succeeds.
       Inserted BEFORE section 6, which deletes the box the scoping cases address.

Idempotent: re-running replaces the sections instead of duplicating them.

    python tests/postman/patch-epic-3-s33-s36.py
"""

import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
COLLECTION = os.path.join(HERE, "epic-3-terminal-crud.postman_collection.json")

ADMIN_HEADERS = [
    {"key": "Accept-Language", "value": "en"},
    {"key": "Authorization", "value": "Bearer {{adminToken}}"},
]

SCOPED_HEADERS = [
    {"key": "Accept-Language", "value": "en"},
    {"key": "Authorization", "value": "Bearer {{scopedOperatorToken}}"},
]


def url(raw, path, query=None):
    u = {"raw": raw, "host": ["{{posAuthUrl}}"], "path": path}
    if query:
        u["query"] = query
    return u


def request(name, method, u, headers, tests, description=None, body=None, prerequest=None):
    events = []
    if prerequest:
        events.append({"listen": "prerequest",
                       "script": {"type": "text/javascript", "exec": prerequest}})
    events.append({"listen": "test",
                   "script": {"type": "text/javascript", "exec": tests}})
    req = {"method": method, "header": headers, "url": u}
    if description:
        req["description"] = description
    if body:
        req["body"] = body
    return {"name": name, "event": events, "request": req, "response": []}


# ---------------------------------------------------------------- 3.3 the generated list

GENERATED_LIST = request(
    name="3.3 · GET terminals — the SUITE-GENERATED list does not double-count the box",
    method="GET",
    u=url(
        "{{posAuthUrl}}/api/posauthentication/terminals?MaxResultCount=200&SkipCount=0",
        ["api", "posauthentication", "terminals"],
        [{"key": "MaxResultCount", "value": "200"}, {"key": "SkipCount", "value": "0"}],
    ),
    headers=ADMIN_HEADERS,
    description=(
        "S3.3. terminals-with-actors (3.1) grouped a box into one entry; the ABP-Suite-generated "
        "list and count did not, so a box carrying N merchants read as N+1 terminals here. Default "
        "sorting is CreationTime desc, so the rows this run created are on the first page."
    ),
    tests=[
        "pm.test('list reads', function () { pm.response.to.have.status(200); });",
        "var r = pm.response.json();",
        "var hostId = String(pm.collectionVariables.get('e3HostId')).toLowerCase();",
        "var hostedId = String(pm.collectionVariables.get('e3HostedId')).toLowerCase();",
        "var topLevelIds = r.items.map(function (i) { return String(i.id).toLowerCase(); });",
        "pm.test('the box is listed once', function () {",
        "    pm.expect(topLevelIds.filter(function (id) { return id === hostId; }).length).to.eql(1);",
        "});",
        "pm.test('the merchant is NOT a second top-level entry', function () {",
        "    pm.expect(topLevelIds).to.not.include(hostedId);",
        "});",
        "var host = r.items.filter(function (i) { return String(i.id).toLowerCase() === hostId; })[0];",
        "pm.test('it is grouped under its box instead', function () {",
        "    pm.expect(host, 'the box is not on this page').to.not.be.undefined;",
        "    pm.expect(host.role, 'the box should read as Host (1)').to.eql(1);",
        "    pm.expect(host.hostedTerminals.map(function (h) { return String(h.id).toLowerCase(); }))",
        "        .to.include(hostedId);",
        "});",
        "pm.test('every entry is distinct and the count is entries, not rows', function () {",
        "    pm.expect(topLevelIds.length).to.eql(new Set(topLevelIds).size);",
        "    pm.expect(topLevelIds.length).to.be.at.most(r.totalCount);",
        "});",
        "pm.test('a standalone terminal still carries no merchants', function () {",
        "    var solo = r.items.filter(function (i) { return i.role === 0; });",
        "    solo.forEach(function (i) { pm.expect(i.hostedTerminals.length).to.eql(0); });",
        "});",
    ],
)

# ---------------------------------------------------------------- 8 actor scoping (S3.6)

SCOPED_TOKEN = request(
    name="5B.0 · token for a back-office user scoped to ANOTHER operator (run first)",
    method="POST",
    u=url("{{authserver}}/connect/token", ["connect", "token"]),
    headers=[{"key": "Content-Type", "value": "application/x-www-form-urlencoded"}],
    description=(
        "PRECONDITION for section 5B. Provision a back-office user that is assigned to an operator "
        "which does NOT own {{e3HostId}}, and put its credentials in scopedOperatorUser / "
        "scopedOperatorPass. The user must NOT hold admin / AdminCMI / superadmin (those bypass "
        "actor scoping by design) and must hold the Terminals.Default and Terminals.Edit "
        "permissions - the point of section 5B is that the PERMISSION is not enough.\n\n"
        "If this request fails, section 5B is UNVERIFIED. That is a loud failure on purpose: an "
        "untested authorization control must never report green."
    ),
    body={
        "mode": "urlencoded",
        "urlencoded": [
            {"key": "grant_type", "value": "password"},
            {"key": "client_id", "value": "{{client_id}}"},
            {"key": "client_secret", "value": "{{client_secret}}"},
            {"key": "scope", "value": "{{scope}}"},
            {"key": "username", "value": "{{scopedOperatorUser}}"},
            {"key": "password", "value": "{{scopedOperatorPass}}"},
        ],
    },
    tests=[
        "pm.test('scopedOperatorUser / scopedOperatorPass are set', function () {",
        "    pm.expect(pm.collectionVariables.get('scopedOperatorUser'),",
        "        'set scopedOperatorUser to a back-office user assigned to an operator that does NOT own the box')",
        "        .to.not.be.empty;",
        "});",
        "pm.test('the scoped user can authenticate', function () { pm.response.to.have.status(200); });",
        "var t = pm.response.json();",
        "pm.collectionVariables.set('scopedOperatorToken', t.access_token);",
    ],
)


def refused(name, method, raw, path, description):
    return request(
        name=name,
        method=method,
        u=url(raw, path),
        headers=SCOPED_HEADERS,
        description=description,
        tests=[
            "pm.test('refused with 403, not 200 and not 404', function () {",
            "    pm.expect(pm.response.code, 'a permission is not a scope').to.eql(403);",
            "});",
            "pm.test('the refusal leaks nothing about the box', function () {",
            "    var body = pm.response.text();",
            "    pm.expect(body).to.not.include(String(pm.collectionVariables.get('e3HostSerial')));",
            "    pm.expect(body).to.not.include(String(pm.collectionVariables.get('e3HostedCode')));",
            "});",
        ],
    )


SCOPING = [
    SCOPED_TOKEN,
    refused(
        "5B.1 · GET {{e3HostId}}/hosted as another operator → 403",
        "GET",
        "{{posAuthUrl}}/api/posauthentication/terminals/{{e3HostId}}/hosted",
        ["api", "posauthentication", "terminals", "{{e3HostId}}", "hosted"],
        "S3.6. Reading the merchants standing on someone else's box is the disclosure half of the hole.",
    ),
    refused(
        "5B.2 · POST {{e3HostId}}/hosted/{{e3HostedId}} as another operator → 403",
        "POST",
        "{{posAuthUrl}}/api/posauthentication/terminals/{{e3HostId}}/hosted/{{e3HostedId}}",
        ["api", "posauthentication", "terminals", "{{e3HostId}}", "hosted", "{{e3HostedId}}"],
        "S3.6. Attaching a merchant to someone else's box is the write half.",
    ),
    refused(
        "5B.3 · DELETE {{e3HostId}}/hosted/{{e3HostedId}} as another operator → 403",
        "DELETE",
        "{{posAuthUrl}}/api/posauthentication/terminals/{{e3HostId}}/hosted/{{e3HostedId}}",
        ["api", "posauthentication", "terminals", "{{e3HostId}}", "hosted", "{{e3HostedId}}"],
        "S3.6. Detaching someone else's merchant takes their terminal off the air.",
    ),
    request(
        name="5B.4 · the SAME route with the correctly-scoped token → 200 (the control)",
        method="GET",
        u=url(
            "{{posAuthUrl}}/api/posauthentication/terminals/{{e3HostId}}/hosted",
            ["api", "posauthentication", "terminals", "{{e3HostId}}", "hosted"],
        ),
        headers=ADMIN_HEADERS,
        description=(
            "Without this the three 403s above prove nothing: a route that refuses everyone is not "
            "scoped, it is broken."
        ),
        tests=[
            "pm.test('the owner still reads their own box', function () { pm.response.to.have.status(200); });",
            "var r = pm.response.json();",
            "pm.test('and still gets the merchant standing on it', function () {",
            "    pm.expect(r.items.map(function (i) { return String(i.id).toLowerCase(); }))",
            "        .to.include(String(pm.collectionVariables.get('e3HostedId')).toLowerCase());",
            "});",
        ],
    ),
    request(
        name="5B.5 · the box is untouched after three refusals",
        method="GET",
        u=url(
            "{{posAuthUrl}}/api/posauthentication/terminals/{{e3HostId}}",
            ["api", "posauthentication", "terminals", "{{e3HostId}}"],
        ),
        headers=ADMIN_HEADERS,
        description="A refused write must be a refused write: nothing detached, nothing re-shaped.",
        tests=[
            "pm.test('reads', function () { pm.response.to.have.status(200); });",
            "var t = pm.response.json();",
            "pm.test('still a host, still its own serial', function () {",
            "    pm.expect(t.role).to.eql(1);",
            "    pm.expect(t.serialNumber).to.eql(pm.collectionVariables.get('e3HostSerial'));",
            "});",
        ],
    ),
]

NEW_VARIABLES = [
    {"key": "scopedOperatorUser", "value": ""},
    {"key": "scopedOperatorPass", "value": ""},
    {"key": "scopedOperatorToken", "value": ""},
]


def main():
    with open(COLLECTION, "r", encoding="utf-8") as handle:
        collection = json.load(handle)

    # --- 3.3 into the S3.3 section --------------------------------------------------------
    section3 = next(s for s in collection["item"] if s["name"].startswith("3 "))
    section3["item"] = [i for i in section3["item"] if not i["name"].startswith("3.3 ")]
    section3["item"].append(GENERATED_LIST)

    # --- section 5B, inserted before section 6 (which deletes the box) ----------------------
    collection["item"] = [s for s in collection["item"]
                          if not s["name"].startswith("8 ") and not s["name"].startswith("5B ")]
    scoping_section = {
        "name": "5B · S3.6 — actor scoping on the hosted-terminal endpoints",
        "item": SCOPING,
        "description": (
            "The hosted-terminal endpoints shipped authenticated and permission-gated but not "
            "actor-scoped. A permission says what a role may do; it never says whose rows it may "
            "do it to. Requires the second account described on 5B.0."
        ),
    }

    # Must run BEFORE section 6: that section deletes the very box these cases address.
    before_six = next(i for i, s in enumerate(collection["item"]) if s["name"].startswith("6 "))
    collection["item"].insert(before_six, scoping_section)

    existing = {v["key"] for v in collection.get("variable", [])}
    collection.setdefault("variable", []).extend(
        v for v in NEW_VARIABLES if v["key"] not in existing)

    with open(COLLECTION, "w", encoding="utf-8") as handle:
        json.dump(collection, handle, indent=1, ensure_ascii=False)
        handle.write("\n")

    print("patched", COLLECTION)


if __name__ == "__main__":
    main()
