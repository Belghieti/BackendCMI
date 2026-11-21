#!/usr/bin/env bash
# ---------------------------------------------------------------------------
# set-auth-requirement.sh
# Set ActorPaymentModes.AuthRequirement for ALL rows (or only the NULL ones) in
# the running environment's DB, then drop Payment's cached resolutions in Redis.
#
# Values (PaymentAuthRequirement flags): 0=None  1=User  2=Terminal  3=Both
#                                        NULL = "not configured" (revert)
#
# EFFECTIVE meaning (what the enforcers actually do): the Terminal bit is never
# read from the data — a terminal session is ALWAYS required in both services
# (Payment: clientType baseline, all rules true; MC: unconditional). Only the
# User bit matters, so the enum is effectively binary:
#     0 == 2  -> terminal only          (no operator on top)
#     1 == 3  -> terminal + operator
#     NULL    -> terminal + operator    (after the MC fix; Payment already)
# Default VALUE=0 therefore means "terminal-authenticated, no operator", NOT
# "no auth".
#
# Why the Redis step matters: Payment's AuthRequirementResolver caches every
# resolved (actorId, mode) in the DISTRIBUTED cache (Redis, cache name
# "PaymentAuthRequirement") — INCLUDING the "not configured" outcome. A plain
# `docker restart cmibills_payment` does NOT clear it. This script deletes only
# the *PaymentAuthRequirement* keys — never FLUSHALL (DataProtection ring lives
# in that Redis). MerchantConfiguration reads the view live, nothing to clear.
#
# Preview by default (APPLY unset). Provider-aware (Oracle / PostgreSQL); reads
# the connection string from the payment container. Docker only.
#
# Usage:
#   ./set-auth-requirement.sh                       # PREVIEW: distribution per mode, no change
#   ./set-auth-requirement.sh APPLY=1               # set ALL rows -> 0 (None) + clear cache
#   ./set-auth-requirement.sh APPLY=1 VALUE=2       # set ALL rows -> 2 (Terminal)
#   ./set-auth-requirement.sh APPLY=1 ONLY_NULL=1   # touch only rows that are NULL
#   ./set-auth-requirement.sh APPLY=1 VALUE=NULL    # revert everything to "not configured"
# ---------------------------------------------------------------------------
set -euo pipefail
for a in "$@"; do case "$a" in *=*) export "${a%%=*}"="${a#*=}";; esac; done

APPLY="${APPLY:-1}"
VALUE="${VALUE:-0}"
ONLY_NULL="${ONLY_NULL:-0}"

case "${VALUE^^}" in 0|1|2|3|NULL) ;; *) echo "ERROR: VALUE must be 0,1,2,3 or NULL (got '$VALUE')"; exit 1;; esac

PAY_CTR="${PAY_CTR:-$(docker ps --format '{{.Names}}' | grep -iE 'payment' | grep -viE 'method|mode' | head -1 || true)}"
[ -z "$PAY_CTR" ] && { echo "ERROR: no payment container running"; exit 1; }
echo ">> reading DB config from container: $PAY_CTR"

ENV_DUMP="$(docker exec "$PAY_CTR" printenv || true)"
get_env() { echo "$ENV_DUMP" | grep -iE "^$1=" | head -1 | cut -d= -f2- || true; }

PROVIDER="$(get_env 'Database__Provider')"; PROVIDER="${PROVIDER:-PostgreSQL}"
if echo "$PROVIDER" | grep -qi oracle; then
  CS="$(get_env 'ConnectionStrings__Or_Payment')"
  [ -z "$CS" ] && CS="$(get_env 'ConnectionStrings__Or_AdministrationService')"
  DRIVER=oracle
else
  CS="$(get_env 'ConnectionStrings__Payment')"
  [ -z "$CS" ] && CS="$(get_env 'ConnectionStrings__AdministrationService')"
  DRIVER=postgres
fi
[ -z "$CS" ] && { echo "ERROR: could not read connection string from $PAY_CTR env"; exit 1; }
echo ">> provider=$PROVIDER driver=$DRIVER  apply=$APPLY  value=$VALUE  only_null=$ONLY_NULL"
echo "$CS" | sed 's/Password=[^;]*/Password=<redacted>/i' | sed 's/^/>> conn: /'

# --- python via stdin (quoted heredoc = literal; no nested quoting)
docker run -i --rm --network host \
  -e CS="$CS" -e DRIVER="$DRIVER" -e APPLY="$APPLY" -e VALUE="$VALUE" -e ONLY_NULL="$ONLY_NULL" \
  python:3.12-slim sh -c 'if [ "$DRIVER" = oracle ]; then pip install -q oracledb >/dev/null 2>&1; else pip install -q "psycopg[binary]" >/dev/null 2>&1; fi; python -' <<'PY'
import os
cs, driver = os.environ["CS"], os.environ["DRIVER"]
apply     = os.environ.get("APPLY") == "1"
value     = os.environ.get("VALUE", "0").upper()
only_null = os.environ.get("ONLY_NULL") == "1"
to_null   = value == "NULL"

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

DIST_JOIN = ('SELECT pm."Code", apm."AuthRequirement", COUNT(*) FROM "ActorPaymentModes" apm '
             'LEFT JOIN "PaymentModes" pm ON pm."Id" = apm."PaymentModeId" '
             'GROUP BY pm."Code", apm."AuthRequirement" ORDER BY 1, 2')
DIST_FLAT = 'SELECT NULL, "AuthRequirement", COUNT(*) FROM "ActorPaymentModes" GROUP BY "AuthRequirement" ORDER BY 2'
NAMES = {None: "NULL(not configured)", 0: "0 None", 1: "1 User", 2: "2 Terminal", 3: "3 Both"}

def distribution(label):
    try:
        cur.execute(DIST_JOIN); rows = cur.fetchall()
    except Exception:
        con.rollback() if driver != "oracle" else None
        cur.execute(DIST_FLAT); rows = cur.fetchall()
    total = sum(int(r[2]) for r in rows)
    print("%s  (%d rows)" % (label, total))
    for code, v, n in rows:
        v = None if v is None else int(v)
        print("   %-14s %-22s %5d" % (code or "-", NAMES.get(v, str(v)), int(n)))
    return total

distribution("BEFORE")

where = ' WHERE "AuthRequirement" IS NULL' if only_null else ""
if not apply:
    print("-- PREVIEW only. Re-run with APPLY=1 to set %s%s." % ("NULL" if to_null else value, " on NULL rows only" if only_null else " on ALL rows"))
    raise SystemExit(0)

if to_null:
    cur.execute('UPDATE "ActorPaymentModes" SET "AuthRequirement" = NULL' + where)
else:
    cur.execute('UPDATE "ActorPaymentModes" SET "AuthRequirement" = ' + P(1) + where, [int(value)])
print("UPDATED  %d rows -> %s" % (cur.rowcount, "NULL" if to_null else value))
con.commit()
distribution("AFTER ")
print("== written OK")
PY

[ "$APPLY" = "1" ] || exit 0

# --- clear Payment's cached resolutions in Redis (targeted, never FLUSHALL)
REDIS_CTR="$(docker ps --format '{{.Names}}' | grep -iE '^redis$|redis' | head -1 || true)"
if [ -z "$REDIS_CTR" ]; then echo ">> WARN: no redis container found — Payment may serve cached (stale) requirements until TTL"; exit 0; fi
RPASS="$( { echo "$ENV_DUMP" | grep -iE '^Redis__Configuration=' ; docker exec "$PAY_CTR" cat /app/appsettings.json 2>/dev/null; } \
          | grep -o 'password=[^,"]*' | head -1 | cut -d= -f2 || true)"
echo ">> clearing Payment resolver cache in redis ($REDIS_CTR): keys *PaymentAuthRequirement*"
N_BEFORE=$(docker exec -e REDISCLI_AUTH="$RPASS" "$REDIS_CTR" redis-cli --scan --pattern '*PaymentAuthRequirement*' | wc -l | tr -d ' ')
docker exec -e REDISCLI_AUTH="$RPASS" "$REDIS_CTR" sh -c "redis-cli --scan --pattern '*PaymentAuthRequirement*' | xargs -r redis-cli DEL" >/dev/null
N_AFTER=$(docker exec -e REDISCLI_AUTH="$RPASS" "$REDIS_CTR" redis-cli --scan --pattern '*PaymentAuthRequirement*' | wc -l | tr -d ' ')
echo ">> redis: $N_BEFORE cached resolutions found, $N_AFTER remaining"
echo ">> done. Next extractive / declare call resolves fresh from the DB."
