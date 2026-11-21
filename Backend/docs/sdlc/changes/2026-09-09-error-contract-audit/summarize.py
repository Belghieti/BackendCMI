import json
import os
import collections

here = os.path.dirname(os.path.abspath(__file__))
rows = json.load(open(os.path.join(here, "throws.json"), encoding="utf-8"))


def bucket(r):
    if not r["has_code"]:
        return "A. no code at all"
    k = r["code_kind"]
    if k == "interpolated-string" or k == "composed-string":
        return "B. code is built at runtime"
    if k == "literal-prose":
        return "C. code is an English/French sentence"
    if k == "localized-message":
        return "D. code is a localized message"
    if k == "literal-code":
        return "E. code is an inline UPPER_SNAKE literal"
    if k == "constant-ref":
        return "F. code is a declared constant  (OK)"
    return "G. code is some other expression"


for r in rows:
    r["bucket"] = bucket(r)

order = sorted({r["bucket"] for r in rows})
services = sorted({r["service"] for r in rows})

print("=" * 78)
print("THROW SITES BY BUCKET  (production code under services/, tests excluded)")
print("=" * 78)
tot = collections.Counter(r["bucket"] for r in rows)
for b in order:
    print("  %-42s %4d" % (b, tot[b]))
print("  %-42s %4d" % ("TOTAL", len(rows)))
broken = sum(tot[b] for b in order if not b.startswith(("E.", "F.")))
print()
print("  needs a real code (buckets A-D, G): %d" % broken)
print("  usable today (E declared inline, F constant): %d" % (tot.get(
    "E. code is an inline UPPER_SNAKE literal", 0) + tot.get(
    "F. code is a declared constant  (OK)", 0)))

print()
print("=" * 78)
print("PER SERVICE — sites needing a real code")
print("=" * 78)
per = collections.Counter(
    r["service"] for r in rows if not r["bucket"].startswith(("E.", "F.")))
allper = collections.Counter(r["service"] for r in rows)
print("  %-26s %8s %8s" % ("service", "broken", "total"))
for s, n in per.most_common():
    print("  %-26s %8d %8d" % (s, n, allper[s]))

print()
print("=" * 78)
nb = sum(1 for r in rows if r["bucket"] == "B. code is built at runtime")
print("THE %d RUNTIME-BUILT CODES (unbounded cardinality — unmatched by any client)" % nb)
print("=" * 78)
for r in rows:
    if r["bucket"] == "B. code is built at runtime":
        print("  %s:%d" % (r["path"], r["line"]))
        print("      %s" % r["code"])

print()
print("=" * 78)
print("TARGET SERVICES — every broken site (payment / merchantconfiguration / posauthentication)")
print("=" * 78)
for svc in ("payment", "merchantconfiguration", "posauthentication"):
    sel = [r for r in rows
           if r["service"] == svc and not r["bucket"].startswith(("E.", "F."))]
    print()
    print("### %s  (%d)" % (svc, len(sel)))
    byfile = collections.defaultdict(list)
    for r in sel:
        byfile[r["path"]].append(r)
    for p in sorted(byfile):
        print("  %s" % p)
        for r in sorted(byfile[p], key=lambda x: x["line"]):
            print("      L%-6d %-34s %s" % (
                r["line"], r["bucket"].split(". ")[1][:33], r["code"][:60]))
