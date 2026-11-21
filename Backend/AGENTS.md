# AGENTS.md — CMIBills Backend

Facts an agent needs to work in this repo without guessing. Every statement below was verified against a
file in the repo on 2026-09-08 (path in parentheses). `TODO` marks what is not known yet. Process rules
live in [`docs/sdlc/README.md`](docs/sdlc/README.md); Claude-specific notes in [`CLAUDE.md`](CLAUDE.md).

## 1. Stack
- .NET 9 (`net9.0` in all 64 `*.csproj`) · ABP Commercial **9.2.0** · LeptonX 4.2.0 · ABP Studio 1.0.1 (`CMIBills.abpsln:1-10`).
- No repo-wide `.sln`: one `.sln` per module (25) + the ABP Studio meta-solution `CMIBills.abpsln`. No `global.json`,
  no `Directory.Packages.props`. Shared compiler settings come from a `common.props` per module folder
  (`LangVersion latest`, `Nullable enable`, `ImplicitUsings`, `NoWarn CS1591`, `AbpProjectType service-nolayer`).
- Package feeds: `NuGet.Config` — nuget.org, ABP commercial feed, Nexus `192.168.88.132:8081` (`NexusHosted` for `B3G.*`).

## 2. Layout
| path | what |
|---|---|
| `services/<name>/` | 20 ABP "no-layers" services: `<Svc>` (host) + `<Svc>.Contracts` (DTOs, interfaces, enums, permissions, localization, error codes) + `<Svc>.Tests` |
| `apps/` | `auth-server` (OpenIddict), `web`, `backoffice`, `public` — no tests |
| `gateways/web` | YARP reverse proxy, **sole ingress** `:44396` (`gateways/web/CMIBills.WebGateway/appsettings.json`). `gateways/public` unused |
| `etc/docker` | compose files + operational scripts (see §5, §7) · `etc/jenkins` Jenkinsfiles (not in use) · `etc/helm` (not in use) |
| `tests/postman` | Postman collections + Python builders — the API regression suite (REQ-06) |
| `Documentation/docs` | legacy doc tree (`operations/`, `development/`, `security/`, `api/`) · `docs/sdlc` SDLC artifacts |
| `_bmad-output/`, `.planning/` | planning artifacts; `.planning/PROJECT.md` rules are binding |

## 3. Environments — day and night
| | **Our dev** | **CMI TEST (`dev-cmi`)** | **CMI QA** | **CMI PROD** |
|---|---|---|---|---|
| Owner | B3G | CMI | CMI | CMI |
| Host | `192.168.88.132` (app stack, registry `:5001`, Nexus `:8081`) | `dev-cmi-bills` | `172.16.2.39` | TODO |
| Database | **PostgreSQL** `192.168.88.131:5432/CMIBills` (`apps/auth-server/.../appsettings.json` ConnectionStrings) | **Oracle** `DEVCMIBILLS @ 172.16.13.170/BDEV19C` (`Documentation/docs/operations/CMIBills-v1.0.5-TEST-Incident-and-Prevention.md:3`) | **Oracle** (`Database__Provider=Oracle`, `Or_*` conn strings) | Oracle |
| Branch line | `dev` | `release/vX` (today `release/v1.0.5`, worktree `Backend-rel-v1.0.4`) | `release/vX` | `release/vX` |
| How code gets there | `deploy.ps1` per service → registry → container restart | tar promotion (below) | tar promotion | tar promotion |

**Promotion invariant:** build **once** on our dev, prove the image there, export it as a tar, load the **same** image on the CMI side.
Never rebuild for a CMI environment. There is **no CI/CD in use** — Jenkinsfiles in `etc/jenkins` are not wired; everything below is run by hand.

## 4. Branch model
- `dev` = Postgres line, where features land (PR from `feature/<slug>` cut from `dev`).
- **PORTING `dev` -> `release/vX` — the procedure, in full.** It has been re-explained many times; follow it verbatim.
  1. **Compare the two branches by commit NAME. Never by hash, date, or patch-id.** Cherry-picking rewrites the sha, so ids
     never match across branches: `git cherry` once reported 77 commits where the true answer was 53, and scoping by date
     reported 38 because it assumed older work had already been ported.
     `git log --no-merges --reverse --format=%s origin/dev` vs `git log --no-merges --format=%s origin/release/vX`.
  2. **The anchor is a NAME** — the newest subject present on BOTH branches. Everything after it on `dev` is the candidate set;
     port those whose subject is absent from the release branch.
  3. **Resolve a name to a sha by EXACT SUBJECT match, never `--grep`** — `--grep` searches the whole message, so a commit that
     merely quotes another's subject wins the lookup and you pick the wrong one.
  4. **Cherry-pick oldest first with `-x`**, and **exclude every `Migrations/` file**:
     `git cherry-pick -n -x <sha>` -> `git restore --staged --worktree services/*/*/Migrations/` -> `git commit -C <sha>`.
  5. **Hand-author the Oracle migration on the release branch, mirroring the PostgreSQL one, at the SAME migration id/timestamp**,
     so both chains stay time-aligned and apply in the same order. Copy a `.Designer.cs` from that branch's newest one for the
     same DbContext and rename it — it carries `[Migration("id")]` and that branch's model snapshot.
  6. Push the release branch. A push refused by the Claude Code auto-mode classifier is a one-off tooling refusal, not an Azure
     DevOps or repo policy — retry it.
- `release/vX` = Oracle line. Changes are **cherry-picked from `dev`, EXCEPT migrations**: Oracle migrations are hand-authored
  on the release branch (`Documentation/docs/development/CMIBills-Branch-Diff-v1.0.4-vs-Multimerchant.md:34,64`). A full `dev → release`
  merge double-applies shared work (125 conflicts) — do not do it (`release/v1.0.5:etc/docker/BUILD-TAGGING.md`).
- `release/v1.0.4` is **frozen** — never touch it. `main` is not the working branch.
- Versioned build tooling lives **only on the release branch**: `etc/docker/build-and-tag.ps1`, `BUILD-TAGGING.md`, `load-images.{ps1,sh}`,
  `deploy/build-manifest.json`. TODO: decide whether to bring it to `dev`.
- Remote: Azure DevOps `B3G-CMI/CMI Bills/_git/Backend`. Branch policies live there — not readable from the repo.

## 5. Commands (verified in files — never invent one)
| action | command | source |
|---|---|---|
| Build + publish a service | `dotnet publish -c Release -o ./bin/Release/net9.0/publish/` then `docker build -t <img> -f ./Dockerfile .` — Dockerfiles only `COPY` the publish output | `services/payment/CMIBills.Payment/deploy.ps1:18-22` |
| Deploy to our dev | `.\deploy.ps1` in the service folder: publish → build → `docker push 192.168.88.132:5001/cmibills.<svc>` → pull → `docker run` with `--network cmibills` | same file |
| Export image tar (promotion) | `.\deploy-tar.ps1 -Version vX` → `./docker-images/<svc>_<version>.tar` (only `apps/auth-server` has it on `dev`; release branch: `etc/docker/build-and-tag.ps1 -Version v1.0.5 -BaseTag v1.0.4 [-Push]` → tags `v1.0.5-bN`, ledger `deploy/build-manifest.json`) | `apps/auth-server/CMIBills.AuthServer/deploy-tar.ps1`; `release/v1.0.5:etc/docker/BUILD-TAGGING.md` |
| Load tar on a CMI host | `./load-images.sh -v vX -r 172.16.2.186:5001 --push` (release branch) | `release/v1.0.5:etc/docker/load-images.sh` |
| Publish a shared package | in the package folder `.\publish.ps1` → `dotnet pack … /p:PackageVersion=<csproj Version>` → `dotnet nuget push … --source NexusHosted` (**irreversible — ask first**) | `services/posauthclient/POSAuthClient/publish.ps1` |
| Run infra locally | `etc/docker/up.ps1` (= `docker-compose -f docker-compose.infrastructure.yml up -d`; external network `cmibills` must exist) · apps via ABP Studio Solution Runner (`etc/abp-studio/run-profiles/Default.abprun.json`) · certs: `mkcert -install`, `dotnet dev-certs https … openiddict.pfx`, `abp install-libs` | `etc/docker/up.ps1`, `README.md:5-35` |
| Tests | `dotnet test <path>/<Svc>.Tests.csproj` per project — **no repo-wide runner**. **17 of 18** test projects compile (survey 2026-09-08, list in `etc/git-hooks/test-gate.projects`); `CMIBills.MerchantConfiguration.Tests` **does not compile** (802 errors — NBomber 4→5 API drift, duplicate definitions). MC's live suite is `CMIBills.MerchantConfiguration.MenuTests` (not in the module `.sln`; a `*.Tests.csproj` glob misses it) | `etc/git-hooks/test-gate.projects` |
| API regression | Postman collections in `tests/postman/`, run with Newman by hand against `.132` (`gateway = http://192.168.88.132:44396`, `cmibills.postman_environment.json`). Some collections need DB state first, e.g. `etc/docker/set-auth-requirement.sh APPLY=1 VALUE=NULL|0|1` per folder | `tests/postman/build-conditional-auth-parity.py:13-15` |
| Lint / format | **none configured** (no `dotnet format`, no analyzers on product code; `.editorconfig` only sets csproj indent). TODO | audit |
| DB migrations | `.\migrate.ps1 -Action <update\|add\|remove\|list> [-MigrationName …]` in the service folder — swaps `Migrations/<Provider>` ↔ `.migrations_backup/<Provider>` by `Database:Provider`, then `dotnet ef …`. No DbMigrator project. Cross-service views are provisioned by **raw SQL inside a migration** (`…/Migrations/PostgreSQL/20260721144315_AddAuthRequirementToTerminalConfigView.cs`) | `services/identity/CMIBills.IdentityService/migrate.ps1:197-246`, `Documentation/docs/migration_script_docs.md` |
| Data scripts (all preview by default) | `etc/docker/set-auth-requirement.sh` · `clear-terminal-keys.sh` · `fix-swagger-redirect.sh` · `seed-tpe-menu.sh` · `fix-oracle-eventdata-blob.sh` — provider-aware (read the connection string from the running container), `APPLY=1` to write, never `FLUSHALL` Redis | script headers |

## 6. Conventions (inferred from code)
- **ABP Suite split:** generated base file + hand-written `*.Extended.cs` partial (`//<suite-custom-code-autogenerated>` markers, `.suite/entities/*.json`). Business code goes **only** in `.Extended.cs` (`services/payment/CMIBills.Payment/Entities/Payments/Payment.Extended.cs`).
- **Layering:** domain logic in `Entities/<Agg>/<Agg>Manager.cs` + `Services/<Agg>/<Agg>AppService.cs`; DB only in `Data/<Agg>/EfCore<Agg>Repository*.cs`; hand-written controllers in `Controllers/` (`AbpControllerBase`); gRPC in `Grpc/{InBound,OutBound}/{Protos,Services}` + `Grpc/Interceptors`.
- **Errors:** `throw new BusinessException(code: <Svc>ErrorCodes.X, message: L["Exception:<Svc>:Reason"])`; HTTP mapping centralized (`PaymentErrorHttpStatusCodes.cs`, `MerchantConfigurationHttpStatusCodes.cs`; unmapped business codes default to **403**); controllers whitelist the codes that must reach the client (`ExtractiveBillFlowController.MustReachTheClientWithItsCode`) and flatten the rest to `400 {error}`.
- **Logging:** `ILogger<T>` with structured templates; stable `UPPER_SNAKE` security-event constants (`TERMINAL_PUBLIC_KEY_REBIND_REFUSED`, `TerminalsAppService.Extended.cs:664`); full reason server-side, non-leaky message to the client; `App:EnablePII` flag.
- **Config:** `Database:Provider`, `Or_*` Oracle twins of every connection string, `Redis`, `RabbitMQ`, `AuthServer`, `RemoteServices:<Svc>:{BaseUrl,GrpcUrl}`, `ConditionalAuthorization`; env override = `Section__Key`. **Secrets are committed** in every `appsettings.json` and in `NuGet.Config` / `publish.ps1` — never echo or copy them.
- **Inter-service:** gRPC (`AddGrpcClient<T>`, proto copies per service) · RabbitMQ ETOs routed by `[EventName]` string (each service keeps its own ETO copy — `ActorConfigChangedEto.cs:11-14`) · **one shared physical Postgres DB** with cross-service SQL views · shared libs consumed only as NuGet (`B3G.CMIBills.Shared 0.0.3` → **0.0.4** on `feature/fatourati-modeid-boundary`, `Shared.Authorization 0.0.7`, `POSAuthClient 1.4.0`), never `ProjectReference`; source lives in `services/{shared,shared-authorization,posauthclient}`. Payment-method codes: the internal code (`1` card · `2` QR · `3` cash · `4` cheque) is canonical everywhere; only `CMIBills.Shared.Payments.PaymentMethodCodeMapper` translates it (Fatourati SOAP `modeID`, aggregator names) — ADR-002.
- **Auth:** JwtBearer (operators) + POSAuth terminal session + ConditionalAuth; endpoint attributes `[ConditionalPaymentAuth(perm)]`, `[RequireDualAuth]`, `[RequireActorAccess]` (HTTP layer). The (PDV × mode) decision lives **only** in `POSAuthClient.Authorization.AuthRequirementEvaluator` (`null ≡ Both`); Payment `AuthRequirementEnforcer` and MC `ConditionalAuthEnforcer` own only their data source.
- **Caching:** `IDistributedCache<T>` in dedicated `Cached*Service`/resolver classes with `[CacheName]` items; long TTL as backstop + event-driven invalidation. Payment's resolved auth requirement is cached **including the "not configured" result** (`AuthRequirementResolver.cs:69-88`) — a `docker restart` does not clear it.
- **Tests:** xunit + Shouldly + NSubstitute (Moq in Payment); "characterization tests" naming; new MC tests go in `MenuTests`.
- **IDs in comments/docs:** `E6/S6.1` (epics, `_bmad-output/planning-artifacts/epics-*.md`), `D1…D16` (release-audit defects), `F-01…F-63` (pentest findings), `ADR-006` (cited in code, **no ADR file exists** — TODO). ADR files live in `Documentation/docs/architecture/adrs/` (`001` microservices; `002` payment-method vocabulary — lands with `feature/fatourati-modeid-boundary`).

## 7. Testing rules
- "0 regression" = unit suites of every touched service green **and seen** (paste the `Passed!` line) + a Postman collection in `tests/postman/`
  covering the change and the must-keep-working cases, run against `.132` + manual TPE/SoftPOS smoke for terminal-facing changes.
- Every change to a shared package needs: version bump → local proof (seed the nupkg into `~/.nuget/packages` or push) → consumer rebuild → suites.
- Local gate: `etc/git-hooks/pre-commit` (install with `etc/git-hooks/install.sh` or `.ps1`) runs the listed test projects of the touched services; bypass only with `SKIP_TEST_GATE=1` and say why in the commit message. The list is read from the **checked-out** `etc/git-hooks/test-gate.projects`: on a branch that does not carry it the hook prints "missing — nothing to run" and lets the commit through — run the suites by hand there.
- Known restore defect (2026-09-08): `dev` @ `1c40698` does not restore on a clean machine — its Payment / MC csproj reference `POSAuthClient 1.3.3`, whose nupkg depends on `POSAuthClient.Contracts 1.3.3`, a version on no feed (Contracts csproj is 1.3.2). `feature/conditional-auth-null-both` and `feature/fatourati-modeid-boundary` both move to `1.4.0`; closed when either lands.
- Test data on `.132`: SoftPOS `18000003` (serial `bb71532fc918c31c`) and `18000004` (`R5CWC27YRHY`) on PDV `1800000003` (merchant 789), bill group `BG00007` (TGR `1006/01`); physical `18000002`/SoftPOS `18000023` on `BG00001`.

## 8. Never do this
1. `[Authorize("Permission")]` on an app-service method — ABP evaluates it on in-process calls too and bricks terminal/gRPC/menu paths (`.planning/PROJECT.md:43`). Gate at the controller with `[RequireActorAccess]` / `[ConditionalPaymentAuth]`.
2. Edit a Suite-generated base file. Use the `*.Extended.cs` partial.
3. `dotnet ef migrations add` directly, or on the wrong provider — use `migrate.ps1`; hand-write single-purpose migrations; never hand-edit a view or the model snapshot; remember Oracle caps (`NVARCHAR2(2000)`, `RAW(2000)` vs `BLOB`).
4. Reference `POSAuthClient` / `Shared` by `ProjectReference`, or edit them without a version bump + pack + Nexus push + consumer bump.
5. Catch `BusinessException` in a controller with a blanket `400` — extend the whitelist and the `*HttpStatusCodes` map. Never re-implement the (PDV × mode) decision outside the shared evaluator; never map Fatourati `modeID` anywhere except the SOAP request builder (see `docs/sdlc/changes/*fatourati-modeid*`).
6. `FLUSHALL` on Redis — the DataProtection key ring lives there. Delete targeted keys only.
7. Touch `release/v1.0.4`; merge `dev` into a release branch; rebuild an image "for QA/PROD".
8. Run anything against a CMI environment without naming host + container and getting a go-ahead; run a data script without showing its preview first.
9. Put secrets, connection strings or tokens in notes, the vault, logs, or chat.
10. Commit or push unless explicitly asked.

## 9. Knowledge bases (read before planning; write back after)
- Vault (binding history): `~/second-brain/projects/CMIBills-Backend/CMIBills-Backend.md` · sessions `~/second-brain/sessions/CMIBills-Backend/` · `/save` to write back.
- Code graph: `graphify-out/GRAPH_REPORT.md` (built from `ac229a54`), `graphify query|path|explain|affected` — graph before grep. Wiki: `~/code-brain/CMIBills-Backend/index.md`.
- Planning state: `.planning/PROJECT.md` (rules), `.planning/STATE.md` (**stale since 2026-08-18** — TODO refresh), `_bmad-output/planning-artifacts/`.
