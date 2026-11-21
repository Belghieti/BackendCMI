#!/usr/bin/env python3
"""Free the duplicate terminal serials that block 20260914120000 on an Oracle target.

WHY THIS EXISTS. 20260914120000_AllowSharedTerminalCodePerDevice creates a UNIQUE index on
SerialNumber over live rows. That column has never been constrained, so on a target holding two live
rows for one device the migration aborts with ORA-01452. The migration is right to refuse: two rows
claiming one physical phone is a provisioning fault, and silently keeping both would let SoftPOS
login - which resolves a device by SerialNumber ALONE through ABP's FindAsync (== SingleOrDefault) -
throw for that device forever. Fix the data, not the migration.

WHAT IT DOES. For each duplicated live serial it KEEPS THE OLDEST row and soft-deletes the rest
(IsDeleted = 1). Soft, not hard: the rows stay readable, and the change is reversible by flipping the
flag back. Oldest is kept because it is the one anything else is most likely to already reference.

WHAT IT REFUSES TO TOUCH. A row is only ever soft-deleted when it has NO payments and NO auth
challenges pointing at it. A duplicate that carries history is a different problem - a real device
enrolled twice - and it is reported and left alone for a human, because merging history is not
something a migration-unblocking script should decide.

    preview (default):  python dedupe-terminal-serials-oracle.py
    apply:              APPLY=1 python dedupe-terminal-serials-oracle.py
"""
import io
import json
import os
import re
import sys

import oracledb

APPLY = os.environ.get("APPLY") == "1"
SETTINGS = os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "..", "..",
    "services", "posauthentication", "CMIBills.POSAuthentication", "appsettings.json")


def connect():
    """Oracle DSN from POSAUTH_ORACLE_CS if set, else from the service's own settings. The password is
    used, never printed. POSAUTH_ORACLE_CS lets this run on a deploy host that has no source tree:
        POSAUTH_ORACLE_CS='Data Source=172.16.13.170:1521/BDEV19C;User Id=DEVCMIBILLS;Password=<PWD>'
    """
    cs = os.environ.get("POSAUTH_ORACLE_CS")
    if not cs:
        raw = re.sub(r"^\s*//.*$", "", io.open(SETTINGS, encoding="utf-8-sig").read(), flags=re.M)
        cs = json.loads(raw)["ConnectionStrings"]["Or_POSAuthentication"]
    q = dict(x.split("=", 1) for x in cs.split(";") if "=" in x)
    print(">> target: %s as %s" % (q["Data Source"], q["User Id"]))
    return oracledb.connect(user=q["User Id"], password=q["Password"], dsn=q["Data Source"])


def has_history(cur, terminal_id):
    for table, column in (("Payments", "TerminalId"), ("AuthChallenges", "TerminalId")):
        cur.execute("select count(*) from user_tables where table_name = :t", t=table)
        if not cur.fetchone()[0]:
            continue
        cur.execute('select count(*) from "%s" where "%s" = :i' % (table, column), i=terminal_id)
        if cur.fetchone()[0]:
            return True
    return False


def main():
    cn = connect()
    cn.autocommit = False
    cur = cn.cursor()

    cur.execute('''SELECT "SerialNumber", COUNT(*) FROM "Terminals"
                   WHERE "IsDeleted" = 0 AND "SerialNumber" IS NOT NULL
                   GROUP BY "SerialNumber" HAVING COUNT(*) > 1 ORDER BY 1''')
    duplicated = cur.fetchall()

    if not duplicated:
        print(">> no duplicate live serials. 20260914120000 can be applied.")
        return 0

    print(">> %d duplicated serial(s) across %d live rows\n"
          % (len(duplicated), sum(n for _, n in duplicated)))

    to_delete, protected = [], []
    for serial, _ in duplicated:
        cur.execute('''SELECT "Id", "ExternalTerminalId", "CreationTime" FROM "Terminals"
                       WHERE "IsDeleted" = 0 AND "SerialNumber" = :s
                       ORDER BY "CreationTime", "Id"''', s=serial)
        rows = cur.fetchall()
        keep, rest = rows[0], rows[1:]
        print("  %-30s keep %s  (code=%r, %s)"
              % (serial, str(keep[0])[:12], keep[1], str(keep[2])[:19]))
        for r in rest:
            if has_history(cur, r[0]):
                protected.append((serial, r[0]))
                print("       PROTECTED %s — has payments or auth challenges, left alone"
                      % str(r[0])[:12])
            else:
                to_delete.append(r[0])
                print("       soft-delete %s  (code=%r, %s)" % (str(r[0])[:12], r[1], str(r[2])[:19]))
        print()

    print(">> would soft-delete %d row(s); %d protected" % (len(to_delete), len(protected)))

    if protected:
        print(">> REFUSING to finish: %d duplicate row(s) carry history. Resolve those by hand -\n"
              "   merging a device's history is not this script's decision." % len(protected))
        return 2

    if not APPLY:
        print("\n>> PREVIEW ONLY. Re-run with APPLY=1 to write.")
        return 0

    cur.executemany('UPDATE "Terminals" SET "IsDeleted" = 1, "DeletionTime" = SYSTIMESTAMP '
                    'WHERE "Id" = :1', [(i,) for i in to_delete])
    cn.commit()
    print("\n>> APPLIED: %d row(s) soft-deleted." % len(to_delete))

    cur.execute('''SELECT COUNT(*) FROM (SELECT "SerialNumber" FROM "Terminals"
                   WHERE "IsDeleted" = 0 AND "SerialNumber" IS NOT NULL
                   GROUP BY "SerialNumber" HAVING COUNT(*) > 1)''')
    remaining = cur.fetchone()[0]
    print(">> duplicated live serials remaining: %d %s"
          % (remaining, "— the migration can now be applied." if not remaining else "— STILL BLOCKED"))
    cn.close()
    return 0 if not remaining else 3


sys.exit(main())
