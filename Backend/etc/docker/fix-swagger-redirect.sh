#!/usr/bin/env bash
# ---------------------------------------------------------------------------
# fix-swagger-redirect.sh
# Add a redirect_uri to an OpenIddict client (default: SwaggerTestUI) directly
# in the running environment's DB, then flush the AuthServer's OpenIddict cache.
#
# Why this is safe: the IdentityService seeder (OpenIddictDataSeeder.
# CreateOrUpdateApplicationAsync) is ADDITIVE — it only ADDs missing redirect
# URIs and never clears existing ones. So a URI added here is NOT wiped by a
# later reseed. The real root cause is that OpenIddict:Applications:WebGateway:
# RootUrl on this env is unset/wrong, so the seeder never produced the gateway
# swagger redirect. The durable fix is to set that env var and reseed; this
# script is the immediate unblock.
#
# Works on both Oracle (dev-cmi / QA) and PostgreSQL (.132 dev). Detects the
# provider and connection string from the identity/authserver container env.
# Needs Docker only — the DB driver runs in a throwaway python container, and
# the python is mounted from a temp file (no fragile nested quoting).
#
# ORACLE CAP: on Oracle the RedirectUris column is NVARCHAR2(2000) (EF Oracle's
# default for an unbounded string), so the whole JSON array must stay <= 2000
# chars. The seeder sprays a swagger redirect for EVERY service root+local url
# (~35 entries ≈ 1990 chars), so it is already full. Use REMOVE_PATTERN to drop
# dead entries (e.g. the localhost ones — nobody hits Swagger on the box's own
# localhost) before adding. The script refuses to write past the cap.
#
# Usage (any of these):
#   bash fix-swagger-redirect.sh
#   ./fix-swagger-redirect.sh DRY_RUN=1                              # preview only
#   ./fix-swagger-redirect.sh REMOVE_PATTERN='^http://localhost'      # drop localhost entries + add
#   DRY_RUN=1 REMOVE_PATTERN='^http://localhost' ./fix-swagger-redirect.sh
#   CLIENT_ID=SwaggerTestUI REDIRECT_URI=https://.../swagger/oauth2-redirect.html ./fix-swagger-redirect.sh
#   REDIRECT_URI= REMOVE_PATTERN='^http://localhost' ./fix-swagger-redirect.sh   # remove only, add nothing
# ---------------------------------------------------------------------------
set -euo pipefail

# accept KEY=VALUE positional args too (so `./script DRY_RUN=1` works)
for a in "$@"; do case "$a" in *=*) export "${a%%=*}"="${a#*=}";; esac; done

CLIENT_ID="${CLIENT_ID:-SwaggerTestUI}"
# REDIRECT_URI unset -> default; set to empty string -> add nothing (remove-only run)
REDIRECT_URI="${REDIRECT_URI-https://dev-cmibills-gateway.cmi.co.ma/swagger/oauth2-redirect.html}"
REMOVE_PATTERN="${REMOVE_PATTERN:-}"
DRY_RUN="${DRY_RUN:-0}"

# --- locate the container whose connection string we use. Override with SRC_CTR=<name>.
#     Prefer AUTHSERVER: it is the process that validates redirect_uri, so its connection
#     string is by definition the DB that matters. Falls back to identity.
SRC_CTR="${SRC_CTR:-}"
[ -z "$SRC_CTR" ] && SRC_CTR="$(docker ps --format '{{.Names}}' | grep -iE 'authserver' | head -1 || true)"
[ -z "$SRC_CTR" ] && SRC_CTR="$(docker ps --format '{{.Names}}' | grep -iE 'identity' | head -1 || true)"
AUTH_CTR="$(docker ps --format '{{.Names}}' | grep -iE 'authserver' | head -1 || true)"
[ -z "$SRC_CTR" ] && { echo "ERROR: no identity/authserver container running"; exit 1; }
echo ">> reading DB config from container: $SRC_CTR"

ENV_DUMP="$(docker exec "$SRC_CTR" printenv || true)"
get_env() { echo "$ENV_DUMP" | grep -iE "^$1=" | head -1 | cut -d= -f2- || true; }

PROVIDER="$(get_env 'Database__Provider')"; PROVIDER="${PROVIDER:-PostgreSQL}"
if echo "$PROVIDER" | grep -qi oracle; then
  CS="$(get_env 'ConnectionStrings__Or_IdentityService')"
  [ -z "$CS" ] && CS="$(get_env 'ConnectionStrings__Or_AdministrationService')"
  DRIVER=oracle
else
  CS="$(get_env 'ConnectionStrings__IdentityService')"
  [ -z "$CS" ] && CS="$(get_env 'ConnectionStrings__AdministrationService')"
  DRIVER=postgres
fi
[ -z "$CS" ] && { echo "ERROR: could not read connection string from $SRC_CTR env"; exit 1; }
echo ">> provider=$PROVIDER driver=$DRIVER  client=$CLIENT_ID  dry_run=$DRY_RUN"
echo ">> redirect to add: $REDIRECT_URI"

# --- write the python to a temp file (quoted heredoc = fully literal, no escaping traps)
PYFILE="$(mktemp /tmp/fix_redirect.XXXXXX.py)"
trap 'rm -f "$PYFILE"' EXIT
cat > "$PYFILE" <<'PYEOF'
import os, json, re

cs         = os.environ["CS"]
driver     = os.environ["DRIVER"]
client     = os.environ["CLIENT_ID"]
new_uri    = os.environ.get("REDIRECT_URI", "")      # empty -> remove-only run
remove_pat = os.environ.get("REMOVE_PATTERN", "")
dry        = os.environ.get("DRY_RUN") == "1"
ORA_MAX    = 2000   # RedirectUris is NVARCHAR2(2000) in the Oracle migration (EF default)

# parse ADO.NET-style "k=v;k=v" (TNS descriptors carry no ';' so split is safe)
kv = {}
for part in cs.split(";"):
    if "=" in part:
        k, v = part.split("=", 1)
        kv[k.strip().lower()] = v.strip()

def load(s):
    return json.loads(s) if s else []

SEL_ORA = 'SELECT "Id","RedirectUris" FROM "OpenIddictApplications" WHERE "ClientId"=:1'
UPD_ORA = 'UPDATE "OpenIddictApplications" SET "RedirectUris"=:1 WHERE "Id"=:2'
SEL_PG  = 'SELECT "Id","RedirectUris" FROM "OpenIddictApplications" WHERE "ClientId"=%s'
UPD_PG  = 'UPDATE "OpenIddictApplications" SET "RedirectUris"=%s WHERE "Id"=%s'

# ---- connect + read
if driver == "oracle":
    import oracledb
    con = oracledb.connect(user=kv["user id"], password=kv["password"], dsn=kv["data source"])
    con.fetch_lobs = False
    SEL, UPD = SEL_ORA, UPD_ORA
else:
    import psycopg
    con = psycopg.connect(
        host=kv.get("host"), port=kv.get("port", "5432"), dbname=kv.get("database"),
        user=kv.get("user id") or kv.get("username"), password=kv.get("password"))
    SEL, UPD = SEL_PG, UPD_PG

cur = con.cursor()
cur.execute(SEL, [client])
row = cur.fetchone()
if not row:
    print("!! client not found:", client); raise SystemExit(2)
appid, uris = row
before = load(uris)
print("BEFORE  (%d uris, %d chars):" % (len(before), len(json.dumps(before))))
for u in before: print("   ", u)

# ---- compute the new list: remove matches first, then add
after, removed = list(before), []
if remove_pat:
    rx = re.compile(remove_pat)
    keep = []
    for u in after:
        (removed if rx.search(u) else keep).append(u)
    after = keep
added = False
if new_uri and new_uri not in after:
    after.append(new_uri); added = True

if not removed and not added:
    print("== nothing to do (uri already present / nothing matched REMOVE_PATTERN)"); raise SystemExit(0)

payload = json.dumps(after)
if removed:
    print("REMOVED (%d):" % len(removed))
    for u in removed: print("  -", u)
if added:
    print("ADDED   : +", new_uri)
print("AFTER   (%d uris, %d chars)" % (len(after), len(payload)))

# ---- Oracle cap guard: refuse to write past NVARCHAR2(2000) instead of an ORA-12899 stack trace
if driver == "oracle" and len(payload) > ORA_MAX:
    print("!! %d chars > Oracle cap %d (RedirectUris is NVARCHAR2(2000) on Oracle)." % (len(payload), ORA_MAX))
    print("   Free room first, e.g. REMOVE_PATTERN='^http://localhost'  (need to drop >= %d chars)" % (len(payload) - ORA_MAX))
    raise SystemExit(3)

if dry:
    print("-- DRY_RUN: nothing written"); raise SystemExit(0)

cur.execute(UPD, [payload, appid])
con.commit()
print("== written OK")

# ---- prove it persisted: re-read from the DB after commit
cur.execute(SEL, [client])
chk = load(cur.fetchone()[1])
if new_uri:
    ok = new_uri in chk
    print("VERIFY  : re-read after commit ->", "URI PRESENT in DB" if ok else "!! URI MISSING AFTER COMMIT")
    if not ok: raise SystemExit(4)
print("VERIFY  : %d uris / %d chars now stored" % (len(chk), len(json.dumps(chk))))
PYEOF

echo ">> running DB update in a throwaway python:3.12-slim container ..."
docker run --rm --network host \
  -e CS="$CS" -e DRIVER="$DRIVER" -e CLIENT_ID="$CLIENT_ID" \
  -e REDIRECT_URI="$REDIRECT_URI" -e REMOVE_PATTERN="$REMOVE_PATTERN" -e DRY_RUN="$DRY_RUN" \
  -v "$PYFILE":/fix.py:ro \
  python:3.12-slim sh -c 'if [ "$DRIVER" = oracle ]; then pip install -q oracledb; else pip install -q "psycopg[binary]"; fi; python /fix.py'

if [ "$DRY_RUN" = "1" ]; then
  echo ">> DRY_RUN: skipped AuthServer restart"
elif [ -n "$AUTH_CTR" ]; then
  echo ">> flushing OpenIddict entity cache: docker restart $AUTH_CTR"
  docker restart "$AUTH_CTR"
else
  echo ">> WARN: no authserver container found to restart — clear its OpenIddict cache manually if the 400 persists"
fi
echo ">> done. Retry the Swagger 'Authorize' flow."
