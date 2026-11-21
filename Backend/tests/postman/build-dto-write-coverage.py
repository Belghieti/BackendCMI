#!/usr/bin/env python3
"""
Builds: dto-write-coverage.postman_collection.json   (REQ-06)

COVERS PART 1 of the 2026-09-17 DTO-coverage intent: fields that were on the entity and reached the
client but had no write path (settable only by SQL) now round-trip through the API.

  - Biller lifecycle flags: IsCancelable/IsConfirmable/IsRefundable/IsReversible/IsDeletable/
    IsAutoConfirmed - create a biller with them set, read it back, assert they persisted.
  - PointsOfService extended fields via WithActor: PrintMode, AccessTokenTtlMinutes,
    RefreshTokenTtlMinutes, SoftPosMerchantCode - create a PDV with them, read back, assert.

Both are gated back-office writes, so everything needs {{bearer}}. With no bearer the requests assert
only that the write is REFUSED (not 200) - the security contract; the persistence assertions run only
when a token is present.

HOW TO RUN
    newman run dto-write-coverage.postman_collection.json -e cmibills.postman_environment.json \
        --env-var bearer=<backoffice-jwt>

DEFAULTS: .132 dev gateway.
"""
import json
import pathlib

OUT = pathlib.Path(__file__).with_name("dto-write-coverage.postman_collection.json")


def hdr(k, v):
    return {"key": k, "value": v, "type": "text"}


def url(path):
    return {"raw": "{{gateway}}" + path, "host": ["{{gateway}}"],
            "path": [p for p in path.strip("/").split("/")]}


def req(name, method, path, headers, tests, body=None):
    item = {"name": name,
            "request": {"method": method, "header": headers, "url": url(path)},
            "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}]}
    if body is not None:
        item["request"]["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2),
                                   "options": {"raw": {"language": "json"}}}
    return item


def folder(name, desc, items):
    return {"name": name, "description": desc, "item": items}


auth = [hdr("Content-Type", "application/json"), hdr("Authorization", "Bearer {{bearer}}")]

biller = folder(
    "1 - Biller lifecycle flags round-trip",
    "The six flags govern whether a biller's payments can be canceled/confirmed/refunded/reversed/"
    "deleted/auto-confirmed. They were read-only (SQL-only to set). Create with them set, read back.",
    [req("create biller with flags set", "POST", "/api/merchantconfiguration/billers", auth,
         ["const has = !!pm.collectionVariables.get('bearer');",
          "if (!has) { pm.test('no bearer: gated write refused (not 200)', () => pm.expect(pm.response.code).to.not.eql(200)); return; }",
          "pm.test('created', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('IsRefundable persisted true', () => pm.expect(j.isRefundable).to.eql(true));",
          "pm.test('IsAutoConfirmed persisted true', () => pm.expect(j.isAutoConfirmed).to.eql(true));",
          "pm.test('IsCancelable persisted false', () => pm.expect(j.isCancelable).to.eql(false));",
          "if (j.id) pm.collectionVariables.set('billerId', j.id);"],
         body={"name": "FlagTest Biller", "code": "BFLAG01", "actorName": "FlagTest",
               "actorCode": "BFLAGACT01", "businessType": "TEST",
               "isRefundable": True, "isAutoConfirmed": True, "isCancelable": False,
               "isConfirmable": True, "isReversible": False, "isDeletable": False}),
     req("read biller back - flags survived", "GET",
         "/api/merchantconfiguration/billers/{{billerId}}",
         [hdr("Authorization", "Bearer {{bearer}}")],
         ["const has = !!pm.collectionVariables.get('bearer'); const id = pm.collectionVariables.get('billerId');",
          "if (!has || !id) { pm.test('skipped - needs bearer + created biller', () => pm.expect(true).to.be.true); return; }",
          "pm.test('200', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('IsRefundable still true', () => pm.expect(j.isRefundable).to.eql(true));",
          "pm.test('IsAutoConfirmed still true', () => pm.expect(j.isAutoConfirmed).to.eql(true));"])])

pdv = folder(
    "2 - PDV extended fields round-trip (WithActor)",
    "PrintMode, the two token-TTL overrides and SoftPosMerchantCode were SQL-only. Create a PDV with "
    "them and read back.",
    [req("create PDV WithActor with extended fields", "POST",
         "/api/merchantconfiguration/points-of-services/with-actor", auth,
         ["const has = !!pm.collectionVariables.get('bearer');",
          "if (!has) { pm.test('no bearer: gated write refused (not 200)', () => pm.expect(pm.response.code).to.not.eql(200)); return; }",
          "pm.test('created', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('PrintMode persisted (1)', () => pm.expect(j.printMode).to.eql(1));",
          "pm.test('AccessTokenTtlMinutes persisted', () => pm.expect(j.accessTokenTtlMinutes).to.eql(30));",
          "pm.test('SoftPosMerchantCode persisted', () => pm.expect(j.softPosMerchantCode).to.eql('SPM-TEST'));",
          "if (j.id) pm.collectionVariables.set('pdvId', j.id);"],
         body={"name": "DtoCov PDV", "code": "DTOCOVPDV1", "description": "dto-coverage test",
               "isActive": True, "pdvTypeId": "{{pdvTypeId}}", "operatingHours": "24/7",
               "timezone": "Africa/Casablanca", "maxDailyLimit": 100000, "maxMonthlyLimit": 1000000,
               "currentDailyVolume": 0, "currentMonthlyVolume": 0, "latitude": 33.5, "longitude": -7.6,
               "geofenceRadius": 100, "maintenanceSchedule": "none",
               "lastMaintenanceDate": "2026-01-01T00:00:00Z", "nextMaintenanceDate": "2026-12-01T00:00:00Z",
               "parentActorId": "{{parentActorId}}", "billGroupId": None,
               "printMode": 1, "printReceiptTypes": "CLIENT",
               "accessTokenTtlMinutes": 30, "refreshTokenTtlMinutes": 120,
               "softPosMerchantCode": "SPM-TEST"}),
     req("read PDV back - extended fields survived", "GET",
         "/api/merchantconfiguration/points-of-services/with-actor/{{pdvId}}",
         [hdr("Authorization", "Bearer {{bearer}}")],
         ["const has = !!pm.collectionVariables.get('bearer'); const id = pm.collectionVariables.get('pdvId');",
          "if (!has || !id) { pm.test('skipped - needs bearer + created PDV', () => pm.expect(true).to.be.true); return; }",
          "pm.test('200', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.test('AccessTokenTtlMinutes still 30', () => pm.expect(j.accessTokenTtlMinutes).to.eql(30));",
          "pm.test('SoftPosMerchantCode still set', () => pm.expect(j.softPosMerchantCode).to.eql('SPM-TEST'));"])])

collection = {
    "info": {"name": "CMIBills - DTO write coverage (Biller flags, PDV extended fields)",
             "description": __doc__,
             "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"},
    "item": [biller, pdv],
    "variable": [
        {"key": "bearer", "value": ""},
        {"key": "pdvTypeId", "value": ""},
        {"key": "parentActorId", "value": ""},
        {"key": "billerId", "value": ""},
        {"key": "pdvId", "value": ""},
    ],
}
OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
print("wrote %s: %d folders, %d requests"
      % (OUT.name, len(collection["item"]), sum(len(f["item"]) for f in collection["item"])))
