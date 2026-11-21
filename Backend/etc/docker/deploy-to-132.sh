#!/usr/bin/env bash
# Deploy one service to the B3G dev host 192.168.88.132.
#
# Why not the service's own deploy.ps1: that script uses whatever docker context happens to be
# current, so on this workstation it deploys to the WORKSTATION. Host, containers, ports and network
# are pinned here instead, and the run arguments were read back from the containers actually running
# on .132 - they matched deploy.ps1 exactly, so a recreate cannot silently drop a port, the network,
# or the host-gateway alias.
#
# BUILD HAPPENS ON .132, not locally: Docker Desktop is frequently not running on this workstation,
# and the .132 daemon is the one that has to end up with the image anyway. The build context is
# STAGED first because no service has a .dockerignore - handing docker the service folder would ship
# ~400MB over TCP when the Dockerfile only ever COPYs the ~130MB publish output.
#
# Everything not passed below - connection strings, Redis, the AuthServer URL, and the two refusal
# switches - is BAKED INTO THE IMAGE from appsettings.json. That is why the flag flip rides in this
# deploy, and also why it would promote with a tar to CMI TEST.
#
#   usage: ./deploy-to-132.sh payment|merchantconfiguration|posauthentication
#
set -euo pipefail

CONTEXT=cmibills-tcp
REGISTRY=192.168.88.132:5001
NETWORK=cmibills

case "${1:-}" in
  payment)               DIR=services/payment/CMIBills.Payment;                              NAME=cmibills_payment;               IMG=cmibills.payment;               HTTP=44380; GRPC=7002 ;;
  merchantconfiguration) DIR=services/merchantconfiguration/CMIBills.MerchantConfiguration;  NAME=cmibills_merchantconfiguration; IMG=cmibills.merchantconfiguration; HTTP=44301; GRPC=7005 ;;
  posauthentication)     DIR=services/posauthentication/CMIBills.POSAuthentication;          NAME=cmibills_posauthentication;     IMG=cmibills.posauthentication;     HTTP=44347; GRPC=7004 ;;
  thememanagement)       DIR=services/theme-management/CMIBills.ThemeManagement;             NAME=cmibills_thememanagement;       IMG=cmibills.thememanagement;       HTTP=44339; GRPC=7017 ;;
  *) echo "usage: $0 payment|merchantconfiguration|posauthentication|thememanagement" >&2; exit 2 ;;
esac

IMAGE="$REGISTRY/$IMG"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
SRC="$ROOT/$DIR"
STAGE="${TMPDIR:-/tmp}/cmibills-deploy-$IMG"

echo "==> [1/6] publish   $DIR"
( cd "$SRC" && dotnet publish -c Release -o ./bin/Release/net9.0/publish/ --nologo -v q 2>&1 | grep -E "error|Build FAILED" || true )
test -f "$SRC/bin/Release/net9.0/publish/$(basename "$SRC").dll" || { echo "publish produced no entry assembly" >&2; exit 1; }

echo "==> [2/6] stage     minimal build context"
rm -rf "$STAGE"; mkdir -p "$STAGE/bin/Release/net9.0"
cp -r "$SRC/bin/Release/net9.0/publish" "$STAGE/bin/Release/net9.0/publish"
cp "$SRC/Dockerfile" "$STAGE/Dockerfile"
echo "    context: $(du -sh "$STAGE" | cut -f1)"

echo "==> [3/6] build     $IMAGE   (on .132)"
docker --context "$CONTEXT" build -q -t "$IMAGE" -f "$STAGE/Dockerfile" "$STAGE" >/dev/null

echo "==> [4/6] push      $IMAGE   (registry is on the same host)"
docker --context "$CONTEXT" push -q "$IMAGE" >/dev/null

echo "==> [5/6] recreate  $NAME"
docker --context "$CONTEXT" rm -f "$NAME" >/dev/null 2>&1 || true
docker --context "$CONTEXT" run -d \
  --name "$NAME" \
  --network "$NETWORK" \
  --add-host "localhost:host-gateway" \
  -p "$HTTP:$HTTP" \
  -p "$GRPC:$GRPC" \
  -e RabbitMQ__Connections__Default__HostName="rabbitmq" \
  -e Kestrel__Endpoints__Http__Url="http://host-gateway:$HTTP" \
  -e Kestrel__Endpoints__gRPC__Url="http://host-gateway:$GRPC" \
  "$IMAGE" >/dev/null
rm -rf "$STAGE"

echo "==> [6/6] settle"
sleep 12
echo "    $(docker --context "$CONTEXT" ps --filter "name=^${NAME}$" --format '{{.Status}}   {{.Image}}')"
echo "    --- startup errors, if any ---"
docker --context "$CONTEXT" logs "$NAME" 2>&1 | grep -iE "\[FTL\]|\[ERR\]|Unhandled|FATAL" | head -8 || echo "    (none)"
