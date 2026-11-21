#!/usr/bin/env bash
# READ-ONLY. Answers one question: does the imprint a terminal sent match the serial we have stored?
#
# WHY THIS EXISTS
#   verify-reference recomputes the hardware imprint from the row and compares
#   (TerminalsAppService.Extended.cs -> CryptographyService.VerifyTerminalImprint):
#
#       composite = "{Version}|{SerialNumber}|{MacAddress}|{Salt}"
#       imprint   = Base64( SHA256( UTF8(composite) ) )
#
#   The serial is an INPUT to that hash. So the moment anyone edits Terminals.SerialNumber, every
#   device still presenting an imprint built from the OLD serial fails with INVALID_TERMINAL_IMPRINT
#   — and the controller catches that BusinessException and returns 400 WITHOUT LOGGING IT
#   (TPEAuthenticationController.cs:174-196 has no logger call in the catch), so the server log shows
#   only "Executing BadRequestObjectResult" and no reason at all. That is what this script recovers.
#
#   The salt is a secret. It is read into the container that does the hashing and is NEVER printed.
#
# Usage:
#   ./check-terminal-imprint.sh CODE=12000002
#       -> the imprint this terminal SHOULD be sending, given the row as it stands now
#
#   ./check-terminal-imprint.sh CODE=12000002 IMPRINT='mgPhV+...='
#       -> plus a verdict: does the device's imprint match the stored serial?
#
#   ./check-terminal-imprint.sh CODE=12000002 IMPRINT='mgPhV+...=' TRY=N860W096845
#       -> plus: was it built from THIS other serial instead? (name the previous one here)
#
#   TRY accepts a comma-separated list, so several candidate serials can be tested at once.
set -uo pipefail
for a in "$@"; do case "$a" in *=*) export "${a%%=*}"="${a#*=}";; esac; done
CODE="${CODE:-}"; IMPRINT="${IMPRINT:-}"; TRY="${TRY:-}"

if [ -z "$CODE" ]; then
  echo "usage: $0 CODE=<ExternalTerminalId> [IMPRINT=<what the device sent>] [TRY=<serial>[,<serial>...]]"
  exit 2
fi

POS_CTR="${POS_CTR:-$(docker ps --format '{{.Names}}' | grep -iE 'posauth' | head -1 || true)}"
if [ -z "$POS_CTR" ]; then echo "ERROR: no posauthentication container running"; exit 1; fi
echo ">> reading config from container: $POS_CTR"

ENV_DUMP="$(docker exec "$POS_CTR" printenv 2>/dev/null || true)"
# Inside sh -c on purpose: a Git-Bash/MSYS shell rewrites a bare /app/... argument into a Windows
# path before docker sees it, and the read silently returns nothing.
APPSETTINGS="$(docker exec "$POS_CTR" sh -c 'cat /app/appsettings.json' 2>/dev/null || true)"

get_env() { echo "$ENV_DUMP" | grep -E "^$1=" | head -1 | cut -d= -f2- ; }
from_appsettings() { echo "$APPSETTINGS" | grep -oE "\"$1\"[[:space:]]*:[[:space:]]*\"[^\"]*\"" | head -1 | cut -d'"' -f4 ; }

# HardwareImprintOptions defaults: Version "v1.0", Salt "" (HardwareImprintOptions.cs)
IMP_VERSION="$(get_env 'HardwareImprint__Version')"
[ -z "$IMP_VERSION" ] && IMP_VERSION="$(from_appsettings 'Version')"
[ -z "$IMP_VERSION" ] && IMP_VERSION="v1.0"
IMP_SALT="$(get_env 'HardwareImprint__Salt')"
[ -z "$IMP_SALT" ] && IMP_SALT="$(from_appsettings 'Salt')"

PROVIDER="$(get_env 'Database__Provider')"
[ -z "$PROVIDER" ] && PROVIDER="$(from_appsettings 'Provider')"
[ -z "$PROVIDER" ] && PROVIDER="PostgreSQL"

if echo "$PROVIDER" | grep -qi oracle; then
  DRIVER=oracle
  CS="$(get_env 'ConnectionStrings__Or_POSAuthentication')"
  [ -z "$CS" ] && CS="$(from_appsettings 'Or_POSAuthentication')"
else
  DRIVER=postgres
  CS="$(get_env 'ConnectionStrings__POSAuthentication')"
  [ -z "$CS" ] && CS="$(from_appsettings 'POSAuthentication')"
fi
if [ -z "$CS" ]; then
  echo "ERROR: no connection string in $POS_CTR - neither env nor /app/appsettings.json"
  exit 1
fi

echo ">> provider=$PROVIDER driver=$DRIVER  imprint version=$IMP_VERSION  salt=$([ -n "$IMP_SALT" ] && echo '<set, not printed>' || echo '<empty>')"
echo

docker run -i --rm --network host \
  -e CS="$CS" -e DRIVER="$DRIVER" -e CODE="$CODE" -e IMPRINT="$IMPRINT" -e TRY="$TRY" \
  -e IMP_VERSION="$IMP_VERSION" -e IMP_SALT="$IMP_SALT" \
  python:3.12-slim sh -c 'if [ "$DRIVER" = oracle ]; then pip install -q oracledb >/dev/null 2>&1; else pip install -q "psycopg[binary]" >/dev/null 2>&1; fi; python -' <<'PY'
import base64
import hashlib
import os
import sys

cs, driver = os.environ["CS"], os.environ["DRIVER"]
code = os.environ["CODE"].strip()
provided = os.environ.get("IMPRINT", "").strip()
tries = [t.strip() for t in os.environ.get("TRY", "").split(",") if t.strip()]
version, salt = os.environ["IMP_VERSION"], os.environ.get("IMP_SALT", "")
kv = {k.strip().lower(): v.strip() for k, v in (p.split("=", 1) for p in cs.split(";") if "=" in p)}

if driver == "oracle":
    import oracledb
    con = oracledb.connect(user=kv["user id"], password=kv["password"], dsn=kv["data source"])
    con.fetch_lobs = False
    live = '("IsDeleted" = 0 OR "IsDeleted" IS NULL)'
    bind = ":c"
else:
    import psycopg
    con = psycopg.connect(host=kv.get("host"), port=kv.get("port", "5432"), dbname=kv.get("database"),
                          user=kv.get("user id") or kv.get("username"), password=kv.get("password"))
    live = '"IsDeleted" = false'
    bind = "%(c)s"
cur = con.cursor()

# MacAddress is part of the composite but is not present in every environment's schema, so ask
# before selecting rather than crashing on a column that is absent here.
if driver == "oracle":
    cur.execute("SELECT column_name FROM all_tab_columns WHERE table_name = 'Terminals'")
else:
    cur.execute("SELECT column_name FROM information_schema.columns WHERE table_name = 'Terminals'")
present = {r[0] for r in cur.fetchall()}
has_mac = "MacAddress" in present

cols = '"ExternalTerminalId","SerialNumber"' + (',"MacAddress"' if has_mac else "")
cur.execute('SELECT %s FROM "Terminals" WHERE "ExternalTerminalId" = %s AND %s' % (cols, bind, live),
            {"c": code})
rows = cur.fetchall()
if len(rows) != 1:
    print("REFUSING: expected exactly 1 live terminal with code %r, found %d." % (code, len(rows)))
    sys.exit(1)

serial = (rows[0][1] or "").strip()
mac = ((rows[0][2] or "") if has_mac else "").strip()
if not has_mac:
    print("note: this schema has no MacAddress column; hashing with an empty MAC, as the service does.")


def imprint_of(s):
    # CryptographyService.GenerateHardwareImprint, exactly:
    #   composite = join("|", version, serial.Trim(), mac.Trim(), salt.Trim())
    composite = "|".join([version, (s or "").strip(), mac, salt.strip()])
    return base64.b64encode(hashlib.sha256(composite.encode("utf-8")).digest()).decode()


stored = imprint_of(serial)
print("terminal        : %s" % code)
print("stored serial   : %s" % (serial or "(blank)"))
print("stored MAC      : %s" % (mac or "(blank)"))
print("EXPECTED imprint: %s" % stored)

if not provided:
    print("\nPass IMPRINT='<what the device sent>' to get a verdict.")
    con.close()
    sys.exit(0)

print("device sent     : %s" % provided)
print()
if provided == stored:
    print("VERDICT: MATCH — the imprint agrees with the stored serial.")
    print("         verify-reference did not fail here; look at the checks before it")
    print("         (INVALID_PDV_ASSOCIATION: Terminals.PdvId must equal the PDV's ActorId).")
else:
    print("VERDICT: MISMATCH — verify-reference answers INVALID_TERMINAL_IMPRINT and the")
    print("         controller returns 400 without logging a reason.")
    hit = [t for t in tries if imprint_of(t) == provided]
    if hit:
        print()
        print("         The device's imprint WAS built from serial %r." % hit[0])
        print("         So the row was edited after the device was provisioned. Either put that")
        print("         serial back, or re-provision the device with %r." % serial)
    elif tries:
        print()
        print("         None of the candidate serials %s produces it either, so the difference is")
        print("         not the serial alone — check MacAddress, the HardwareImprint Version, and")
        print("         that this environment's Salt is the one the device was provisioned against."
              % tries)
    else:
        print()
        print("         Re-run with TRY=<the previous serial> to confirm the row was edited.")

con.close()
PY
