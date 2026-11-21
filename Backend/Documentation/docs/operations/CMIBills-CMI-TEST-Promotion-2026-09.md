# Mise en CMI TEST (`dev-cmi`) — error contract + scope guards

**Date:** 2026-09-14 · **Source:** `dev` (this session's work) · **Target:** CMI TEST, host `dev-cmi-bills`, Oracle `DEVCMIBILLS @ 172.16.13.170/BDEV19C`

What is being promoted, in what order, and the three things that will bite if they are skipped.

## What goes

| Commit | What |
|---|---|
| `a035d8a` | Error contract — gRPC refusals keep their status and carry their code on trailers |
| `bccd5fa` | Deploy proof + two Postman premises corrected |
| `dd63ddf` | Scope guard phase 1 — six action paths in Payment, UserActorAssignments writes |
| `f3cede9` | Sweep rows 7-14 verified (docs only) |
| `bf062d1` | Scope guard phase 2 — sweep rows 7, 8, 10, 13, 14 |
| `1b1a7ae` | Bill-create guard + write-gate coverage tests |

**No migration in any of them.** That is the single fact that makes this promotion cheap: per the
branch model, migrations are the one thing that cannot be cherry-picked and must be hand-authored on
the release branch for Oracle. There are none here, so the cherry-pick is clean.

## The route, and why it is not "deploy dev to dev-cmi"

`dev` is the PostgreSQL line. CMI TEST runs the **release line on Oracle**. Code reaches `dev-cmi`
through `release/v1.0.5`, never from `dev` directly, and it reaches it as a **tar of the image that
was already proven on `.132`** — never a rebuild. Rebuilding for a CMI environment is explicitly on
the never-do list, because then the artifact that was tested is not the artifact that ships.

```
dev  --cherry-pick-->  release/v1.0.5  --build-and-tag-->  image  --docker save-->  tar
                                                                                     |
                                                            dev-cmi  <--load-images--+
```

## Step 0 — preconditions

- [ ] `dev` pushed, and everything below already deployed and verified on `.132`.
- [ ] **Drift truth-table run against `.131`** before touching `dev-cmi`. This is a standing rule from
      the v1.0.5 TEST incident: environment schemas have drifted out of step with `__EFMigrationsHistory`
      before, and the history being "ahead" of the schema is exactly how that outage started.
- [ ] The `dev-cmi` duplicate-serial problem resolved or knowingly accepted. Two live rows hold
      `a07b21dfac8182a3`, so `FindAsync` throws and **every SoftPOS login on that box returns a generic
      401 today**. It is a data fault, unrelated to this code, but it will make any post-deploy smoke
      test look like a regression if it is still there.

## Step 1 — cherry-pick to `release/v1.0.5`

Cherry-pick the six commits in order. `release/v1.0.5` exists on `origin`.

Three things already on the release branch, checked rather than assumed:

| Symbol | On `release/v1.0.5`? | Consequence |
|---|---|---|
| `EnsurePaymentInCallerScopeAsync` | **yes**, 1 file | The F-17 guard already exists there; phase 1 adds call sites to it, so it applies on top |
| `ActorIdProperty` | yes, but only in **Payment** (3 files) | MerchantConfiguration's copy lacks it there too, exactly as on `dev`. The port applies cleanly |
| `GrpcErrorTrailers` | **no** | New files, no conflict |

Expect conflicts only where this session also edited surrounding lines. Nothing structural.

## Step 2 — build and tag on `.132`

The versioned tooling lives **only on the release branch** — `etc/docker/build-and-tag.ps1`,
`BUILD-TAGGING.md`, `load-images.{ps1,sh}`, `deploy/build-manifest.json`. It is not on `dev`, which is
why this step happens from a `release/v1.0.5` checkout.

Four services: `payment`, `merchantconfiguration`, `posauthentication`, `notification`. They ship as
**one image set** — the trailer contract spans all four, and the gRPC interceptor fix is in all four
copies.

Record the resulting `-bN` tags in `deploy/build-manifest.json`. That ledger is what tells you later
which image carries which code.

## Step 3 — export and load

Export each image as a tar and load it on `dev-cmi`. Do not rebuild there.

## Step 4 — restart, in this order

MerchantConfiguration first, then Payment, then POSAuthentication and Notification.

**Order is not arbitrary.** MerchantConfiguration is the gRPC *server* whose refusals change; Payment
is the *client* that translates them. Either order works — the trailer is additive in both directions,
a new client reads nothing from an old server and an old client ignores a trailer it does not know —
but starting with the server means the first Payment request after its own restart already meets the
new contract.

## Step 5 — verify

**The gRPC probe is the one that matters**, because it is the only thing that ever proved this fix
end to end. Generate a stub from the service's own `merchantconfig.proto` with `grpcio-tools`, then:

```
GetOperatorByActorId("3fa85f64-5717-4562-b3fc-2c963f66afa6")
```

| | Before | After |
|---|---|---|
| status | `INTERNAL` | `NOT_FOUND` |
| detail | `{"Code":null,"Message":"An internal error occurred during your request!"}` | `Operator with ActorId … not found` |
| trailers | none | `x-cmibills-error-code: MerchantConfiguration:Operator:NotFound` |

**Run it from inside the box.** On `.132` the gRPC ports are published; on a CMI environment they are
deliberately not, which is the network isolation that substitutes for gRPC auth. Do not open them.

Then:

- [ ] `tests/postman/cmibills-error-contract.postman_collection.json` against the CMI gateway. Expect
      the same **two** known failures seen on `.132`: a validation 400 with a null code, and a 401
      whose message is the generic string. Both are open findings this change does not fix. Anything
      else is a regression.
- [ ] A terminal cannot act on another terminal's payment. Confirm, cancel, status and QR.
- [ ] `GetBillsByGroupCodeAsync` now refuses without a token. **This route was anonymous** and closing
      it is the one change here that an existing integration could notice.
- [ ] A TPE smoke: SoftPOS login, terminal configuration, one payment.

## What could break, honestly

**The scope guards refuse callers that used to succeed.** That is the intent, but it means any
legitimate caller relying on the old looseness stops working. The one known wide caller is a
multi-merchant box, and the resolver already covers it — verified in the code and pinned by a test.
Anything else is a case nobody predicted, which is why this needs watching rather than assuming.

**The 37 gRPC statuses change.** A caller that retried on 5xx and gave up on 4xx now sees `NotFound`
where it saw `Internal`. All in-repo callers are handled; nothing outside B3G calls that surface.

**The anonymous bill-group route closes.** If anything was quietly relying on it, it stops. That is
the correct outcome and it is also the most likely source of a surprise ticket.

## Rollback

Redeploy the previous image tags for the four services from `deploy/build-manifest.json`. There is
nothing else to undo: no schema change, no data script, no cache whose shape changed.

**Partial rollback is safe.** Rolling back only MerchantConfiguration leaves Payment translating an
`RpcException` that no longer carries a trailer; `ReadCode` returns null for that and the translator
falls back to the status. There is a test for exactly that case.

**The signal:** a legitimate caller newly refused with `PAYMENT_NOT_FOUND`, or a back-office user
refused on an actor they own.

## Not in this promotion

The localization work (155 of 156 codes have no entry, so every `BusinessException` message is
replaced by the generic string), the POSAuthentication HTTP status map (every one of its codes answers
403 today), and the conditional-auth "which factor" codes, which depend on both. Recorded in
`docs/sdlc/changes/`.
