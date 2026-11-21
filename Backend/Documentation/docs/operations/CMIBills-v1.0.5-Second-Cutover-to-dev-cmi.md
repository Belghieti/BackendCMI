# CMIBills v1.0.5 — Second cutover to dev-cmi

**Date:** 2026-09-16 · **Target:** `dev-cmi-bills` (CMI TEST, Oracle `DEVCMIBILLS` @ `172.16.13.170/BDEV19C`)
**Source of truth:** `release/v1.0.5` @ `babc24d` · images built from `8ef0f43`

This note is the companion to [`CMIBills-v1.0.5-TEST-Incident-and-Prevention.md`](CMIBills-v1.0.5-TEST-Incident-and-Prevention.md)
(what happened on 2026-09-03) and [`CMIBills-v1.0.5-Env-Changes.md`](CMIBills-v1.0.5-Env-Changes.md)
(the env delta of the first shipment). It answers two questions and nothing else:

1. **What did we miss the first time** — stated as process misses, not as symptoms.
2. **What is new since** — what this image set carries that the first one did not.

---

## Part 1 — What we missed

The 2026-09-03 cutover failed on one bug that cascaded, plus two unrelated blockers on the same
terminal test. The incident note has the full chain. What follows is the same material re-read as
**misses**, because a symptom list does not tell you what to do differently.

### Miss 1 — We provisioned the schema from a dump instead of running the migrations

**What it cost.** 23 of 24 `EventData` columns landed as `RAW(2000)` instead of `BLOB`. An ABP event
of 4 292 bytes could not be inboxed, so the broker redelivered it forever, `identityservice` wrote a
full EF stack trace on every retry, its container log reached **31 GB**, the 49 GB disk hit 100 %,
Redis could no longer persist its RDB, `stop-writes-on-bgsave-error` rejected **every write across
every service**, and the environment wedged. From the outside this looked like "the TPE will not
connect", which is why the merchant was asked to retry so many times.

```
ORA-12899: value too large for column "DEVCMIBILLS"."ident_EventInbox"."EventData" (actual: 4292, maximum: 2000)
MISCONF Redis is configured to save RDB snapshots, but it's currently unable to persist to disk
```

**The miss is not the drift.** It is that a schema was accepted into an environment without anyone
comparing it, column by column, against a schema that the migrations had actually built. The
migrations were correct the whole time.

**Gate this time.** The `.131` Oracle instance is the verified gold. Run the drift truth-table
against it *before* starting any service, and run:

```bash
./etc/docker/fix-oracle-eventdata-blob.sh            # PREVIEW - lists every EventData column + type
APPLY=1 ./etc/docker/fix-oracle-eventdata-blob.sh    # convert any RAW(2000) -> BLOB
```

Go-live condition: **`remaining non-BLOB EventData: none`**.

### Miss 2 — One service could take the whole disk

There was no per-container log cap, so a single crash-looping service filled 49 GB. Add to
`/etc/docker/daemon.json` **before** starting services:

```json
{ "log-driver": "json-file", "log-opts": { "max-size": "20m", "max-file": "3" } }
```

Then **recreate** the containers so they pick the cap up. ⚠️ Recreating drops the injected CMI cert —
re-run `inject-cmi-cert.sh cmi-ca.crt cmibills_payment` and the same for `cmibills_merchantconfiguration`.

### Miss 3 — A cache was allowed to freeze the application

The cache-Redis ran with RDB snapshots and `stop-writes-on-bgsave-error yes`. A full disk therefore
turned a *cache* into an application-wide write outage. Set `stop-writes-on-bgsave-error no`
persisted in the redis config (not just at runtime), or disable RDB `save` outright — it is a cache,
not a source of truth. Add a disk alert at 80 %.

### Miss 4 — The terminal menu was never seeded

`MenuLines` on the drifted schema held a `string` placeholder, so the terminal menu came up empty.

```bash
APPLY=1 ./etc/docker/seed-tpe-menu.sh    # seeds the 5 real MenuLines from the .131 gold
```

### Miss 5 — Nobody had planned for a device swap

A re-flashed or replaced device presents a new public key, and the F-01 guard refuses an *anonymous*
rebind — correct behaviour, logged as `TERMINAL_PUBLIC_KEY_REBIND_REFUSED` (terminal `12990002`),
surfacing as `verify-reference 400`. It only looked like a defect because nobody had decided in
advance what a swap looks like operationally.

- **TEST:** `./etc/docker/clear-terminal-keys.sh --code <TerminalCode>`, then re-enrol.
- **PROD:** the authenticated re-key endpoint. Never clear keys by hand in production.

### Miss 6 — We could not actually prove which image was where

Found today, while preparing this set. `deploy/build-manifest.json` is the ledger the whole
promotion rule rests on — build once, prove it, ship *that* image. Its only writer,
`build-and-tag.ps1 -Push`, **destroyed it on every run**: `ConvertFrom-Json` returns a
`PSCustomObject`, which is not an `IDictionary`, so the corrupt-file guard on the next line fired
every time and replaced the freshly-loaded ledger with an empty map. The read half of the
read-modify-write never happened, and entries were then written at the object root while the file
keeps services under `services`.

The practical consequence: after any build, the ledger claimed the four services not in that run had
never been built at all. Fixed and the ledger restored (`8153198`). **This is the miss that would
have made every other gate unverifiable**, because "which image is on dev-cmi" had no reliable
answer.

---

## Part 2 — What is new

### Images

Built from `8ef0f43`, pushed to `192.168.88.132:5001`, exported to
`etc/docker/images/v1.0.5/business/`.

| Service | First cutover | **Now** | TAR |
|---|---|---|---|
| `cmibills.payment` | `v1.0.5-b19` | **`v1.0.5-b39`** | `cmibills_payment_v1.0.5-b39.tar` · 353 MB |
| `cmibills.merchantconfiguration` | `v1.0.5-b19` | **`v1.0.5-b39`** | `cmibills_merchantconfiguration_v1.0.5-b39.tar` · 363 MB |
| `cmibills.posauthentication` | `v1.0.5-b14` | **`v1.0.5-b24`** | `cmibills_posauthentication_v1.0.5-b24.tar` · 345 MB |
| notification · thememanagement · identity · filemanagement | `b1` | unchanged | keep the existing TARs |
| authserver · webgateway | `b2` | unchanged | keep the existing TARs |

Each image is stamped and self-identifying:

```console
$ docker run --rm --entrypoint cat cmibills.payment:v1.0.5-b39 /app/build-info.json
{"service":"payment","version":"v1.0.5-b39","commit":"8ef0f43c72b8ef385da8c1717fd9ff4b7600b5aa"}
```

Load with the existing script — it globs the latest `-bN` per service, so it picks this set up with
no edit:

```bash
./etc/docker/load-images-v1.0.5.sh -r <registry> --push
```

> **Two commits sit above the build point** (`8153198`, `babc24d`). Neither is in a service image:
> one is the build script plus the ledger, the other is a comment. The images are `8ef0f43` and the
> ledger says so. Do not rebuild to "catch up" — that would break build-once.

### Database — four new Oracle migrations

None of these existed at the first cutover. All four are additive; all four were applied and verified
against real Oracle on `.131`.

| Service | Migration |
|---|---|
| MerchantConfiguration | `20260914125000_AddSoftPosMerchantCodeToPointsOfServices` |
| MerchantConfiguration | `20260914130000_AddSoftPosMerchantCodeToTerminalConfigView` |
| MerchantConfiguration | `20260916090000_AddBillerTypeAndLogoPaths` |
| POSAuthentication | `20260914120000_AllowSharedTerminalCodePerDevice` |

Two notes that matter on the Oracle chain specifically:

- `AllowSharedTerminalCodePerDevice` cannot use a partial unique index (PostgreSQL-only). The Oracle
  twin installs the same four guarantees through a function-based index over a `CASE`. It is not a
  translation of the PostgreSQL text and must not be reviewed as one.
- `AddBillerTypeAndLogoPaths` adds three nullable columns and **deliberately backfills nothing**.
  On Oracle `''` is stored as `NULL`, so blank and "not yet classified" are the same value on this
  chain — which is the intended reading, and one more reason not to guess a value for existing rows.

### Behaviour — three refusal switches ship ON

This is the single most important line in this document. These did not exist at the first cutover,
and they are baked **`true`** into the image. Loading the TAR changes behaviour whether or not the
env file mentions them.

| Key | Ships | Effect when on |
|---|---|---|
| `Payment:Entitlement:RejectUnentitledBill` | `true` | A payment for a bill outside the terminal's bill group is refused `PAYMENT_BILL_NOT_ENTITLED` instead of logged |
| `Payment:MultiMerchant:RejectDeprecatedOperatorCodeMismatch` | `true` | A body `OperatorCode` disagreeing with the merchant derived from the terminal's PDV is refused `PAYMENT_OPERATOR_CODE_MISMATCH` |
| `MerchantConfiguration:MultiMerchant:…same key…` | `true` | As above, on the MC side |

**Why the entitlement switch is safe to ship on, including on a freshly provisioned schema.** The
figure that matters is not the 5 % of dev payments that would be refused — it is the 32 % for which
no catalogue is found at all. "No catalogue" is **not** a refusal: a terminal that names no bill
group at terminal or PDV level returns `BillEntitlement.NoCatalogue` and is allowed **unchecked**. On
an environment whose bill groups are not configured yet the switch does nothing whatsoever. It only
bites where a group *is* configured and the submitted bill sits outside it.

**The operator switch is the one to look at.** Measured over the last 90 days of dev data, **0 of
192** payments would have been refused, because in every case the declared code either matched or was
absent. That is a clean measurement on *our* data — it is not a measurement of dev-cmi. If CMI's
integrators send a hard-coded operator code that disagrees with the PDV's real owner, this refuses
them on day one.

To ship with any of these off, set it in that node's env and restart the container:

```
Payment__Entitlement__RejectUnentitledBill=false
Payment__MultiMerchant__RejectDeprecatedOperatorCodeMismatch=false
MerchantConfiguration__MultiMerchant__RejectDeprecatedOperatorCodeMismatch=false
```

The value is read from `IConfiguration` on every call, so there is no cache to clear — but the env
var behind it is read at process start, so a restart is still required.

### Packages

| Package | First cutover | Now |
|---|---|---|
| `B3G.CMIBills.POSAuthClient` | `1.3.3` | **`1.4.1`** |
| `B3G.CMIBills.Shared` | `0.0.3` | **`0.0.4`** |

Both are baked into the images; nothing needs to be present on a feed at the CMI side.

### Thirteen intents, none of which existed at the first cutover

`docs/sdlc/changes/` was created after 2026-09-03, so every intent below is new work in this set.

| Intent | What it changes |
|---|---|
| `2026-09-08-actor-payment-mode-create-404` | `ActorPaymentMode` create with an `AuthRequirement` answered 404 — a re-read of an unsaved insert |
| `2026-09-08-fatourati-modeid-boundary` | One internal payment-method vocabulary, translated only at the SOAP wire |
| `2026-09-08-mc-aquereurid-derivation` | Acquirer id derived rather than trusted from the caller |
| `2026-09-09-error-contract-audit` | Every refusal carries a code the caller can act on |
| `2026-09-10-catalogue-entitlement-on-payment` | A payment must be for a bill the actor is entitled to, not merely one that exists |
| `2026-09-10-derived-imprint-not-stored` | The hardware imprint is derived; stop storing it as state |
| `2026-09-10-pdv-softpos-merchant-code` | A SoftPOS merchant code on the PDV, carried into the terminal configuration |
| `2026-09-11-conditional-auth-which-factor` | A conditional-auth refusal tells the terminal *which* factor to obtain |
| `2026-09-11-scope-guard-on-action-paths` | Action paths re-check the caller's scope, not only read paths |
| `2026-09-14-shared-terminal-code-per-device` | One terminal code, many devices — the id stays unique, the code may repeat |
| `2026-09-15-backoffice-ecarts-quick-wins` | Closes the backoffice écarts that were already 90 % built |
| `2026-09-16-biller-type-and-logo-paths` | A declarative biller is a shop; billers and bills carry a logo |
| `2026-09-16-declarative-operator-code-enforced` | The declared operator code is compared, and can now be refused |

---

## Evidence for this set

**Unit suites, `release/v1.0.5`, all green:**

| Suite | Result |
|---|---|
| `CMIBills.Payment.Tests` | `Passed! Failed: 0, Passed: 715` |
| `CMIBills.MerchantConfiguration.MenuTests` | `Passed! Failed: 0, Passed: 331` |
| `CMIBills.POSAuthentication.Tests` | `Passed! Failed: 0, Passed: 522` |

The release counts are lower than dev's 355 and 526 by exactly 24 + 4 tests. Both gaps are
deliberate, documented in the files themselves, and account for the difference precisely: the
PostgreSQL golden-master assertions pin the view's SQL *text* the PostgreSQL way (`DISTINCT ON`,
unquoted aliases, `= true`) and cannot hold on Oracle; what is kept on this chain is the part that
does the real work — the view compared byte-for-byte against a committed artifact regenerated from
the **Oracle** migration.

**Live smoke on `.132` after deploying this code — 6 / 6:**

1. `softpos-login` → 200
2. `tpe-configuration` carries `softpos_merchant_code`
3. a bill outside the group → `403 PAYMENT_BILL_NOT_ENTITLED`
4. the refusal reaches the client **with its code**, not flattened to `400 {error}`
5. the refusal carries a **real localized message**, not the generic string
6. a bill inside the group is not refused by this check

**Postman:** `tests/postman/declarative-separation.postman_collection.json` — 4 folders, 6 requests,
covering the two 2026-09-16 intents plus the must-keep-working cases. Its operator-code assertions
follow `{{rejectsOperatorMismatch}}` rather than pinning one posture, so the collection stays honest
on a node configured either way.

---

## Cutover order

Order matters — the schema and the disk guard go in **before** anything starts, so a drift can never
bomb the disk a second time.

1. Docker log rotation in `daemon.json`; recreate containers; **re-inject the CMI cert**.
2. Redis: `stop-writes-on-bgsave-error no` persisted; disk alert at 80 %.
3. Drift truth-table against the `.131` gold. `fix-oracle-eventdata-blob.sh` preview → `APPLY=1`.
   Gate: **no non-BLOB EventData**.
4. Load the three TARs (`load-images-v1.0.5.sh`), leaving the other six services on their current images.
5. **Decide the three refusal switches** and write the decision into the env files before starting.
6. Start; confirm the four new Oracle migrations applied; `seed-tpe-menu.sh` if `MenuLines` is bare.
7. TPE: if the device was swapped, clear its key and re-enrol.
8. Run the Postman collection against the gateway.

---

*Images and TARs are derived artifacts and are not in git (`etc/docker/images/` is ignored) — they
are rebuildable from `8ef0f43` at any time with `build-and-tag.ps1 -Version v1.0.5 -BaseTag v1.0.4`.*
