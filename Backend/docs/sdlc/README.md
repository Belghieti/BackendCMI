# SDLC loop — how a change moves through this repo

One page. The rules an agent (or a person) follows for every non-trivial change. Facts about the
repo itself live in [`/AGENTS.md`](../../AGENTS.md); this page is only the *process*.

## The loop

```
intent.md ──► spec.md ──► plan.md ──► implement ──► verify ──► promote
 (what/why)    (how, and    (steps,     (branch off   (tests +    (dev .132 → tar →
               why not the  tests,      dev, small    Postman +   CMI TEST → QA → PROD,
               obvious way) rollback)   commits)      smoke)      same image, never rebuilt)
      ▲            ▲            ▲                                        ▲
   human gate   human gate   human gate                              human gate
```

Artifacts for one change live together in `docs/sdlc/changes/<yyyy-mm-dd>-<slug>/`
(`intent.md`, `spec.md`, `plan.md`), copied from [`templates/`](./templates/). They are committed
with the code so the PR carries its own reasoning.

## Before writing an intent
1. Read the vault note — `~/second-brain/projects/CMIBills-Backend/CMIBills-Backend.md` — and
   `.planning/PROJECT.md`. Decisions recorded there are **binding unless the user overrides them**.
2. Ask the graph before grepping: `graphify-out/GRAPH_REPORT.md`, then
   `graphify query "…"` / `graphify affected "<symbol>"` (blast radius is not visible from one file
   in this microservice mesh). `~/code-brain/CMIBills-Backend/index.md` is the generated wiki.
3. Drill the requester. An intent with open questions is normal; an intent that guesses is not.

## Human gates — mandatory, no exceptions
| Gate | Why it exists here |
|---|---|
| **Spec sign-off before any code** | Two enforcers drifted on `null` because a mirror was written without a spec. |
| **Anything touching auth, secrets, Fatourati wire fields, MAC/key selection, money movement** | Payments platform; a silent semantic change is a production incident. |
| **Any DB migration or data script on any environment** | Dev is Postgres, CMI is Oracle — migrations are hand-authored on the release line; data scripts are `APPLY=1`-gated for a reason. Preview first, show the output, then apply. |
| **Any push outside the machine** — `git push`, Nexus `publish.ps1`, image push to a registry | Irreversible (a NuGet version can never be overwritten). |
| **Any run against a CMI environment (TEST `dev-cmi`, QA, PROD)** | Name the host and the container out loud, get the go-ahead, then act. Prefer read-only diagnosis first. |
| **Deploy / promotion** | The image proven on `.132` is the one promoted. "Rebuild for QA" breaks the guarantee — refuse and promote the existing tar. |

## Definition of done (0 regression)
- Unit suites of every touched service green — and you have **seen** them green (paste the summary line).
- A Postman collection under `tests/postman/` covers the new behaviour **and** the must-keep-working
  cases (REQ-06), run against `.132`.
- TPE/SoftPOS-facing changes: manual smoke on `.132` with a real device or the SoftPOS test rows.
- Rollback procedure written and its commands tested at least once.
- Session written back to the vault (`/save`) — no secrets, `<REDACTED>`.

## Where this loop is intentionally lighter
Typos, comments, doc-only changes, dev-data fixes on `.132`: skip intent/spec, keep the commit
message honest, still run the gate hook.
