#!/usr/bin/env bash
# ---------------------------------------------------------------------------
# clear-terminal-keys.sh  —  full TPE reset for a test environment
#
#   1. DB    : clear Terminals.PublicKey for ALL terminals (or one with CODE=)
#              so the D1 rebind guard accepts the next enrolment
#              (guard = string.IsNullOrWhiteSpace → NULL, or ' ' if NOT NULL).
#   2. Redis : delete every TPE-related cache/token key — targeted patterns,
#              NEVER FLUSHALL (the DataProtection key ring lives in that Redis):
#                session_token:*            POSAuth session tokens
#                terminal_tokens:*          per-terminal token lists
#                blacklist:*                revoked tokens
#                softpos-login-failures*    SoftPOS lockouts
#                TerminalConfigurationView:* MC terminal config cache
#                PaymentAuthRequirement*    Payment cached auth resolutions
#
# Effect: every TPE on the env is logged out and must re-enrol (new key bind).
# Preview by default. Provider-aware (Oracle / PostgreSQL). Docker only.
#
# Usage:
#   ./clear-terminal-keys.sh                 # PREVIEW: list terminals + key state + redis key counts
#   ./clear-terminal-keys.sh APPLY=1         # clear ALL public keys + all TPE redis keys
#   ./clear-terminal-keys.sh APPLY=1 CODE=12990002      # one terminal (ExternalTerminalId or SerialNumber)
#   ./clear-terminal-keys.sh APPLY=1 CODE=<serial>      # ONE device, when a code covers several
#   ./clear-terminal-keys.sh APPLY=1 CODE=12990002 ALL_DEVICES=1   # every device on that code
#   ./clear-terminal-keys.sh APPLY=1 DB_ONLY=1          # skip redis
#   ./clear-terminal-keys.sh APPLY=1 REDIS_ONLY=1       # skip DB
# ---------------------------------------------------------------------------
set -euo pipefail
# args: KEY=VALUE (APPLY=1 CODE=... DB_ONLY=1 REDIS_ONLY=1) or --code <code>
while [ $# -gt 0 ]; do
  case "$1" in
    --code) export CODE="${2:-}"; shift 2;;
    *=*)    export "${1%%=*}"="${1#*=}"; shift;;
    *)      shift;;
  esac
done

APPLY="${APPLY:-1}"; CODE="${CODE:-}"; DB_ONLY="${DB_ONLY:-0}"; REDIS_ONLY="${REDIS_ONLY:-0}"
# A terminal code can cover SEVERAL devices now - one row per phone on the same merchant - so
# clearing every key behind a code has to be asked for explicitly. See the refusal in the DB step.
ALL_DEVICES="${ALL_DEVICES:-0}"

POS_CTR="${POS_CTR:-$(docker ps --format '{{.Names}}' | grep -iE 'posauth' | head -1 || true)}"
[ -z "$POS_CTR" ] && { echo "ERROR: no posauthentication container running"; exit 1; }
ENV_DUMP="$(docker exec "$POS_CTR" printenv || true)"
get_env() { echo "$ENV_DUMP" | grep -iE "^$1=" | head -1 | cut -d= -f2- || true; }

PROVIDER="$(get_env 'Database__Provider')"; PROVIDER="${PROVIDER:-PostgreSQL}"
if echo "$PROVIDER" | grep -qi oracle; then
  CS="$(get_env 'ConnectionStrings__Or_POSAuthentication')"; [ -z "$CS" ] && CS="$(get_env 'ConnectionStrings__Or_AdministrationService')"; DRIVER=oracle
else
  CS="$(get_env 'ConnectionStrings__POSAuthentication')";    [ -z "$CS" ] && CS="$(get_env 'ConnectionStrings__AdministrationService')";    DRIVER=postgres
fi
[ -z "$CS" ] && { echo "ERROR: could not read connection string from $POS_CTR env"; exit 1; }

echo ">> posauth=$POS_CTR provider=$PROVIDER apply=$APPLY scope=${CODE:-ALL} db_only=$DB_ONLY redis_only=$REDIS_ONLY"
echo "$CS" | sed 's/Password=[^;]*/Password=<redacted>/i' | sed 's/^/>> conn: /'

# ============================ 1. DATABASE ============================
if [ "$REDIS_ONLY" != "1" ]; then
docker run -i --rm --network host -e CS="$CS" -e DRIVER="$DRIVER" -e APPLY="$APPLY" -e CODE="$CODE" -e ALL_DEVICES="$ALL_DEVICES" \
  python:3.12-slim sh -c 'if [ "$DRIVER" = oracle ]; then pip install -q oracledb >/dev/null 2>&1; else pip install -q "psycopg[binary]" >/dev/null 2>&1; fi; python -' <<'PY'
import os, uuid
cs, driver, apply, code = os.environ["CS"], os.environ["DRIVER"], os.environ.get("APPLY") == "1", os.environ.get("CODE", "")
kv = {k.strip().lower(): v.strip() for k, v in (p.split("=", 1) for p in cs.split(";") if "=" in p)}

if driver == "oracle":
    import oracledb
    con = oracledb.connect(user=kv["user id"], password=kv["password"], dsn=kv["data source"]); con.fetch_lobs = False
    P = lambda i: ":%d" % i
else:
    import psycopg
    con = psycopg.connect(host=kv.get("host"), port=kv.get("port", "5432"), dbname=kv.get("database"),
                          user=kv.get("user id") or kv.get("username"), password=kv.get("password"))
    P = lambda i: "%s"
cur = con.cursor()

def gid(rid):
    return uuid.UUID(bytes_le=bytes(rid)) if isinstance(rid, (bytes, bytearray)) else uuid.UUID(str(rid))

where, args = "", []
if code:
    where, args = ' WHERE "ExternalTerminalId"=%s OR "SerialNumber"=%s' % (P(1), P(2)), [code, code]

cur.execute('SELECT "Id","ExternalTerminalId","SerialNumber","PublicKey","IsSoftPos" FROM "Terminals"' + where + ' ORDER BY "ExternalTerminalId"', args)
rows = cur.fetchall()
if not rows: raise SystemExit("!! no terminals matched (%s)" % (code or "ALL"))
with_key = [r for r in rows if (r[3] or "").strip()]
print("TERMINALS: %d total, %d with a bound public key" % (len(rows), len(with_key)))
print("   %-12s %-16s %-7s %-8s %s" % ("code", "serial", "softpos", "key_len", "id"))
for rid, ext, sn, pk, sp in rows:
    print("   %-12s %-16s %-7s %-8d %s" % (ext or "-", sn or "-", "yes" if sp else "no", len((pk or "").strip()), gid(rid)))

if not apply:
    print("-- PREVIEW only. Re-run with APPLY=1 to clear %d key(s)." % len(with_key)); raise SystemExit(0)
if not with_key:
    print("== no bound keys to clear"); raise SystemExit(0)

# A terminal code can now cover SEVERAL devices - one row per phone on the same merchant - and the
# WHERE above matches on the code OR the serial, so passing a code here reaches every sibling and
# de-enrols the whole shop in one statement. That is occasionally what you want and never what you
# want by accident, so it has to be asked for. Pass the SERIAL instead of the code to clear exactly
# one device; the same WHERE already matches it.
if len(rows) > 1 and os.environ.get("ALL_DEVICES") != "1":
    raise SystemExit(
        "!! REFUSING: %r matches %d terminals (%d with a bound key).\n"
        "   A terminal code covers every device of a merchant. Clearing them all de-enrols every\n"
        "   phone in the shop at once.\n"
        "   -> to clear ONE device, re-run with its SERIAL NUMBER instead of the code\n"
        "   -> to clear all %d deliberately, re-run with ALL_DEVICES=1"
        % (code or "ALL", len(rows), len(with_key), len(rows)))

try:
    cur.execute('UPDATE "Terminals" SET "PublicKey"=NULL' + where, args); how = "NULL"
except Exception as e:
    if "ORA-01407" not in str(e): raise          # anything but "cannot update to NULL" is a real error
    con.rollback()
    # column is NOT NULL on this schema -> write a single space (passes IsNullOrWhiteSpace in the guard).
    # binds shift by one because the value is now :1 / first %s
    where_fb = (' WHERE "ExternalTerminalId"=%s OR "SerialNumber"=%s' % (P(2), P(3))) if code else ""
    cur.execute('UPDATE "Terminals" SET "PublicKey"=' + P(1) + where_fb, [" "] + args)
    how = "' ' (column is NOT NULL on this schema; a space passes IsNullOrWhiteSpace)"
print("UPDATED  %d rows -> PublicKey = %s" % (cur.rowcount, how))
con.commit()

cur.execute('SELECT COUNT(*) FROM "Terminals"' + where + (' AND' if where else ' WHERE') + ' LENGTH(TRIM("PublicKey")) > 0', args)
left = int(cur.fetchone()[0])
print("VERIFY   %d terminal(s) still hold a key -> %s" % (left, "OK, all cleared" if left == 0 else "!! NOT CLEARED"))
if left: raise SystemExit(4)
PY
fi

# ============================ 2. REDIS ============================
[ "$APPLY" = "1" ] || { echo ">> PREVIEW: redis untouched (APPLY=1 to delete TPE keys)"; }
if [ "$DB_ONLY" != "1" ]; then
  REDIS_CTR="$(docker ps --format '{{.Names}}' | grep -iE '^redis$|redis' | head -1 || true)"
  [ -z "$REDIS_CTR" ] && { echo ">> WARN: no redis container found"; exit 0; }
  RPASS="$( { echo "$ENV_DUMP" | grep -iE '^Redis__Configuration=' ; docker exec "$POS_CTR" cat /app/appsettings.json 2>/dev/null; } \
            | grep -o 'password=[^,"]*' | head -1 | cut -d= -f2 || true)"
  PATTERNS='*session_token:* *terminal_tokens:* *blacklist:* *softpos-login-failures* *TerminalConfigurationView:* *PaymentAuthRequirement*'
  echo ">> redis ($REDIS_CTR): TPE keys"
  for p in $PATTERNS; do
    n=$(docker exec -e REDISCLI_AUTH="$RPASS" "$REDIS_CTR" redis-cli --scan --pattern "$p" | wc -l | tr -d ' ')
    if [ "$APPLY" = "1" ]; then
      docker exec -e REDISCLI_AUTH="$RPASS" "$REDIS_CTR" sh -c "redis-cli --scan --pattern '$p' | xargs -r redis-cli DEL" >/dev/null
      left=$(docker exec -e REDISCLI_AUTH="$RPASS" "$REDIS_CTR" redis-cli --scan --pattern "$p" | wc -l | tr -d ' ')
      printf '   deleted %4s  (left %s)  %s\n' "$n" "$left" "$p"
    else
      printf '   would delete %4s  %s\n' "$n" "$p"
    fi
  done
fi
[ "$APPLY" = "1" ] && echo ">> done. Every TPE must re-enrol (fresh key bind) and log in again."
exit 0
