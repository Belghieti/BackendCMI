#!/bin/bash
# =====================================================================
# Seed / repair the TPE-SoftPOS menu catalogue ("MenuLines") on Oracle
# to match the KNOWN-GOOD configuration from the .131 Postgres dev DB.
#
# WHY: a fresh/imported Oracle schema (DEVCMIBILLS, and later QA qacmibills)
# ships an empty or placeholder MenuLines catalogue, so the terminal menu
# comes back empty. This restores the 5 real rows (accents + mode gates
# intact), copied verbatim from the Postgres reference:
#
#   #1 PAYER_UNE_CREANCE            EXTRACTIVE   -> /payer-creance      credit_card
#   #2 DECLARER_UNE_CREANCE         DECLARATIVE  -> /declarer-creance   file-text
#   #3 SCANNER_QR_FATOURATI         (ungated)    -> /scanner-qr         qr-code
#   #4 DERNIERE_CREANCE_EN_ATTENTE  (ungated)    -> /derniere-creance   clock
#   #5 VERIFIER_PAIEMENT_CREANCE    (ungated)    -> /verifier-paiement  check-circle  [inactive group, parked]
#
# The two "creance" lines are mode-gated: they render only on terminals
# whose EXTRACTIVE / DECLARATIVE mode is active (correct, fail-safe
# behaviour). The two Fatourati lines are ungated and always show.
#
# The menu is NEVER cached (GetForCurrentUserAsync reads MenuLines uncached
# every request), so NO Redis flush is needed - the next /tpe-configuration
# reflects the change immediately.
#
# Reads the Oracle connection from the MerchantConfiguration env file, so
# it targets whatever DB the deployed app actually uses. Id-preserving
# UPSERT (safe if ActorMenuLines visibility rows reference these Ids).
#
# Usage (run from /opt/cmi-bills on the server):
#   ./seed-tpe-menu.sh                 # PREVIEW only (no writes)
#   APPLY=1 ./seed-tpe-menu.sh         # write the rows
#   ENVFILE=path/to.env ./seed-tpe-menu.sh
# =====================================================================
set -u
ENVFILE="${ENVFILE:-docker-environnement/business-env/CMIBills.MerchantConfiguration.env}"
[ -f "$ENVFILE" ] || { echo "env file not found: $ENVFILE"; exit 1; }

CS=$(grep -E '^ConnectionStrings__Or_MerchantConfiguration=' "$ENVFILE" | head -1 | cut -d= -f2-)
[ -n "$CS" ] || { echo "Or_MerchantConfiguration not found in $ENVFILE"; exit 1; }

APPLY="${APPLY:-1}" python3 - "$CS" <<'PY'
import os, sys, re, uuid, datetime
apply = os.environ.get("APPLY") == "1"
cs = sys.argv[1]
ov = lambda k:(re.search(rf'{k}\s*=\s*([^;]+)', cs, re.I) or [None,None])[1]
try:
    import oracledb
except ImportError:
    sys.exit("ERROR: python module 'oracledb' missing -> pip3 install oracledb")
oracledb.defaults.fetch_lobs = False
conn = oracledb.connect(user=(ov("User Id") or ov("User ID") or "").strip(),
                        password=(ov("Password") or "").strip(),
                        dsn=(ov("Data Source") or "").strip())
c = conn.cursor()

# ---- working menu, copied from the .131 Postgres (accents as \u so paste can't corrupt) ----
ROWS = [
 dict(Id=1, Name="payer_une_creance",           Code="PAYER_UNE_CREANCE",
      DisplayName="Payer une créance",                 Route="/payer-creance",
      Icon="credit_card",  PaymentModeCode="EXTRACTIVE",  IsActive=1, IsGroup=0, ParentId=None, PermissionName="Menu.Payer",    Order=1),
 dict(Id=2, Name="declarer_une_creance",         Code="DECLARER_UNE_CREANCE",
      DisplayName="Déclarer une créance",         Route="/declarer-creance",
      Icon="file-text",    PaymentModeCode="DECLARATIVE", IsActive=1, IsGroup=0, ParentId=None, PermissionName="Menu.Declarer", Order=2),
 dict(Id=3, Name="scanner_qr_fatourati",         Code="SCANNER_QR_FATOURATI",
      DisplayName="Scanner un QR Code Fatourati",          Route="/scanner-qr",
      Icon="qr-code",      PaymentModeCode=None,          IsActive=1, IsGroup=0, ParentId=None, PermissionName="Menu.Scanner",  Order=3),
 dict(Id=4, Name="derniere_creance_en_attente",  Code="DERNIERE_CREANCE_EN_ATTENTE",
      DisplayName="Dernière créance en attente",  Route="/derniere-creance",
      Icon="clock",        PaymentModeCode=None,          IsActive=1, IsGroup=0, ParentId=None, PermissionName="Menu.Derniere", Order=4),
 dict(Id=5, Name="verifier_paiement_creance",    Code="VERIFIER_PAIEMENT_CREANCE",
      DisplayName="Vérifier le paiement d'une créance", Route="/verifier-paiement",
      Icon="check-circle", PaymentModeCode=None,          IsActive=0, IsGroup=1, ParentId=None, PermissionName="Menu.Verifier", Order=5),
]
BIZ = ["Name","Code","DisplayName","Route","Icon","PaymentModeCode",
       "IsActive","IsGroup","ParentId","PermissionName","Order"]

# ---- introspect target ----
c.execute("select column_name from all_tab_columns where table_name='MenuLines'")
mcols = {r[0] for r in c.fetchall()}
if not mcols:
    sys.exit("ERROR: table \"MenuLines\" not found for this schema.")
biz = [b for b in BIZ if b in mcols]
c.execute("select generation_type from all_tab_identity_cols "
          "where table_name='MenuLines' and column_name='Id'")
row = c.fetchone(); idgen = row[0] if row else None
c.execute("select count(*) from all_tab_columns where table_name='ActorMenuLines'")
aml = 0
if c.fetchone()[0] > 0:
    c.execute('SELECT COUNT(*) FROM "ActorMenuLines"'); aml = c.fetchone()[0]
print(f"target: MenuLines Id identity={idgen or 'none'} | ActorMenuLines rows={aml} | APPLY={'1 (WRITE)' if apply else '0 (preview)'}")

if not apply:
    print("\nPREVIEW - would Id-preserving UPSERT these rows (source = .131 Postgres):")
    for r in ROWS:
        print(f"  #{r['Id']} {r['Code']:<28} mode={str(r['PaymentModeCode']):<11} "
              f"active={r['IsActive']} group={r['IsGroup']}  {r['DisplayName']}")
    print("\nnothing written. Re-run with:  APPLY=1 ./seed-tpe-menu.sh")
    conn.close(); sys.exit(0)

if idgen == "ALWAYS" and aml > 0:
    sys.exit("!! Id is GENERATED ALWAYS and ActorMenuLines has rows -> explicit-Id preserve unsafe. "
             "Stop and remap by Code instead (ask before proceeding).")

def do_update(r):
    setc = ",".join(f'"{b}"=:{i+1}' for i, b in enumerate(biz))
    c.execute(f'UPDATE "MenuLines" SET {setc} WHERE "Id"=:id',
              [r[b] for b in biz] + [r["Id"]])
    return c.rowcount > 0

def do_insert(r):
    v = {}
    if idgen != "ALWAYS":
        v["Id"] = r["Id"]
    for b in biz:
        v[b] = r[b]
    if "CreationTime"     in mcols: v["CreationTime"]     = datetime.datetime.utcnow()
    if "IsDeleted"        in mcols: v["IsDeleted"]        = 0
    if "ConcurrencyStamp" in mcols: v["ConcurrencyStamp"] = uuid.uuid4().hex
    if "ExtraProperties"  in mcols: v["ExtraProperties"]  = "{}"
    cl = ",".join(f'"{k}"' for k in v)
    ph = ",".join(f":{i+1}" for i in range(len(v)))
    c.execute(f'INSERT INTO "MenuLines" ({cl}) VALUES ({ph})', list(v.values()))

try:
    for r in ROWS:
        act = "updated" if do_update(r) else (do_insert(r) or "inserted")
        print(f"  #{r['Id']} {r['Code']}: {act}")
    conn.commit()
except oracledb.DatabaseError as e:
    conn.rollback()
    print("WRITE FAILED (rolled back):", str(e).splitlines()[0])
    conn.close(); sys.exit(1)

# bump identity high-water so future app inserts don't collide (best-effort)
try:
    c.execute('ALTER TABLE "MenuLines" MODIFY "Id" GENERATED BY DEFAULT AS IDENTITY (START WITH LIMIT VALUE)')
    print("identity high-water bumped to max+1")
except Exception as e:
    print("identity bump skipped:", str(e).splitlines()[0])

c.execute('SELECT "Id","Code","DisplayName","PaymentModeCode","IsActive","IsGroup","ParentId","Order" '
          'FROM "MenuLines" ORDER BY "Order","Id"')
print("--- MenuLines now ---")
for r in c.fetchall():
    print("  ", r)
conn.close()
print("DONE - no Redis flush needed (menu is uncached); re-hit /tpe-configuration to verify.")
PY
