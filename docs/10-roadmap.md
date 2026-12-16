# Roadmap

Dates count from the day the first agent starts (day 1). The phase table in `01-decisions.md` section 10 is binding; this document adds milestones, the gates and what the owner sees. Windows assume agents run in parallel as described in `11-parallel-work-plan.md` and the owner spends about five hours a week. They are estimates.

## Phase 0: Foundation and measurement (weeks 1 to 2)

| Milestone | Capability | Workstreams | The owner sees |
|---|---|---|---|
| Accounts and server exist | `owner:` actions of "Before any agent starts" | OWN | Checklist ticked |
| Skeleton builds and tests pass | `milestone:skeleton` | FND (26 tasks, strictly in order, one senior agent) | A green build on `main` |
| Launch schema exists | `milestone:launch-schema` | DAT | Empty MySQL database gets all tables by migration |
| Prices are being archived | `milestone:prices-flowing` | ING | Job run log shows observations arriving |
| Staging and production answer | `milestone:staging-live`, `milestone:production-live` | OPS | The domain shows a first page over TLS |
| Design foundation | `milestone:design-foundation` | DES | The style guide page on staging |
| Gate A | VAL | Owner, VAL | A written decision under `docs/validation/` |

Exit: all of the above. Price archiving must start as early as possible in this phase, even before any page exists (decision DATA-1).

## Phase 1: Pilot (weeks 3 to 8)

| Milestone | Workstreams |
|---|---|
| All Counter-Strike 2 page types render on staging from real data | DAT (read models), DES (components), WEB, SEO, TLS |
| Hand-written pages: methodology, glossary batches, first articles, legal pages reviewed | CNT, OWN |
| First 300 pages released to the index; sitemaps submitted | SEO, ING (`IndexStateEvaluationJob`) |
| Second-vertical pilot of 300 to 500 pages released in its own cohort | EXP-041 to EXP-046 |
| Demand tests live: alerts, alert channels, inventory tracking, extension, newsletter, pricing, neutrality message | VAL |

Exit: `milestone:phase-1-live` and `feature:second-vertical-pilot`. The 90-day clock for gate B starts on the release day.

## Phase 2: Build what the tests support (weeks 9 to 20)

Unconditional: email sign-in, watchlist, email alerts, basic inventory import, statistics pages, newsletter sign-up, further content, the free read-only data interface endpoints.

Conditional on a passed demand test (decision EVD-3): Telegram, Discord and web push alert channels; full inventory tracking with the shareable value card; weekly personal email; automated social posting; bots.

Gate B falls in this phase (about week 20 to 21). Its outcome sets phases 4 and 5: scale Counter-Strike 2, scale the pilot vertical, or stop and rethink.

Exit: `milestone:accounts`, gate B decision recorded.

## Phase 3: Money and reach (months 6 to 8)

Advertising network once traffic passes the threshold in the monetisation plan; consent platform first. Subscriptions at the prices the pricing test supports (`feature:validation-pricing-passed`), through the merchant of record. Public data interface commercial tiers, embeddable widgets, open dataset. Browser extension only if its demand test passed.

Exit: `milestone:billing`, first revenue.

## Phase 4: Scale the winning vertical (months 9 to 12)

Full catalogue and content for the vertical chosen at gate B. Further economies in the order the measurements support (default order in decision POS-6). A first translated language only if the German test passed. Gate B is read again at 180 days.

## Phase 5: Breadth (months 13 to 24)

Remaining economies, the game-currency board, the cross-game composite index, the annual report, later-phase community features.

## Expected traffic along the way

From decision EVD-1, monthly visits as 10th percentile / median / 90th percentile: month 6: 1,800 / 7,000 / 19,900; month 12: 5,400 / 20,200 / 51,800; month 18: 12,700 / 46,600 / 112,900; month 24: 20,800 / 77,600 / 193,000. These numbers are replaced by the re-run model at gate A and by measurements at gate B.

## Stop rules

- Gate B fails for both verticals at day 180 (under 40 percent indexed, or under 1,000 organic clicks in 28 days): stop adding pages; the owner decides between a different vertical, a narrower tool-only site, or ending the project. Price archiving keeps running because it is nearly free.
- A demand test fails: the feature is not built; its tasks stay in the backlog marked blocked.
- A marketplace or rights holder objects: switch off that connector with its kill switch the same day (decision DATA-4).
