# Code-side · Un-publish host ports (attack surface)

**Closes:** 152736 (Prometheus /metrics ×14), 45329 (RabbitMQ mgmt 15672), 48080 (AMQP 5672 ×2), 82023 (open TCP services); reduces 48131, 86728, 150004.
**Owner:** DevOps · **Repo:** ✅ · **Effort:** Med (compose easy; the work is re-verifying internal connectivity)

## What's wrong
`docker compose` publishes **host ports on `0.0.0.0`** for nearly everything, so each is directly reachable on the PCI host. Only the public edge (ideally just `443`) should be exposed; all containers already share the `cmibills` docker network and can reach each other by name.

## The change — remove `ports:` mappings you don't need to expose
**Infra** (`etc/docker/docker-compose.infrastructure.yml`): drop host mappings for `redis 6379`, `rabbitmq 5672` + `15672`, `elasticsearch 9200`, `kibana 5601`, `grafana 3001`, `prometheus 9090`, `portainer 9000/9443`, `ntfy 8066`. For admin tools you still need, bind to loopback (`127.0.0.1:PORT:PORT`) and reach via SSH tunnel, **not** `0.0.0.0`.

**Microservices** (`docker-compose.business.yml`, `docker-compose.core.yml`): drop the per-service `44xxx` app-port and `7xxx` gRPC host mappings. Keep only the gateway/web entry points (`webgateway 44396`, `web 44324`) — and ideally front those with the TLS reverse proxy so only `443` is public.

**Prerequisite for the gRPC ports:** services currently call each other by **host IP** (e.g. `GrpcUrl http://192.168.88.132:7004`). Re-point these to docker DNS names (e.g. `http://cmibills.payment:7004`) in the env files/appsettings **before** removing the `7xxx` mappings, or inter-service gRPC breaks.

**Prometheus scrape targets:** rewrite `etc/docker/prometheus/prometheus.yml` targets from `172.x.x.x:44xxx` to the internal container names (e.g. `cmibills.payment:44380`) so Prometheus scrapes `/metrics` over the `cmibills` network instead of the public ports.

**Defense-in-depth (Backend):** `/metrics` is currently anonymous (`endpoints.MapMetrics()` in every `*Module.cs`, e.g. `services/payment/CMIBills.Payment/CMIBillsPaymentModule.cs:162,179`). Either gate it behind authorization or move it to an internal-only listener.

## Related (separate docs)
- The **CI stack** (Jenkins/SonarQube/Nexus in `docker-compose.infrastructure.extra.yml`) and the **MCP server** are host/ops actions → `../not-our-code/03-host-firewall-mcp-ci.md`.
- A **host firewall** as the immediate compensating control → [`../../artifacts/ufw-host-firewall.sh`](../../artifacts/ufw-host-firewall.sh).

## Verify
After redeploy: gateway routing still works; `docker exec` into a service and confirm it reaches `rabbitmq:5672`, `redis:6379`, peer gRPC by name; Prometheus targets are `UP`; from off-host, only `443` answers.
