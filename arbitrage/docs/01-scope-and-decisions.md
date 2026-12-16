# 01. Scope and decisions

## Goals

1. The arbitrage application lives in this repository under `arbitrage/`, isolated from the public site: its own solution, database, secrets, deployment pipeline and subdomain.
2. It runs on a supported .NET release instead of .NET Framework 4.7.2 and ASP.NET MVC 5.
3. The rebuild closes the known gaps of the legacy application:
   - exact Steam fee function instead of a flat 13%,
   - a persisted per-unit inventory ledger,
   - a reconciler that records fills instead of placements,
   - no secrets in git,
   - the wallet oversizing bug and the other trade-affecting bugs in [09-legacy-mapping-and-bug-register.md](09-legacy-mapping-and-bug-register.md).
4. It enforces the five invariants of the brief (section "Invariants" in [06-trading-engine.md](06-trading-engine.md)).
5. It supports the strategy the backtest found profitable: Steam buy orders below the ask for the Steam to CSFloat direction. The legacy code only buys at the ask, which loses money (cycleMultiplier about 0.95).

## Non-goals

- No public pages. The legacy public case pages, marketing pages, sitemap and open registration are dropped. Public content belongs to the main site.
- No port of the legacy simulator in the first release. Stored order books keep being collected so a simulator can be rebuilt later (work package group L).
- No trading of items other than cases.
- No multi-user support. One administrator.

## Decisions

Each decision is final for the implementation unless the owner changes it. "Research" means the web research of 2026-12-16.

| Number | Decision | Reason |
|---|---|---|
| D1 | Rewrite in place in a new solution. No incremental migration with a proxy in front of the old application. | The legacy application is about 8,600 lines with no tests and its trading core must be redesigned anyway. Microsoft's guidance recommends in-place migration for small and medium applications. |
| D2 | Target **.NET 10** (long-term support, supported until 2028-11-14) with **C# 14**. | .NET 11 is out but ends support the same day and its matching Entity Framework Core release was not confirmed as final. Long-term support is the lower-risk choice. Research. |
| D3 | One process: `Arbitrage.Web` contains the administrator pages and the scheduled work. | The owner's simply.com Standard Suite runs only web applications that answer requests; there is no separate machine for a worker (owner's decision, 2026-12-16). |
| D4 | Scheduled work is advanced by a scheduler opening a secret address, `/internal/tick?key=…`, every few minutes. Each call does a bounded slice of work and stores its progress in MySQL. The address can only advance the schedule: it cannot change settings, credentials, mode or limits, and a second simultaneous call does nothing (single-run lock). | Shared hosting has no background processes. The legacy price fetch token started a whole 13-minute run with no overlap guard; this one is bounded, idempotent and locked. See [08-hosting-and-deployment.md](08-hosting-and-deployment.md). |
| D5 | User interface: **Razor Pages**, server rendered, with small plain JavaScript for charts. | A single-administrator tool with forms and tables. Razor Pages has built-in anti-forgery protection and is the simplest for inexpensive models to implement correctly. Blazor is Microsoft's default for new applications but adds a second rendering model for no benefit here. |
| D6 | Data access: **Entity Framework Core 10** with code-first migrations. | The legacy schema existed only as a code comment. Migrations give a reviewable, repeatable schema. |
| D7 | Database: **MySQL 8.4**, starting from an empty database with no tables and no data (owner's decision, 2026-12-16). The arbitrage area gets its own database, separate from the public site's. Provider: Oracle's `MySql.EntityFrameworkCore` 10.x (the community Pomelo provider had no release for Entity Framework Core 10 on 2026-12-16). It runs at simply.com (decision D8). | Owner's decision. MySQL 8 has what the design needs: `SELECT … FOR UPDATE SKIP LOCKED` for unit reservation and `GET_LOCK` for the single-run guarantee. |
| D8 | Hosting (owner's decision, 2026-12-16): the simply.com Standard Suite of virtualeconomyindex.com, nothing else. The application is a self-contained 32-bit .NET 10 deployment in the subdomain's folder, running out of process (the public site takes the plan's single in-process slot), deployed by FTPS from a GitHub Actions button. The database is a MySQL 8.4 database of the same plan. | Owner's decision. simply.com runs modern .NET only self-contained and 32-bit, with one application pool per plan. Research, see [08-hosting-and-deployment.md](08-hosting-and-deployment.md). |
| D9 | Subdomain: `arbitrage.virtualeconomyindex.com`. Configurable in one place (`Hosting:PublicHostName`). | Working name. See open decision O3. |
| D10 | All money is integer cents in typed values (`EuroCents`, `UnitedStatesDollarCents`). Rates are `decimal`. | The 1-cent fee minimums decide profit on cheap cases. Floating point and mixed currencies caused legacy bugs. |
| D11 | Steam prices are read and written in euro only. The US dollar to euro exchange rate is never part of a trade decision. | The legacy application read Steam prices in US dollars and placed orders in euro at the European Central Bank rate, which differs from Steam's own conversion. The exchange rate cancels out of cycleMultiplier, so it is not needed. |
| D12 | A trade is recorded as filled only when the venue reports the fill. Placements are orders, not fills. | Bugs T3 and T4 in the bug register. Required by invariant 3. |
| D13 | The Steam to CSFloat direction is maker-style: a Steam buy order below the ask. The matching CSFloat listing is created when the buy order fill is detected, for the filled quantity only. | Buying at the ask loses money. Listing before the fill (legacy behaviour) shrinks inventory silently when the order does not fill. Note: the brief says "at the same time". This plan reads that as "at the time of the fill". Between the fill and the CSFloat sale the position carries price risk for the listed unit, which the brief already accepts for listed units. |
| D14 | Three trading modes, default `Observe`: `Observe` (collect prices, reconcile, compute decisions, place nothing), `DryRun` (as Observe and record the orders it would have placed), `Live`. | Lets every phase run in production against real data before any money moves. |
| D15 | Venue credentials are stored encrypted in the database with the ASP.NET Core Data Protection interface. The key ring lives in the application folder (`App_Data/keys`), outside the database. Infrastructure secrets (database connection string, tick key, setup code) are GitHub secrets written into `appsettings.Production.json` at deployment. The administrator login is created on a one-time setup page and stored hashed in the database. | The legacy application stored the Steam Guard file next to its own decryption key and committed passwords to git. |
| D16 | The Steam session is obtained and renewed by the application from a refresh token. Cookies are no longer pasted into a settings page. | Pasted cookies expire and were shown back in the browser. See [05-venue-integrations.md](05-venue-integrations.md). Depends on manual verification item V7. |
| D17 | The new history starts clean. No file is copied from the legacy repository without review, and `Web.config` is never copied. | The legacy history contains credentials and personal data. |
| D18 | Tests: xUnit version 3, plus Testcontainers for database tests. Continuous integration runs on every pull request that touches `arbitrage/`. | The legacy application had no tests. Research confirmed both tools are current. |
| D19 | Central package management (`Directory.Packages.props`), the `.slnx` solution format, nullable reference types on, warnings as errors. | Current defaults. Keeps versions in one file. |
| D20 | No legacy data is imported. The new database starts empty and the schema is created only by migrations. | Owner's decision. Legacy order books were also stored in US dollars with the conversion problem of D11, so they would not mix with clean euro data. |

## Open decisions for the owner

The plan proceeds on the recommended option. Changing one later costs the work listed.

| Number | Question | Recommended | Alternative and cost |
|---|---|---|---|
| O1 | Decided 2026-12-16: the simply.com Standard Suite only, no separate server. | | |
| O2 | Decided 2026-12-16: a MySQL 8.4 database of the same plan. | | |
| O3 | Subdomain name. | `arbitrage.virtualeconomyindex.com` | Any other name. A neutral name such as `desk.` reveals less in certificate transparency logs, which list every issued certificate publicly. |
| O4 | Should the administrator pages be reachable from the whole internet, or only from allowed addresses? | Whole internet with login plus a second factor (time-based one-time password). | Address allow-list in Caddy, or reachable only through a private network tool. Safer, less convenient. |
| O5 | Who sends the Steam trade offer when a CSFloat listing sells? | Keep the current CSFloat browser extension or mobile application flow until verification item V4 is done, then switch to automatic sending. | Automatic from day one. Not recommended: CSFloat may not verify a sale sent without its extension (unverified). |
| O6 | Is the Steam Guard secret considered exposed? | Yes, treat as exposed. The database password was in git and the decryption key sat beside the encrypted file. Re-link the mobile authenticator. | Keep it. Risk: anyone who copied the legacy database can confirm trades. Removing the authenticator may trigger a Steam trade hold of several days (unverified), so pick a quiet moment. |

## Phases

The owner's view of these phases, with the exact moment to start agents on each group of work packages, is [00-owner-guide.md](00-owner-guide.md).

| Phase | Outcome | Money at risk |
|---|---|---|
| 0. Prerequisites | Secrets rotated, subdomain and database created, GitHub secrets set | None |
| 1. Foundation | Solution, continuous integration, a hello page deployed to the subdomain | None |
| 2. Domain | Exact fee functions, rates, sizing, fully unit tested | None |
| 3. Persistence | Schema, migrations, ledger state machine | None |
| 4. Venue clients | Steam and CSFloat clients, sessions, rate limits | None |
| 5. Observe mode in production | Price feed, balances, ledger sync, reconciler running against real accounts, placing nothing | None |
| 6. Dry run | Decision engine records the orders it would place, compared with reality for at least 7 days | None |
| 7. Live, small | Hard limits of a few dollars per order, one case per direction | Small |
| 8. Live, scaled and legacy switched off | Limits raised step by step, legacy application disabled | Full |
