"""Classify every BusinessException / UserFriendlyException throw in production code.

ABP 9.2:
  BusinessException(string code = null, string message = null, string details = null, ...)
  UserFriendlyException(string message, string code = null, string details = null, ...)

So the FIRST positional argument means opposite things in the two types. A
`throw new BusinessException("Failed to fetch actor")` sets the *code* to prose.
"""
import os
import re
import json
import sys

ROOT = r"C:\Users\IbrahimLAMRABET\Documents\B3G\Projects\CMIBills\Code\Backend-dev\services"

SKIP_DIR = re.compile(r"[\\/](bin|obj|Migrations|\.migrations_backup)[\\/]", re.I)
TEST_PROJ = re.compile(r"[\\/][^\\/]*Tests?[\\/]", re.I)

TYPES = ("BusinessException", "UserFriendlyException", "AbpAuthorizationException")


def split_args(s):
    """Split a C# argument list on top-level commas."""
    out, depth, cur, i, instr = [], 0, [], 0, None
    while i < len(s):
        c = s[i]
        if instr:
            if c == "\\" and instr == '"':
                cur.append(c)
                i += 1
                if i < len(s):
                    cur.append(s[i])
                i += 1
                continue
            if c == instr:
                instr = None
            cur.append(c)
        elif c in "\"'":
            instr = c
            cur.append(c)
        elif c in "([{":
            depth += 1
            cur.append(c)
        elif c in ")]}":
            depth -= 1
            cur.append(c)
        elif c == "," and depth == 0:
            out.append("".join(cur).strip())
            cur = []
        else:
            cur.append(c)
        i += 1
    if "".join(cur).strip():
        out.append("".join(cur).strip())
    return out


def match_paren(text, open_idx):
    depth, i, instr = 0, open_idx, None
    while i < len(text):
        c = text[i]
        if instr:
            if c == "\\" and instr == '"':
                i += 2
                continue
            if c == instr:
                instr = None
        elif c in "\"'":
            instr = c
        elif c == "(":
            depth += 1
        elif c == ")":
            depth -= 1
            if depth == 0:
                return i
        i += 1
    return -1


# A literal is usable as a code if a client can match it verbatim: no whitespace,
# no punctuation that signals a sentence. `PAYMENT_X`, `Payment:InvalidPdvCode`
# and `POSAuth:SoftPos:NotSoftPosTerminal` all qualify; "Failed to fetch actor" does not.
CODEISH = re.compile(r"^[A-Za-z][A-Za-z0-9_:.\-]*$")


def classify_first(arg):
    """What is this first positional argument?"""
    a = arg.strip()
    if a.startswith("$\"") or a.startswith("$@\""):
        return "interpolated-string"
    if a.startswith('"') and a.endswith('"'):
        lit = a[1:-1]
        return "literal-code" if CODEISH.match(lit) else "literal-prose"
    if a.startswith("L["):
        return "localized-message"
    if re.match(r"^[\w.]*(ErrorCodes|DomainErrorCodes|Consts|Codes)\.", a):
        return "constant-ref"
    if "+" in a or "string.Format" in a or "$" in a:
        return "composed-string"
    return "expression"


def strip_comments(text):
    """Blank out // and /* */ comments, preserving offsets and newlines, so a
    commented-out throw is not counted. String literals are respected."""
    out = list(text)
    i, n, instr, verbatim = 0, len(text), None, False
    while i < n:
        c = text[i]
        if instr:
            if verbatim:
                if c == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        i += 2
                        continue
                    instr, verbatim = None, False
            else:
                if c == "\\":
                    i += 2
                    continue
                if c == instr:
                    instr = None
            i += 1
            continue
        if c == "@" and i + 1 < n and text[i + 1] == '"':
            instr, verbatim = '"', True
            i += 2
            continue
        if c in "\"'":
            instr = c
            i += 1
            continue
        if c == "/" and i + 1 < n and text[i + 1] == "/":
            while i < n and text[i] != "\n":
                out[i] = " "
                i += 1
            continue
        if c == "/" and i + 1 < n and text[i + 1] == "*":
            while i < n and not (text[i] == "*" and i + 1 < n and text[i + 1] == "/"):
                if text[i] != "\n":
                    out[i] = " "
                i += 1
            for _ in range(2):
                if i < n:
                    out[i] = " "
                    i += 1
            continue
        i += 1
    return "".join(out)


rows = []
for dirpath, dirnames, filenames in os.walk(ROOT):
    if SKIP_DIR.search(dirpath + os.sep):
        continue
    if TEST_PROJ.search(dirpath + os.sep):
        continue
    for fn in filenames:
        if not fn.endswith(".cs"):
            continue
        path = os.path.join(dirpath, fn)
        try:
            text = open(path, encoding="utf-8-sig").read()
        except Exception:
            continue
        text = strip_comments(text)
        rel = os.path.relpath(path, ROOT).replace("\\", "/")
        service = rel.split("/")[0]
        for m in re.finditer(r"\bnew\s+(" + "|".join(TYPES) + r")\s*\(", text):
            typ = m.group(1)
            op = text.index("(", m.end() - 1)
            cp = match_paren(text, op)
            if cp < 0:
                continue
            args = split_args(text[op + 1: cp])
            line = text.count("\n", 0, m.start()) + 1
            named = {}
            positional = []
            for a in args:
                nm = re.match(r"^(\w+)\s*:\s*(.*)$", a, re.S)
                if nm and nm.group(1) in (
                    "code", "message", "details", "innerException", "logLevel"
                ):
                    named[nm.group(1)] = nm.group(2).strip()
                else:
                    positional.append(a)

            if typ == "UserFriendlyException":
                code = named.get("code")
                if code is None and len(positional) >= 2:
                    code = positional[1]
            else:  # BusinessException / AbpAuthorizationException
                code = named.get("code")
                if code is None and positional:
                    code = positional[0]

            first_kind = classify_first(positional[0]) if positional else "none"
            has_code = code is not None
            code_kind = classify_first(code) if code else "none"
            rows.append(dict(
                service=service, path=rel, line=line, type=typ,
                has_code=has_code, code_kind=code_kind, first_kind=first_kind,
                code=(code or "")[:90],
                snippet=re.sub(r"\s+", " ", text[m.start():cp + 1])[:160],
            ))

out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "throws.json")
json.dump(rows, open(out, "w", encoding="utf-8"), indent=1)

print("TOTAL throw sites:", len(rows))
print()
print("--- by type x code presence ---")
agg = {}
for r in rows:
    agg.setdefault((r["type"], r["has_code"]), 0)
    agg[(r["type"], r["has_code"])] += 1
for (t, h), n in sorted(agg.items()):
    print("  %-28s %-14s %d" % (t, "WITH code" if h else "NO code", n))

print()
print("--- what the 'code' actually is ---")
kinds = {}
for r in rows:
    kinds.setdefault(r["code_kind"], 0)
    kinds[r["code_kind"]] += 1
for k, n in sorted(kinds.items(), key=lambda x: -x[1]):
    print("  %-22s %d" % (k, n))

print()
print("--- PROSE-AS-CODE (BusinessException whose code is prose or interpolated) ---")
bad = [r for r in rows
       if r["type"] != "UserFriendlyException"
       and r["code_kind"] in ("literal-prose", "interpolated-string", "composed-string")]
print("  count:", len(bad))
per = {}
for r in bad:
    per.setdefault(r["service"], 0)
    per[r["service"]] += 1
for s, n in sorted(per.items(), key=lambda x: -x[1]):
    print("     %-24s %d" % (s, n))

print()
print("--- interpolated (leaks an id into the code/message) ---")
leaky = [r for r in rows if r["code_kind"] == "interpolated-string"]
print("  count:", len(leaky))

print()
print("--- codeless by service ---")
per = {}
for r in rows:
    if not r["has_code"]:
        per.setdefault(r["service"], 0)
        per[r["service"]] += 1
for s, n in sorted(per.items(), key=lambda x: -x[1]):
    print("  %-24s %d" % (s, n))
print()
print("wrote", out)
