# Spec — <short title>

**Intent:** [intent.md](./intent.md) · **Status:** draft | in review | signed-off

## Approach — and why over the obvious alternative
What we will do, in enough detail that the plan can be derived from it. Then the one-paragraph
answer to "why not the simpler/obvious way?" — this paragraph is what reviewers read first.

## Interfaces / contracts affected
| Contract | Kind (REST · gRPC · ETO · DB schema · view · NuGet package · TPE payload · Fatourati wire) | Change | Compatible? |
|---|---|---|---|
| | | | |

Blast radius check: `graphify affected "<symbol>"` output summarised here (or "not applicable — no shared symbol touched").

## Data & environments
- Schema / migration needed? Postgres (dev) and Oracle (release) both? Who authors the Oracle one and where it lands:
- Data scripts (`etc/docker/*.sh`) needed per env, and the order relative to the code deploy:
- Caches to invalidate (Redis keys / TTLs) and how:

## Open concerns (things we are unsure about)
Be blunt. Each item: what we don't know, what would resolve it, who can answer.
- 
- 

## Rejected alternatives
| Alternative | Why rejected |
|---|---|
| | |

## Test strategy (0 regression)
- Unit suites that must stay green (per touched service):
- New tests that prove the change (name them):
- Postman collection (REQ-06) to add/extend in `tests/postman/`:
- Manual smoke (TPE / SoftPOS / backoffice) and on which env:

## Sign-off
| Who | Role | When | Decision |
|---|---|---|---|
| | | | approved / approved-with-changes / rejected |
