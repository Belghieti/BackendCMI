# Intent — close the backoffice écarts that are already 90 % built

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills), relaying the backoffice developer |
| **Date** | 2026-09-15 |
| **Change folder** | `docs/sdlc/changes/2026-09-15-backoffice-ecarts-quick-wins/` |
| **Source document** | `SPECIFICATION_BACKEND_ECARTS_METIER.md` (backoffice dev) + our verified reply, `~/Downloads/REPONSE_BACKEND_ECARTS_METIER.md` |

## Raw request (unedited)

> if teh cahnegs easy can we do them befor we sedn man do it as the inetent flow if it possible and
> implemnt them man using the sdlc

## Problem statement

The backoffice developer sent eight "écarts" between the validated mockups and the API. Verified
against the code and the `.132` database, most of them are **not missing features** — they are
existing capability that is either unexposed, exposed only to a terminal session, or exposed on a
route he did not know to look at. Three of them are small enough to close before the reply is even
sent, which turns a specification round-trip into a fait accompli.

What is actually missing, per écart:

| écart | what is genuinely absent |
|---|---|
| 2 · transactions par PDV | `Payment.PdvCode` exists and is populated (**4 109 / 4 110 rows**, 9 PDVs) but is on neither `PaymentDto` nor `GetPaymentsInput` |
| 1 · créanciers d'un PDV | the resolution exists and supports `entityType="PDV"`; the **grouped-by-biller** shape exists only behind the terminal-gated declarative route |
| 5 · sessions d'un terminal | `SessionTokenService.GetActiveTokensForTerminalAsync` exists and returns everything the mockup needs; there is no HTTP route over it |

## Why now

- The reply to the backoffice dev is written and about to go out. Shipping the three closures with it
  means he unblocks four screens on the same day instead of after a spec cycle.
- All three are additive. None changes an existing response shape, an auth decision, or a wire
  contract — which is what makes them safe to batch. Today already produced three regressions from
  changes that *looked* additive and were not (`bf062d1`); the distinction this change rests on is
  that nothing here removes or narrows anything.

## Known constraints

- **`SessionTokenInfo` carries the session `Token` itself.** A list endpoint must project, never
  serialise the object. Related: the vault already records that this token is stored in Redis in clear
  and has been logged.
- **`entityId` means different things per `entityType`** in `GetBillsByActorCoreAsync`: the terminal
  branch takes an **ActorId**, the PDV branch takes the **PointsOfService Id**. Any new PDV-facing
  route must say which, and its actor-access gate must agree with its body — the mismatch between
  those two is precisely what broke `/declarative/forms/bills/{billId}` this morning.
- Payment's `GetListAsync` / `GetCountAsync` already carry ~16 optional filter parameters. Adding one
  more is additive but must be defaulted, or every existing caller breaks.
- `Payment.PdvCode` is a **code string**, not a GUID, and 405 live rows have it empty. The contract
  must be `pdvCode`, and the empty case must be a normal answer rather than an error.
- 0-regression definition applies: suites green and seen, a Postman collection under `tests/postman/`,
  rollback written.

## Explicitly out of scope

- **Closing the anonymous read** on `cached-terminal-configuration/by-terminal-id/{terminalId}`
  (200 with real terminal data, no token). It is the most urgent finding in the reply, but it is an
  **auth change** — a named human gate in `docs/sdlc/README.md`, and the exact move that caused two of
  today's three incidents. It gets its own intent, its own in-process-caller sweep, and its own
  sign-off.
- Creating `ActorRelationType PDV_BILLER_SCOPE`. Decided against: BillGroups already answers the
  question and a third source of truth would make the requested referential integrity unenforceable.
- Aggregation routes (écarts 6 · 7), PDV branding writes (écart 4), the TPE consultation role
  (écart 3), receipts contract (écart 8). All real, none of them one-sitting work.
- Anything on a CMI environment. Dev `.132` only.

## Open questions for the requester

1. **Is the grouped-by-biller shape actually needed**, or does the flat list of a PDV's authorised
   créances — already callable at `GET /bills/bills-by-actor/{entityId}?entityType=PDV` — carry the
   screen? If the flat list is enough, item B drops out of this change entirely.
2. The backoffice dev's proposed session contract includes `userId` / `userName`. **A POS session has
   no user** — it belongs to a terminal. Confirm that dropping those two fields is acceptable rather
   than inventing them.
3. Should `pdvCode` also be exposed on `PaymentHistoryDto` (the TPE-facing history shape), or only on
   the backoffice `PaymentDto`? Defaulting to backoffice-only, since the TPE already knows its own PDV.
