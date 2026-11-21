#!/bin/bash
# =====================================================================
# CMIBills v1.0.5 — one-shot COMBINED deploy on the dev-cmi server.
# Paste & run from the deploy dir (e.g. /opt/cmi-bills or ./cmi-bills).
# Idempotent where it can be; safe to re-run.
#
#   [1] EventData BLOB precheck (Oracle drift guard, 2026-09-03 incident)
#   [2] ENV     — SoftPOS RequireTerminalAuth=true; sync Notification InternalApiKey
#   [3] COMPOSE — bump the 9 changed services to their real :v1.0.5-bN from the tars
#   [4] IMAGES  — load the tars, dual-tag (:v1.0.5 + :v1.0.5-bN), push
#   [5] up -d   — recreate changed containers; runtime migrators apply migrations at startup
#   [6] CMI CERT— re-inject cmi-ca.crt into payment + merchant (recreate drops it)
#   [7] VERIFY  — all 9 containers, image/label, log scan for ORA-/migration, + the DB verify SQL
#
# The 9 changed services (rest stay v1.0.4): payment b41, merchantconfiguration b44,
# posauthentication b27, thememanagement b2, notification b3, identity b2, filemanagement b1,
# authserver b5, webgateway b2. Build: release/v1.0.5 @ 63efb3f.
#
# Flags:  APPLY_EVENTDATA=1  -> actually convert drifted EventData RAW(2000)->BLOB in step 1
#         REGISTRY=..  ENVDIR=..  IMGDIR=..  CERT=..
# =====================================================================
set -u
cd "$(dirname "$0")" || exit 1
REGISTRY="${REGISTRY:-172.16.2.186:5001}"
ENVDIR="${ENVDIR:-./docker-environnement}"
IMGDIR="${IMGDIR:-./images/v1.0.5}"
CERT="${CERT:-cmi-ca.crt}"
COMPOSE=(-f docker-compose.business.yml -f docker-compose.core.yml -f docker-compose.front.yml)
line(){ echo "=================================================="; }

# ---------------------------------------------------------------- 1) EVENTDATA PRECHECK
line; echo "[1/7] PRECHECK — Oracle EventData must be BLOB (2026-09-03 outage guard)"
if [ -f ./fix-oracle-eventdata-blob.sh ]; then
  if [ "${APPLY_EVENTDATA:-0}" = "1" ]; then
    APPLY=1 bash ./fix-oracle-eventdata-blob.sh || { echo "[ABORT] EventData conversion failed"; exit 1; }
    bash ./fix-oracle-eventdata-blob.sh 2>&1 | grep -i "remaining non-BLOB EventData" || true
  else
    out="$(bash ./fix-oracle-eventdata-blob.sh 2>&1)"; echo "$out" | tail -18
    if echo "$out" | grep -qiE "nothing to do\.|non-BLOB EventData: none"; then
      echo "  EventData OK — all BLOB."
    else
      echo "[ABORT] drifted EventData columns found. Re-run once with:  APPLY_EVENTDATA=1 ./deploy-v1.0.5.sh"
      exit 1
    fi
  fi
else
  echo "  [WARN] fix-oracle-eventdata-blob.sh not here — confirm EventData is BLOB manually before proceeding."
fi

# ---------------------------------------------------------------- 2) ENV
line; echo "[2/7] ENV — apply v1.0.5 changes to what changed"
PAY="$ENVDIR/business-env/CMIBills.Payment.env"
MC="$ENVDIR/business-env/CMIBills.MerchantConfiguration.env"
for f in "$PAY" "$MC"; do
  if [ -f "$f" ]; then
    cp -n "$f" "$f.bak-v105-$(date +%Y%m%d_%H%M)" 2>/dev/null || true
    sed -i 's/^ConditionalAuthorization__Rules__SoftPOS__RequireTerminalAuth=false$/ConditionalAuthorization__Rules__SoftPOS__RequireTerminalAuth=true/' "$f"
    echo "  ${f##*/}: SoftPOS RequireTerminalAuth = $(grep -oE 'SoftPOS__RequireTerminalAuth=[a-z]+' "$f" | head -1 | cut -d= -f2)"
  else
    echo "  [WARN] not found: $f"
  fi
done
# Notification__InternalApiKey — Payment<->Notification internal auth; reuse if present, else generate;
# sync the SAME value into both (they must match).
NOTIF="$ENVDIR/business-env/CMIBills.Notification.env"
KEY_NAME="Notification__InternalApiKey"
if [ -f "$PAY" ] && [ -f "$NOTIF" ]; then
  KEY=$(grep -hoE "^${KEY_NAME}=.*" "$PAY" "$NOTIF" 2>/dev/null | head -1 | cut -d= -f2-)
  if [ -z "$KEY" ]; then
    KEY=$( (command -v openssl >/dev/null 2>&1 && openssl rand -hex 32) || python3 -c "import secrets;print(secrets.token_hex(32))" )
    echo "  generated a new $KEY_NAME"
  else
    echo "  reusing existing $KEY_NAME"
  fi
  for f in "$PAY" "$NOTIF"; do
    if grep -qE "^${KEY_NAME}=" "$f"; then sed -i "s#^${KEY_NAME}=.*#${KEY_NAME}=${KEY}#" "$f"
    else printf '\n%s=%s\n' "$KEY_NAME" "$KEY" >> "$f"; fi
  done
  echo "  $KEY_NAME synced in Payment + Notification (value hidden)"
fi
# Fatourati__SecretEncryptionKey: already present — DO NOT rotate, it decrypts secrets already in the DB.
# The three refusal switches (SoftPOS already handled above; Payment MultiMerchant/Entitlement) ship
# baked true in the image. To disable one on this node, add it to that service's .env before this runs.

# ---------------------------------------------------------------- 3) COMPOSE
line; echo "[3/7] COMPOSE — set the 9 changed services to their real :v1.0.5-bN (from the tars); rest stay v1.0.4"
bn(){ ls "$IMGDIR/$1/cmibills_${2}_v1.0.5"*.tar 2>/dev/null | sed -E 's/.*_(v1\.0\.5-b[0-9]+)\.tar/\1/' | sort -V | tail -1; }
setimg(){ if [ -n "$3" ]; then sed -i -E "s#(/${2}):v1\.0\.[0-9]+(-b[0-9]+)?#\1:${3}#g" "$1"; else echo "  [WARN] no tar for $2 — its compose tag is left as-is (will fail to pull if stale)"; fi; }
setimg docker-compose.business.yml cmibills.payment               "$(bn business payment)"
setimg docker-compose.business.yml cmibills.notification          "$(bn business notification)"
setimg docker-compose.business.yml cmibills.posauthentication     "$(bn business posauthentication)"
setimg docker-compose.business.yml cmibills.merchantconfiguration "$(bn business merchantconfiguration)"
setimg docker-compose.business.yml cmibills.thememanagement       "$(bn business thememanagement)"
setimg docker-compose.core.yml     cmibills.identityservice       "$(bn core identity)"
setimg docker-compose.core.yml     cmibills.filemanagementservice "$(bn core filemanagement)"
setimg docker-compose.front.yml    cmibills.authserver            "$(bn front authserver)"
setimg docker-compose.front.yml    cmibills.webgateway            "$(bn front webgateway)"
grep -hE "image:.*cmibills" docker-compose.business.yml docker-compose.core.yml docker-compose.front.yml \
  | grep -vE "^\s*#" | sed -E 's#.*/(cmibills[._][a-z]+):(v[0-9.b-]+)#  \1 -> \2#'

# ---------------------------------------------------------------- 4) LOAD + PUSH
line; echo "[4/7] IMAGES — load v1.0.5 TARs, dual-tag (:v1.0.5 + :v1.0.5-bN), push"
if [ -f ./load-images-v1.0.5.sh ]; then
  bash ./load-images-v1.0.5.sh -r "$REGISTRY" --push || { echo "[ABORT] image load/push failed"; exit 1; }
else
  echo "[ABORT] ./load-images-v1.0.5.sh not found — copy it here first"; exit 1
fi

# ---------------------------------------------------------------- 5) REDEPLOY
line; echo "[5/7] REDEPLOY — docker compose up -d (only changed images recreate; migrators run at startup)"
docker compose "${COMPOSE[@]}" pull 2>/dev/null || true
docker compose "${COMPOSE[@]}" up -d || { echo "[ABORT] up -d failed"; exit 1; }

# ---------------------------------------------------------------- 6) CMI CERT
line; echo "[6/7] CMI CERT — inject $CERT into payment + merchant, then restart them"
if [ -f ./inject-cmi-cert.sh ] && [ -f "$CERT" ]; then
  for c in cmibills_payment cmibills_merchantconfiguration; do
    echo "  -> inject-cmi-cert.sh $CERT $c"
    bash ./inject-cmi-cert.sh "$CERT" "$c" || echo "  [WARN] inject-cmi-cert returned non-zero for $c"
  done
  docker restart cmibills_payment cmibills_merchantconfiguration >/dev/null 2>&1 || true
else
  echo "  [WARN] ./inject-cmi-cert.sh or $CERT not found — skipping cert injection"
fi

# ---------------------------------------------------------------- 7) VERIFY
line; echo "[7/7] VERIFY — all 9 services: status, image, and startup migration/error scan"
sleep 8
SVCS="cmibills_payment cmibills_merchantconfiguration cmibills_posauthentication cmibills_thememanagement \
cmibills_notification cmibills_identityservice cmibills_filemanagementservice cmibills_authserver cmibills_webgateway"
for c in $SVCS; do
  st=$(docker inspect --format '{{.State.Status}} {{if .State.Health}}{{.State.Health.Status}}{{end}}' "$c" 2>/dev/null || echo "absent")
  bv=$(docker inspect --format '{{index .Config.Labels "org.opencontainers.image.version"}}' "$c" 2>/dev/null)
  ora=$(docker logs --since 10m "$c" 2>&1 | grep -icE 'ORA-[0-9]|Unhandled|FATAL' || true)
  mig=$(docker logs --since 10m "$c" 2>&1 | grep -icE 'Applying migration|Database migration|Migrated' || true)
  flag=""; [ "${ora:-0}" -gt 0 ] && flag="  <<< ${ora} ORA-/FATAL lines — INSPECT"
  printf "  %-34s %-16s label=%-10s miglines=%-3s errs=%-3s%s\n" "$c" "$st" "${bv:-?}" "${mig:-0}" "${ora:-0}" "$flag"
done
line
echo "Then confirm on the Oracle DB (sqlplus / your client):"
cat <<'SQL'
  -- migrations recorded
  SELECT "MigrationId" FROM "__MerchantConfiguration_Migrations"
   WHERE "MigrationId" IN ('20260916100000_ThemeNearestWinsPdvThenOperator','20260917100000_AddPerformanceIndexes');
  SELECT "MigrationId" FROM "__Payment_Migrations"           WHERE "MigrationId"='20260917100000_AddPerformanceIndexes';
  SELECT "MigrationId" FROM "__POSAuthentication_Migrations"  WHERE "MigrationId"='20260917100000_AddPerformanceIndexes';
  -- the 9 performance indexes (expect 9)
  SELECT COUNT(*) FROM user_indexes WHERE index_name IN (
    'IX_PointsOfServices_ActorId','IX_Operators_ActorId','IX_BillGroups_Code','IX_BillGroups_BillId',
    'IX_ActorPaymentMethods_ActorId','IX_ActorPaymentModes_ActorId_ActorType',
    'IX_Payments_TerminalId_CreationTime','IX_Payments_Reference','IX_Terminals_ActorId');
SQL
line; echo "v1.0.5 combined deploy done. Roll back a service: set its compose tag to v1.0.4 + up -d."
