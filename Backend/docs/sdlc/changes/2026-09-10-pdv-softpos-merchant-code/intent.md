# Intent — A SoftPOS merchant code on the PDV, carried into the terminal configuration

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-10 |
| **Change folder** | `docs/sdlc/changes/2026-09-10-pdv-softpos-merchant-code/` |
| **Status** | **BUILT + DEPLOYED** (2026-09-15) - code reaches the phone in the TPE configuration payload |
| **Uniqueness** | [uniqueness.md](./uniqueness.md) — read from the LIVE `.132` database. `SerialNumber` has no constraint at all; `Actors` and `PointsOfServices` have only a primary key |

## Raw request (unedited)

> an other intent man featur that should be included in the pdv is the softposmerchantcode wich a code
> taht need to be linked to the pdv in case that pdv has will support tpe softpos that said its need to
> be in the configuration also returned man in this case deeeep dive on how will appplay it man and
> this intentent also add it

## What is being asked

A new field on the PDV, `SoftPosMerchantCode`, set when that point of service supports SoftPOS
terminals, and returned to the device in the terminal configuration response.

## Deep dive — how a PDV field actually reaches a terminal today

There are **three different routes** a PDV-level value takes, and which one you pick decides the
entire size of the change. Verified by tracing every custom field currently on the PDV entity:

| PDV field | In `vw_terminal_configuration2` | In `TerminalConfigurationView` | In `TpeConfigurationDto` | Route |
|---|:--:|:--:|:--:|---|
| `PrintMode` | yes | yes | yes | **A** |
| `PrintReceiptTypes` | yes | yes | yes | **A** |
| `BillGroupId` | no | no | no | B |
| `AccessTokenTtlMinutes` | no | no | no | C |
| `RefreshTokenTtlMinutes` | no | no | no | C |
| `MaxDailyLimit` / `MaxMonthlyLimit` | no | no | no | B (and enforced nowhere — see the [derived-value sweep](../2026-09-10-derived-imprint-not-stored/intent.md)) |

- **Route A — the terminal-configuration view.** `PointsOfServices` → `vw_terminal_configuration2` →
  `TerminalConfigurationView` → `TpeConfigurationDto`. **This is the only route that puts a value in
  the payload the device receives**, so it is the one this request needs.
- **Route B — the gRPC PDV DTO.** `PdvCompleteInfo` / `PdvInfoDto`, read server-side by Payment. The
  device never sees these.
- **Route C — read directly from the entity server-side.** The token TTLs, consumed at session
  issuance.

Only **two** of the six existing custom PDV fields take Route A. It is not the default, and doing it
is more work than adding a column.

### The full Route A change list, in order

Derived from `PrintMode`, which is the closest existing analogue and was traced end to end.

| # | File | Change |
|---|---|---|
| 1 | `Entities/PointsOfServices/PointsOfService.Extended.cs:37` region | The property, in the hand-written custom section, not the Suite-generated base |
| 2 | `Data/MerchantConfigurationDbContext.cs:358` | Column mapping on the `PointsOfServices` entity |
| 3 | Migration, PostgreSQL | `migrate.ps1 -Action add` on `dev`; hand-written, single-purpose |
| 4 | Migration, Oracle | **Hand-authored on the release branch**, per the branch model. Mind the `NVARCHAR2` caps |
| 5 | `vw_terminal_configuration2` | Add the column. The view is provisioned by **raw SQL inside a migration**, and re-provisions on MerchantConfiguration startup, so the view change rides the app deploy |
| 6 | `MenuTests/GoldenMaster/vw_terminal_configuration2.golden.sql` **and its pinned SHA-256** | `TerminalConfigurationViewGoldenMasterTests` compares the migration's live `Up()` SQL against this file. **It will fail, by design** — that gate exists so a silent change to the TPE's data contract cannot ship. Updating it is part of the change, not a workaround |
| 7 | `Entities/Views/TerminalConfigurationView.cs:29` region | Property on the view entity |
| 8 | `Data/MerchantConfigurationDbContext.cs:433` region | Second column mapping, for the **view** entity, in the view's snake_case naming |
| 9 | `Services/TpeConfiguration/TerminalConfigurationAppService.cs` | Compose it into the response, in the relevant `Map*Config` method |
| 10 | `Contracts/…/TerminalConfigurations/TpeConfigurationDto.cs` | The field. `MerchantAffiliationDto` (`:95-110`) is the natural home — it already carries `MerchantId`, `MerchantName`, `PdvId`, `PdvName` |
| 11 | `ObjectMapping/MerchantConfigurationApplicationAutoMapperProfile.cs:98,107` | Both mappings, if the PDV DTOs carry it too |
| 12 | `Entities/PointsOfServices/PointsOfServiceManager.Extended.cs:52,104,172` | Three carry-through sites that copy PDV fields |
| 13 | Back-office create/update DTOs and the PDV form | Someone has to be able to set it |
| 14 | Redis | The resolved terminal configuration is cached. Confirm the invalidation path covers a PDV-field change, or the device keeps the old config for the full TTL |

Add to that a Postman collection asserting the field appears in the configuration response, per REQ-06.

## Design questions that have to be answered first

**1. What is its relationship to `Operator.MerchantCode`?** A merchant code already exists, on the
operator: `Operator.Extended.cs:50`, required and length-capped
(`OperatorManager.cs:43-44`), and it is the key `GetOperatorByMerchantCodeAsync` resolves on. So this
would be the platform's **second** merchant code, at a different level. Is `SoftPosMerchantCode`

- a genuinely different identifier, issued by the acquirer specifically for SoftPOS acceptance, or
- a PDV-level **override** of the operator's merchant code, used when the transacting terminal is SoftPOS?

The answer changes the name, the validation, and whether a fallback to the operator's code exists.

**2. Does it follow nearest-wins?** Every other resolved value in this platform walks Terminal → PDV →
Operator. `BillGroupId` exists on both the terminal and the PDV for exactly that reason. Is this
PDV-only, or does a terminal-level override need to exist from the start?

**3. Should it be conditional on the terminal being SoftPOS? — resolved by question 4's answer below.** The request says "in case that PDV
supports SoftPOS". **`IsSoftPos` is not in the view and not in `TerminalConfigurationView`** — the
terminal configuration currently has no idea whether the terminal is SoftPOS. So either the code is
returned unconditionally to every terminal on that PDV, or `IsSoftPos` gets added to the view as
well, which widens the change and the golden master.

**4. Required, or optional? — ANSWERED 2026-09-11.** The requester settled this and it resolves the
gap I raised: *"its a code related to pdv, and when creating a terminal softpos need to check if that
pdv support or not"*.

**The presence of the code IS the marker that the PDV supports SoftPOS.** Nothing else needs to be
invented, and my worry that the flag lives on the terminal falls away:

- `SoftPosMerchantCode` is nullable on the PDV. Set means this PDV accepts SoftPOS; unset means it
  does not.
- **Terminal creation gains a rule:** creating a terminal with `IsSoftPos = true` on a PDV whose
  `SoftPosMerchantCode` is unset is refused, with its own code.
- The configuration carries the code, and a SoftPOS terminal can only exist where there is one to
  carry, so question 3 resolves too: it can be returned whenever it is set, with no need to add
  `IsSoftPos` to the view.

That makes this **two** pieces of work, not one: the field and its plumbing (Route A), and a new
validation on the SoftPOS branch of terminal creation. The second is where the value actually gets
enforced, and per this sweep's own warning it should land in the same change so the field does not
become a fifth configured-and-ignored PDV value.

**5. What consumes it, and does it reach the Fatourati wire?** This is the one that decides the risk
class. If the device only displays or echoes it, this is a configuration plumbing change. **If it is
ever used to identify the merchant on an outbound transaction, it becomes the same problem as
`AquereurID`** — a merchant identity that must be derived server-side and never trusted from the
device, with the mismatch handling the requester already asked about. The
[entitlement sweep](../2026-09-10-catalogue-entitlement-on-payment/pattern-sweep.md) row 11 records
that MerchantConfiguration still takes `AquereurID` straight from the request body. Do not add a second
merchant identity that can travel client-to-server before that is settled.

## Pattern sweep — "a per-PDV configuration value the device needs"

The shape: a value configured per point of service that has to reach the terminal. Swept the PDV
entity's custom fields and the three routes above.

| Verdict | Where | Note |
|---|---|---|
| **Template to copy** | `PrintMode`, `PrintReceiptTypes` | The only two that take Route A, and therefore the only working precedent for this request. Copy their plumbing exactly. |
| **Same shape, different route** | `BillGroupId` | PDV-level, terminal-overridable, but resolved server-side and never sent to the device. If `SoftPosMerchantCode` turns out to be server-side only, this is the template instead, and the change is a third the size. |
| **Same shape, not plumbed at all** | `AccessTokenTtlMinutes`, `RefreshTokenTtlMinutes` | Configurable per PDV, consumed server-side. Fine, but shows Route A is the exception rather than the norm. |
| **Same shape, plumbed and dead** | `MaxDailyLimit`, `MaxMonthlyLimit`, `CurrentDailyVolume`, `CurrentMonthlyVolume` | Reach Payment's `PdvCompleteInfo` over gRPC and are compared nowhere. **The warning this sweep produces:** adding a PDV field and carrying it to a consumer is not the same as it being used. Whatever consumes `SoftPosMerchantCode` should land in the same change, or this becomes the fifth configured-and-ignored PDV field. |

**Searched and found clean.** No existing per-PDV *code* field other than `BillGroupId`, so there is
no naming collision inside the PDV. The collision risk is with `Operator.MerchantCode`, which is
question 1.

## Known constraints

- Schema change on both provider lines, plus a view change, plus the golden master and its SHA-256.
- The view re-provisions on MerchantConfiguration startup, so the view and the app deploy together.
- The terminal configuration is a device-facing contract. Adding a field is additive and safe for
  existing clients; making it required or changing a status is not.
- 0 regression, a test that fails without the change, and a Postman collection asserting the field in
  the configuration response.

---

# BUILD STATUS — 2026-09-14

**Built, tested and applied to `.132`.** Full gate: **1 614 passed, 2 failed** — the two are the
pre-existing `AdministrationService` template tests, proven pre-existing by stashing this work and
re-running.

## Decisions taken, and the two I assumed rather than blocked on

Locked by the requester: **Route A** (into the terminal configuration the device receives),
**PDV-only** (no terminal-level override), nullable, **presence is the SoftPOS-capability marker**,
and terminal creation refuses a SoftPOS on a PDV without one.

Two of the design questions above were still open. Rather than stop, both were answered explicitly:

**Q1 — relationship to `Operator.MerchantCode`: a genuinely distinct identifier, with NO fallback.**
Falling back to the operator's code would make every PDV under that operator look SoftPOS-capable,
which destroys the only signal this field carries. The two are separate codes at separate levels.

**Q5 — outbound only.** It is composed into the configuration the server sends a device and is never
read back off a request. The intent's own warning applies: a merchant identity that can travel
client-to-server is the `AquereurID` problem, and this must not become a second one. Nothing in this
change accepts it as input.

## What shipped

| # | Change | Where |
|---|---|---|
| 1 | `SoftPosMerchantCode` on the PDV entity | `PointsOfService.Extended.cs` |
| 2 | Column mapping + 50-char cap | `MerchantConfigurationDbContext.cs`, `PointsOfServiceConsts.cs` |
| 3 | Column migration | `20260914125000_AddSoftPosMerchantCodeToPointsOfServices` |
| 4 | View migration | `20260914130000_AddSoftPosMerchantCodeToTerminalConfigView` |
| 5 | Golden master re-baselined — SQL, SHA-256, byte/line counts, 23→24 columns | `MenuTests/GoldenMaster/` + `TerminalConfigurationViewGoldenMasterTests` |
| 6 | View entity property + snake_case mapping | `TerminalConfigurationView.cs`, `MerchantConfigurationDbContext.cs` |
| 7 | `softpos_merchant_code` on the device payload | `TpeConfigurationDto.MerchantAffiliationDto` |
| 8 | Composed into the response | `TerminalConfigurationAppService.cs` |
| 9 | `soft_pos_merchant_code = 30` on the PDV gRPC message, **4 proto copies** | `merchantconfig.proto` ×4 |
| 10 | Carried on both PDV DTOs + both explicit AutoMapper profiles | MC and POSAuth contracts |
| 11 | **The rule**: `GuardPdvAcceptsSoftPosAsync` + `PdvDoesNotAcceptSoftPos` | `TerminalsAppService.Extended.cs` |
| 12 | 3 capability tests + harness `GivenSoftPosCapablePdv` | `POSAuthentication.Tests` |

## Three things worth knowing

**The proto field is `soft_pos_merchant_code`, not `softpos_merchant_code`.** Both mapping hops are
AutoMapper by convention, and protobuf generates `SoftposMerchantCode` (lowercase p) from the latter,
which would not match `SoftPosMerchantCode` on either DTO. The JSON name the device sees is still
`softpos_merchant_code` — that one is set explicitly and is independent.

**The view column is APPENDED, not placed beside `print_receipt_types` where it reads better.**
PostgreSQL's `CREATE OR REPLACE VIEW` matches existing columns positionally and can only add at the
end; a mid-list insert fails with `cannot change name of view column "ntfy_server_url" to
"softpos_merchant_code"`. The first version did exactly that and **would have failed on every
database that already had the view** — found by applying it, not by reading it.

**A SoftPOS request naming NO PDV is let through, logged as `SOFTPOS_PDV_CAPABILITY_UNCHECKED`.** A
SoftPOS with no point of service has nothing to hold a code and arguably should be refused, but "the
back office sent no PDV" is a long-standing tolerated shape on every terminal route. Closing it here
would tighten a rule nobody asked to tighten, under cover of a different change. The gap is logged
and left as its own decision.

The capability guard is **mutation-proven**: disabling the call failed
`CreateWithActor_SoftPosOnAPdvWithNoSoftPosMerchantCode_IsRefused`, and only that test. Reverted.

## Applied to `.132`

`PointsOfServices.SoftPosMerchantCode` `character varying(50) NULL`, and the view carries
`softpos_merchant_code`. **View row count 127 before and after — the grain is unchanged**, which was
the thing to check: this adds one projected column to an existing SELECT, with no new join, no new
`GROUP BY` and no predicate. Zero PDVs are marked SoftPOS-capable, which is correct: none has been
issued a code yet.

## Still open

Oracle twins of both migrations (hand-authored on the release branch per the branch model — and note
MerchantConfiguration DOES have Oracle migrations, in `.migrations_backup/Oracle/`, swapped by
`migrate.ps1`); the back-office create/update DTOs and PDV form so someone can set the value; the
Redis invalidation check for a PDV-field change; and the Postman collection per REQ-06.
