> 🏢 **CMI RESPONSIBILITY — host / network.** Firewall, the rogue MCP host process, and host segmentation are CMI's; **hand off to CMI**. ⚠️ Exception: *which* ports get published is set in **B3G's docker-compose** — see [code-side/02-docker-port-exposure.md](../code-side/02-docker-port-exposure.md) for the part B3G owns. See [RESPONSIBILITY-SPLIT.md](../../RESPONSIBILITY-SPLIT.md).

# Not-our-code · Host firewall, rogue MCP server, CI-stack relocation

**Closes/reduces:** 48288 (MCP server), 42017 (SSH exposure), and the **network layer** of 45329/48080/152736/82023 (the compose-side fix is in `../code-side/02-docker-port-exposure.md`).
**Owner:** Server-Infra / DevOps · **Where:** host `172.16.2.39` · **Effort:** Med

## 1) 🚨 Kill the rogue MCP server (QID 48288)
The scanner found a **Model Context Protocol server listening on the network** on the PCI host. It is **not defined anywhere in the repo** (no `.mcp.json`, no compose service, no source listener) → it's a **host-level process**, almost certainly a developer **AI/agent tool (Claude Code / BMAD MCP) left running on production**.
```bash
# on 172.16.2.39 — identify and stop it
sudo ss -tlnp | grep -iE 'mcp|node|python|claude' || sudo ss -tlnp
sudo lsof -i -P -n | grep LISTEN
# once identified:
sudo systemctl stop <unit>     # or kill the PID
sudo systemctl disable <unit>  # remove autostart
```
**Policy:** no developer/AI tooling runs on a cardholder-data-environment (CDE) host. If ever needed, bind to `127.0.0.1` only.

## 2) 🚨 Relocate the CI stack off the PCI host
`etc/docker/docker-compose.infrastructure.extra.yml` runs a full **Jenkins (8080/50000), SonarQube (9001), Nexus (8081/5001)** stack on the same cardholder host. Build infrastructure must **not** live on the CDE.
- Move that compose file's services to a **separate build server**.
- Until moved, firewall those ports off the network (below) and remove their `ports:` mappings.

## 3) Host firewall — the immediate compensating control (42017, network layer of the exposure cluster)
Apply [`../../artifacts/ufw-host-firewall.sh`](../../artifacts/ufw-host-firewall.sh): default-deny inbound, `443` public, `22` from the admin/bastion CIDR only, admin tools (RabbitMQ mgmt/Prometheus/Grafana) reachable **only via the bastion** if at all.
```bash
export ADMIN_CIDR=10.0.0.0/24      # your real management network
sudo -E bash ufw-host-firewall.sh
```
> This is a *compensating control* — still remove the host `ports:` mappings in `etc/docker/*.yml` (`../code-side/02-docker-port-exposure.md`) so exposure isn't re-introduced on the next deploy.

## Verify
From off-host, only `443` answers; RabbitMQ `15672`/AMQP `5672`, Prometheus `9090`, Grafana `3001`, Jenkins/Sonar/Nexus, and the MCP port are all filtered; `ss -tlnp` no longer shows the MCP process.
