#!/bin/bash
# =====================================================================
# Load CMIBills v1.0.5 image TARs, retag to the registry, optionally push.
#
#   ./load-images-v1.0.5.sh [-r 172.16.2.186:5001] [--push]
#
# Why this is a v1.0.5-specific script (vs load_images_nexus.sh):
#   - v1.0.5 TARs carry a PER-SERVICE build number (-bN), not one flat
#     version: payment/mc = b19, posauth = b14, others = b1/b2. The old
#     script's cmibills_<svc>_<VERSION>.tar pattern can't find them.
#   - v1.0.5 is a PARTIAL release: only the 9 changed services ship new
#     images; the rest keep their v1.0.4 images (not touched here).
#   - The tar's internal image is tagged v1.0.5-bN; compose references a
#     UNIFORM :v1.0.5, so we retag -bN -> :v1.0.5 at push time. The -bN
#     stays in the tar name + the image's OCI label for traceability.
#   - filemanagement's image loads as cmibills.filemanagement but compose
#     expects cmibills.filemanagementservice -> retagged below.
# =====================================================================

set -u
RELEASE="v1.0.5"                       # uniform tag pushed to the registry (compose refs this)
REGISTRY="${REGISTRY:-172.16.2.186:5001}"
PUSH="${PUSH:-false}"
BASE_IMAGE_DIR="${BASE_IMAGE_DIR:-./images/$RELEASE}"

while [[ $# -gt 0 ]]; do
  case $1 in
    -r|--registry) REGISTRY="$2"; shift 2 ;;
    -p|--push)     PUSH="true";   shift ;;
    -d|--dir)      BASE_IMAGE_DIR="$2"; shift 2 ;;
    *) echo "Unknown option: $1"; exit 1 ;;
  esac
done

echo "=================================================="
echo "CMIBills $RELEASE image load"
echo "  registry : $REGISTRY"
echo "  push     : $PUSH"
echo "  images   : $BASE_IMAGE_DIR"
echo "=================================================="

# tarkey -> "category|loaded_image_in_tar|registry_image"
#   tar path      = $BASE_IMAGE_DIR/<category>/cmibills_<tarkey>_<RELEASE>-b<N>.tar  (globbed, latest -bN)
#   build_version = derived from the tar filename (e.g. v1.0.5-b19) — no hardcoding, survives rebuilds
#   loaded image  = what `docker load` produces (baked when saved: <loaded_image>:<build_version>)
#   registry img  = the name compose/registry expects (fixes filemanagement -> filemanagementservice)
#   pushed tag    = $REGISTRY/<registry_image>:$RELEASE   (uniform, what compose references)
declare -A V105=(
  [payment]="business|cmibills.payment|cmibills.payment"
  [merchantconfiguration]="business|cmibills.merchantconfiguration|cmibills.merchantconfiguration"
  [posauthentication]="business|cmibills.posauthentication|cmibills.posauthentication"
  [notification]="business|cmibills.notification|cmibills.notification"
  [thememanagement]="business|cmibills.thememanagement|cmibills.thememanagement"
  [identity]="core|cmibills.identityservice|cmibills.identityservice"
  [filemanagement]="core|cmibills.filemanagement|cmibills.filemanagementservice"
  [authserver]="front|cmibills.authserver|cmibills.authserver"
  [webgateway]="front|cmibills.webgateway|cmibills.webgateway"
)

# deterministic order: business, then core, then front
ORDER="payment merchantconfiguration posauthentication notification thememanagement identity filemanagement authserver webgateway"

ok=0; fail=0
for tarkey in $ORDER; do
  IFS='|' read -r category loaded_image registry_image <<< "${V105[$tarkey]}"
  # pick the latest matching tar for this service in this release (handles any -bN)
  tar_file=$(ls "${BASE_IMAGE_DIR}/${category}/cmibills_${tarkey}_${RELEASE}"*.tar 2>/dev/null | sort -V | tail -1)
  target="${REGISTRY}/${registry_image}:${RELEASE}"

  echo ""
  if [ -z "$tar_file" ] || [ ! -f "$tar_file" ]; then
    echo "---- ${tarkey} ----"
    echo "  [SKIP] no ${BASE_IMAGE_DIR}/${category}/cmibills_${tarkey}_${RELEASE}*.tar"; fail=$((fail+1)); continue
  fi
  build_version=$(basename "$tar_file" | sed -E "s/^cmibills_${tarkey}_//; s/\.tar$//")
  echo "---- ${tarkey} (${build_version} -> ${RELEASE}) ----"

  echo "  [LOAD] $tar_file"
  if ! docker load -i "$tar_file"; then echo "  [ERROR] load failed"; fail=$((fail+1)); continue; fi

  # dual-tag: uniform :v1.0.5 (what compose references) AND :v1.0.5-bN (registry-level traceability)
  target_bn="${REGISTRY}/${registry_image}:${build_version}"
  echo "  [TAG ] ${loaded_image}:${build_version} -> ${target}  +  :${build_version}"
  if ! docker tag "${loaded_image}:${build_version}" "$target" \
     || ! docker tag "${loaded_image}:${build_version}" "$target_bn"; then
    echo "  [ERROR] tag failed"; fail=$((fail+1)); continue
  fi

  if [ "$PUSH" = "true" ]; then
    echo "  [PUSH] $target  +  $target_bn"
    if ! docker push "$target" || ! docker push "$target_bn"; then
      echo "  [ERROR] push failed"; fail=$((fail+1)); continue
    fi
  fi
  echo "  [OK  ] $target  (+ ${build_version})"; ok=$((ok+1))
done

echo ""
echo "=================================================="
echo "done: $ok ok, $fail failed/skipped (of 9 v1.0.5 services)"
echo "unchanged services (administration, auditlogging, gdpr, language, saas, web) keep v1.0.4"
echo "next: bump docker-compose.{business,core,front}.yml image tags v1.0.4 -> $RELEASE, then up -d"
echo "=================================================="
[ "$fail" -eq 0 ]
