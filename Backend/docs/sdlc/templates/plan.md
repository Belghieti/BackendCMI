# Plan — <short title>

**Spec:** [spec.md](./spec.md) · **Branch:** `feature/<slug>` off `dev` · **Target:** dev → (cherry-pick + Oracle migration) → `release/vX`

## Files to change — in order
Each step is one reviewable commit. State the file, the change, and what proves it.

| # | File(s) | Change | Proof (test / build / script output) |
|---|---|---|---|
| 1 | | | |
| 2 | | | |

Shared packages touched (`services/posauthclient`, `services/shared`, `services/shared-authorization`)?
→ version bump · `publish.ps1` (pack + Nexus push, needs go-ahead) · `PackageReference` bump in every consumer · consumers rebuilt.

## Tests that must pass
- [ ] `dotnet test` on: <list the test projects, e.g. services/payment/CMIBills.Payment.Tests>
- [ ] New tests: <names>
- [ ] Postman: `tests/postman/<collection>.json` folders <…> green against `.132` (state set with `etc/docker/set-auth-requirement.sh` etc. as required)
- [ ] Manual smoke: <what, where, by whom>

## Data / env steps (order matters)
1. 
2. 

## Rollback procedure
- Code: redeploy previous image tag `<svc>:<version>` (ledger: `deploy/build-manifest.json` on the release branch) — exact command:
- Data: reverse script / `VALUE=NULL` style revert — exact command:
- Cache: keys to clear:
- Who decides rollback, and the signal that triggers it:

## Human gates in this plan
- [ ] spec signed off before step 1
- [ ] go-ahead before any Nexus push / `git push` / release-branch change
- [ ] go-ahead before any run against a CMI environment (TEST / QA / PROD)
