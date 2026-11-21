#!/bin/bash
# =====================================================================
# Fix the ABP event inbox/outbox "EventData" column drift on Oracle.
#
# ROOT CAUSE: the DEVCMIBILLS (and likely QA) Oracle schema was imported
# with "EventData" as RAW(2000) instead of BLOB. The gold Postgres (.131)
# has it as bytea (unbounded). Any published/consumed event whose payload
# exceeds 2000 bytes hits ORA-12899 -> the message can't be inboxed ->
# the broker redelivers it forever -> EF logs a full stack trace each time
# -> the container json log grew to 31G and filled the disk.
# (Same family as the earlier merchconf_EventOutbox RAW->BLOB fix.)
#
# WHAT IT DOES: scans every *_EventInbox / *_EventOutbox "EventData" column
# and, for any that is NOT already BLOB, converts it to BLOB in a
# data-preserving temp-column swap (RAW -> TO_BLOB). NOT NULL is restored
# to match the original. These are transient tables, so this is low risk.
#
# Reads the Oracle connection from the MerchantConfiguration env file
# (single shared schema DEVCMIBILLS, user devcmibills owns all the tables).
#
#   ./fix-oracle-eventdata-blob.sh            # PREVIEW (no writes)
#   APPLY=1 ./fix-oracle-eventdata-blob.sh    # convert drifted columns
#   ENVFILE=path/to.env ./fix-oracle-eventdata-blob.sh
# =====================================================================
set -u
ENVFILE="${ENVFILE:-docker-environnement/business-env/CMIBills.MerchantConfiguration.env}"
[ -f "$ENVFILE" ] || { echo "env file not found: $ENVFILE"; exit 1; }
CS=$(grep -E '^ConnectionStrings__Or_MerchantConfiguration=' "$ENVFILE" | head -1 | cut -d= -f2-)
[ -n "$CS" ] || { echo "Or_MerchantConfiguration not found in $ENVFILE"; exit 1; }

APPLY="${APPLY:-0}" python3 - "$CS" <<'PY'
import os, sys, re
apply = os.environ.get("APPLY") == "1"
cs = sys.argv[1]
ov = lambda k:(re.search(rf'{k}\s*=\s*([^;]+)', cs, re.I) or [None,None])[1]
try:
    import oracledb
except ImportError:
    sys.exit("ERROR: python module 'oracledb' missing -> pip3 install oracledb")
conn = oracledb.connect(user=(ov("User Id") or ov("User ID") or "").strip(),
                        password=(ov("Password") or "").strip(),
                        dsn=(ov("Data Source") or "").strip())
c = conn.cursor()

# every EventData column on an inbox/outbox table, with its current type
c.execute("""
  SELECT table_name, data_type, data_length, nullable
  FROM user_tab_columns
  WHERE column_name='EventData'
    AND (table_name LIKE '%EventInbox' OR table_name LIKE '%EventOutbox')
  ORDER BY table_name
""")
cols = c.fetchall()
if not cols:
    sys.exit("no *_EventInbox/*_EventOutbox EventData columns found (wrong schema?)")

print(f"{'TABLE':<26} {'TYPE':<12} {'LEN':>6} {'NULL':>4} {'ROWS':>6}  ACTION")
todo = []
for t, dt, dl, nn in cols:
    c.execute(f'SELECT COUNT(*) FROM "{t}"'); n = c.fetchone()[0]
    ok = dt.upper() == "BLOB"
    if not ok:
        todo.append((t, dt.upper(), nn))
    print(f"{t:<26} {dt:<12} {str(dl):>6} {nn:>4} {n:>6}  {'ok (BLOB)' if ok else 'DRIFTED -> BLOB'}")

print(f"\n{len(todo)} column(s) need conversion to BLOB.")
if not apply:
    print("PREVIEW only. Re-run with:  APPLY=1 ./fix-oracle-eventdata-blob.sh")
    conn.close(); sys.exit(0)
if not todo:
    print("nothing to do."); conn.close(); sys.exit(0)

for t, dt, nn in todo:
    print(f"-- {t} ({dt}) ...", end=" ")
    try:
        c.execute(f'ALTER TABLE "{t}" ADD ("EventData_b" BLOB)')
        if dt == "RAW":
            c.execute(f'UPDATE "{t}" SET "EventData_b" = TO_BLOB("EventData")')
        else:  # VARCHAR2 / NVARCHAR2 fallback (text -> raw -> blob)
            c.execute(f'UPDATE "{t}" SET "EventData_b" = TO_BLOB(UTL_RAW.CAST_TO_RAW(TO_CHAR("EventData")))')
        c.execute(f'ALTER TABLE "{t}" DROP COLUMN "EventData"')
        c.execute(f'ALTER TABLE "{t}" RENAME COLUMN "EventData_b" TO "EventData"')
        if nn == "N":
            c.execute(f'ALTER TABLE "{t}" MODIFY ("EventData" NOT NULL)')
        conn.commit()
        print("OK -> BLOB")
    except Exception as e:
        conn.rollback()
        print("FAIL:", str(e).splitlines()[0])

# re-report
c.execute("""
  SELECT table_name, data_type FROM user_tab_columns
  WHERE column_name='EventData'
    AND (table_name LIKE '%EventInbox' OR table_name LIKE '%EventOutbox')
  ORDER BY table_name
""")
bad = [t for t, dt in c.fetchall() if dt.upper() != "BLOB"]
print("\nremaining non-BLOB EventData:", bad if bad else "none - all BLOB")
conn.close()
PY
