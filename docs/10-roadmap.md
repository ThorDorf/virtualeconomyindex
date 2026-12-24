# Roadmap

Dates count from the day the first agent starts (day 1). The phase table in `01-decisions.md` section 10 is binding; this document adds milestones, the gates and what the owner sees. Windows assume agents run in parallel as described in `11-parallel-work-plan.md` and the owner spends about five hours a week. They are estimates.

## Phase 0: Live (weeks 1 to 2)

| Milestone | Capability | Workstreams | The owner sees |
|---|---|---|---|
| simply.com suite and GitHub secrets ready | `owner:hosting-ready`, `owner:github-secrets` | OWN (about 30 minutes) | Stage 1 of the owner guide ticked |
| A first page on the domain, publish on every merge | `milestone:skeleton`, `milestone:production-live` | FND and OPS (critical path FND-001, 005, 009, 012, 006, 014, 016, OPS-001, 010, 021, 022) | https://virtualeconomyindex.com answers within the first days |
| Launch schema exists | `milestone:launch-schema` | DAT | The empty database gets its tables at application start |
| Prices are being archived | `milestone:prices-flowing` | ING (keyless sources) | `/owner/status` shows observations arriving |
| First item pages and the fee calculator | `page:cs2-item`, the fee calculator tool page | DES, WEB, TLS, SEO | Real pages on the domain |
| Sitemap submitted | `seo:sitemaps` | SEO, OWN-014 | Search Console shows the sitemap |

Price archiving starts as early as possible, even before most pages exist (decision DATA-1). About 160 tasks carry phase 0; most are small and run in parallel.

## Phase 1: Counter-Strike 2 core (weeks 2 to 6)

| Milestone | Workstreams |
|---|---|
| All Counter-Strike 2 page types live from real data (unfinished ones hidden by configuration switches) | DAT (read models), DES (components), WEB, SEO, TLS |
| Hand-written pages: methodology, glossary batches, first articles, legal pages reviewed | CNT, OWN |
| First cohort released to the index, further cohorts opening weekly; sitemaps submitted | SEO, ING (`IndexStateEvaluationJob`) |
| Second-vertical pilot of 300 to 500 pages released in its own cohort | EXP-041 to EXP-046 |
| Demand tests live: alerts, alert channels, inventory tracking, extension, newsletter, pricing, neutrality message | VAL |

Exit: `milestone:phase-1-live` and `feature:second-vertical-pilot`. The 90-day clock for checkpoint B starts on the release day.

## Phase 2: Retention and distribution (weeks 7 to 14)

Sign-in (email, Steam, Google), watchlist, alerts on email, Telegram, Discord and web push, inventory tracking with the shareable value card, weekly personal email, newsletter, automated social posting, Discord and Telegram bots, press kit, statistics pages, further content, the free read-only data interface endpoints. By the owner's decision of 2026-12-16 none of these waits for a demand test (decision EVD-3); the tests run beside them as measurement.

Checkpoint B falls about week 20 to 21 (90 days after the first release).

Exit: `milestone:accounts`.

## Phase 3: Money and reach (months 4 to 6)

Consent platform, then the advertising network once traffic passes the threshold in the monetisation plan. Subscriptions through the merchant of record at the prices in decision MON-2 unless the owner changes them after reading the pricing measurement. Public data interface commercial tiers, embeddable widgets, open dataset, browser extension.

Exit: `milestone:billing`, first revenue.

## Further economies: from phase 1, beside the Counter-Strike 2 core

By the owner's decision of 2026-12-18 (POS-6) further economies no longer wait for phase 4. Their source verification, connectors, game rows and archiving run in the same task queue as the Counter-Strike 2 core, which keeps priority (at most four expansion tasks at a time). Each economy is released in its own cohort as soon as its pages pass the data-quality rule (30 days of archived history). Order: Old School RuneScape and RuneScape 3, Guild Wars 2, EVE Online, Rust, Dota 2 and Team Fortress 2, then Final Fantasy XIV, Warframe, the full Magic catalogue, Path of Exile, Path of Exile 2, Pokémon cards, Hypixel SkyBlock, Yu-Gi-Oh cards and Albion Online. The game-currency board and the cross-game composite index follow in phase 2.

## Phase 4: Languages (months 7 to 9)

First translated languages, after the German test (VAL-E14); any economy not yet released. Checkpoint B is read again at 180 days.

## Phase 5: Scale (months 10 to 18)

Further economies beyond the POS-6 list, the annual report, Russian, later-phase community features.

## Expected traffic along the way

From decision EVD-1, monthly visits as 10th percentile / median / 90th percentile: month 6: 1,800 / 7,000 / 19,900; month 12: 5,400 / 20,200 / 51,800; month 18: 12,700 / 46,600 / 112,900; month 24: 20,800 / 77,600 / 193,000. These numbers are replaced by the re-run model at checkpoint A and by measurements at checkpoint B.

## Review points

The owner chose to build without go or stop gates, so these are prompts to review, not automatic stops.

- Checkpoint B at day 180 shows under 40 percent of pages indexed, or under 1,000 organic clicks in 28 days, for both verticals: the plan is far below even its pessimistic case. Review whether to keep adding pages. Price archiving is nearly free and keeps running either way.
- A demand measurement shows almost no interest in a feature: finish what is in progress, and put the next effort elsewhere.
- A marketplace or rights holder objects: switch off that connector with its kill switch the same day (decision DATA-4). This one is not optional.
