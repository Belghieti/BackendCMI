"""Post-deploy smoke for the intents now running on .132.

READ-ONLY by design. The entitlement probe uses GetFatouratiImpayes (POST .../extractive/impayes),
a LOOKUP of unpaid bills that sits behind the same EnforceBillEntitlementAsync as the three write
paths - so a refusal there proves the check without creating a payment. Nothing here writes to the
database or to Redis.

  1  softpos-login       the device resolves by serial under a shared CMI code
  2  tpe-configuration   the PDV's softpos_merchant_code reaches the phone
  3  entitlement REFUSES a bill outside the terminal's group
  4  error contract      that refusal arrives as 403 WITH ITS CODE, not a flattened 400
  5  error MESSAGE       and with the sentence written for it, not the generic string
  6  entitlement ALLOWS  a bill inside the group is not refused by this check
"""
import io, json, re, sys, urllib.error, urllib.request
import psycopg2

GATEWAY = "http://192.168.88.132:44396"
SERIAL = "06e2ab6a934d214f"
TERMINAL_CODE = "18000003"
IN_GROUP = "01"          # BG00007's only member
OUT_OF_GROUP = "02"      # belongs to BG00002
GENERIC_PREFIX = "An internal error occurred"
BASE = r"C:\Users\IbrahimLAMRABET\Documents\B3G\Projects\CMIBills\Code\Backend-dev\services"


def _settings(p):
    return json.loads(re.sub(r"^\s*//.*$", "", io.open(p, encoding="utf-8-sig").read(), flags=re.M))


def db():
    cs = _settings(BASE + r"\posauthentication\CMIBills.POSAuthentication\appsettings.json"
                   )["ConnectionStrings"]["POSAuthentication"]
    low = {k.lower(): v for k, v in (x.split("=", 1) for x in cs.split(";") if "=" in x)}
    return psycopg2.connect(host=low.get("host"), port=int(low.get("port", 5432)),
                            dbname=low.get("database"),
                            user=low.get("username") or low.get("user id"),
                            password=low.get("password"))


def call(path, body=None, token=None, tid=None):
    data = json.dumps(body).encode("utf-8") if body is not None else None
    r = urllib.request.Request(GATEWAY + path, data=data,
                               method="POST" if data is not None else "GET")
    if data is not None:
        r.add_header("Content-Type", "application/json")
    if token:
        r.add_header("X-Session-Token", token)
        r.add_header("X-Terminal-ID", tid)
    try:
        with urllib.request.urlopen(r, timeout=90) as resp:
            return resp.status, resp.read().decode("utf-8", "replace")
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode("utf-8", "replace")


def impayes(token, tid, bill_code, pdv_code, operator_code):
    return call("/api/payment/extractive/impayes", {
        "typeCanal": "1", "operatorCode": operator_code, "paymentMode": "1",
        "terminalCode": TERMINAL_CODE, "billerCode": "1006", "billCode": bill_code,
        # CreancierVal is {NomChamp, ValeurChamp} - both [Required], so a wrong shape is rejected by
        # model validation BEFORE the entitlement check runs and the probe proves nothing.
        "creancierVals": [{"nomChamp": "01", "valeurChamp": "123456"}],
        "pdvCode": pdv_code, "params": [],
    }, token, tid)


def dig(payload, dotted):
    node = payload
    for part in dotted.split("."):
        if not isinstance(node, dict) or part not in node:
            return "<<missing>>"
        node = node[part]
    return node


def main():
    cn = db(); cn.autocommit = True; cur = cn.cursor()
    cur.execute('SELECT "PdvId","BillGroupId" FROM "Terminals" '
                'WHERE "ExternalTerminalId"=%s AND NOT "IsDeleted"', (TERMINAL_CODE,))
    pdv_actor, group = cur.fetchone()
    # The CODES live on Actors, not on the profile tables: PointsOfServices/Operators carry the
    # profile and point back at their actor row. PointsOfServices.ParentActorId is the operator.
    cur.execute('SELECT "Code" FROM "Actors" WHERE "Id"=%s', (pdv_actor,))
    pdv_code = cur.fetchone()[0]
    cur.execute('SELECT "ParentActorId" FROM "PointsOfServices" WHERE "ActorId"=%s', (pdv_actor,))
    operator_actor = cur.fetchone()[0]
    cur.execute('SELECT "Code" FROM "Actors" WHERE "Id"=%s', (operator_actor,))
    row = cur.fetchone(); operator_code = row[0] if row else "789"
    cn.close()

    print("LIVE .132  terminal %s  group %s  pdv %s  operator %s\n"
          % (TERMINAL_CODE, group, pdv_code, operator_code))
    fails = []

    # ---------------------------------------------------------------- 1 login
    print("1. softpos-login")
    st, body = call("/api/posauthentication/terminals/softpos-login", {"serialNumber": SERIAL})
    print("   HTTP %s" % st)
    if st != 200:
        print("   *** FAIL: %s" % body[:200]); print("\nABORT - no session"); return 1
    j = json.loads(body); token, tid = j.get("sessionToken"), j.get("id")
    print("   PASS - resolved to terminal %s" % tid)

    # ---------------------------------------------------------------- 2 config
    print("\n2. tpe-configuration carries softpos_merchant_code")
    st, body = call("/api/merchantconfiguration/%s/tpe-configuration" % tid, None, token, tid)
    print("   HTTP %s" % st)
    if st != 200:
        print("   *** FAIL: %s" % body[:200]); fails.append("tpe-configuration")
    else:
        v = dig(json.loads(body), "data.tpe_info.merchant_affiliation.softpos_merchant_code")
        print("   softpos_merchant_code = %r" % v)
        if v == "<<missing>>":
            print("   *** FAIL: field absent"); fails.append("softpos_merchant_code absent")
        else:
            print("   PASS - field present in the payload the phone receives")

    # ---------------------------------------------------------------- 3+4 refusal
    print("\n3. entitlement REFUSES a bill outside %s  (billCode=%s)" % (group, OUT_OF_GROUP))
    st, body = call("/api/posauthentication/terminals/softpos-login", {"serialNumber": SERIAL})
    j = json.loads(body); token, tid = j.get("sessionToken"), j.get("id")
    st, body = impayes(token, tid, OUT_OF_GROUP, pdv_code, operator_code)
    print("   HTTP %s" % st)
    print("   body  %s" % body[:260].replace("\n", " "))
    if st == 403:
        print("   PASS - refused")
    else:
        print("   *** FAIL: expected 403, got %s" % st); fails.append("refusal status")

    print("\n4. the refusal carries its CODE (not flattened to 400 {error})")
    if "PAYMENT_BILL_NOT_ENTITLED" in body:
        print("   PASS - PAYMENT_BILL_NOT_ENTITLED reached the client")
    else:
        print("   *** FAIL: code absent - the catch-all flattened it"); fails.append("error code")

    # ---------------------------------------------------------------- 5 message
    # The half of the contract a HUMAN reads. The code is for the terminal; this is for the person at
    # the counter, and it was "An internal error occurred during your request!" for all 58 payment
    # codes until PaymentErrorMessageLocalizer was wired in.
    print("\n5. the refusal carries a REAL message, not the generic string")
    try:
        msg = json.loads(body)["error"]["message"]
    except Exception:
        msg = ""
    print("   message: %s" % msg)
    if not msg or GENERIC_PREFIX in msg:
        print("   *** FAIL: still the generic string"); fails.append("generic message")
    else:
        print("   PASS")

    # ---------------------------------------------------------------- 6 allowed
    print("\n6. entitlement ALLOWS a bill inside %s  (billCode=%s)" % (group, IN_GROUP))
    st, body = call("/api/posauthentication/terminals/softpos-login", {"serialNumber": SERIAL})
    j = json.loads(body); token, tid = j.get("sessionToken"), j.get("id")
    st, body = impayes(token, tid, IN_GROUP, pdv_code, operator_code)
    print("   HTTP %s" % st)
    print("   body  %s" % body[:200].replace("\n", " "))
    if "PAYMENT_BILL_NOT_ENTITLED" in body:
        print("   *** FAIL: an in-group bill was refused by the entitlement check")
        fails.append("false refusal")
    else:
        print("   PASS - not refused by THIS check (any other outcome is a downstream concern)")

    print("\n" + "=" * 70)
    print("FAILURES: %d  %s" % (len(fails), (" | ".join(fails)) if fails else "- all green"))
    return 1 if fails else 0


sys.exit(main())
