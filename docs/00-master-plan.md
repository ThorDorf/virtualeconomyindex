# Master plan

Date: 2026-12-16. This is the entry point. It says what we are building, why, what the evidence says about the odds, and where every detail lives.

## 1. The goal

Make virtualeconomyindex.com the neutral index of virtual economies: prices, price history, marketplace comparison, named indexes and tools for virtual items and game currencies, across marketplaces and across games. Revenue comes from advertising, marketplace partnerships and data subscriptions. The CS Arbitrage application lives in the same repository under `arbitrage/` and on its own subdomain; it has its own plan and nothing here touches it.

## 2. What the evidence says, before anything else

The owner asked for assumptions to be checked with data rather than guessed. Three evidence reviews were done after the first draft of this plan. They changed it materially. The full register of 35 assumptions, each with an evidence grade and a probability range, is in `14-assumptions-evidence-and-validation.md`.

| Finding | Source grade | Consequence |
|---|---|---|
| A bottom-up model gives a median of about 20,000 visits a month after one year and about 78,000 after two (10th to 90th percentile: 5,400 to 51,800 and 20,800 to 193,000). The first draft's forecast was about four times higher. | C (model on 16 measured keyword volumes plus judgement) | Expectations are set by this model, not by the first draft. Its inputs are replaced by measurements at checkpoint A. |
| Artificial intelligence overviews now appear on roughly 80 percent of non-branded queries; click-through at positions 3 to 8 is about 1 to 3 percent. | B | Ranking is worth less than it was. Tools, live prices and release pages get priority. No forecast depends on price rich results. |
| Counter-Strike 2 is a small, shrinking and contested market: about 4 million reachable searches a month, players down about 23 percent in a year, market value down about 41 percent, at least twelve data sites on the same terms. | B | A second vertical (trading cards) is piloted in phase 1, and the measured results decide where to scale. |
| Neutral data sites get 50 to 85 percent of their visits from search; total visits are 1.2 to 2 times organic visits. Only products with daily-use features do better. | B | Search is the main channel. Retention features are built as planned; their use is measured. |
| A competitor already gives alerts and portfolio tracking away, and sells data access at 120 to 240 dollars a month. Single-game indexes already exist. | A and C | Alerts and tracking are acquisition features, not paid features. Prices are measured with a test while billing is built. The index is not the growth plan. |
| Google says gradual release has no search benefit in itself; site quality decides indexing. | A | The data-quality rule is what matters. Release cohorts are kept as the measuring instrument. |
| Refusing gambling money does not make the business unviable. | B | Decision POS-5 stands. |

Honest summary: this can become a useful, modestly profitable data site. On current evidence, "very large traffic" is a low-probability outcome (the review puts 100,000 organic visits a month by month 18 at 2 to 6 percent) unless a vertical with much larger demand than Counter-Strike 2 proves winnable. The measurements in this plan will show early whether that is happening.

## 3. The owner's decision and the strategy

Shown the evidence above on 2026-12-16, the owner chose to **build everything as planned** rather than stage the build behind go or stop gates (decision EVD-3). So:

1. Archive prices from the first day, because history cannot be bought later and everything valuable is derived from it.
2. Publish only pages that show something one marketplace cannot: comparison, history, spread, liquidity, an index or a calculation.
3. Build the full Counter-Strike 2 site, every retention and distribution feature, the paid tiers and the browser extension in their phases, without waiting for test results. Release the full catalogue as pages pass their data-quality rule.
4. Run a 300 to 500 page pilot of a second vertical (trading cards) in phase 1, because it is cheap and Counter-Strike 2 alone is a small, shrinking market.
5. Measure everything anyway. The experiments and checkpoints stay, as information for the owner: they show what is working and where the next effort should go.

## 4. The three checkpoints

They do not block work. Each produces a written result under `docs/validation/` that the owner reads.

| Checkpoint | When | Question | Measured by |
|---|---|---|---|
| A | End of phase 0 (week 2) | With a real keyword export, which page types and verticals have the most reachable demand? | One-month keyword tool purchase, model re-run |
| B | 90 days after the first release, again at 180 days | Do released pages get indexed, ranked and clicked, and which vertical does better? | Indexed share (target 70 percent); item pages in the top ten for their own name (target 20 percent); organic clicks in 28 days (target 1,000 at day 90, 3,000 at day 180); pilot versus Counter-Strike 2 per indexed page |
| C | Rolling | How much do visitors want each feature, and at what price? | Sign-up and click measurements, one per feature |

Thresholds and sample sizes are in `14-assumptions-evidence-and-validation.md` sections 5 and 6. That document calls these "gates"; after the owner's decision they are checkpoints.

## 5. What gets built, in order

| Phase | Window | Outcome |
|---|---|---|
| 0 Live | weeks 1 to 2 | A first page on the domain within days and publish on every merge; then price archiving from the keyless sources, the first item pages and the fee calculator; sitemap in Search Console |
| 1 Counter-Strike 2 core and early breadth | weeks 2 to 6 | Item, case, collection, marketplace, index, movers and tool pages; catalogue released in weekly cohorts; second-vertical pilot released; beside it, further economies verified, connected and archiving (POS-6) |
| 2 Retention and distribution | weeks 7 to 14 | Accounts, watchlists, alerts on all channels, inventory tracking, newsletter, automated social posts, bots, press kit, statistics pages |
| 3 Money and reach | months 4 to 6 | Subscriptions, public data interface with a free attributed tier, embeddable widgets, browser extension, advertising network |
| 4 Languages | months 7 to 9 | First translated languages; further economies now run from phase 1 beside the Counter-Strike 2 core (POS-6, 2026-12-18), currency board and composite index in phase 2 |
| 5 Scale | months 10 to 18 | Remaining economies, trading cards at full scale, annual report |

The dated roadmap with exit conditions is `10-roadmap.md`.

## 6. Technology in one paragraph

Minimal by the owner's instruction (decisions section 0): everything runs on the owner's simply.com Standard Suite (ASP variant, Windows and IIS), next to the CS Arbitrage application. One ASP.NET Core application on .NET 10 serves the pages and the `/api/` endpoints; one MySQL database in the same suite. Every merge to `main` is published by a GitHub Actions workflow over FTP, the automatic version of "Publish" in Visual Studio, and a revert undoes it. Shared hosting cannot keep a background program running, so simply.com's URL cron calls `/jobs/run` every 5 minutes and the site does its background work in short steps (prices are 5 to 15 minutes fresh). No server of our own, Docker, SSH, Cloudflare, staging or monitoring services until a measured problem calls for one; the upgrade paths are written down in `06-architecture.md` section 13. Running cost: only the simply.com plan you already have.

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
| `10-roadmap.md` | Phases, milestones, checkpoints and what the owner sees at each |
| `11-parallel-work-plan.md` | How many agents work at once without collisions |
| `12-agent-runbook.md` | How to start the work: exact prompts and commands |
| `13-owner-checklist.md` | Everything only the owner can do, in order, with cost |
| `14-assumptions-evidence-and-validation.md` | What is known, what is guessed, and the experiment that tests each guess |
| `tasks/` | 712 tasks in 16 workstreams, each executable by a fast model without design decisions |
| `research/` | The ten research and evidence reports behind all of the above, with sources |

## 8. What the owner must decide or do first

1. Done on 2026-12-16: the owner read the evidence and chose to build everything as planned (section 3), with minimal infrastructure.
2. Follow `13-owner-checklist.md`: it goes stage by stage and says when to paste which prompt to start agents. Before the first publish: two steps in the simply.com control panel and GitHub, about 30 minutes.

## 9. Known weaknesses of this plan

- Much of the research ran into a shared limit on page fetches. Every unverified fact is marked "Verify" where it is used, and the task that first depends on it must check it.
- The traffic model rests on 16 measured keyword volumes. Checkpoint A replaces them.
- Marketplace terms on displaying prices, and most marketplace fees, are unverified. The owner's permission emails come before launch.
- The specification documents were written in parallel by separate agents and then reconciled twice. Contradictions may remain; `01-decisions.md` wins, and a task that finds one stops and reports it.
- The second-vertical pilot depends on Scryfall's terms allowing our use. Old School RuneScape is the fallback.
