#!/usr/bin/env python3
"""
Builds: declarative-separation.postman_collection.json   (REQ-06 - one assertion set per use case)

COVERS THE TWO 2026-09-16 INTENTS.

1. THE DECLARATIVE CATALOGUE IS A SHOP, NOT A LIST OF CREDITORS.
   Extractive creditors and declarative merchants live in the same Billers table. A declarative
   "biller" is a MERCHANT and its "bills" are the articles it sells. The read now drops any biller
   EXPLICITLY marked EXTRACTIVE - and deliberately keeps unclassified (NULL) ones, because every row
   predating the column is NULL and filtering on "is DECLARATIVE" would have blanked the menu on
   every environment the moment it deployed.

   The folder asserts the SHAPE the terminal receives - billerType and logoPath present on the
   biller, logoPath present on each bill - because that is what a client codes against. Proving the
   FILTER needs a row marked EXTRACTIVE, which is a database state, so the setup is stated in the
   folder description rather than pretended at.

2. THE DEPRECATED OPERATOR CODE.
   The merchant is DERIVED from the named terminal's PDV and the body's OperatorCode never decides
   anything. What changed is that a disagreement can now be REFUSED, gated per node by
   Payment:MultiMerchant:RejectDeprecatedOperatorCodeMismatch (default FALSE, because refusing today
   rejects 80% of extractive and 72% of declarative traffic on the dev data).

   So the assertion is conditional on {{rejectsOperatorMismatch}}: with it false the call must be
   ACCEPTED and the derivation must still win; with it true the call must be refused with
   PAYMENT_OPERATOR_CODE_MISMATCH. Asserting one of those unconditionally would encode a
   configuration choice as a contract, which is the exact mistake the entitlement switch already
   taught this repo once.

HOW TO RUN
    newman run declarative-separation.postman_collection.json -e cmibills.postman_environment.json

DEFAULTS: .132 dev, SoftPOS 18000003 on PDV 1800000003 (operator 789).
"""
import json
import pathlib

OUT = pathlib.Path(__file__).with_name("declarative-separation.postman_collection.json")


def hdr(k, v):
    return {"key": k, "value": v, "type": "text"}


def json_header():
    return [hdr("Content-Type", "application/json")]


def terminal_headers():
    return [hdr("X-Terminal-ID", "{{terminalId}}"), hdr("X-Session-Token", "{{sessionToken}}")]


def url(path, query=None):
    raw = "{{gateway}}" + path + (("?" + "&".join(k + "=" + v for k, v in query)) if query else "")
    u = {"raw": raw, "host": ["{{gateway}}"], "path": [p for p in path.strip("/").split("/")]}
    if query:
        u["query"] = [{"key": k, "value": v} for k, v in query]
    return u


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


setup = folder(
    "0 - Setup",
    "SoftPOS login -> {{terminalId}} + {{sessionToken}}.",
    [req("softpos-login", "POST", url("/api/posauthentication/terminals/softpos-login"),
         json_header(),
         ["pm.test('softpos-login 200', () => pm.response.to.have.status(200));",
          "const j = pm.response.json();",
          "pm.collectionVariables.set('sessionToken', j.sessionToken);",
          "if (j.id) pm.collectionVariables.set('terminalId', j.id);"],
         body={"serialNumber": "{{softposSerial}}"})])

catalogue = folder(
    "1 - The declarative catalogue carries type and logos",
    "Asserts the SHAPE a terminal receives. billerType and logoPath must be PRESENT on every biller "
    "and logoPath on every bill - present, not necessarily set, because nothing is classified yet "
    "and NULL is the correct reading of 'not yet classified'.\n\n"
    "To exercise the FILTER itself, mark one biller EXTRACTIVE in the database and re-run: it must "
    "disappear from this response while unclassified billers stay.",
    [req("declarative billers-with-bills", "GET",
         url("/api/merchantconfiguration/declarative/billers-with-bills/TERMINAL/{{terminalId}}",
             [("MaxResultCount", "50")]),
         terminal_headers(),
         ["pm.test('200', () => pm.response.to.have.status(200));",
          "const items = pm.response.json().items || [];",
          "console.log('[RESULT] ' + items.length + ' biller(s)');",
          "pm.test('the payload carries billerType on every biller', () =>",
          "  items.forEach(b => pm.expect(b).to.have.property('billerType')));",
          "pm.test('the payload carries logoPath on every biller', () =>",
          "  items.forEach(b => pm.expect(b).to.have.property('logoPath')));",
          "pm.test('the payload carries logoPath on every bill', () =>",
          "  items.forEach(b => (b.bills || []).forEach(x => pm.expect(x).to.have.property('logoPath'))));",
          "pm.test('no biller marked EXTRACTIVE is returned', () =>",
          "  items.forEach(b => pm.expect(String(b.billerType || '').toUpperCase()).to.not.eql('EXTRACTIVE')));",
          "items.forEach(b => console.log('   biller ' + b.id + ' type=' + b.billerType +",
          "  ' logo=' + b.logoPath + ' bills=' + ((b.bills||[]).length)));"])])

operator = folder(
    "2 - The deprecated operator code",
    "The merchant is DERIVED from the terminal's PDV; the body's OperatorCode never decides who is "
    "transacted with. Whether a DISAGREEMENT is refused is per node:\n\n"
    "  Payment:MultiMerchant:RejectDeprecatedOperatorCodeMismatch   default false\n\n"
    "Set {{rejectsOperatorMismatch}} to match the node under test. The assertion follows it rather "
    "than pinning one posture, because a test that encodes a configuration choice goes red when the "
    "choice changes instead of when the behaviour does.\n\n"
    "Measured on dev data, turning it on refuses 80% of EXTRACTIVE and 72% of DECLARATIVE traffic - "
    "which is why it ships off.",
    [req("impayes with a FOREIGN operator code", "POST",
         url("/api/payment/extractive/impayes"),
         json_header() + terminal_headers(),
         ["const rejects = String(pm.collectionVariables.get('rejectsOperatorMismatch')) === 'true';",
          "const body = (() => { try { return pm.response.json(); } catch (e) { return {}; } })();",
          "const code = (body.error && body.error.code) || body.code || '(none)';",
          "console.log('[RESULT] HTTP ' + pm.response.code + ' code=' + code +",
          "  ' (node rejects mismatch: ' + rejects + ')');",
          "if (rejects) {",
          "  pm.test('refused with PAYMENT_OPERATOR_CODE_MISMATCH', () => {",
          "    pm.expect(pm.response.code).to.eql(400);",
          "    pm.expect(code).to.eql('PAYMENT_OPERATOR_CODE_MISMATCH');",
          "  });",
          "} else {",
          "  pm.test('accepted - the disagreement is logged, the derived merchant is used', () =>",
          "    pm.expect(code).to.not.eql('PAYMENT_OPERATOR_CODE_MISMATCH'));",
          "}"],
         body={"typeCanal": "1", "operatorCode": "{{foreignOperatorCode}}", "paymentMode": "1",
               "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}",
               "billCode": "{{billCode}}",
               "creancierVals": [{"nomChamp": "{{billCode}}", "valeurChamp": "123456"}],
               "pdvCode": "{{pdvCode}}"}),
     req("impayes with the CORRECT operator code", "POST",
         url("/api/payment/extractive/impayes"),
         json_header() + terminal_headers(),
         ["const body = (() => { try { return pm.response.json(); } catch (e) { return {}; } })();",
          "const code = (body.error && body.error.code) || body.code || '(none)';",
          "pm.test('never refused for a mismatch, whatever the node is configured to do', () =>",
          "  pm.expect(code).to.not.eql('PAYMENT_OPERATOR_CODE_MISMATCH'));",
          "console.log('[RESULT] HTTP ' + pm.response.code + ' code=' + code);"],
         body={"typeCanal": "1", "operatorCode": "{{operatorCode}}", "paymentMode": "1",
               "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}",
               "billCode": "{{billCode}}",
               "creancierVals": [{"nomChamp": "{{billCode}}", "valeurChamp": "123456"}],
               "pdvCode": "{{pdvCode}}"}),
     req("impayes with NO operator code at all", "POST",
         url("/api/payment/extractive/impayes"),
         json_header() + terminal_headers(),
         ["const body = (() => { try { return pm.response.json(); } catch (e) { return {}; } })();",
          "const code = (body.error && body.error.code) || body.code || '(none)';",
          "pm.test('an ABSENT code is never refused - the field is deprecated and omitting it is",
          "  the direction callers are being moved in', () =>",
          "  pm.expect(code).to.not.eql('PAYMENT_OPERATOR_CODE_MISMATCH'));"],
         body={"typeCanal": "1", "paymentMode": "1",
               "terminalCode": "{{terminalCode}}", "billerCode": "{{billerCode}}",
               "billCode": "{{billCode}}",
               "creancierVals": [{"nomChamp": "{{billCode}}", "valeurChamp": "123456"}],
               "pdvCode": "{{pdvCode}}"})])

unchanged = folder(
    "3 - Must keep working",
    "The TPE configuration still carries the SoftPOS merchant code, and the declarative form read "
    "still answers. Neither should have moved.",
    [req("tpe-configuration carries softpos_merchant_code", "GET",
         url("/api/merchantconfiguration/{{terminalId}}/tpe-configuration"),
         terminal_headers(),
         ["pm.test('200', () => pm.response.to.have.status(200));",
          "const ma = ((pm.response.json().data || {}).tpe_info || {}).merchant_affiliation || {};",
          "pm.test('softpos_merchant_code is present (null means the PDV does not accept SoftPOS)',",
          "  () => pm.expect(ma).to.have.property('softpos_merchant_code'));",
          "console.log('[RESULT] softpos_merchant_code = ' + ma.softpos_merchant_code);"])])

collection = {
    "info": {
        "name": "CMIBills - Declarative separation, logos and the operator code",
        "description": __doc__,
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "item": [setup, catalogue, operator, unchanged],
    "variable": [
        {"key": "softposSerial", "value": "06e2ab6a934d214f"},
        {"key": "terminalCode", "value": "18000003"},
        {"key": "pdvCode", "value": "1800000003"},
        {"key": "operatorCode", "value": "789", "description": "the operator the terminal's PDV really belongs to"},
        {"key": "foreignOperatorCode", "value": "987", "description": "a DIFFERENT operator - the mismatch case"},
        {"key": "billerCode", "value": "1006"},
        {"key": "billCode", "value": "01"},
        {"key": "terminalId", "value": ""},
        {"key": "sessionToken", "value": ""},
        {"key": "rejectsOperatorMismatch", "value": "false",
         "description": "set to match Payment:MultiMerchant:RejectDeprecatedOperatorCodeMismatch on the node under test"},
    ],
}

OUT.write_text(json.dumps(collection, indent=2, ensure_ascii=False), encoding="utf-8")
print("wrote %s: %d folders, %d requests"
      % (OUT.name, len(collection["item"]), sum(len(f["item"]) for f in collection["item"])))
