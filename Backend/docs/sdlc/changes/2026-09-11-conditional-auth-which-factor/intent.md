# Intent — A conditional-auth refusal must tell the terminal which factor to obtain

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-11 |
| **Change folder** | `docs/sdlc/changes/2026-09-11-conditional-auth-which-factor/` |
| **Status** | **BUILT + DEPLOYED** (2026-09-15) - POSAuthClient 1.4.1 on Nexus; three codes proven live on .132 |
| **Depends on** | [error-contract audit](../2026-09-09-error-contract-audit/intent.md) — new codes are useless without a status map entry and a localization entry, see Constraints |

## Raw request (unedited)

> help the user know wich of the auth need to do terminal or user man this in the tpe in the
> conditionioneel auth , its allways 401 wich is good but what the tpe need to do authenticate user or
> terminal what you solution architucture this is an other intent

## Problem statement

Conditional auth answers a uniform 401, which is right. But the refusal does not say **which factor
is missing**, so the device cannot act on it.

The requester confirmed the consequence: **the TPE always prompts for operator login.** That is the
right guess most of the time, because the user leg is the data-driven one. It is the wrong guess
exactly when the terminal session is the thing that died — and then the operator is asked to log in,
does so, and is refused again, with no path out.

### The server already knows the answer and throws it away

`AuthRequirementEvaluator.Evaluate` returns a decision carrying five facts:

```
RequiresUser / RequiresTerminal      what this (PDV × mode) demands
UserSatisfied / TerminalSatisfied    what the caller actually presented
DenyReason                           a precise human-readable string
```

`HasLiveTerminalSession` (`:143-165`) already separates three terminal states: no principal at all,
a principal with no terminal id, and a terminal id whose session has **expired**.

Both enforcers then log every one of those fields and send the caller a code and a generic message:

```csharp
_logger.LogWarning("Auth requirement NOT satisfied. PDV={Pdv} Mode={Mode} RequiresUser={RequiresUser} "
                 + "RequiresTerminal={RequiresTerminal} Source={Source} Reason={Reason} …", …);

throw new BusinessException(
    code: PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED,
    message: _localizer["Exception:Payment:AuthRequirementNotSatisfied"]);
```

`AuthRequirementEnforcer.cs:146-155`, and `ConditionalAuthEnforcer.cs:104-109` in MerchantConfiguration
does the same. **Nothing needs to be computed. The information exists at the point of refusal and is
written to a log the device cannot read.**

One structural fact that simplifies the design: the terminal leg is **baseline only**, taken from the
`clientType` configuration, and the stored Terminal bit is deliberately ignored
(`AuthRequirementEvaluator.cs:95-96`). So for a given TPE build the terminal requirement is constant;
only the user requirement varies per PDV and mode.

## Decisions taken with the requester

| # | Question | Decision |
|---|---|---|
| 1 | What does the TPE do today? | Always prompts operator login. It has no terminal-recovery branch driven by the refusal. |
| 2 | How should the server say which factor is missing? | **Distinct error codes.** The TPE already branches on code everywhere else, and it needs no new response shape. |
| 3 | Is disclosing the missing factor acceptable? | **Only when a terminal session is already present.** An anonymous caller keeps the opaque 401. |
| 4 | Distinguish an expired session from no session? | **Yes.** Expired means silently re-login and retry; never enrolled means provisioning, and the two need different recovery. |

### Resolving the tension between 3 and 4

Taken literally, decision 3 would suppress decision 4: an expired session is not "present", so the
expired case would get the opaque code and the TPE could never tell it from "no session".

The evaluator makes the resolution obvious. **The disclosure gate is whether the caller presented a
terminal identity at all, not whether it is still valid.** `principal.GetTerminalId()` non-empty
means this is a device we issued a token to — it has proved it is provisioned, even if the session
has since expired. No terminal id means anonymous, and anonymous keeps the opaque refusal.

That satisfies both decisions with no compromise. **Flagging it as derived by me, not given by the
requester** — it needs a yes before the spec.

## Proposed shape

| Caller state | Code | What the TPE does |
|---|---|---|
| Terminal id present, session live, operator missing | `…_USER_AUTH_REQUIRED` | Prompt operator login, then retry. What it already does. |
| Terminal id present, session expired | `…_TERMINAL_SESSION_EXPIRED` | Re-run the login flow silently, retry once, no operator prompt. |
| No terminal identity at all | the existing `…_AUTH_REQUIREMENT_NOT_SATISFIED` | Unchanged, opaque. Also the fallback for clients that do not know the new codes. |

Each service raises its own vocabulary, per the error-contract decision that a service never leaks
another's namespace: `PAYMENT_*` in Payment, `MerchantConfiguration:Auth:*` in MerchantConfiguration.
All map to **401**, so no status changes and no deployed client breaks.

Keeping the old code as the anonymous and legacy answer is what makes this purely additive.

## Pattern sweep — "the server computes a precise reason, logs it, and sends a generic one"

Standing rule: name the shape, not the instance. This one is everywhere on the TPE-facing auth
surface, which is the worst place for it, because the device is unattended and cannot ask a person.

| Verdict | Where | What is discarded |
|---|---|---|
| **CONFIRMED — this intent** | `AuthRequirementEnforcer.cs:146-155` (Payment), `ConditionalAuthEnforcer.cs:104-109` (MC) | Five fields logged, one opaque code sent. |
| **CONFIRMED** | `TPEAuthenticationController.cs:221-234` — the `AuthenticationFailed()` helper | Logs the real business code, returns `{ error = "authentication_failed", message = "Authentication failed." }`. Deliberately opaque, which is defensible for a login endpoint, but it is the same discard. |
| **CONFIRMED — worse** | `TPEAuthenticationController.cs:174-196`, the `verify-reference` catch | Returns a 400 built from the exception **and logs nothing at all**. Yesterday's `INVALID_TERMINAL_IMPRINT` debugging cost an afternoon for exactly this reason. |
| **CONFIRMED** | `SoftPosLoginService.cs:171` | Duplicate serials make `FindAsync` throw; the caller gets a generic 401. The real cause, two rows sharing a serial, appears only in a stack trace. Live on dev-cmi right now. |
| **Related, already recorded** | 155 of 156 error codes have no localization entry | Even a code that reaches the client arrives with `"An internal error occurred during your request!"`. See the [error-contract audit](../2026-09-09-error-contract-audit/audit.md) §L2. |

**Searched and found clean.** The extractive and declarative controllers propagate their codes to the
client through the F-54 envelope and the `MustReachTheClientWithItsCode` whitelist, which is the
correct pattern and the one this change should copy.

**What the sweep changes.** This is not one endpoint's problem. The whole TPE auth surface discards
its own diagnosis. I would scope the change as "the conditional-auth refusal", as asked, but write
the rule once so the other three rows can adopt it, rather than solving it a fourth time by hand.

## Known constraints

- **A new code is inert without two other entries.** It needs a row in the service's HTTP status map,
  or it answers ABP's default 403 instead of 401, and a localization entry keyed by the code, or the
  message is replaced by the generic string. Both are findings of the error-contract audit, which is
  why this intent depends on it.
- Additive only. The old code remains for anonymous callers and for TPE builds that do not know the
  new ones, so nothing deployed breaks.
- The TPE app has to implement the terminal-recovery branch. Backend-only, this changes nothing the
  operator sees.
- 0 regression, a test that fails without the change, and a Postman collection asserting the code for
  each of the three caller states.

## Open question for the requester

The disclosure gate derived above — terminal identity presented, rather than session valid — needs
confirming. It is the one design point I decided rather than asked.

---

## Build record — 2026-09-15

**Status: BUILT.** All four decisions implemented as specified. The open question below was answered
by the requester as part of "build it in full", and the derived disclosure gate was kept as written.

### Where the decision lives

`MissingAuthFactor` and its classifier sit in **POSAuthClient**, beside `AuthRequirementDecision` —
the same reason the decision itself lives there. Two hand-written copies is exactly how Payment and
MerchantConfiguration drifted on `null`, and "which factor is missing" is the same kind of rule.

| value | meaning |
|---|---|
| `None` | the requirement is satisfied |
| `Undisclosed` | refused, and deliberately not saying why (no terminal identity presented) |
| `User` | device fine, operator missing — prompt operator login, retry |
| `TerminalSessionExpired` | device provisioned, session lapsed — re-login silently, retry once |

`Undisclosed` is also the fallback for any state the classification does not model, so a future
evaluator change degrades to silence rather than to a wrong recovery instruction.

### The gate

As derived: **terminal identity presented**, not session validity. A non-empty terminal id means a
device we issued a token to. Gating on validity would fold the expired case back in with the
anonymous one — the single case worth telling apart.

### Codes

| caller state | Payment | MerchantConfiguration | status |
|---|---|---|---|
| live device, operator missing | `PAYMENT_USER_AUTH_REQUIRED` | `MerchantConfiguration:Auth:UserAuthRequired` | 401 |
| device provisioned, session expired | `PAYMENT_TERMINAL_SESSION_EXPIRED` | `MerchantConfiguration:Auth:TerminalSessionExpired` | 401 |
| anonymous / unmodelled state | `PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED` | `MerchantConfiguration:Auth:RequirementNotSatisfied` | 401 |

Additive: the old code remains, all six map to the same 401, and no deployed TPE changes behaviour
until it opts in.

### The dependency paid off twice

This intent depended on the error-contract audit because a new code is inert without a status-map row
and a localization entry. Both halves bit, and both were caught by tests rather than in the field:

- **The status-map row.** `ExtractiveErrorContractTests` failed the moment the two 401 codes were
  added, because the extractive controller's blanket catch flattens any code not on its whitelist to
  `400 { error }`. Without that, a device would have read "malformed request" instead of the recovery
  instruction — the exact failure this intent exists to prevent.
- **The localization entry.** Payment's codes carry no colon, so ABP's namespace rule never fired and
  every message was the generic string. Fixed service-wide by `PaymentErrorMessageLocalizer` rather
  than per code. MerchantConfiguration's codes are already colon-namespaced, so its entries work.

### Package

`B3G.CMIBills.POSAuthClient` **1.4.0 → 1.4.1**, and `.Contracts` with it — the packed nuspec makes
POSAuthClient 1.4.1 depend on Contracts **1.4.1**, the same shape as the old 1.3.3 restore defect if
only one is published. **Both must go to Nexus together.**

Proven before any push by seeding the packed nupkgs into the NuGet global packages folder with a
`.nupkg.metadata`. `B3G.*` is source-mapped exclusively to NexusHosted, which is the right policy and
not one to weaken for a proof run; the global folder is consulted ahead of every source, so both
consumers built and tested against the real package with nothing published.

### Tests

| where | what |
|---|---|
| `POSAuthClient.Tests/Authorization/MissingAuthFactorTests.cs` | the three states, the gate, and that the server-side reason is unchanged — 8 tests |
| `CMIBills.Payment.Tests/.../AuthRequirementEnforcerTests.cs` | code per state, plus the body/claim mismatch staying opaque — 4 tests |
| `CMIBills.MerchantConfiguration.MenuTests/.../ConditionalAuthEnforcerTests.cs` | the same four, MC vocabulary |
| `tests/postman/which-auth-factor.postman_collection.json` | 9 requests, 5 folders, both services, 401 **and** code asserted on every one |

`ShouldDeny` in the MC suite required a deliberate change: it asserted the single opaque code and
went red across eight cases. That was the test binding the RULE to one wording of the answer, so it
now accepts any refusal code and four new tests pin which code each state gets. A change to the
client contract now reads as a contract change, not as eight unrelated rule failures.

**Gate: 1664 passed** (from 1640). The two `AdministrationService` failures reproduce identically at
`origin/dev` on untouched code.

### Not done

- Nexus push of both packages — irreversible, awaiting the go-ahead.
- Deploy to `.132` — after the push, so no image can carry a package version no feed has.
- The TPE app still has to implement the terminal-recovery branch. Backend-only, this changes nothing
  the operator sees until the device uses it.
