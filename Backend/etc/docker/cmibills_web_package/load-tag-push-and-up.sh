#!/usr/bin/env bash
set -euo pipefail

TAR_FILE="cmibills_web_latest.tar"
VERSION="${1:-v1.0.0}"
REGISTRY="${2:-172.16.2.186:5001}"
IMAGE_NAME="cmibills_web"
PUSH="${3:-false}"

echo "Loading image from: $TAR_FILE"
LOAD_OUTPUT=$(docker load -i "$TAR_FILE")
echo "$LOAD_OUTPUT"

LOADED_REF=$(printf "%s" "$LOAD_OUTPUT" | awk -F': ' '/Loaded image:/ {print $2; exit}')
if [ -z "$LOADED_REF" ]; then
  echo "Could not determine loaded image reference from docker load output." >&2
  exit 1
fi

TARGET="$REGISTRY/${IMAGE_NAME}:$VERSION"

echo "Tagging $LOADED_REF -> $TARGET"
docker tag "$LOADED_REF" "$TARGET"

if [ "$PUSH" = "true" ]; then
  echo "Pushing $TARGET"
  docker push "$TARGET"
fi

echo "Bringing up docker-compose..."
# Use the compose file in the same folder
docker compose -f docker-compose.web.yml up -d

echo "Done."
