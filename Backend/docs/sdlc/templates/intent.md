# Intent — <short title>

| | |
|---|---|
| **Requester** | <name / role> |
| **Date** | <yyyy-mm-dd> |
| **Change folder** | `docs/sdlc/changes/<yyyy-mm-dd>-<slug>/` |

## Raw request (unedited)
> Paste the request exactly as it was made — chat message, ticket text, email. Do not rephrase.

## Problem statement
One paragraph, in the requester's terms: what is wrong or missing today, observable how (log line, screen, test, incident).

## Why now
What forces this now — an incident, a release date, a blocked test campaign, a regulatory/partner (CMI) demand.
Link the incident / log / artifact: <link or path>

## Known constraints
- Environments affected (our dev `.132` Postgres · CMI TEST/QA/PROD Oracle) and which must not change:
- Branch line (dev vs `release/vX`) and whether an Oracle migration will be needed:
- Non-negotiables (0 regression on …, no schema change, no contract change for the TPE, …):
- Binding prior decisions from the vault (`~/second-brain/projects/CMIBills-Backend/`) or `.planning/` that apply:

## Explicitly out of scope
- 
- 

## Open questions for the requester
- 
