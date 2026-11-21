#!/usr/bin/env bash
# Install the repo's git hooks into .git/hooks (copy, so it works on Windows/Git Bash too).
# Existing graphify hooks (post-commit / post-checkout) are left untouched — different hook names.
set -euo pipefail
REPO="$(git rev-parse --show-toplevel)"
SRC="$REPO/etc/git-hooks/pre-commit"
DST="$REPO/.git/hooks/pre-commit"
if [ -f "$DST" ] && ! cmp -s "$SRC" "$DST"; then
  cp "$DST" "$DST.bak.$(date +%Y%m%d%H%M%S)"
  echo ">> existing pre-commit backed up"
fi
cp "$SRC" "$DST" && chmod +x "$DST"
echo ">> installed: $DST"
echo ">> gate list: $REPO/etc/git-hooks/test-gate.projects"
