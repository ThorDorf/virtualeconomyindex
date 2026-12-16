# Arbitrage area: migration plan

This folder plans the move of the CS Arbitrage application from the repository `cs-arbitrage.store` (ASP.NET MVC 5 on .NET Framework 4.7.2) into this repository as a self-contained area under `arbitrage/`, rebuilt on .NET 10.

Status: plan only. No application code exists in `arbitrage/` yet. Written 2026-12-16.

## What the application does

It profits from the price gap on Counter-Strike 2 cases between CSFloat (cheap, low fees) and the Steam Community Market (expensive, high fees). Profit counts only in withdrawable CSFloat US dollars. The economic rules are in [03-domain-and-pricing-math.md](03-domain-and-pricing-math.md).

## Reading order

| Document | Content |
|---|---|
| [00-owner-guide.md](00-owner-guide.md) | **For the owner.** Every step you do yourself, in order, and exactly when to start agents on which work packages |
| [01-scope-and-decisions.md](01-scope-and-decisions.md) | Goals, non-goals, every decision with its reason, open decisions for the owner |
| [02-target-architecture.md](02-target-architecture.md) | Folder layout, projects, dependencies, processes, coding rules |
| [03-domain-and-pricing-math.md](03-domain-and-pricing-math.md) | Money types, exact Steam fee, rates, sizing, test vectors |
| [04-database-schema.md](04-database-schema.md) | Every table, column, state machine and constraint, including the inventory ledger |
| [05-venue-integrations.md](05-venue-integrations.md) | Steam and CSFloat endpoints, sessions, rate limits, facts that must be verified by hand |
| [06-trading-engine.md](06-trading-engine.md) | Price feed, decision engine, executor, reconciler, risk limits |
| [07-security-and-secrets.md](07-security-and-secrets.md) | Secret rotation, secret storage, administrator access, hardening |
| [08-hosting-and-deployment.md](08-hosting-and-deployment.md) | simply.com hosting, how the trading loop runs there, deployment by FTPS, backups |
| [09-legacy-mapping-and-bug-register.md](09-legacy-mapping-and-bug-register.md) | Old component to new component, every known bug and where it is fixed |
| [10-work-packages.md](10-work-packages.md) | The step-by-step build order. Start here when implementing |
| [11-manual-verification-checklist.md](11-manual-verification-checklist.md) | Venue facts only a human with the real accounts can confirm |

## Rules for whoever implements this (human or model)

1. Work one work package at a time, in the order of [10-work-packages.md](10-work-packages.md). Do not start a package before its dependencies are merged.
2. One work package is one pull request. The pull request description lists each acceptance criterion and how it was met.
3. Touch only files under `arbitrage/` and the workflow files named `.github/workflows/arbitrage-*.yml`. Everything else in this repository belongs to the public site.
4. Never use abbreviated names in code, configuration keys, database objects or text. Write `ExchangeRate`, not `Fx`. Write `Quantity`, not `Qty`. Allowed: product names (`CSFloat`, `Steam`), and the established terms `Id` (as a database key suffix), `Api`, `Url`, `Http`, `Smtp`, `Utc`. Single letters such as `r` appear in formulas in these documents only; code uses full names (`sellerProceeds`).
5. Never commit a secret, cookie, token, password, personal name or address. See [07-security-and-secrets.md](07-security-and-secrets.md).
6. Never hardcode a fee, rate, margin, limit, delay or price. All of them are configuration with validation. See the options tables in [02-target-architecture.md](02-target-architecture.md).
7. All money is integer minor units (cents) in a typed value. No `double` or `float` anywhere in pricing code.
8. A fact marked **unverified** must not be relied on. Code that depends on it sits behind a configuration switch that is off by default until the matching item in [11-manual-verification-checklist.md](11-manual-verification-checklist.md) is ticked.
9. Real trading stays off (`Trading:Mode = Observe`) until the owner turns it on. No work package changes that default.
10. If a work package is unclear or contradicts another document, stop and ask. Do not guess on anything that touches money.

## Sources this plan was built from

- The project brief (goal, venue facts, economics, invariants).
- The written explanation of the legacy code base and the modernization report for legacy pull request 25. The legacy source code itself was not read for this plan, by instruction. File and class names of the legacy code quoted here come from those two documents.
- Web research on 2026-12-16 for .NET versions, hosting, libraries and venue behaviour. Each venue fact carries a verification mark in [05-venue-integrations.md](05-venue-integrations.md).
