# Master plan

Date: 2026-12-16. This is the entry point. It says what we are building, why, what the evidence says about the odds, and where every detail lives.

## 1. The goal

Make virtualeconomyindex.com the neutral index of virtual economies: prices, price history, marketplace comparison, named indexes and tools for virtual items and game currencies, across marketplaces and across games. Revenue comes from advertising, marketplace partnerships and data subscriptions. The CS Arbitrage application lives in the same repository under `arbitrage/` and on its own subdomain; it has its own plan and nothing here touches it.

## 2. What the evidence says, before anything else

The owner asked for assumptions to be checked with data rather than guessed. Three evidence reviews were done after the first draft of this plan. They changed it materially. The full register of 35 assumptions, each with an evidence grade and a probability range, is in `14-assumptions-evidence-and-validation.md`.

| Finding | Source grade | Consequence |
|---|---|---|
| A bottom-up model gives a median of about 20,000 visits a month after one year and about 78,000 after two (10th to 90th percentile: 5,400 to 51,800 and 20,800 to 193,000). The first draft's forecast was about four times higher. | C (model on 16 measured keyword volumes plus judgement) | The plan is staged behind three decision gates. The model's inputs are replaced by measurements at gate A. |
| Artificial intelligence overviews now appear on roughly 80 percent of non-branded queries; click-through at positions 3 to 8 is about 1 to 3 percent. | B | Ranking is worth less than it was. Tools, live prices and release pages get priority. No forecast depends on price rich results. |
| Counter-Strike 2 is a small, shrinking and contested market: about 4 million reachable searches a month, players down about 23 percent in a year, market value down about 41 percent, at least twelve data sites on the same terms. | B | A second vertical (trading cards) is piloted in phase 1, and the measured results decide where to scale. |
| Neutral data sites get 50 to 85 percent of their visits from search; total visits are 1.2 to 2 times organic visits. Only products with daily-use features do better. | B | Search is the main channel. Retention features are built only in the order their demand tests justify. |
| A competitor already gives alerts and portfolio tracking away, and sells data access at 120 to 240 dollars a month. Single-game indexes already exist. | A and C | Alerts and tracking are acquisition features, not paid features. Prices are tested before billing is built. The index is not the growth plan. |
| Google says gradual release has no search benefit in itself; site quality decides indexing. | A | The data-quality rule is what matters. Release cohorts are kept as the measuring instrument. |
| Refusing gambling money does not make the business unviable. | B | Decision POS-5 stands. |

Honest summary: this can become a useful, modestly profitable data site. On current evidence, "very large traffic" is a low-probability outcome (the review puts 100,000 organic visits a month by month 18 at 2 to 6 percent) unless a vertical with much larger demand than Counter-Strike 2 proves winnable. The plan is built to find that out cheaply and early.

## 3. Strategy in five sentences

1. Archive prices from the first day, because history cannot be bought later and everything valuable is derived from it.
2. Publish only pages that show something one marketplace cannot: comparison, history, spread, liquidity, an index or a calculation.
3. Put a small Counter-Strike 2 site and a 300 to 500 page pilot of a second vertical live within eight weeks, then measure indexation, ranking and click-through for 90 days.
4. Test demand for every expensive feature (alert channels, inventory tracking, extension, paid tiers, translation) with a cheap real-world test before building it.
5. Scale the vertical and the features that the measurements support, and stop or change the rest.

## 4. The three gates

| Gate | When | Question | Decided by |
|---|---|---|---|
| A | End of phase 0 (week 2) | With a real keyword export, does the model still support the order of page types and verticals? | One-month keyword tool purchase, model re-run |
| B | 90 days after the first release, again at 180 days | Do released pages get indexed, ranked and clicked, and which vertical does better? | Indexed share at least 70 percent; at least 20 percent of item pages in the top ten for their own name; at least 1,000 organic clicks in 28 days at day 90 and 3,000 at day 180; pilot versus Counter-Strike 2 per indexed page |
| C | Rolling | Does anyone want this feature at this price? | Sign-up and click tests with numeric thresholds, one per feature |

Thresholds, sample sizes and decision tables are in `14-assumptions-evidence-and-validation.md` sections 5 and 6. The owner makes each gate decision and records it under `docs/validation/`.

## 5. What gets built, in order

| Phase | Window | Outcome |
|---|---|---|
| 0 Foundation and measurement | weeks 1 to 2 | Repository skeleton, staging and production, price archiving running, first static pages live, keyword export, gate A |
| 1 Pilot | weeks 3 to 8 | Counter-Strike 2 item, case, collection, marketplace, index, movers and tool pages; first 300 pages released; second-vertical pilot released; demand tests running |
| 2 Build what the tests support | weeks 9 to 20 | Sign-in, watchlist, email alerts, the retention features that passed, newsletter, statistics pages; gate B |
| 3 Money and reach | months 6 to 8 | Subscriptions at tested prices, public data interface with a free attributed tier, embeddable widgets, advertising network |
| 4 Scale the winning vertical | months 9 to 12 | Full catalogue of the vertical chosen at gate B; more economies in measured order |
| 5 Breadth | months 13 to 24 | Remaining economies, currency board, composite index, annual report |

The dated roadmap with exit conditions is `10-roadmap.md`.

## 6. Technology in one paragraph

C# on .NET 10, ASP.NET Core Razor Pages rendered on the server, MySQL 8.4 with Entity Framework Core, one background worker, Tailwind CSS, plain script modules, no JavaScript framework. One Linux server with Docker Compose and Caddy behind Cloudflare's free plan; simply.com keeps the domain and mailboxes. Expected running cost is 10 to 25 euro a month until traffic justifies more. All of it is fixed in `01-decisions.md` and detailed in `06-architecture.md`.

## 7. The documents

| Document | What it answers |
|---|---|
| `01-decisions.md` | Every binding decision, with identifiers. It wins over every other document. |
| `02-product-specification.md` | Every page type, metric, tool, account feature and tier, section by section |
| `03-search-engine-optimisation-playbook.md` | How pages get indexed and ranked: on-page rules, technical rules, structured data, linking, content calendar, measurement |
| `04-traffic-growth-and-retention-playbook.md` | Every other traffic source, retention loops, press, community, distribution |
| `05-monetisation-plan.md` | Advertising, consent, partnerships, subscriptions, payments, revenue model |
| `06-architecture.md` | Projects, hosting, jobs, connectors, configuration, delivery, security, testing |
| `07-data-model.md` | Every table and every named query |
| `08-data-sources-and-compliance.md` | Each data source with endpoints and terms, brand rules, privacy, Danish and European rules |
| `09-interface-design-system.md` | Tokens, layout, every component, formatting rules, accessibility, performance budgets |
| `10-roadmap.md` | Phases, milestones, gates and what the owner sees at each |
| `11-parallel-work-plan.md` | How many agents work at once without collisions |
| `12-agent-runbook.md` | How to start the work: exact prompts and commands |
| `13-owner-checklist.md` | Everything only the owner can do, in order, with cost |
| `14-assumptions-evidence-and-validation.md` | What is known, what is guessed, and the experiment that tests each guess |
| `tasks/` | 752 tasks in 16 workstreams, each executable by a fast model without design decisions |
| `research/` | The ten research and evidence reports behind all of the above, with sources |

## 8. What the owner must decide or do first

1. Read section 2 above and `14-assumptions-evidence-and-validation.md` section 8, and confirm that a validation-first build is what you want.
2. Confirm or change the decisions in `01-decisions.md`. The ones most worth a second look: a separate server instead of the simply.com web space (HOST-1, HOST-3), MySQL in a container on that server for the site's price history (TECH-3), the Steam Community Market grey area (DATA-4), and the tier split and prices (MON-1, MON-2).
3. Work through "Before any agent starts" in `13-owner-checklist.md`.
4. Start agents with `12-agent-runbook.md`.

## 9. Known weaknesses of this plan

- Much of the research ran into a shared limit on page fetches. Every unverified fact is marked "Verify" where it is used, and the task that first depends on it must check it.
- The traffic model rests on 16 measured keyword volumes. Gate A replaces them.
- Marketplace terms on displaying prices, and most marketplace fees, are unverified. The owner's permission emails come before launch.
- The specification documents were written in parallel by separate agents and then reconciled twice. Contradictions may remain; `01-decisions.md` wins, and a task that finds one stops and reports it.
- The second-vertical pilot depends on Scryfall's terms allowing our use. Old School RuneScape is the fallback.
