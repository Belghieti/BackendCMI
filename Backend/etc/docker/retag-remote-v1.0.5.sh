#!/bin/bash
# =====================================================================
# Add the :v1.0.5-bN tag to images ALREADY in the remote registry.
# Use this only if images were pushed as uniform :v1.0.5 (old script) and
# you want the -bN tags too. If you (re)run load-images-v1.0.5.sh --push,
# it already dual-pushes :v1.0.5 + :v1.0.5-bN and you don't need this.
#
#   ./retag-remote-v1.0.5.sh [-r 172.16.2.186:5001] [--from v1.0.5]
# =====================================================================
set -u
REGISTRY="${REGISTRY:-172.16.2.186:5001}"
FROM="${FROM:-v1.0.5}"                 # existing tag in the remote to copy from
while [[ $# -gt 0 ]]; do
  case $1 in
    -r|--registry) REGISTRY="$2"; shift 2 ;;
    --from) FROM="$2"; shift 2 ;;
    *) echo "Unknown option: $1"; exit 1 ;;
  esac
done

# image -> target -bN tag (the v1.0.5 build numbers)
declare -A BN=(
  [cmibills.payment]=v1.0.5-b19
  [cmibills.merchantconfiguration]=v1.0.5-b19
  [cmibills.posauthentication]=v1.0.5-b14
  [cmibills.notification]=v1.0.5-b1
  [cmibills.thememanagement]=v1.0.5-b1
  [cmibills.identityservice]=v1.0.5-b1
  [cmibills.filemanagementservice]=v1.0.5-b1
  [cmibills.authserver]=v1.0.5-b2
  [cmibills.webgateway]=v1.0.5-b2
)

ok=0; fail=0
for img in "${!BN[@]}"; do
  src="$REGISTRY/$img:$FROM"
  dst="$REGISTRY/$img:${BN[$img]}"
  echo "== $img : $FROM -> ${BN[$img]}"
  if docker pull "$src" >/dev/null 2>&1 && docker tag "$src" "$dst" && docker push "$dst" >/dev/null 2>&1; then
    echo "  [OK] $dst"; ok=$((ok+1))
  else
    echo "  [WARN] failed (is $src in the registry?)"; fail=$((fail+1))
  fi
done
echo "=================================================="
echo "retag done: $ok ok, $fail failed (of ${#BN[@]})"
