# CMIBills build & tagging — never guess "which -b has which code" again

Every service image is now traceable to the exact commit it was built from. Three git-derived layers.

## 1. Version = computed from git (not hand-incremented)

Each service versions independently. The build number is the count of commits that touched that
service since the previous release **build** — so it only moves when the service actually changes.

> **Baseline = the actual shipped build, not the newest commit.** v1.0.4 is the
> `[Release] PCI wave + payment fixes` commit **`98c2bb7`** (2026-07-10). Everything after it —
> the whole security wave, reconciliation, conditional (PDV×mode) auth, SoftPOS, refund — is
> v1.0.5 content and must show in the `-bN`. Anchor `-bN` there, or you hide a month of work.

```
N   = git rev-list --count 98c2bb7..HEAD -- services/<service>/    # 98c2bb7 == tag v1.0.4
tag = 192.168.88.132:5001/cmibills.<service>:v1.0.5-b$N
```

Example (release/v1.0.5 from 98c2bb7): `payment v1.0.5-b12`, `merchantconfiguration v1.0.5-b11`,
`posauthentication v1.0.5-b6`, `authserver`/`webgateway` `b2`.

## 2. Provenance baked into every image

The Dockerfiles take `--build-arg GIT_SHA / BUILD_VERSION / SERVICE` and stamp them as OCI labels
plus `/app/build-info.json`. Any image (or running container) tells you what it is:

```
docker inspect <img> --format '{{json .Config.Labels}}'   # org.opencontainers.image.revision / .version, com.cmibills.service
docker exec <container> cat /app/build-info.json          # {"service":..,"version":..,"commit":..}
```

## 3. Git is the ledger

`build-and-tag.ps1 -Push` creates an annotated tag `<service>/v1.0.5-bN -> <commit>` and appends the
image digest to `deploy/build-manifest.json`. So git + the manifest record every build/deploy.

```
git show payment/v1.0.5-b12       # the exact source of that image
cat deploy/build-manifest.json    # the deploy ledger
```

## Usage

```powershell
# dry-run: compute versions + build stamped images (no push, no tags)
./etc/docker/build-and-tag.ps1 -Version v1.0.5 -BaseTag v1.0.4      # v1.0.4 tag must point at 98c2bb7

# real: build, push image + git tag, update the manifest
./etc/docker/build-and-tag.ps1 -Version v1.0.5 -BaseTag v1.0.4 -Push
git push origin --tags
```

## What's already in v1.0.5 vs what is not

Re-measured from `98c2bb7`, `release/v1.0.5` already carries the full security wave, reconciliation,
conditional auth, SoftPOS, refund, getImpayés (24 commits). The **only** thing still dev-only is
**multimerchant** (`AddTerminalParentTerminalId` + host/hosted terminal model). Bring it across as a
focused port onto release — a full `dev -> release` merge double-applies the shared work (125 conflicts,
29 of them duplicated migrations) and must be avoided.

## Follow-up (optional)

- Port the same Dockerfile stamp to the other 4 services + gateways when they next build.
- Add a `GET /api/<svc>/version` endpoint per service returning `/app/build-info.json`, so provenance
  is reachable over HTTP (through the gateway) without docker access.
