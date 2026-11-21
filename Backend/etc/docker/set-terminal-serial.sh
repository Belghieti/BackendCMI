#!/usr/bin/env bash
# Prints a terminal's current SerialNumber / Imprint, then replaces them. Provider-aware
# (Oracle / PostgreSQL); reads the connection from the running POSAuthentication container.
#
#   ./set-terminal-serial.sh CODE=12000002 SERIAL=N860W096845
#   ./set-terminal-serial.sh CODE=12000002 IMPRINT='mgPhV+WLL1eLpYf0SPjK7iUNFsMfpJwqga4XZ+vhIpg='
#   ./set-terminal-serial.sh CODE=12000002 SERIAL=N860W096845 IMPRINT='mgPhV+...='
#   ./set-terminal-serial.sh CODE=18000003 SERIAL=06e2ab6a934d214f DRY=1     # show, do not write
#
# WHICH FIELD DOES WHAT — they are not interchangeable:
#   SerialNumber  softpos-login matches on it ALONE and exactly (SoftPosLoginService.cs:171, a
#                 SingleOrDefault: a duplicate makes login THROW, so this refuses to create one).
#                 verify-reference recomputes SHA256(Version|Serial|Mac|Salt) from it and compares
#                 to what the device sent, so THIS is the field that fixes INVALID_TERMINAL_IMPRINT.
#                 Payment initiate also compares it (PaymentsAppService.Extended.cs:1064).
#   Imprint       the stored column. verify-reference NEVER reads it. Compared in one place only,
#                 TPEAuthenticationAppService.cs:396, on the re-key path.
set -uo pipefail
for a in "$@"; do case "$a" in *=*) export "${a%%=*}"="${a#*=}";; esac; done
# ":-" and not "-": a plain dash substitutes the default only when the variable is UNSET, so a
# leftover EMPTY SERIAL exported by an earlier paste into the same interactive shell silently skips
# that field. That is not hypothetical — it is what made a run report "NEW serial : (unchanged)".
CODE="${CODE:-12000002}"; SERIAL="${SERIAL:-N860W068721}"; IMPRINT="${IMPRINT:-mgPhV+WLL1eLpYf0SPjK7iUNFsMfpJwqga4XZ+vhIpg=}"; DRY="${DRY:-0}"

# Say out loud what the arguments resolved to, before touching anything.
echo ">> resolved: CODE=${CODE:-<none>} SERIAL=${SERIAL:-<unchanged>} IMPRINT=${IMPRINT:-<unchanged>} DRY=$DRY"

if [ -z "$CODE" ] || { [ -z "$SERIAL" ] && [ -z "$IMPRINT" ]; }; then
  echo "usage: $0 CODE=<ExternalTerminalId> [SERIAL=<new>] [IMPRINT=<new>] [DRY=1]"
  exit 2
fi

POS_CTR="${POS_CTR:-$(docker ps --format '{{.Names}}' | grep -iE 'posauth' | head -1 || true)}"
[ -z "$POS_CTR" ] && { echo "ERROR: no posauthentication container running"; exit 1; }

ENV_DUMP="$(docker exec "$POS_CTR" printenv 2>/dev/null || true)"
# Inside sh -c on purpose: Git-Bash rewrites a bare /app/... argument into a Windows path.
APPSETTINGS="$(docker exec "$POS_CTR" sh -c 'cat /app/appsettings.json' 2>/dev/null || true)"
get_env() { echo "$ENV_DUMP" | grep -E "^$1=" | head -1 | cut -d= -f2- ; }
from_app() { echo "$APPSETTINGS" | grep -oE "\"$1\"[[:space:]]*:[[:space:]]*\"[^\"]*\"" | head -1 | cut -d'"' -f4 ; }

PROVIDER="$(get_env 'Database__Provider')"; [ -z "$PROVIDER" ] && PROVIDER="$(from_app 'Provider')"
[ -z "$PROVIDER" ] && PROVIDER="PostgreSQL"
if echo "$PROVIDER" | grep -qi oracle; then
  DRIVER=oracle; CS="$(get_env 'ConnectionStrings__Or_POSAuthentication')"
  [ -z "$CS" ] && CS="$(from_app 'Or_POSAuthentication')"
else
  DRIVER=postgres; CS="$(get_env 'ConnectionStrings__POSAuthentication')"
  [ -z "$CS" ] && CS="$(from_app 'POSAuthentication')"
fi
[ -z "$CS" ] && { echo "ERROR: no connection string in $POS_CTR"; exit 1; }
echo ">> $POS_CTR  provider=$PROVIDER  terminal=$CODE"
echo

docker run -i --rm --network host -e CS="$CS" -e DRIVER="$DRIVER" -e CODE="$CODE" \
  -e SERIAL="$SERIAL" -e IMPRINT="$IMPRINT" -e DRY="$DRY" \
  python:3.12-slim sh -c 'if [ "$DRIVER" = oracle ]; then pip install -q oracledb >/dev/null 2>&1; else pip install -q "psycopg[binary]" >/dev/null 2>&1; fi; python -' <<'PY'
import os, sys

driver = os.environ["DRIVER"]
code = os.environ["CODE"].strip()
serial = os.environ.get("SERIAL", "").strip()
imprint = os.environ.get("IMPRINT", "").strip()
dry = os.environ.get("DRY") == "1"
kv = {k.strip().lower(): v.strip()
      for k, v in (p.split("=", 1) for p in os.environ["CS"].split(";") if "=" in p)}

if driver == "oracle":
    import oracledb
    con = oracledb.connect(user=kv["user id"], password=kv["password"], dsn=kv["data source"])
    con.fetch_lobs = False
    live, now, b = '("IsDeleted" = 0 OR "IsDeleted" IS NULL)', "SYSTIMESTAMP", lambda n: ":" + n
else:
    import psycopg
    con = psycopg.connect(host=kv.get("host"), port=kv.get("port", "5432"), dbname=kv.get("database"),
                          user=kv.get("user id") or kv.get("username"), password=kv.get("password"))
    live, now, b = '"IsDeleted" = false', "NOW()", lambda n: "%(" + n + ")s"
cur = con.cursor()

SEL = ('SELECT "ExternalTerminalId","SerialNumber","Imprint","IsSoftPos" FROM "Terminals"'
       ' WHERE "ExternalTerminalId" = %s AND %s' % (b("c"), live))


def row():
    cur.execute(SEL, {"c": code})
    return cur.fetchall()


rows = row()
if len(rows) != 1:
    sys.exit("REFUSING: expected exactly 1 live terminal %r, found %d." % (code, len(rows)))
_, old_serial, old_imprint, softpos = rows[0]

print("OLD  serial  : %s" % (old_serial or "(blank)"))
print("     imprint : %s" % (old_imprint or "(blank)"))
print("     softpos : %s" % ("yes" if softpos in (1, True, "1") else "no"))
print()
print("NEW  serial  : %s" % (serial or "(unchanged)"))
print("     imprint : %s" % (imprint or "(unchanged)"))

if serial:
    cur.execute('SELECT "ExternalTerminalId" FROM "Terminals" WHERE "SerialNumber" = %s AND %s'
                % (b("s"), live), {"s": serial})
    clash = [r[0] for r in cur.fetchall() if r[0] != code]
    if clash:
        sys.exit("\nREFUSING: serial %r is already on %s. softpos-login uses SingleOrDefault, so a"
                 " duplicate makes that call throw for both boxes." % (serial, ", ".join(map(str, clash))))

sets, p = [], {"c": code}
if serial:
    sets.append('"SerialNumber" = %s' % b("s")); p["s"] = serial
if imprint:
    sets.append('"Imprint" = %s' % b("i")); p["i"] = imprint

if dry:
    print("\nDRY=1 — nothing written.")
    con.close(); sys.exit(0)

cur.execute('UPDATE "Terminals" SET %s, "LastModificationTime" = %s WHERE "ExternalTerminalId" = %s AND %s'
            % (", ".join(sets), now, b("c"), live), p)
if cur.rowcount != 1:
    con.rollback()
    sys.exit("\nROLLED BACK: the UPDATE touched %d rows, expected 1." % cur.rowcount)
con.commit()

after = row()[0]
print("\nWRITTEN (committed)")
print("     serial  : %s" % after[1])
print("     imprint : %s" % (after[2] or "(blank)"))
con.close()
PY
