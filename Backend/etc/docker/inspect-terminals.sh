#!/usr/bin/env bash
# READ-ONLY. Lists the Terminals rows that decide whether a SoftPOS device can log in, and flags the
# provisioning mistakes that make a correct-looking terminal unusable.
#
# WHY THESE COLUMNS
#   softpos-login matches on SerialNumber ALONE, exactly, and then refuses anything whose IsSoftPos is not
#   set (POSAuth:SoftPos:NotSoftPosTerminal). So a device is reachable only if all three line up:
#     IsSoftPos = 1                     the box was ticked when the terminal was created
#     SerialNumber = the device code    ANDROID_ID in production, 16 hex characters
#     ExternalTerminalId                the 8-digit code the TPE sends as terminalCode
#   Ticking the box does not fill the serial, and nothing stops the two identifiers being swapped or
#   duplicated - which is exactly what this checks.
#
# Provider-aware (Oracle / PostgreSQL). Reads the connection string from the running POSAuthentication
# container: the CMI boxes override it with env vars, the dev stack runs on the baked appsettings, and env
# wins - so this always talks to the database that service is really using. Docker only. Writes nothing.
#
# Usage:
#   ./inspect-terminals.sh                 # SoftPOS rows + the provisioning checks
#   ./inspect-terminals.sh ALL=1           # every terminal
#   ./inspect-terminals.sh CODE=18000003   # one terminal, by ExternalTerminalId or SerialNumber
set -uo pipefail
for a in "$@"; do case "$a" in *=*) export "${a%%=*}"="${a#*=}";; esac; done
ALL="${ALL:-1}"; CODE="${CODE:-}"

POS_CTR="${POS_CTR:-$(docker ps --format '{{.Names}}' | grep -iE 'posauth' | head -1 || true)}"
if [ -z "$POS_CTR" ]; then echo "ERROR: no posauthentication container running"; exit 1; fi
echo ">> reading DB config from container: $POS_CTR"

ENV_DUMP="$(docker exec "$POS_CTR" printenv 2>/dev/null || true)"
# The path goes inside sh -c on purpose: a Git-Bash/MSYS shell rewrites a bare /app/... argument into a
# Windows path before docker ever sees it, and the read silently returns nothing.
APPSETTINGS="$(docker exec "$POS_CTR" sh -c 'cat /app/appsettings.json' 2>/dev/null || true)"

get_env() { echo "$ENV_DUMP" | grep -iE "^$1=" | head -1 | cut -d= -f2- ; }
from_appsettings() { echo "$APPSETTINGS" | grep -oE "\"$1\"[[:space:]]*:[[:space:]]*\"[^\"]*\"" | head -1 | cut -d'"' -f4 ; }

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
  echo "ERROR: no connection string in $POS_CTR - neither env (ConnectionStrings__*) nor /app/appsettings.json"
  exit 1
fi
echo ">> provider=$PROVIDER driver=$DRIVER"
echo "$CS" | sed 's/[Pp]assword=[^;]*/Password=<redacted>/' | sed 's/^/>> conn: /'

docker run -i --rm --network host -e CS="$CS" -e DRIVER="$DRIVER" -e ALL="$ALL" -e CODE="$CODE" \
  python:3.12-slim sh -c 'if [ "$DRIVER" = oracle ]; then pip install -q oracledb >/dev/null 2>&1; else pip install -q "psycopg[binary]" >/dev/null 2>&1; fi; python -' <<'PY'
import os, re
cs, driver = os.environ["CS"], os.environ["DRIVER"]
show_all, code = os.environ.get("ALL") == "1", os.environ.get("CODE", "").strip()
kv = {k.strip().lower(): v.strip() for k, v in (p.split("=", 1) for p in cs.split(";") if "=" in p)}

if driver == "oracle":
    import oracledb
    con = oracledb.connect(user=kv["user id"], password=kv["password"], dsn=kv["data source"])
    con.fetch_lobs = False
    deleted = '("IsDeleted" = 0 OR "IsDeleted" IS NULL)'
else:
    import psycopg
    con = psycopg.connect(host=kv.get("host"), port=kv.get("port", "5432"), dbname=kv.get("database"),
                          user=kv.get("user id") or kv.get("username"), password=kv.get("password"))
    deleted = '"IsDeleted" = false'
cur = con.cursor()

# Ask the schema what it actually has before selecting. The environments drift (a column that exists on one
# is absent on another), and a hard-coded column list turns that into a crash instead of a report.
if driver == "oracle":
    cur.execute("SELECT column_name FROM all_tab_columns WHERE table_name = 'Terminals'")
else:
    cur.execute("SELECT column_name FROM information_schema.columns WHERE table_name = 'Terminals'")
present = {r[0] for r in cur.fetchall()}

WANT = ["ExternalTerminalId", "SerialNumber", "IsSoftPos", "IsActive", "Status",
        "PdvId", "ParentTerminalId", "PublicKey", "CreationTime"]
cols = [c for c in WANT if c in present]
missing = [c for c in WANT if c not in present]
if missing:
    print("note: columns not in this schema, shown blank: " + ", ".join(missing))

cur.execute('SELECT ' + ", ".join('"%s"' % c for c in cols) + ' FROM "Terminals" WHERE ' + deleted)
rows = [dict(zip([d[0] for d in cur.description], r)) for r in cur.fetchall()]
for r in rows:
    for c in missing:
        r[c] = None
rows.sort(key=lambda r: (str(r["CreationTime"]), str(r["ExternalTerminalId"])), reverse=True)

# A column this schema does not have reads "-", never "no": absent is not false, and printing it as false
# is how a report invents a problem (every terminal "inactive") or hides one.
def yn(v): return "-" if v is None else ("yes" if v in (1, True, "1") else "no")
def s(v):  return "" if v is None else str(v).strip()
def short(v, n):
    t = s(v)
    return (t[: n - 1] + "~") if len(t) > n else t

sel = rows
if code:
    sel = [r for r in rows if code in (s(r["ExternalTerminalId"]), s(r["SerialNumber"]))]
elif not show_all:
    sel = [r for r in rows if r["IsSoftPos"] in (1, True, "1")]

note = "" if (code or show_all) else "  (SoftPOS only - pass ALL=1 for every terminal)"
print("\n%d live terminals; showing %d%s\n" % (len(rows), len(sel), note))
hdr = "%-20s%-26s%-9s%-8s%-6s%-9s%-20s" % ("ExternalTerminalId", "SerialNumber", "SoftPOS", "Active", "key?", "hosted?", "created")
print(hdr)
print("-" * len(hdr))
for r in sel:
    print("%-20s%-26s%-9s%-8s%-6s%-9s%-20s" % (
        short(r["ExternalTerminalId"], 19), short(r["SerialNumber"], 25),
        yn(r["IsSoftPos"]), yn(r["IsActive"]),
        "yes" if r["PublicKey"] else "no",
        "yes" if r["ParentTerminalId"] else "no",
        str(r["CreationTime"])[:19]))

print("\n=== provisioning checks (all terminals) ===")
soft = [r for r in rows if r["IsSoftPos"] in (1, True, "1")]
print("  SoftPOS terminals: %d of %d" % (len(soft), len(rows)))

def report(label, bad, why):
    if bad:
        print("  [!] %s: %d   - %s" % (label, len(bad), why))
        for r in bad[:10]:
            print("        ExternalTerminalId=%r  SerialNumber=%r  SoftPOS=%s"
                  % (s(r["ExternalTerminalId"]), s(r["SerialNumber"]), yn(r["IsSoftPos"])))
    else:
        print("  [ok] %s: none" % label)

ANDROID_ID = re.compile(r"[0-9a-fA-F]{16}")

report("SoftPOS with a blank serial",
       [r for r in soft if not s(r["SerialNumber"])],
       "softpos-login matches on SerialNumber alone, so this device can never log in")
report("SoftPOS whose serial EQUALS its terminal code",
       [r for r in soft if s(r["SerialNumber"]) and s(r["SerialNumber"]) == s(r["ExternalTerminalId"])],
       "the terminal code was pasted into the serial; the real device code is missing")
report("SoftPOS whose serial is not a 16-hex device code",
       [r for r in soft if s(r["SerialNumber"]) and not ANDROID_ID.fullmatch(s(r["SerialNumber"]))],
       "production device codes are 16 hex chars (ANDROID_ID); test rows legitimately differ")
report("NOT flagged SoftPOS but carrying a device-code-shaped serial",
       [r for r in rows if r["IsSoftPos"] not in (1, True, "1") and ANDROID_ID.fullmatch(s(r["SerialNumber"]) or "x")],
       "looks like a SoftPOS device whose box was never ticked - login refuses it with NotSoftPosTerminal")

by_serial = {}
for r in rows:
    if s(r["SerialNumber"]):
        by_serial.setdefault(s(r["SerialNumber"]), []).append(s(r["ExternalTerminalId"]))
dups = {k: v for k, v in by_serial.items() if len(v) > 1}
if dups:
    print("  [!] duplicate serials: %d   - softpos-login takes one of them, and which one is not defined" % len(dups))
    for k, v in list(dups.items())[:10]:
        print("        %r -> terminals %s" % (k, v))
else:
    print("  [ok] duplicate serials: none")

by_ext = {}
for r in rows:
    if s(r["ExternalTerminalId"]):
        by_ext.setdefault(s(r["ExternalTerminalId"]), []).append(s(r["SerialNumber"]))
dups_ext = {k: v for k, v in by_ext.items() if len(v) > 1}
if dups_ext:
    print("  [!] duplicate ExternalTerminalId: %d" % len(dups_ext))
    for k, v in list(dups_ext.items())[:10]:
        print("        %r -> serials %s" % (k, v))
else:
    print("  [ok] duplicate ExternalTerminalId: none")

con.close()
PY
