# 14. Assumptions, evidence and validation

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

Date: 2026-12-16. Owner: workstream VAL (decision EVD-7). This is the single place where the owner sees what is known, what is guessed, and how each guess gets tested. It summarises the three evidence reviews (`docs/research/08-evidence-search.md`, `09-evidence-demand-and-traffic-model.md`, `10-evidence-product-and-revenue.md`; called review 08, 09 and 10 below) and turns them into experiments with numeric thresholds. Where this document and `docs/01-decisions.md` disagree, the decisions file wins.

## 1. How to read this document

**Evidence grades.**

| Grade | Meaning |
|---|---|
| A | Official documentation or a direct measurement, such as Google's product snippet rules or Steam player counts |
| B | A large third-party study with a stated method |
| C | Case studies, vendor data, or figures extrapolated from A or B |
| D | Judgement, ours or an expert's; every ranking share in the traffic model is grade D |

**Probability ranges.** A range such as "25 to 45 percent" is the reviewer's judgement of how likely a stated outcome is. It was not computed from data. A width of 20 points is the honest size of our ignorance. The only computed probabilities are the percentiles of the traffic model in section 4, and they are no better than its judged inputs.

**Limits of the evidence review.**

- Each review could fetch 30 to 35 pages; 79 returned content in total. Search results came back as titles without snippets, so no number was taken from a page that was not opened.
- Only 16 keyword volumes were measured, all for the United States, and 10 of them are marketplace brand names. The item-name class, 44 percent of modelled demand, rests on one measured term.
- Traffic tools disagree by up to two times on the same site. Nothing was found on click-through rates for item-price queries, on the share of new sites that reach a given traffic level, or on any competitor's subscriber count or advertising income.
- Published case studies are winners; the register says where a number comes from chosen winners.

## 2. What the evidence changed

| Finding | Numbers | Source, grade | Decision changed |
|---|---|---|---|
| The first forecast of total visits was about four times too high | Month 12: 80,000 planned, modelled median 20,200. Month 24: 400,000 against 77,600. Every planned base figure was above the model's 90th percentile | Review 09 model, C to D | EVD-1 replaces every earlier forecast |
| Search, not habit, brings most visits to a neutral data site | Search is 50 to 85 percent of visits for three neutral databases; total visits are 1.2 to 2 times organic visits. The old plan implied 5 times | Similarweb, B | POS-4; retention features are built in the order their tests justify |
| Artificial intelligence overviews roughly tripled in 2026 | 28.66 percent of tracked non-branded queries in May 2025, 84.16 percent in September 2026 | SE Ranking, Ahrefs, B | SEO-3, SEO-7: positions 3 to 8 are worth 1 to 3 percent of search volume |
| A young domain wins small keywords only | Domains under two years old hold 2.03 percent of top-ten positions; those that stand out have 1,921 referring domains against a median of 45 | SE Ranking, B | SEO-3: 25 to 45 percent chance of 3,000 organic visits a month by month 9 |
| Two search rules were corrected | Gradual release has no benefit in itself; site quality decides indexation. Product markup may not span variants, and its restricted list names weapons | Google, A | SEO-2: cohorts stay only as the measuring instrument. SEO-4: variant pages only, small test batch |
| Counter-Strike 2 is small, shrinking and crowded | About 4.1 million reachable searches a month (1.9 to 7.4 million); players down 22.7 percent in a year; market value down about 41 percent | Steam counts A; volumes C | POS-6: second-vertical pilot in phase 1; order decided at gate B |
| The index slot is not open | Two documented incumbent figures, which disagree (5.19 against 4.76 billion United States dollars) | Review 10, C | POS-3: indexes are cheap to build but are not the growth plan |
| The market leader gives away what our Plus tier sold, and charges only for data | Unlimited alerts and portfolios free; data plans at 119.90 and 239.90 dollars a month | Pricempire pricing page, A | MON-1, MON-2: prices and tiers are hypotheses until tested |
| Affiliate programmes pay for new accounts only | DMarket: 20 percent of its fee; users registered over 180 days ago do not count | Programme terms, A | The low affiliate case is the planning case |
| Nothing supports automated social posts, a large extension base, or neutrality as a reason to choose a site | The latecomer extension has 60,000 users, not 1,000,000; 50 competitor reviews never mention bias | Review 10, C to D | EVD-3, EVD-6: each sits behind a demand test |

## 3. The assumption register

Verdicts: **keep**, **changed** (the plan was altered because of the evidence), **test** (test before investing). "Probability" is the chance that the assumption as worded turns out true. Experiments are in section 5. Task VAL-014 updates the register monthly.

| Id | Assumption | Grade | Probability | Key evidence | Verdict | Experiment | Decisions |
|---|---|---|---|---|---|---|---|
| ASM-01 | 3,000 organic visits a month by month 9 | B | 25 to 45% | Ahrefs: 1.74 to 6.11% of pages reach the top ten in a year | changed | VAL-E02 | SEO-3, EVD-1 |
| ASM-02 | Pages that pass SEO-1 avoid a site-wide demotion in year one | C | 60 to 80% | Zyppy, over 400 sites: winners have own data and task completion | keep | VAL-E02 | SEO-1, SEO-2 |
| ASM-03 | Item pages hold page one against marketplaces through two core updates | C | 30 to 50% | Intermediaries lost in two 2026 updates | test | VAL-E02, day 180 | POS-2, EVD-5 |
| ASM-04 | The data-quality rule raises the indexed share | A | 65 to 85% | Google, July 2026 | keep | VAL-E02 | SEO-1, SEO-2 |
| ASM-05 | Gradual release raises the indexed share by 10 points | D | 15 to 35% | Google denied it twice | changed | VAL-E18 | SEO-2 |
| ASM-06 | 20% of cohort 1 item pages reach position 10 or better for their own name | D | 15 to 35% | The one supporting site has 7,300 referring domains | test | VAL-E01, VAL-E02 | SEO-3, EVD-5 |
| ASM-07 | With an overview, click-through at positions 3 to 8 is 1 to 3% | B | 60 to 80% | SE Ranking, 33,553 sites; Ahrefs, 300,000 keywords | changed | VAL-E02 | SEO-3, EVD-1 |
| ASM-08 | Price, tool and index pages keep a higher click-through rate than glossary pages | B, conflicting | 55 to 75% | 2025 prevalence by intent; no 2026 breakdown | keep | VAL-E02 | SEO-7 |
| ASM-09 | Overviews appear on under 30% of item-price queries in 2027 | B | 15 to 35% | Three trackers above 70% | changed | VAL-E01 | SEO-3, SEO-7 |
| ASM-10 | One tool earns 50 referring domains in 12 months | C | 30 to 50% | Chosen winners only; incumbent authority 32 | test | VAL-E05 | SEO-7 |
| ASM-11 | A price shows in the snippet for 30% of indexed variant pages | A rules, D display | 35 to 60% | Google documentation; no test found | test | VAL-E04 | SEO-4 |
| ASM-12 | Four translated languages add 20% organic visits | C to D | 20 to 40% | Target countries each give 3 to 9% of competitor visits, already on English pages | changed | VAL-E14 | URL-6 |
| ASM-13 | Reachable Counter-Strike 2 demand is 1.9 to 7.4 million searches a month | C | 70 to 85% | 1.3 million non-brand clicks to three databases | test | VAL-E01 | POS-6, EVD-1 |
| ASM-14 | The item-name class is at least 0.8 million searches | C | 65 to 85% | One measured term | test | VAL-E01 | EVD-4 |
| ASM-15 | Global volume is 3.7 to 6.9 times United States volume | C | 60 to 80% | Country shares of three databases | test | VAL-E01 | EVD-1 |
| ASM-16 | Demand keeps falling about 20% a year | A so far | 45 to 65% | Nine monthly player declines | keep as risk | none; tracked monthly | POS-6 |
| ASM-17 | A second vertical earns more impressions per indexed page | C to D | 40 to 60% | Card incumbents: 6.8 and 11.4 million organic visits, authority 68 and 80 | test | VAL-E03 | POS-6, EVD-5 |
| ASM-18 | Expansion adds 5% to organic visits at month 12, 15% at month 24 | D | 40 to 60% | Capture rates are judgement | test | VAL-E03 | EVD-1 |
| ASM-19 | Total visits are 1.4 to 3.5 times organic visits at month 12 | C | 55 to 75% | Five comparables at 1.2 to 4 | changed | VAL-E17 | POS-4, EVD-1 |
| ASM-20 | Retention features lift that multiple to 2.5 to 4 | D | 20 to 40% | Pricempire is half direct after several years | test | VAL-E17 | POS-4, EVD-3 |
| ASM-21 | 2% of item-page views end in an alert sign-up | C | 35 to 55% | Triggered messages: 8.21% clicks against 0.84% | test | VAL-E06 | MON-1, EVD-6 |
| ASM-22 | People want alert channels other than email | D | 25 to 45% | Nothing found | test | VAL-E07 | MON-1, EVD-3 |
| ASM-23 | Inventory tracking is a top-two source of accounts | C to D | 55 to 75% | Every competitor offers it | keep basic import | VAL-E08 | EVD-3 |
| ASM-24 | Inventory trackers return on four days a week | D | 15 to 30% | Investors log in less when prices fall | test | VAL-E08 | EVD-3 |
| ASM-25 | An extension reaches 20,000 installs in 12 months | C | 8 to 20% | BetterFloat has 60,000 | changed | VAL-E09 | EVD-3 |
| ASM-26 | The weekly email reaches 5,000 subscribers by month 12 | B clicks, D growth | 8 to 18% | Omeda: median click rate 2.86% | changed: 1,500 to 2,500 | VAL-E10 | EVD-6 |
| ASM-27 | Neutrality affects which site users choose | D | 15 to 30% | No review mentions bias | test | VAL-E12 | POS-2, POS-5 |
| ASM-28 | An index earns one recognised citation in 18 months | C | 30 to 50% | Two documented incumbents | changed | none; one press note at the next market move | POS-3 |
| ASM-29 | Automated posts and bots bring 7% of visits at month 12 | D | 10 to 25% | No evidence found | test | VAL-E13 | EVD-3 |
| ASM-30 | 1 to 3% of registered users pay for Plus as specified | B, C | 15 to 30% | RevenueCat median 2.18%; the leader's plan is free | test | VAL-E11 | MON-1, MON-2 |
| ASM-31 | A data tier at 24 euro or more finds 20 customers by 250,000 sessions | C | 35 to 55% | Incumbent data prices | test | VAL-E11 | MON-2 |
| ASM-32 | The first advertising network nets 2 to 5 dollars per thousand sessions | C | 25 to 40% | Tool sites earn 52% above one network's average | test | VAL-E15 | MON-4 |
| ASM-33 | Affiliate income reaches 3.84 dollars per thousand sessions | A terms, D earnings | 10 to 25% | Pay on new accounts only | changed: plan on 0.27 | VAL-E16 | MON-5 |
| ASM-34 | Marketplace money is 25% of revenue at 250,000 sessions | C | 35 to 55% | No disclosed earnings | test | VAL-E16 | MON-5 |
| ASM-35 | The business covers its fixed costs without gambling money | B | 90 to 97% | Costs are 25 to 60 euro a month | keep | none | POS-5 |

## 4. The traffic model

**Formula.** Organic visits = sum over query classes of (global monthly searches × language reach × rank share × click-through rate) × (1 + expansion add-on). Total visits = organic visits × total-to-organic multiple. Rank share is the volume-weighted share of a class's searches for which the site holds a top-ten position.

**Inputs at month 12 (low / base / high).**

| Input | Low | Base | High | Grade |
|---|---|---|---|---|
| Item names, searches a month | 0.8M | 1.8M | 3.0M | C |
| The seven other classes together (per class: review 09, section 1.2) | 1.1M | 2.3M | 4.4M | C to D |
| Language reach (English only) | 0.60 | 0.75 | 0.90 | D |
| Rank share, items (other classes: review 09, section 4.1) | 4% | 12% | 25% | D |
| Click-through rate, items | 1.5% | 2.5% | 4.5% | D |
| Expansion add-on | 0% | 5% | 15% | D |
| Total-to-organic multiple | 1.4 | 2.2 | 3.5 | C |
| Chance of a stall or demotion that cuts rank share to one fifth | | 15% | | D |

**Arithmetic for one class in full (item names, month 12).**

- Base: 1,800,000 × 0.75 × 0.12 × 0.025 = 4,050 visits a month.
- Low: 800,000 × 0.60 × 0.04 × 0.015 = 288.
- High: 3,000,000 × 0.90 × 0.25 × 0.045 = 30,375.

The eight classes at base sum to 8,714. With the expansion add-on: 8,714 × 1.05 = 9,149 organic visits. Total: 9,149 × 2.2 = 20,127.

**Click-through rate by position (non-branded queries; review 08, grade B).**

| Position | No overview | With overview, base | With overview, conservative |
|---|---|---|---|
| 1 | 22% | 9% | 4% |
| 2 | 10% | 5% | 2.5% |
| 3 | 6% | 3.2% | 1.8% |
| 4 | 4% | 2.4% | 1.2% |
| 5 | 3% | 2.0% | 0.9% |
| 6 | 2.2% | 1.5% | 0.7% |
| 7 | 1.6% | 1.1% | 0.5% |
| 8 | 1.2% | 0.85% | 0.4% |
| 9 | 0.8% | 0.55% | 0.3% |
| 10 | 0.5% | 0.4% | 0.25% |

A caution: the model in review 09 was built before this table existed and used recalled rates of 2 to 3.5 percent. In this table 2.5 percent is an average position of about 4 with an overview, not 5 to 8. If cohort pages sit at positions 5 to 8 (about 1.4 percent on average), base organic visits are about 55 percent of the figures below. The outputs are kept because EVD-1 is binding; the re-run at gate A must use this table (SEO-3), and the median may fall.

**Outputs (EVD-1), monthly visits, from 40,000 simulated draws.**

| | Month 6 | Month 12 | Month 18 | Month 24 |
|---|---|---|---|---|
| Organic: 10th percentile / median / 90th percentile | 700 / 2,800 / 7,400 | 2,600 / 9,300 / 21,800 | 5,400 / 19,700 / 43,900 | 8,500 / 31,400 / 70,500 |
| Total: 10th percentile / median / 90th percentile | 1,800 / 7,000 / 19,900 | 5,400 / 20,200 / 51,800 | 12,700 / 46,600 / 112,900 | 20,800 / 77,600 / 193,000 |

**Realistic expectation in one sentence.** About 10,000 organic and 20,000 total visits a month after one year and about 30,000 organic and 80,000 total after two, with one chance in ten of staying under 21,000 total at two years and one chance in ten of passing 190,000.

**What must be true to reach the 90th percentile.** At least two of these four: one tool ranks in the top three for its head term; a retention product lifts the multiple to 4; the second-vertical pilot works; an index is cited during a market-moving event. None is in the base case. The model applies no decline in demand; a continued fall of 20 percent a year cuts the month-24 figures by about a third.

**The five most sensitive inputs, and how each is replaced by a measurement.** The middle column is month-24 total visits when only that input moves from low to high (base 78,600).

| Input | Effect | Replaced by | When |
|---|---|---|---|
| 1. Rank share | 29,000 to 136,000 | First the share of top-ten places held by sites with authority under 40 or younger than two years (VAL-E01, export 3); then the keyword volume of queries where a cohort page averages position 10 or better, divided by class volume (VAL-E02) | Gate A (optional, EVD-4); days 30 to 180 after cohort 1 |
| 2. Class volumes | 36,000 to 142,000 | Exports 1 and 2 of VAL-E01, classified by landing-page pattern | Gate A (optional, EVD-4) |
| 3. Click-through rate | 44,000 to 137,000 | The audit picks the column of the table above per class (VAL-E01); then Search Console click-through rate by position, page type and device (VAL-E02) | Gate A (optional, EVD-4); gate B |
| 4. Total-to-organic multiple | 47,000 to 126,000 | Entrances (page views whose referrer is not the site itself) from the first-party page-view counter (or the IIS access logs of the host, if they are readable), as the stand-in for visits (HOST-7), divided by Search Console clicks (VAL-E17) | Monthly; gate B |
| 5. Expansion add-on | 72,000 to 103,000 | Impressions and clicks per indexed pilot page against Counter-Strike 2 pages (VAL-E03) | Gate B |

Language reach and the global multiplier are replaced at gate A if the owner runs it (country data in export 2; otherwise they stay model inputs until Search Console country data accumulates); the stall probability by the cohort 1 indexed share. The demand trend is tracked monthly from the Steam player average and the two published market values. The model and every re-run are kept in `docs/validation/traffic-model.md`.

## 5. The experiments

**Rules shared by all experiments.**

- **Counting.** Public pages are cached and identical for every visitor (HOST-2), so a small script reports events (experiment, arm, event name) to an uncached endpoint that adds one to a daily counter. No cookie, browser storage, address or identifier is kept. The arm is drawn at random per page view. An "exposure" is a page view in which the element was rendered, so rates are per page view, slightly stricter than per visitor. The first-party page-view counter (HOST-7) is the cross-check; no third-party analytics is used.
- **Honest demand tests.** Every "notify me" form says that the feature does not exist yet and that the address is used for one message when it opens. Addresses are deleted after that message, or after 12 months.
- **Sample size.** To tell a pass threshold p1 from a fail threshold p0 with about 80 percent power at 5 percent significance: n = 7.85 × (p1(1 − p1) + p0(1 − p0)) ÷ (p1 − p0)². This two-proportion approximation is conservative for a single measured rate. Example: 2 percent against 0.7 percent gives 7.85 × (0.0196 + 0.00695) ÷ 0.000169 = 1,233. Every sample below is computed this way from the two thresholds beside it.
- **Decision at full sample.** At or above p1: pass. At or below p0: fail. Between: inconclusive; build only the cheapest version or run once more.
- **Low-traffic rule.** If the sample is not reached by the deadline: pass early when successes already equal p1 × n; fail early when half the sample is reached and the rate is below p0; otherwise "not passed": the expensive version is not built (EVD-3) and the test resumes when traffic has doubled.
- **Records and cost.** Each result is recorded in `docs/validation/<experiment-identifier>.md`. Cost counts tasks of workstream VAL and owner hours.

### VAL-E01 Keyword export, audit and model re-run (gate A): how large is each query class, and can a new domain reach page one? (tests ASM-06, ASM-09, ASM-13 to ASM-15)

- **Optional (EVD-4).** Run only if the owner chooses; it is not needed before launch and nothing waits for it. Without it, cohorts are ordered by the proxy demand score of the search playbook (section 2.4).
- **Design.** One month of a keyword tool. Exports (sizes in review 09, section 7): (1) organic keywords with volume, position and landing page for csgoskins.gg, stash.clash.gg, csgodatabase.com, pricempire.com, tradeupspy.com, steamanalyst.com, csfloat.com and cs.money; (2) volume and difficulty for about 4,700 seeded terms: 2,125 item names bare and with "price", 46 containers with three modifiers, 60 tool terms, 150 marketplace terms, 100 glossary terms and 13 head terms, plus four more countries for the top 500; (3) top-ten results with authority and domain age for 500 sampled terms; (4) result-page features for those 500; (5) referring domains and (6) channel mix of the neutral sites; (7) keywords of incumbents in other verticals; (8) five-year trends for ten head terms. Audit: 200 item queries, checked for an overview and for a non-marketplace site with authority 40 or less at positions 3 to 10.
- **Metric.** Class volumes (export rows classified by landing-page pattern); share of top-ten places held by sites with authority under 40 or younger than two years; audit share. Source: the CSV exports.
- **Sample and thresholds (reviews 08 and 09).** Pass: item-class volume at least 0.8 million, young or low-authority share at least 2 percent, audit share at least 40 percent. Fail: volume under 0.8 million, share under 2 percent, or audit under 20 percent. Telling 40 from 20 percent needs 79 queries; 200 allows two demand strata.
- **Then.** Pass: phase 1 as planned. Fail: the low case becomes the planning case (gate A). Cost: two tasks, one owner day, about 140 dollars.

### VAL-E02 Cohort 1 indexation and ranking (gate B): do released pages get indexed, shown and clicked? (tests ASM-01 to ASM-04, ASM-06 to ASM-08)

- **Design.** The 300 pages of cohort 1 and the hand-written cohort 0, read at days 30, 60, 90 and 180 after release, by page type and device.
- **Metrics.** Indexed share: indexed ÷ submitted pages (`indexation_checks`, `page_index_states`). Shown share: indexed pages with at least 10 impressions in the last 28 days. Ranking share: indexed pages averaging position 10 or better, with at least 10 impressions in 28 days, for a query containing the page's own name. Click-through rate at positions 1 to 5, non-branded, once the page type has 5,000 impressions. The last three come from the Search Console Performance report, read in the interface or its export with a URL filter per page type and a device filter (the BigQuery bulk export is an optional upgrade, not used at launch, HOST-7); crawl health from `crawler_hits_daily`.
- **Sample.** 70 against 40 percent indexed needs 39 pages. 20 against 8 percent ranking needs 127 indexed item pages; 165 item pages give that if 77 percent are indexed. Cases and collections (60 pages, 76 needed) and lists (60 pages, 280 needed) are short: a result between their thresholds is inconclusive and is re-read at day 180. Smaller page types are judged by counts.

| Page type (pages) | Indexed share, pass / fail | Shown share | Ranking share | Click-through rate |
|---|---|---|---|---|
| Item (about 165) | 70% / under 40% | 50% / under 20% | 20% / under 8% | 3% / under 1.5%, or desktop under 1% |
| Case and collection (60) | 70% / under 40% | 50% / under 20% | 30% / under 12% | as item |
| Category and weapon list (about 60) | 70% / under 40% | 30% / under 10% | 10% / under 4% | 2% / under 1% |
| Marketplace profile, index, movers, tool (about 21) | all but two / under half | 10 pages / under 4 | 3 pages / none | recorded |
| Glossary and article (about 60; comparison group) | 70% / under 40% | recorded | recorded | 1.5% / under 0.8% |

Whole site, organic clicks in 28 days: day 90, pass at 1,000 with 20 referring domains, fail under 300; day 180, pass at 3,000 with 40 referring domains, fail under 1,000.

- **Where the thresholds come from.** Indexed share: the search playbook's stall rule. Item ranking share, item click-through rate and whole-site pass figures: review 08. The other ranking thresholds scale the item figures by the model's base rank shares (cases 6 percent against items 4 percent, lists 2 percent). Shown share and count rules are judgement. Whole-site fail figures are about half the model's low case.
- **Then.** Pass: the next cohorts open. Otherwise: gate B. Cost: two tasks, plus the owner's 30 minutes a week of OWN-021.

### VAL-E03 Second-vertical pilot: does a pilot page earn more search exposure than a Counter-Strike 2 page? (tests ASM-17, ASM-18)

- **Design.** 300 to 500 pilot pages (trading cards; Old School RuneScape as the fallback) in their own cohort and sitemap file, on the same templates, compared with cohort 1 item pages at the same age.
- **Metric.** The four metrics of VAL-E02, plus impressions and clicks per indexed page in 28 days; same sources.
- **Sample and thresholds (judgement, from the model's expansion input).** Pass: indexed share within 10 points of Counter-Strike 2, and impressions and clicks per indexed page at least 1.5 times the Counter-Strike 2 figures. Fail: indexed share under 40 percent, or both ratios under 0.67. 300 pages cover the share metrics; impressions per page are skewed, so medians and totals are compared without a significance test.
- **Then.** Pass: the vertical's full catalogue is built first. Fail: it stays at pilot size and the fallback is piloted. Cost: two tasks; the pilot pages belong to workstream EXP.

### VAL-E04 Price rich result: does Google show a price in the snippet of variant and case pages? (tests ASM-11)

- **Design.** `Product` markup with one `AggregateOffer` on 50 released variant pages and on 10 of the 40 cases; the other 30 cases are the control.
- **Metric.** Indexed marked-up pages showing a price ÷ indexed marked-up pages: Search Console product snippets report and a manual check of each live snippet.
- **Sample and thresholds (review 08).** Pass: 30 percent 60 days after indexation. Fail: under 10 percent, any policy warning, or test cases indexed over 5 points below the control. 59 indexed pages are needed and the batch gives 60 at most, so results between the thresholds are inconclusive.
- **Then.** Pass: markup on all variant pages. Fail: removed; no forecast changes. Cost: two tasks, one owner hour.

### VAL-E05 Tools and links: does a tool earn more links than an article of equal effort? (tests ASM-10)

- **Design.** The trade-up calculator and one data article get the same outreach list in the same week.
- **Metric.** New referring domains to each URL after 90 days: Search Console Links report (and Bing Webmaster Tools only if it has been added, HOST-7).
- **Sample and thresholds (review 08).** Pass: 10 domains and three times the article. Fail: under 5. One pair is a single comparison, not statistics; it can only rule out the extremes.
- **Then.** Pass: further tools come before further articles. Fail: link targets are cut. Cost: two tasks, three owner hours.

### VAL-E06 Alert demand: do visitors ask for email price alerts? (tests ASM-21)

- **Design.** A labelled "notify me" form on item pages, shown to a random half of page views.
- **Metric.** Distinct valid addresses submitted ÷ exposures: first-party event counts. Stage 2, once email alerts exist: clicks ÷ alert emails delivered.
- **Sample and thresholds (review 10).** Pass 2 percent, fail under 0.7 percent: 1,233 exposures, about a month at the base case and three or more at the low case. Stage 2: pass 15 percent, fail under 5 percent: 137 delivered alerts.
- **Then.** Pass: email alerts are built. Fail: they are not; the watchlist stays the only saved state. Cost: two tasks, shared with VAL-E07.

### VAL-E07 Alert channel preference: which channels do people choose when offered? (tests ASM-22)

- **Design.** The same form offers tick boxes: email, Telegram, Discord, browser notification.
- **Metric.** Sign-ups ticking a channel ÷ all sign-ups: first-party sign-up records.
- **Sample and thresholds (judgement; the reviews give none).** A channel passes at 25 percent and fails under 10 percent: 97 sign-ups, about 4,850 exposures at a 2 percent sign-up rate. Expect the low-traffic rule.
- **Then.** A passing channel is built after email; a failing one is not built.

### VAL-E08 Inventory tracking demand: do people value an inventory and come back? (tests ASM-23, ASM-24)

- **Design.** The inventory value tool (profile address pasted, no account) with a labelled "track this daily, notify me" form on the result.
- **Metric.** Completions ÷ tool-page exposures; profiles valued again on a later day within 7 days ÷ profiles valued (matched by a hash of the profile identifier). First-party counts.
- **Sample and thresholds (review 10).** Pass: 5 percent complete and 25 percent return. Fail: under 2 percent or under 10 percent. 585 exposures and 97 completions.
- **Then.** Pass: daily tracking and portfolios are built. Fail: the tool stays a one-off calculator. Cost: one shared set-up task, one read-out.

### VAL-E09 Browser extension demand: would visitors install an extension? (tests ASM-25)

- **Design.** A button "Browser extension: not built yet. Notify me" on item pages and the tools hub, for 30 days.
- **Metric.** Sign-ups ÷ exposures: first-party counts.
- **Sample and thresholds (review 10).** Pass 3 percent, fail under 1 percent: 765 exposures.
- **Then.** Pass: built in phase 3. Fail: dropped. Cost: one shared set-up task, one read-out.

### VAL-E10 Weekly email: do visitors subscribe? (tests ASM-26)

- **Design.** An inline box, no overlay, on index and movers pages, labelled as not yet started.
- **Metric.** Sign-ups ÷ exposures: first-party counts. Later: unique clicks ÷ delivered emails over six issues.
- **Sample and thresholds (review 10).** Pass 1 percent, fail under 0.3 percent: 2,065 exposures. Clicks: pass 2.5 percent, fail under 1.2 percent: 1,683 delivered emails, about 280 subscribers over six issues.
- **Then.** Pass: the automated weekly email is built. Fail: it is not. Cost: one shared set-up task, one read-out.

### VAL-E11 Pricing: is there demand for paid plans, and at which price? (tests ASM-30, ASM-31)

- **Design.** The pricing page shows the plans with "notify me" buttons. Three price pairs rotate by calendar week, so nobody sees two prices in one visit: Plus 5.99 and Pro 24 euro; Plus 8.99 and Pro 49; Plus 3.99 and Pro 79.
- **Ethics rule.** Nobody is charged and no payment details are requested. The page states above the plans that they are not yet available and that the price shown is being tested and may change. Everyone who signs up is offered the lowest tested price for their first 12 months.
- **Metric.** Clicks on a plan's button ÷ pricing-page exposures, per price pair; Pro enquiries (sign-ups ticking "commercial use"). First-party counts.
- **Sample and thresholds (review 10).** Pass: 4 percent click Plus, or 5 Pro enquiries. Fail: under 1.5 percent and no enquiry. That needs 668 exposures, and 1,138 per price to tell 4 from 2 percent between two prices. The pricing page will have perhaps 50 to 150 views a month in year one, so the low-traffic rule applies. A price is preferred only when every arm has 20 clicks; otherwise the MON-2 prices stand.
- **Then.** Pass: billing is built at the best tested price and MON-2 is updated. Fail: Plus is dropped or redesigned; data access is offered on request. Cost: two tasks.

### VAL-E12 Neutrality as a message: does saying "we sell nothing" change behaviour? (tests ASM-27)

- **Design.** Two headlines on the home page and game hub, drawn at random: one on neutrality, one on coverage. A one-question survey asks why the visitor chose the site.
- **Metric.** Exposures followed by a click to a deeper page ÷ exposures, per headline; survey answers naming independence ÷ answers. First-party counts.
- **Sample and thresholds (review 10).** Pass: 15 percent relative lift, or 20 percent of answers. Fail: no lift and under 5 percent. Review 10 proposed sign-up rates with 4,000 views per arm, but a 15 percent lift on a 2 percent rate needs about 36,700 per arm. The click-onward rate is used instead: 1,690 per arm (34.5 against 30 percent). Survey: 72 answers.
- **Then.** Pass: neutrality leads titles and press material. Fail: it stays a policy (POS-5) and the message leads with coverage and history. Cost: two tasks.

### VAL-E13 Automated social posts: do daily chart posts bring visits? (tests ASM-29)

- **Design.** One post a day for four weeks on Bluesky, a Telegram channel and one Discord server, posted by hand with tagged links so that no automation is built first. No paid platform.
- **Metric.** Tagged arrivals per post within 7 days: first-party counts, checked against the first-party page-view counter or the referrers in the IIS access logs of the host, if they are readable (HOST-7).
- **Sample and thresholds (review 10).** Pass: median 20 visits per post on one channel. Fail: under 5 on all. 28 posts per channel; visits per post are counts, so the median is used, and between the thresholds the test runs four more weeks once.
- **Then.** Pass: the post generator is built for the passing channels. Fail: no automation. Cost: two tasks, five owner minutes a day.

### VAL-E14 German-language test: do German pages add visits? (tests ASM-12)

- **Design.** The 50 English pages with the most clicks are published in German under `/de/`. Review 08 proposed 300 pages; 50 limits the cost.
- **Metric.** German clicks ÷ the English counterparts' clicks over 90 days; indexed share of both sets. Search Console Performance report filtered to `/de/` and to the English counterparts (interface or export), `page_index_states`.
- **Sample and thresholds (review 08).** Pass: 15 percent of English clicks, 60 percent indexed, English indexed share down at most 5 points. Fail: under 5 percent. 39 pages tell 60 percent indexed from 30 percent. The click ratio counts only if the English pages had 200 clicks in the period; otherwise "not passed".
- **Then.** Pass: German is translated in full and a second language tested. Fail: no translation. Cost: two tasks.

### VAL-E15 Advertising revenue: what does a session earn? (tests ASM-32)

- **Design.** The first advertising network on one page type (list pages), behind the consent platform, for 30 days.
- **Metric.** Net revenue ÷ sessions on those pages × 1,000: network report, with page views from the first-party page-view counter (HOST-7) as the denominator when the network reports no session count. Guard: Core Web Vitals stay "Good".
- **Sample and thresholds.** Pass: 2 dollars per thousand sessions. Fail: under 1 dollar (review 10; the monetisation model's low case). 30 days and 20,000 sessions: revenue is not a proportion, and 30 days covers the monthly cycle of advertiser budgets. At the base case this traffic exists only around month 12.
- **Then.** Pass: advertising on all permitted templates. Fail: slots stay empty until the second network's traffic threshold. Cost: two tasks, two owner hours.

### Measurements that need no build of their own

| Id | Tests | Metric and source | Pass / fail | Read at |
|---|---|---|---|---|
| VAL-E16 | Affiliate income (ASM-33, ASM-34) | Share of outbound clicks (`affiliate_clicks`) credited as new users, and revenue per thousand sessions, from programme reports; 60 days, 2,000 clicks | 5% and 1 dollar / under 2% or under 0.25 dollars | Gate C |
| VAL-E17 | The multiple (ASM-19, ASM-20) | Total visits (entrances from the first-party page-view counter, as in section 4) ÷ Search Console clicks; share of weekly visits that are signed in or arrive tagged from our own messages; 8 weeks | 25% returning / under 12% | Gate B |
| VAL-E18 | Gradual release (ASM-05) | Cohort 3 split at random: half released at once, half at 500 a week; indexed share 28 days after release | Gradual arm 10 points higher: keep the waiting rules / otherwise drop them | Cohort 3 |

Review 08 also proposed releasing half of the item pages without the comparison and history modules. That test is not run, because those pages would fail SEO-1.

## 6. The gates as decision procedures

The owner decides at every gate. A gate changes the plan only through a pull request that edits `docs/01-decisions.md`.

### Gate A: end of phase 0 (EVD-4)

Optional: held only if the owner buys the keyword export (VAL-E01). Nothing waits for it; without it, phase 1 proceeds unchanged.

Inputs: the read-out of VAL-E01 and the re-run model. Recorded in `docs/validation/gate-a.md`.

| Result | Action |
|---|---|
| All three pass thresholds met; re-run median within 30 percent of EVD-1 | Proceed with phase 1 unchanged |
| Item-class volume under 0.8 million, or young and low-authority share under 2 percent, or audit share under 20 percent | The low case becomes the planning case. Counter-Strike 2 is limited to cohort 1 and the tools; the second-vertical pilot and the demand tests get the freed effort |
| Audit share between 20 and 40 percent | Proceed, but no cohort beyond the second opens before gate B |
| Re-run median differs from EVD-1 by more than 30 percent | EVD-1 is replaced with the new figures |
| A class's measured volume changes the order of classes | Cohort 1 and 2 contents are reordered |
| Export 7 shows a higher reachable demand per page for the fallback vertical | The pilot vertical is swapped |

### Gate B: 90 and 180 days after cohort 1 (EVD-5)

Inputs: VAL-E02, VAL-E03, VAL-E17. Recorded in `docs/validation/gate-b-090.md` and `gate-b-180.md`. "Passes" means the item row and the whole-site figures of VAL-E02 pass; "fails" means either fails.

| Counter-Strike 2 | Pilot | Action |
|---|---|---|
| Passes | Passes | Build the second vertical's full catalogue first; keep opening Counter-Strike 2 cohorts |
| Passes | Inconclusive | Scale Counter-Strike 2; keep the pilot at its size; re-read at day 180 |
| Passes | Fails | Scale Counter-Strike 2; pilot the fallback vertical |
| Inconclusive | Any | Hold: no cohort beyond the second; apply the stall procedure of the search playbook; re-read at day 180 |
| Fails | Passes on its own thresholds | Move the main effort to the second vertical; freeze Counter-Strike 2 at its released pages |
| Fails | Fails, day 90 | Stall procedure; nothing expensive is started |
| Fails | Fails, day 180 | Stop and rethink: the owner chooses between a different vertical pilot, a retention-led product, or maintenance mode at hosting cost only |

### Gate C: rolling (EVD-6)

Inputs: each read-out of VAL-E04 to VAL-E16 as it completes. Recorded in `docs/validation/gate-c-log.md`, one dated row per decision.

| Result | Action |
|---|---|
| Pass | The feature is built to its specification; the read-out task provides the capability that the feature's tasks wait for |
| Inconclusive | Only the cheapest version is built, or the test is extended once |
| Not passed under the low-traffic rule | Not built; the test resumes when traffic has doubled |
| Fail | Not built; the register records it; no re-test for six months unless new evidence appears |

## 7. What we will not know, and the residual risks

- **Whether the item-page positions last.** Ninety days of ranking says little about the next core update; a comparable site gained 55 percent and lost 17.5 percent ten weeks apart.
- **The base rate for new sites.** No survivorship-aware dataset exists, so the percentiles in section 4 remain judgement around measured inputs.
- **Causes.** The experiments measure demand for a feature, not whether the feature causes people to return. A passed demand test can still produce a feature few people use.
- **Small samples.** Several tests will end under the low-traffic rule. That protects against building on nothing; it does not prove a feature would fail.
- **Shrinking market.** Players and market value have fallen for nine months. The model applies no decline. The pilot is the hedge; it may fail too.
- **Artificial intelligence overviews.** Prevalence tripled in a year and desktop click-through at position 1 fell from 16.7 to 2.1 percent in one study. Counter-Strike 2 is a desktop game. The trend can make every threshold above harder to reach.
- **Competitors.** The leader already gives alerts and portfolios away and can copy a methodology page in a week. Twelve other data sites target the same terms.
- **Platform rules.** Valve bars skin trading sites as tournament sponsors and is moving activity back to Steam; Steam endpoints are a grey area (DATA-4); the Chrome Web Store restricts affiliate links in extensions; Google's product snippet filter names weapons. Any of these can remove a data source, a revenue line or a feature without notice.

## 8. Summary for the owner

**The honest odds.**

| Outcome | Chance |
|---|---|
| 3,000 organic visits a month by month 9 | 25 to 45% |
| 20,000 total visits a month at month 12 | about 50% (it is the model's median, and the median may fall at the optional gate A) |
| Under 5,400 total visits a month at month 12 | about 10% |
| 100,000 organic visits a month by month 18 | 2 to 6% |
| The site covers its hosting costs | 90 to 97% |
| The site pays for the owner's time within two years | low: the median, 77,600 visits a month at 3 to 10 dollars per thousand sessions, is 230 to 780 dollars a month |

**At risk before each gate.**

| Gate | Money | Owner time (estimate) | What is built by then |
|---|---|---|---|
| Launch, week 1; A (optional) after it | About 25 euro of hosting; 140 dollars for the keyword tool only if the owner runs gate A | Under one hour before launch (MIN-5, `docs/13-owner-checklist.md`), plus one day for the export if gate A is run | The live site, price archiving from the keyless sources, the fee calculator and a first set of item pages |
| B, first read, about month 5 | About 125 euro of hosting in total | 1 to 2 hours a week | Counter-Strike 2 core pages, 300 released pages, 300 to 500 pilot pages, the demand tests |
| B, second read, about month 8 | About 200 euro in total | The same rhythm | Only the features whose tests passed |
| C, each test | Nothing extra | 0 to 3 hours per test | One or two small tasks per test; nothing over ten tasks before a pass |

The cost of the coding agents is not estimated here.

**The three cheapest ways to raise the odds.**

1. **Buy the data early, if the owner chooses (optional gate A, EVD-4).** The keyword export and the 200-query audit cost about 140 dollars and one day, and they replace the two most sensitive inputs of the model. Cohort 1 can then be chosen from measured volumes and from queries where small sites already rank; building does not wait for it.
2. **Put the first link effort into one tool.** The trade-up calculator's incumbent has authority 32; a tool that wins its head term could alone add 10,000 to 30,000 visits a month. Young domains that rank have about 40 times the links of those that do not, so a few hours of honest outreach a month is worth more than more pages.
3. **Run the second-vertical pilot early and let gate B choose.** Card demand is many times larger than Counter-Strike 2 demand, and 300 to 500 pages on existing templates is the cheapest hedge against a shrinking launch market.
