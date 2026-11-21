# Intent — a declarative biller is a shop, and both billers and bills get a logo

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-16 |
| **Status** | **BUILT** — migration applied on dev Postgres, nothing backfilled |

## Raw request (unedited)

> also we need to add a logopatb attributes in the biller i guess and in the bill also i guess man
> not sure about also i need to add a separation or type of the biller declarative cause even we
> store it like that man its actually a merchant and the bills store so i need to be sure that this
> separation and the get biller and bills in declarative return only this man

## The problem

Extractive creditors and declarative merchants are stored in the **same `Billers` table**, and
nothing distinguished them. A declarative "biller" is not a creditor at all — it is a **merchant**,
and its "bills" are the **articles it sells**. The declarative catalogue read could therefore hand a
terminal a water company next to a corner store, because it had no way to tell which was which.

## What changed

Three nullable columns, one filter.

| column | table | what |
|---|---|---|
| `BillerType` | `Billers` | `EXTRACTIVE` (a creditor) or `DECLARATIVE` (a merchant). NULL = not yet classified |
| `LogoPath` | `Billers` | path to the shop/creditor logo |
| `LogoPath` | `Bills` | path to the article's own picture |

`LogoPath` is a **path, not an image**, on purpose: the file is served by the file service, and the
column has to stay small enough to ride in a catalogue payload a TPE downloads every time it opens
the menu. Separate columns on both entities because on the declarative side a shop has a logo and
each article has its own picture; on the extractive side the bill's is usually null and the biller's
logo is what shows.

## The filter, and why it is shaped this way

The declarative read (`GetBillersWithBillsByActorAsync` → `GroupBillsByBillerAsync`) now drops any
biller **explicitly marked `EXTRACTIVE`**.

It does **not** filter on "is `DECLARATIVE`". That distinction is the whole safety property:

- Every row that predates this column is `NULL`. Filtering on `== DECLARATIVE` would have blanked
  the declarative menu on **every environment the moment this deployed**.
- Dropping only explicit `EXTRACTIVE` means today nothing changes, and the filter becomes exact as
  the data is classified — at which point "unclassified" is the empty set.

Dropped billers are logged with their ids, so classifying the data can be verified from the logs
rather than guessed at.

**Extractive reads are deliberately untouched.** The request was about the declarative catalogue, and
the extractive path is the main flow — changing it was not asked for and is not worth the risk.

## No backfill

Nothing guesses a type for the 13 existing billers. Deriving one from `BusinessType`, or from whether
a row happens to have forms, would be a guess written into the database as if it were a fact, and the
first wrong guess empties somebody's catalogue. **Classification is a back-office action.**

## A latent defect found while doing this

`dotnet ef migrations list` stopped at `20260813120000`. **EF could not see three migrations** —
including the two SoftPOS ones from 2026-09-14 that are already in the dev ledger and working live.

They were hand-written without a `.Designer.cs`, and therefore carried neither `[Migration("id")]`
nor `[DbContext(typeof(MerchantConfigurationDbContext))]`. EF identifies a migration by those two
attributes, never by file name, so it skipped all three. They had been applied to dev out of band,
which made the ledger look correct while **a fresh database would never have run them** and would
silently lack `SoftPosMerchantCode` and the view column.

Both attributes added inline to all three. `dotnet ef migrations list` now shows them, with only the
new one `(Pending)`. The Oracle chain on `release/v1.0.5` was never affected — its migrations were
authored with proper Designers.

## Tests

`BillerTypeSeparationTests` pins the classification rule itself, because getting it backwards is
what would empty a live menu: explicit `EXTRACTIVE` is dropped (case- and whitespace-insensitive),
and `DECLARATIVE`, `NULL`, empty and unknown values are all kept. Also pinned: the two kinds are not
confusable, unclassified is `NULL` rather than a magic string, and the stored values are exactly
`"EXTRACTIVE"` / `"DECLARATIVE"` — a contract with the back office and with SQL that a refactor to an
enum must not silently break.

## Not done

- **No back-office UI** to set `BillerType` or upload a logo. The columns and the read are ready;
  populating them is the next step and needs a screen.
- **No Oracle twin yet** — to be hand-authored on `release/v1.0.5` at the same migration id.
