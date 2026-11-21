#!/usr/bin/env bash
# =====================================================================================================
# diagnose-ingress.sh — prove, from inside the server, where an inbound connection actually dies.
#
# READ-ONLY. Starts nothing, stops nothing, restarts nothing, writes nothing but its own report file.
# Safe to run on a CMI environment during an incident. Every command it runs is a read.
#
#   ./diagnose-ingress.sh
#   DOMAIN=dev-cmibills-gateway.cmi.co.ma ./diagnose-ingress.sh
#   DOMAIN=... PORT=8443 GATEWAY_PORT=44396 ./diagnose-ingress.sh
#
# It answers one question: of the seven links below, which is the FIRST that fails?
#
#     L1  containers up                          yours
#     L2  app answers on loopback                yours
#     L3  nginx running, config valid            yours
#     L4  nginx answers for this Host            yours
#     L5  nginx reachable on the real NIC        yours
#     ---------------------------------------------------- above all green = this server is serving
#     L6  the name resolves here                 CMI DNS
#     L7  the name reaches THIS box              CMI DNS / F5 / firewall / routing
#
# L1-L5 green with L6 or L7 red means the server is doing its job and the break is in front of it.
# That is the sentence this script exists to let you say with evidence attached.
#
# Report: ./ingress-diagnosis-<host>-<UTC>.txt   (also printed to the terminal)
# =====================================================================================================

DOMAIN="${DOMAIN:-dev-cmibills-gateway.cmi.co.ma}"
PORT="${PORT:-443}"
SCHEME="${SCHEME:-https}"
GATEWAY_PORT="${GATEWAY_PORT:-44396}"     # WebGateway — the app's sole ingress (AGENTS.md §2)

# The four vhosts the host nginx on dev-cmi-bills is documented to terminate, as inspected 2026-07-03
# (Documentation/docs/security/remediation/not-our-code/02-host-tls-certificate.md). Only the gateway
# one carries the API; the others failing narrows the fault to a vhost instead of to nginx as a whole.
VHOSTS="${VHOSTS:-dev-cmibills-gateway.cmi.co.ma:44396 dev-cmibills-authserver.cmi.co.ma:44306 dev-cmibills-backoffice.cmi.co.ma:44324 dev-cmibills-ntfy.cmi.co.ma:8066}"
NGINX_CONF="${NGINX_CONF:-/etc/nginx/conf.d/cmibills.conf}"
CERT_PATH="${CERT_PATH:-/etc/nginx/ssl/CMI-Global2026-Cert.crt}"
OUT="./ingress-diagnosis-$(hostname -s 2>/dev/null || echo host)-$(date -u +%Y%m%d-%H%M%SZ).txt"

exec > >(tee "$OUT") 2>&1

RED=''; GRN=''; YEL=''; OFF=''
if [ -t 1 ]; then RED=$'\033[31m'; GRN=$'\033[32m'; YEL=$'\033[33m'; OFF=$'\033[0m'; fi

declare -A VERDICT
say()  { printf '\n\033[1m== %s\033[0m\n' "$*"; }
sub()  { printf -- '-- %s\n' "$*"; }
have() { command -v "$1" >/dev/null 2>&1; }
pass() { VERDICT["$1"]="PASS"; printf '   %sPASS%s  %s\n' "$GRN" "$OFF" "$2"; }
fail() { VERDICT["$1"]="FAIL"; printf '   %sFAIL%s  %s\n' "$RED" "$OFF" "$2"; }
warn() { VERDICT["$1"]="WARN"; printf '   %sWARN%s  %s\n' "$YEL" "$OFF" "$2"; }

# Every HTTP check goes through this. The obvious inline form is wrong: when curl cannot connect it
# writes its error AND its -w line, the substitution is then two lines, and "take field 1" yields a
# non-empty token that reads as success. This always returns exactly one line.
#   probe <url> [resolve-spec]  ->  "<http_code>|<seconds>|<peer-ip>"     (000 = never connected)
probe() {
    local url="$1" resolve="${2:-}" out
    local args=(-sS -k --max-time 12 -o /dev/null -w '%{http_code}|%{time_total}|%{remote_ip}')
    [ -n "$resolve" ] && args+=(--resolve "$resolve")
    out="$(curl "${args[@]}" "$url" 2>/dev/null | head -1)" || true
    printf '%s' "${out:-000|0|}"
}
why() { curl -sS -k --max-time 12 -o /dev/null "$@" 2>&1 | head -1; }   # the human-readable reason
code_of()  { printf '%s' "${1%%|*}"; }
answered() { local c; c="$(code_of "$1")"; [ -n "$c" ] && [ "$c" != "000" ]; }

printf '=====================================================================================\n'
printf ' CMIBills ingress diagnosis            READ-ONLY, this script changes nothing\n'
printf '   domain  : %s://%s:%s\n' "$SCHEME" "$DOMAIN" "$PORT"
printf '   gateway : app expected on 127.0.0.1:%s\n' "$GATEWAY_PORT"
printf '   host    : %s\n' "$(hostname -f 2>/dev/null || hostname)"
printf '   when    : %s   (local %s)\n' "$(date -u '+%Y-%m-%d %H:%M:%SZ')" "$(date '+%H:%M:%S %Z')"
printf '   uptime  : %s\n' "$(uptime -p 2>/dev/null || uptime)"
printf '   report  : %s\n' "$OUT"
printf '=====================================================================================\n'

# -----------------------------------------------------------------------------------------------
say "L0  addresses this box answers on"
if have ip; then ip -4 -o addr show scope global | awk '{print "   "$2"\t"$4}'
elif have ifconfig; then ifconfig 2>/dev/null | grep -E 'inet ' | sed 's/^/   /'
else printf '   (no ip/ifconfig)\n'; fi
LANIP="$(ip -4 -o addr show scope global 2>/dev/null | awk 'NR==1{split($4,a,"/"); print a[1]}')"
printf '   primary : %s\n' "${LANIP:-unknown}"

# -----------------------------------------------------------------------------------------------
say "L1  containers"
if have docker && docker ps >/dev/null 2>&1; then
    docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}' 2>/dev/null | sed 's/^/   /'
    sub "restart counts — a climbing count is a crash loop even while the status says Up"
    for c in $(docker ps --format '{{.Names}}' 2>/dev/null); do
        printf '   %-42s restarts=%s\n' "$c" "$(docker inspect -f '{{.RestartCount}}' "$c" 2>/dev/null)"
    done
    DOWN="$(docker ps -a --filter 'status=exited' --filter 'status=restarting' --format '{{.Names}} ({{.Status}})' 2>/dev/null)"
    if [ -n "$DOWN" ]; then
        sub "not running (old one-shot containers here are normal — read the names)"
        printf '   %s\n' "$DOWN"
        if printf '%s' "$DOWN" | grep -qiE 'gateway|nginx|proxy|authserver'; then
            fail L1 "an INGRESS container is not running: $DOWN"
        else
            warn L1 "some containers are stopped, none of them on the ingress path"
        fi
    else
        pass L1 "every container is up"
    fi
else
    warn L1 "cannot talk to docker as this user — re-run with sudo if L2/L3 look wrong"
fi

# -----------------------------------------------------------------------------------------------
say "L2  the app itself, nginx bypassed entirely  (127.0.0.1:$GATEWAY_PORT)"
sub "401 counts as a PASS here: it means the gateway parsed the request and applied auth"
BEST=""
for path in "/" "/health" "/api/abp/application-configuration" "/api/posauthentication/terminals/terminals-with-actors?MaxResultCount=1"; do
    R="$(probe "http://127.0.0.1:${GATEWAY_PORT}${path}")"
    printf '   %-72s -> %s\n' "$path" "$R"
    answered "$R" && BEST="$R"
done
if [ -n "$BEST" ]; then
    pass L2 "the gateway is serving on 127.0.0.1:$GATEWAY_PORT (HTTP $(code_of "$BEST"))"
else
    fail L2 "nothing answers on 127.0.0.1:$GATEWAY_PORT — this is the application, not the network"
    printf '   curl says: %s\n' "$(why "http://127.0.0.1:${GATEWAY_PORT}/")"
fi

# -----------------------------------------------------------------------------------------------
say "L3  nginx: is it running, and does it accept its own config"
NGINX_CTR=""
have docker && docker ps >/dev/null 2>&1 && \
    NGINX_CTR="$(docker ps --format '{{.Names}}' 2>/dev/null | grep -iE 'nginx|proxy' | head -1)"

if [ -n "$NGINX_CTR" ]; then
    printf '   nginx runs as a CONTAINER: %s\n' "$NGINX_CTR"
    docker exec "$NGINX_CTR" nginx -v 2>&1 | sed 's/^/   /'
    sub "nginx -t"
    if docker exec "$NGINX_CTR" nginx -t 2>&1 | sed 's/^/   /'; then
        pass L3 "nginx up and config valid (container $NGINX_CTR)"
    else
        fail L3 "nginx -t rejected the config"
    fi
    sub "what is actually loaded — server_name / listen / proxy_pass / certificates"
    docker exec "$NGINX_CTR" sh -c 'nginx -T 2>/dev/null | grep -nE "server_name|listen |proxy_pass|ssl_certificate "' 2>/dev/null | sed 's/^/   /'
elif have systemctl && systemctl is-active --quiet nginx 2>/dev/null; then
    printf '   nginx runs as a SYSTEMD service\n'
    nginx -v 2>&1 | sed 's/^/   /'
    systemctl status nginx --no-pager -n 3 2>/dev/null | sed 's/^/   /'
    sub "nginx -t"
    if nginx -t 2>&1 | sed 's/^/   /'; then
        pass L3 "nginx up and config valid (systemd)"
    else
        fail L3 "nginx -t rejected the config"
    fi
    sub "what is actually loaded — server_name / listen / proxy_pass / certificates"
    nginx -T 2>/dev/null | grep -nE "server_name|listen |proxy_pass|ssl_certificate " | sed 's/^/   /'
else
    fail L3 "no nginx found RUNNING, as a container or as a systemd unit, on this box"
fi

# The single most likely cause of "every container is Up but nothing connects", and it is on record:
# 02-host-tls-certificate.md lists `systemctl enable nginx` TWICE (gaps 2 and 12) — on dev-cmi-bills
# the unit was inspected as DISABLED on 2026-07-03. Containers are compose-managed and come back after
# a reboot on their own; a disabled nginx does not. A short uptime next to a dead nginx IS the answer.
sub "does nginx survive a reboot — the documented gap on this host"
if have systemctl; then
    ENABLED="$(systemctl is-enabled nginx 2>&1)"
    ACTIVE="$(systemctl is-active  nginx 2>&1)"
    printf '   systemctl is-enabled nginx -> %s\n' "$ENABLED"
    printf '   systemctl is-active  nginx -> %s\n' "$ACTIVE"
    UPSECS="$(cut -d. -f1 /proc/uptime 2>/dev/null)"
    [ -n "$UPSECS" ] && printf '   this box has been up %s hours\n' "$((UPSECS/3600))"
    if [ "$ACTIVE" != "active" ] && [ -n "$UPSECS" ] && [ "$UPSECS" -lt 86400 ]; then
        printf '   %s>> nginx is NOT running and this box rebooted within the last 24h.%s\n' "$RED" "$OFF"
        printf '      That is the documented gap (nginx unit disabled). Start it and it comes back:\n'
        printf '         sudo systemctl start nginx && sudo systemctl enable nginx\n'
    elif [ "$ENABLED" = "disabled" ]; then
        printf '   %s>> nginx is running now but the unit is DISABLED — the next reboot loses it.%s\n' "$YEL" "$OFF"
        printf '         sudo systemctl enable nginx\n'
    fi
fi

sub "the documented config and cert files for this host"
for f in "$NGINX_CONF" "$CERT_PATH"; do
    if [ -e "$f" ]; then printf '   present  %-44s %s\n' "$f" "$(stat -c '%y' "$f" 2>/dev/null | cut -d. -f1)"
    else printf '   %sMISSING  %s%s\n' "$YEL" "$f" "$OFF"; fi
done

sub "listening sockets — 0.0.0.0/:: is reachable, 127.0.0.1 is loopback only"
if have ss; then ss -lntp 2>/dev/null | sed 's/^/   /'
elif have netstat; then netstat -lntp 2>/dev/null | sed 's/^/   /'
else printf '   (no ss/netstat)\n'; fi

# -----------------------------------------------------------------------------------------------
say "L4  nginx on loopback, with the real Host header"
sub "nginx + its vhost + its upstream, with DNS and the network taken out of the picture"
R="$(probe "${SCHEME}://${DOMAIN}:${PORT}/" "${DOMAIN}:${PORT}:127.0.0.1")"
printf '   / forced to 127.0.0.1 -> %s\n' "$R"
if answered "$R"; then
    pass L4 "nginx accepted Host=$DOMAIN and answered (HTTP $(code_of "$R"))"
else
    fail L4 "nginx did not answer for Host=$DOMAIN on loopback — server_name, listener, or no nginx"
    printf '   curl says: %s\n' "$(why --resolve "${DOMAIN}:${PORT}:127.0.0.1" "${SCHEME}://${DOMAIN}:${PORT}/")"
fi
sub "real API paths through nginx — 401 is a PASS, it means the request reached the app"
for path in "/api/posauthentication/terminals/terminals-with-actors?MaxResultCount=1" \
            "/api/merchantconfiguration/bill-groups?MaxResultCount=1"; do
    printf '   %-72s -> %s\n' "$path" "$(probe "${SCHEME}://${DOMAIN}:${PORT}${path}" "${DOMAIN}:${PORT}:127.0.0.1")"
done

sub "the other vhosts this nginx terminates — all four dead means nginx; one dead means that vhost"
for vh in $VHOSTS; do
    name="${vh%%:*}"; up="${vh##*:}"
    edge="$(probe "https://${name}/" "${name}:443:127.0.0.1")"
    back="$(probe "http://127.0.0.1:${up}/")"
    printf '   %-40s edge=%-18s upstream 127.0.0.1:%-6s %s\n' "$name" "$(code_of "$edge")" "$up" "$(code_of "$back")"
done

# -----------------------------------------------------------------------------------------------
say "L5  nginx on this box's own address  (${LANIP:-unknown})"
if [ -n "$LANIP" ]; then
    R="$(probe "${SCHEME}://${DOMAIN}:${PORT}/" "${DOMAIN}:${PORT}:${LANIP}")"
    printf '   / via %s -> %s\n' "$LANIP" "$R"
    if answered "$R"; then
        pass L5 "nginx is bound to the real interface, not only loopback (HTTP $(code_of "$R"))"
    else
        fail L5 "answers on 127.0.0.1 but not on $LANIP — a loopback-only listener, or a local firewall"
        printf '   curl says: %s\n' "$(why --resolve "${DOMAIN}:${PORT}:${LANIP}" "${SCHEME}://${DOMAIN}:${PORT}/")"
    fi
else
    warn L5 "could not determine this box's address"
fi
sub "local firewall"
if have firewall-cmd && firewall-cmd --state >/dev/null 2>&1; then firewall-cmd --list-all 2>/dev/null | sed 's/^/   /'
elif have ufw && ufw status >/dev/null 2>&1; then ufw status verbose 2>/dev/null | sed 's/^/   /'
elif have iptables; then iptables -S 2>/dev/null | head -25 | sed 's/^/   /'
else printf '   (none found)\n'; fi

# -----------------------------------------------------------------------------------------------
say "L6  DNS — does the published name resolve, from this box"
have getent && getent hosts "$DOMAIN" 2>/dev/null | sed 's/^/   /'
if have dig; then dig +short "$DOMAIN" 2>/dev/null | sed 's/^/   dig: /'
elif have nslookup; then nslookup "$DOMAIN" 2>&1 | sed 's/^/   /'; fi
RESOLVED="$(getent hosts "$DOMAIN" 2>/dev/null | awk 'NR==1{print $1}')"
if [ -n "$RESOLVED" ]; then
    if [ "$RESOLVED" = "$LANIP" ] || [ "$RESOLVED" = "127.0.0.1" ]; then
        pass L6 "the name points at THIS box ($RESOLVED)"
    else
        warn L6 "the name points at $RESOLVED, not this box (${LANIP:-?}) — an F5/VIP in front, or a stale record"
    fi
else
    fail L6 "$DOMAIN does not resolve from this box — CMI DNS"
fi
sub "resolvers";            sed 's/^/   /' /etc/resolv.conf 2>/dev/null
sub "/etc/hosts overrides"; grep -i "$DOMAIN" /etc/hosts 2>/dev/null | sed 's/^/   /' || printf '   (none)\n'

# -----------------------------------------------------------------------------------------------
say "L7  the published name, end to end, exactly as a client uses it"
R="$(probe "${SCHEME}://${DOMAIN}:${PORT}/")"
printf '   %s://%s:%s/ -> %s    (code|seconds|peer)\n' "$SCHEME" "$DOMAIN" "$PORT" "$R"
if answered "$R"; then
    pass L7 "the published name works from this box (HTTP $(code_of "$R"), peer ${R##*|})"
else
    fail L7 "the published name does not complete from this box"
    printf '   curl says: %s\n' "$(why "${SCHEME}://${DOMAIN}:${PORT}/")"
fi
sub "TLS certificate on the published name — an expired cert fails exactly like a network fault"
if have openssl; then
    echo | timeout 12 openssl s_client -connect "${DOMAIN}:${PORT}" -servername "$DOMAIN" 2>/dev/null \
      | openssl x509 -noout -subject -issuer -dates -ext subjectAltName 2>/dev/null | sed 's/^/   /' \
      || printf '   (no TLS handshake — see L7)\n'
else printf '   (openssl not installed)\n'; fi

# -----------------------------------------------------------------------------------------------
say "L8  what nginx has actually been seeing"
sub "last 15 access lines — empty means nothing is arriving at nginx at all"
if [ -n "$NGINX_CTR" ]; then
    docker logs --tail 15 -t "$NGINX_CTR" 2>&1 | sed 's/^/   /'
else
    tail -n 15 /var/log/nginx/access.log 2>/dev/null | sed 's/^/   /' || printf '   (no access.log)\n'
    sub "last 15 error lines"
    tail -n 15 /var/log/nginx/error.log 2>/dev/null | sed 's/^/   /' || printf '   (no error.log)\n'
fi
sub "inbound connections on :$PORT right now"
have ss && ss -tn "sport = :$PORT" 2>/dev/null | head -15 | sed 's/^/   /'

# -----------------------------------------------------------------------------------------------
say "VERDICT"
printf '\n   %s\n' "---------------------------------------------------------------------------"
for L in L1 L2 L3 L4 L5 L6 L7; do
    case "$L" in
        L1) W="containers up";                    OWN="yours" ;;
        L2) W="app answers on loopback";          OWN="yours" ;;
        L3) W="nginx running, config valid";      OWN="yours" ;;
        L4) W="nginx answers for this Host";      OWN="yours" ;;
        L5) W="nginx reachable on the real NIC";  OWN="yours" ;;
        L6) W="name resolves";                    OWN="CMI DNS" ;;
        L7) W="name reaches this box";            OWN="CMI DNS / F5 / firewall" ;;
    esac
    printf '   %-3s %-5s %-38s (%s)\n' "$L" "${VERDICT[$L]:-n/a}" "$W" "$OWN"
done
cat <<'EOT'

   Reading it:
     L1-L5 PASS, L6 or L7 FAIL   the server is serving correctly; the break is in front of it —
                                 DNS, the F5/VIP, a firewall rule, or routing. Send this file.
     L2 FAIL                     the application is down. Ours. nginx is irrelevant until L2 is green.
     L2 PASS, L4 FAIL            nginx config: server_name, the listener, or the upstream.
     L4 PASS, L5 FAIL            nginx bound to loopback only, or a local firewall.
     L6 names another IP         normal when an F5/VIP fronts this box. L7 failing while L5 passes
                                 then means the VIP is not forwarding to us.
EOT
printf '\n   report written to: %s\n\n' "$OUT"
