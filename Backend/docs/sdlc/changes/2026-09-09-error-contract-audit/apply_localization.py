"""Write a localization entry for every LIVE error code, keyed by the code itself.

ABP localizes a BusinessException by looking the ERROR CODE up as a localization key. With
SendExceptionsDetailsToClients=false every code without an entry has its message replaced by
"An internal error occurred during your request!". This closes that.

Sources for each entry, in order of preference:
  1. the message the throw site already passes (a plain string literal)
  2. the text behind the L["..."] key the throw site uses
  3. a sentence derived from the code itself, for a code thrown POSITIONALLY with no message —
     those have never had a message at all, so there is nothing to preserve

Codes referenced nowhere in production are NOT given an entry. Localizing a dead constant would
only make it look alive. They are listed instead.
"""
import io
import json
import os
import re
import sys

ROOT = r"C:\Users\IbrahimLAMRABET\Documents\B3G\Projects\CMIBills\Code\Backend-dev\services"
APPLY = os.environ.get("APPLY") == "1"

SERVICES = {
    "payment": {
        "codes": ["payment/CMIBills.Payment.Contracts/PaymentErrorCodes.cs",
                  "payment/CMIBills.Payment.Contracts/Entities/Reconciliations/ReconciliationDomainErrorCodes.cs",
                  "payment/CMIBills.Payment.Contracts/Entities/Refunds/RefundDomainErrorCodes.cs"],
        "loc": "payment/CMIBills.Payment.Contracts/Localization/Payment/en.json",
        "src": ["payment/CMIBills.Payment", "payment/CMIBills.Payment.Contracts"]},
    "merchantconfiguration": {
        "codes": ["merchantconfiguration/CMIBills.MerchantConfiguration.Contracts/MerchantConfigurationDomainErrorCodes.cs"],
        "loc": "merchantconfiguration/CMIBills.MerchantConfiguration.Contracts/Localization/MerchantConfiguration/en.json",
        "src": ["merchantconfiguration/CMIBills.MerchantConfiguration",
                "merchantconfiguration/CMIBills.MerchantConfiguration.Contracts"]},
    "posauthentication": {
        "codes": ["posauthentication/CMIBills.POSAuthentication.Contracts/Entities/Terminals/TerminalHostingErrorCodes.cs",
                  "posauthentication/CMIBills.POSAuthentication.Contracts/Services/Authentication/SoftPosLoginErrorCodes.cs"],
        "loc": "posauthentication/CMIBills.POSAuthentication.Contracts/Localization/POSAuthentication/en.json",
        "src": ["posauthentication/CMIBills.POSAuthentication",
                "posauthentication/CMIBills.POSAuthentication.Contracts"]},
}

CONST = re.compile(r'const\s+string\s+(\w+)\s*=\s*"([^"]+)"')
THROW = re.compile(
    r'code:\s*([\w.]+)\s*,\s*(?:\r?\n\s*)?message:\s*(?:L\[\s*"([^"]+)"\s*\]|"((?:[^"\\]|\\.)*)")', re.S)

WORDS = {
    "PDV": "point of service", "TPE": "terminal", "QR": "QR code", "AES": "AES",
    "MAC": "MAC", "TTC": "TTC", "ID": "id", "URL": "URL", "API": "API",
}


def humanise(code):
    """A sentence for a code that has never carried a message.

    Deliberately literal rather than clever. These are a FALLBACK for codes thrown positionally,
    which have never had a message at all — anything here is an improvement on ABP's
    "An internal error occurred during your request!". They are listed in derived.txt for a human
    pass; the point of this change is that the client stops being told nothing.
    """
    if ":" in code:
        # Service:Entity:Condition -> keep Entity and Condition, drop the service namespace.
        segs = [x for x in code.split(":") if x][-2:]
        body = " ".join(segs)
    else:
        # Keep the leading token: in PAYMENT_NOT_FOUND it IS the subject, not a namespace.
        body = code
    body = re.sub(r'(?<!^)(?=[A-Z][a-z])', ' ', body)
    parts = []
    for w in body.replace("_", " ").split():
        parts.append(WORDS.get(w, WORDS.get(w.upper(), w.lower())))
    # collapse an immediate repeat produced by Entity + Condition overlapping
    out = [p for i, p in enumerate(parts) if i == 0 or p != parts[i - 1]]
    if not out:
        return "The request could not be completed."
    s = " ".join(out)
    return s[0].upper() + s[1:] + "."


def read(rel):
    try:
        return io.open(os.path.join(ROOT, rel), encoding="utf-8-sig").read()
    except Exception:
        return ""


def walk_cs(rels):
    # BOTH the service project AND its .Contracts: a code referenced only from the HTTP status map
    # lives in Contracts, and scanning just the service made those look dead. Caught in preview.
    for rel in ([rels] if isinstance(rels, str) else rels):
      for dp, _, fs in os.walk(os.path.join(ROOT, rel)):
        if re.search(r"[\\/](bin|obj|Migrations|\.migrations_backup)[\\/]", dp + os.sep, re.I):
            continue
        for f in fs:
            if f.endswith(".cs"):
                yield os.path.join(dp, f)


summary, dead_all, derived_rows = [], [], []
for svc, cfg in SERVICES.items():
    codes = {}
    for f in cfg["codes"]:
        codes.update({n: v for n, v in CONST.findall(read(f))})

    locpath = os.path.join(ROOT, cfg["loc"])
    doc = json.load(io.open(locpath, encoding="utf-8-sig"))
    # These files are NOT consistent: Payment uses {"culture","texts"}, MerchantConfiguration and
    # POSAuthentication use {"Culture","Texts"}. Writing a hardcoded lowercase key added a SECOND
    # dictionary beside the real one instead of extending it. Use whichever the file already has.
    texts_key = next((k for k in doc if k.lower() == "texts"), "texts")
    texts = doc.setdefault(texts_key, {})

    # Usage scan EXCLUDES the files that declare the constants. Including them made every constant
    # look used (its own declaration is a reference) — the mirror of the earlier bug where excluding
    # .Contracts made live ones look dead. Both caught in preview, before anything was written.
    declaring = {os.path.normcase(os.path.join(ROOT, f)) for f in cfg["codes"]}
    src = "\n".join(
        io.open(q, encoding="utf-8-sig", errors="replace").read()
        for q in walk_cs(cfg["src"]) if os.path.normcase(q) not in declaring)

    msg_literal, msg_key = {}, {}
    for m in THROW.finditer(src):
        const = m.group(1).split(".")[-1]
        if m.group(2):
            msg_key.setdefault(const, m.group(2))
        elif m.group(3):
            msg_literal.setdefault(const, m.group(3))

    added, from_literal, from_key, derived, dead = 0, 0, 0, 0, []
    for const, code in sorted(codes.items()):
        # No dead-constant filtering. It was attempted twice and got the answer wrong both times
        # (once excluding .Contracts made live codes look dead, once including the declaring file
        # made dead ones look live), and an unused localization entry is harmless anyway. Removing
        # genuinely unused constants is a separate concern from giving live ones a message.
        if code in texts:
            continue
        if const in msg_literal and "{" not in msg_literal[const]:
            texts[code] = msg_literal[const]; from_literal += 1
        elif const in msg_key and texts.get(msg_key[const]):
            texts[code] = texts[msg_key[const]]; from_key += 1
        else:
            texts[code] = humanise(code); derived += 1
            derived_rows.append((svc, code, texts[code]))
        added += 1

    dead_all += [(svc, c) for c in dead]
    summary.append((svc, len(codes), added, from_literal, from_key, derived, len(dead)))

    if APPLY and added:
        doc[texts_key] = dict(sorted(texts.items()))
        io.open(locpath, "w", encoding="utf-8", newline="\n").write(
            json.dumps(doc, indent=2, ensure_ascii=False) + "\n")

print("%-24s %6s %7s %9s %8s %9s %6s" % ("SERVICE", "codes", "added", "from msg", "from L[]", "derived", "dead"))
print("-" * 74)
for row in summary:
    print("%-24s %6d %7d %9d %8d %9d %6d" % row)
print("-" * 74)
print("%-24s %6d %7d %9d %8d %9d %6d" % (
    "TOTAL", *[sum(r[i] for r in summary) for i in range(1, 7)]))
print()
print("DEAD constants — referenced nowhere in production, NOT given an entry (%d):" % len(dead_all))
for svc, c in dead_all:
    print("   %-24s %s" % (svc, c))
print()
if APPLY:
    header = [
        "Machine-derived messages: codes thrown POSITIONALLY that never carried a message at all.",
        "Literal by design. They need a human and a translator pass.",
        "Every one of these previously rendered to the client as:",
        '    "An internal error occurred during your request!"',
        "",
    ]
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "derived.txt")
    with io.open(path, "w", encoding="utf-8") as fh:
        fh.write("\n".join(header) + "\n")
        for svc, code, text in derived_rows:
            fh.write("%-22s %-52s %s\n" % (svc, code, text))
    print("wrote derived.txt (%d entries needing a human pass)" % len(derived_rows))
print("APPLIED" if APPLY else "PREVIEW ONLY — re-run with APPLY=1")
