#!/usr/bin/env python3
"""
Builds: pdv-print-settings.postman_collection.json   (REQ-06)

COVERS PART B of the 2026-09-16 terminal-branding intent: the PDV print settings (PrintMode,
PrintReceiptTypes) are now settable from the back office, not only by raw SQL.

THE DEFECT. PointsOfService.PrintMode / PrintReceiptTypes exist on the entity and already reach the
terminal in its configuration payload - but they were on NONE of the write DTOs, so the only way to
change what the terminal prints was a direct UPDATE on the table. Same shape as the BillerType defect.

THE FIX. The two fields were added to the WithActor create/update DTOs (the path the back office uses
to author a PDV: PDV + Actor together, parent-operator validated) and set on the tracked entity in the
app service's .Extended.cs overrides, so they ride the same INSERT/UPDATE - no positional-arg drop.

THE ROUND-TRIP THIS ASSERTS. Create a PDV WithActor with PrintMode = DirectFromTpe (1) and a
PrintReceiptTypes value; read it back; assert both persisted. That is the whole point - a value
accepted then dropped is the bug. Then flip it back to SystemCaisse (0) on update and re-read.

The whole collection needs a back-office bearer ({{bearer}}) - creating a PDV is a gated write. With
no bearer the requests assert only that the write is REFUSED (not 200), which is itself the security
contract; the persistence assertions run only when a token is present.

HOW TO RUN
    newman run pdv-print-settings.postman_collection.json -e cmibills.postman_environment.json \
        --env-var bearer=<backoffice-jwt>

DEFAULTS: .132 dev gateway. Creates a throwaway PDV under the operator actor given by {{parentActorId}}.
"""
import json
import pathlib

OUT = pathlib.Path(__file__).with_name("pdv-print-settings.postman_collection.json")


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


auth_hdr = [hdr("Content-Type", "application/json"), hdr("Authorization", "Bearer {{bearer}}")]


def pdv_body(print_mode, print_types, with_stamp=False):
    b = {"name": "{{pdvName}}", "code": "{{pdvCode}}", "description": "print-settings test PDV",
         "isActive": True, "pdvTypeId": "{{pdvTypeId}}", "operatingHours": "24/7",
         "timezone": "Africa/Casablanca", "maxDailyLimit": 100000, "maxMonthlyLimit": 1000000,
         "currentDailyVolume": 0, "currentMonthlyVolume": 0, "latitude": 33.5, "longitude": -7.6,
         "geofenceRadius": 100, "maintenanceSchedule": "none",
         "lastMaintenanceDate": "2026-01-01T00:00:00Z", "nextMaintenanceDate": "2026-12-01T00:00:00Z",
         "parentActorId": "{{parentActorId}}", "billGroupId": None,
         "printMode": print_mode, "printReceiptTypes": print_types}
    if with_stamp:
        b["actorId"] = "{{createdActorId}}"
        b["concurrencyStamp"] = "{{stamp}}"
    return b


create = folder(
    "1 - Create a PDV with PrintMode = DirectFromTpe",
    "The write path. With a bearer it must accept and echo the print settings back; with none it must "
    "refuse (not 200).",
    [req("create WithActor, PrintMode=1", "POST",
         "/api/merchantconfiguration/points-of-services/with-actor",
         auth_hdr,
         ["const hasBearer = !!pm.collectionVariables.get('bearer');",
          "if (!hasBearer) {",
          "  pm.test('no bearer: the gated write is refused (not 200)', () =>",
          "    pm.expect(pm.response.code).to.not.eql(200));",
          "  return;",
          "}",
          "pm.test('created (200)', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('PrintMode was accepted and echoed back as 1 (DirectFromTpe)', () =>",
          "  pm.expect(j.printMode).to.eql(1));",
          "pm.test('PrintReceiptTypes echoed back', () =>",
          "  pm.expect(j.printReceiptTypes).to.eql('CLIENT,MERCHANT'));",
          "if (j.id) pm.collectionVariables.set('createdPdvId', j.id);",
          "if (j.actor && j.actor.id) pm.collectionVariables.set('createdActorId', j.actor.id);",
          "console.log('[RESULT] created PDV ' + j.id + ' printMode=' + j.printMode);"],
         body=pdv_body(1, "CLIENT,MERCHANT"))])

read_back = folder(
    "2 - Read it back - the value PERSISTED (the whole point)",
    "A value accepted then dropped is the defect. Re-read the row and assert PrintMode survived the "
    "INSERT.",
    [req("get the PDV, assert PrintMode persisted", "GET",
         "/api/merchantconfiguration/points-of-services/with-actor/{{createdPdvId}}",
         [hdr("Authorization", "Bearer {{bearer}}")],
         ["const hasBearer = !!pm.collectionVariables.get('bearer');",
          "const id = pm.collectionVariables.get('createdPdvId');",
          "if (!hasBearer || !id) { pm.test('skipped - needs bearer + a created PDV', () => pm.expect(true).to.be.true); return; }",
          "pm.test('200', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('PrintMode persisted as 1, not the default 0', () => pm.expect(j.printMode).to.eql(1));",
          "pm.test('PrintReceiptTypes persisted', () => pm.expect(j.printReceiptTypes).to.eql('CLIENT,MERCHANT'));",
          "if (j.concurrencyStamp) pm.collectionVariables.set('stamp', j.concurrencyStamp);",
          "console.log('[RESULT] read-back printMode=' + j.printMode + ' types=' + j.printReceiptTypes);"])])

update = folder(
    "3 - Update flips it back to SystemCaisse (0)",
    "Proves the update path carries the field too - not only create.",
    [req("update WithActor, PrintMode=0", "PUT",
         "/api/merchantconfiguration/points-of-services/with-actor/{{createdPdvId}}",
         auth_hdr,
         ["const hasBearer = !!pm.collectionVariables.get('bearer');",
          "const id = pm.collectionVariables.get('createdPdvId');",
          "if (!hasBearer || !id) { pm.test('skipped - needs bearer + a created PDV', () => pm.expect(true).to.be.true); return; }",
          "pm.test('updated (200)', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('PrintMode is now 0 (SystemCaisse)', () => pm.expect(j.printMode).to.eql(0));",
          "console.log('[RESULT] updated printMode=' + j.printMode);"],
         body=pdv_body(0, None, with_stamp=True))])

collection = {
    "info": {
        "name": "CMIBills - PDV print settings settable from the back office",
        "description": __doc__,
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [create, read_back, update],
    "variable": [
        {"key": "bearer", "value": "", "description": "back-office JWT with PointsOfServices.Create/Edit"},
        {"key": "pdvName", "value": "PrintTest PDV"},
        {"key": "pdvCode", "value": "PDVPRINT01"},
        {"key": "pdvTypeId", "value": "", "description": "a valid PdvType id on the target env"},
        {"key": "parentActorId", "value": "", "description": "an ACTIVE Operator actor id to hang the PDV on"},
        {"key": "createdPdvId", "value": ""},
        {"key": "createdActorId", "value": ""},
        {"key": "stamp", "value": ""},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
print("wrote %s: %d folders, %d requests"
      % (OUT.name, len(collection["item"]), sum(len(f["item"]) for f in collection["item"])))
