# 08 - Evidence review: organic search assumptions

Date: 2026-12-16. Scope: the organic search assumptions in `docs/01-decisions.md` (sections 1, 7, 10) and `docs/03-search-engine-optimisation-playbook.md` (sections 1, 2), tested against published evidence. Web research only; 30 pages fetched (the cap). Search returned titles without snippets, so every number comes from a fetched page unless marked.

Grades: **A** primary measurement or official documentation; **B** large third-party study with stated method; **C** case studies or vendor data; **D** expert opinion or our own judgement. Probabilities are my judgement, not computed from data.

---

## 1. A new domain earns meaningful long-tail traffic within 4 to 9 months

**Claim:** SEO-3 and playbook 1.3: four to nine months to meaningful long-tail traffic; base case 3,000 organic visits a month at month 6, 8,000 at month 9; "domains under one year old hold 0.5 to 0.7 percent of top-ten positions".

**Evidence**

| Source | Method and sample | Finding | Weakness |
|---|---|---|---|
| Ahrefs, "How long does it take to rank", May 2025 | 1 million random URLs first seen September 2023, followed one year | 1.74% reached the top 10 (5.7% in 2017). In a second sample of 2 million English, non-empty pages, 6.11%. Of the pages that got there, 40.82% did so within one month. | Pages, not domains; all site ages mixed; any keyword counts. |
| Same study | Top 10 for 1.3 million United States keywords | 72.9% of top-10 pages are over three years old; 13.7% under one year. | Age by first crawl date. |
| SE Ranking, domain age, 21 May 2026 | Snapshot of 100,000 result pages, 147,195 top-10 domains, WHOIS age | Domains **under two years**: 2.03% of the top 10, 1.42% of the top 3. Median top-10 domain 17.3 years. Median young domain: 45 referring domains; the young domains that stand out: 1,921. One young domain's 75 top-10 keywords: average difficulty 13, maximum volume 590, 40 under 100 searches a month. | One day, one location; correlation only. |
| Ahrefs, search traffic study, December 2023 | About 14 billion pages, estimated traffic | 96.55% of pages get no Google traffic; 1.94% get one to ten visits a month. Of about 20 million pages with no referring domains, 2,997 got over 1,000 visits (1 in 6,671). | Estimates miss long-tail queries. |
| Usermaven via Search Engine Journal, December 2026 | 554 small and medium business sites, same six weeks in 2024 and 2026 | 71% lost search traffic; median drop 28%; search share of traffic fell from 34% to 19%. | One vendor's customers; existing sites. |

**Assessment.** A new domain can rank quickly, for very small keywords. The plan's "0.5 to 0.7 percent under one year" is not on the SE Ranking page as fetched; it gives only a zero-to-two-year bucket at 2.03%. Young domains that rank have about 40 times the links of the median young domain, so links, not age, are the constraint.

**Grade: B** (large studies, none specific to new data sites). **Verdict: weakens the size, supports the direction.**

**Probability:** 25 to 45 percent that the site reaches 3,000 organic visits a month by month 9; 10 to 25 percent that it reaches the base case of 8,000. Reasoning: a young domain wins keywords of tens to hundreds of searches, and search traffic overall is shrinking.

---

## 2. Programmatic data pages with comparison and history are treated as valuable

**Claim:** SEO-1: cross-market comparison, history, spread and liquidity keep pages out of scaled content abuse.

**Evidence**

- Google policy (earlier research, not re-fetched): scaled content abuse covers pages made at scale "primarily to manipulate rankings". Grade A for the rule; silent on where our pages fall.
- Glenn Gabe, August 2026 spam update (earlier research): four thin programmatic or scraped sites demoted, one across its whole domain. Grade C; losers only.
- Zyppy (Cyrus Shepard), 9 April 2026: over 400 winning and losing sites from the December 2025 core update, hand-labelled, traffic from Ahrefs. Winners against losers: allows task completion 83.7% against 50.2%; proprietary assets 92.9% against 57.1%; offers a product or service 70.2% against 34.6%; tight topical focus 75.9% against 61.3%; strong brand 32.6% against 16.1%. Win rate 13.5% with none of the five traits, 68.1% with four. Correlational; subjective labels.
- Amsive (Lily Ray) on the March 2026 core update, via Search Engine Journal: more than 2,000 domains, Sistrix visibility. Aggregators and user-generated platforms lost; first-party sites gained ("the company that owns the thing"). GoodRx, a drug price comparison site, gained 55%.
- Aleyda Solis on the May 2026 core update, Sistrix, United States and United Kingdom, no sample size: "The distinction isn't aggregator vs non-aggregator." Reference aggregators and tools fell 13% (United States) and 29% (United Kingdom); transactional marketplaces rose 17% and 21%; Skyscanner rose 47%; GoodRx fell 17.5% (United States) and 80% (United Kingdom); fandom.com rose 5.6% and 10.2%. In Germany in March (Sistrix), 134 losers against 32 winners; seven language tools fell 7 to 30%.

**Assessment.** SEO-1 matches what distinguishes winners (proprietary data, task completion, focus). Two things cut against us. In two 2026 core updates the sites that own the transaction or brand gained and intermediaries lost; in Counter-Strike 2 the marketplaces own the transaction. And a price comparison site swung from plus 55% to minus 17.5% between two updates ten weeks apart, so even a "valuable" aggregator should expect large swings. No visibility data for any game database or skin price site was found.

**Grade: C.** **Verdict: supports the design rule; weakens the expectation of stable rankings against marketplaces.**

**Probability:** 60 to 80 percent that the site avoids a site-wide spam or quality demotion in year one if SEO-1 is enforced; 30 to 50 percent that item pages hold page-one positions against marketplaces through two consecutive core updates. Reasoning: the design has three of Zyppy's five traits but lacks brand and, until phase 3, a product.

---

## 3. Gated cohorts improve indexation compared with releasing everything at once

**Claim:** SEO-2: cohorts of 300 to 20,000; the next opens at 70% indexed.

**Evidence**

- John Mueller, Google, 9 April 2023 (Search Engine Roundtable): asked whether to publish 8,000 pages at once or gradually, he said there is no reason to delay good content artificially. Earlier, per the same article, he said releasing hundreds of thousands of pages at once is a problem only for server capacity, and trickling "often causes more problems than it solves". Matt Cutts advised the opposite a decade earlier. Grade A.
- Mueller and Martin Splitt, Search Engine Journal, 17 July 2026: if Google's systems are "seriously worried about the quality of the website" they index fewer pages; non-indexing is "sometimes" a quality signal; the not-indexed states mean Google will look again once satisfied with the site. Grade A.
- One case, GasPriceCheck (DEV Community, May, year not shown): 33,620 templated pages released overnight; a few months later about 6,200 indexed (18%), about 18,000 crawled but not indexed, about 8,500 discovered but not indexed. One page was indexed two weeks after about 80 Reddit visits. Grade C to D: one site, no control.

**Assessment.** No experiment shows that drip release raises the indexed share. Google says the opposite about timing and says the driver is site-level quality. The evidence supports the other half of the gate: releasing only pages that pass a quality rule and measuring each batch. The 70% threshold, 14-day minimum and cohort sizes are practitioner belief.

**Grade: D** for "cohorts improve indexation"; **A** for "site quality decides indexation". **Verdict: contradicts the timing mechanism, supports the quality gate.**

**Probability:** 15 to 35 percent that drip timing itself raises the indexed share by 10 percentage points or more; 65 to 85 percent that the data-quality rule does. Reasoning: Google has denied the first twice and described the second.

---

## 4. Single-item price queries are winnable at positions 3 to 8 by a low-authority site

**Claim:** playbook 1.1: a site with authority score 39 ranks second for a 2,900-volume skin query, so thousands of pages at positions 3 to 8 is the realistic year-one win.

**Evidence on winnability.** One data point (pricempire.com at position 2), and that site has about 7,300 referring domains, so it is not low authority next to a new domain. The SE Ranking case shows what a young domain wins: difficulty 13, volumes mostly under 100. Difficulty of item queries has not been measured. Grade D.

**Evidence on click-through rate**

| Source | Method | Finding |
|---|---|---|
| SE Ranking, 30 November 2026 | Search Console data, 33,553 sites, 1.28 million monthly observations, non-branded, five countries; January to April 2025 against May to August 2026 | Median rate: position 1 15.9% to 9.0%; position 2 5.6% to 4.0%; position 3 4.6% to 3.0%. **Desktop position 1: 16.7% to 2.1%. Mobile position 1: 15.6% to 15.2%.** Overviews on tracked queries: 28.66% (May 2025) to 84.16% (September 2026). |
| Ahrefs, 4 February 2026 | 300,000 keywords, Search Console, desktop, December 2025 | Reduction with an overview, positions 1 to 10: 58.0%, 50.8%, 46.4%, 38.8%, 32.6%, 30.5%, 29.7%, 28.8%, 29.7%, 19.4%. |
| First Page Sage and Advanced Web Ranking, 2026 (via a secondary compilation, not checked at source) | 1,184 domains; millions of United States keywords | First Page Sage: position 1 22.6%, position 2 10.2%, position 3 5.8%, position 10 0.5% without an artificial intelligence answer; position 1 3.6% with one. Advanced Web Ranking desktop, July 2026: position 1 20.02% overall, 9.69% with an overview. |
| Anicca, November 2026 | 8,300 non-brand queries, six United Kingdom sites | Positions 1 to 3 about 1.8%; 4 to 6 about 0.8%; 7 to 10 about 0.45%. |

Seer Interactive (53 brands, 5.47 million queries) measured 3.82% without an overview and 2.36% with one across all positions in February 2026. Sources disagree by a factor of five at position 1 because they mix brand and non-brand queries, devices and averaging methods. Desktop figures are the least stable (Advanced Web Ranking: 45.6% in February, 14.6% in May 2026).

**Rates to use in the traffic model** (non-branded). Positions 1 to 3 and 10 without an overview follow First Page Sage; positions 4 to 9 are my interpolation; "with overview" applies the Ahrefs reductions and lands within a point of SE Ranking's 2026 medians (9.0, 4.0, 3.0); the conservative column is my judgement between First Page Sage's 3.6% and Anicca's bands.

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

Example: a 300-search item query at position 5 with an overview yields about 6 visits a month; the 2,900-search top skin about 58. Positions 3 to 8 are worth 1 to 3 percent of volume.

**Grade: B** for the rates; **D** for winnability. **Verdict: weakens.**

**Probability:** 15 to 35 percent that at least 20 percent of the first cohort's item pages average position 8 or better for their own name by month 9. Reasoning: the only supporting case has thousands of referring domains.

---

## 5. Price, tool and navigational queries are less affected by overviews than informational queries

**Claim:** SEO-7 and playbook 1.1: risk "low to medium" for item prices, "low" for tools, indexes and brand; prevalence "informational 36%, commercial 8%, transactional 5%" (Seer).

**Evidence**

| Source | Sample | Finding |
|---|---|---|
| Ahrefs, 10 November 2025 | 146 million desktop result pages, September 2025 | Overviews on 20.5% overall: informational 21.4%, commercial 4.3%, transactional 2.1%, navigational 0.9%. Games 13.7%, shopping 3.2%. One-word queries 9.5%, seven or more words 46.4%. |
| Ahrefs, 2 October 2026 | 232.8 million United States desktop crawls, July to September 2026 | Non-branded keywords: 73.5% (July), 78.3% (September). Branded: 61.3% (July), 82.91% (29 September). The late 2025 study had 24.9% and 13.1% on a different sample. |
| SE Ranking, November 2026 | Tracked non-branded queries | 28.66% (May 2025) to 84.16% (September 2026). Semrush, on 400 commercial keywords: 45.75% (September 2025) to 88% (August 2026). |
| Seer, April 2026 | 53 brands | By format: comparison 95.4%, question 85.9%, **price, cost or buy 83.4%**. The same report gives transactional 5% by intent; it does not reconcile the two. |
| Advanced Web Ranking, 2026 | Search Console, millions of keywords | Qualitative only: transactional queries lose the fewest clicks to an overview, navigational start from the highest rate. |
| SparkToro with Similarweb, June 2026 | United States panel, January to April 2026, size not stated | 68.01% of searches end without a click; 60.45% in 2024 (different panel); about 49% in 2019. A Datos panel (iPullRank, 13.1 billion events, mostly desktop) shows a slower rise, 2.6 points in 15 months to December 2025. |

**Assessment.** The relative claim held in 2025 data and probably still holds. The absolute claim does not: by the third quarter of 2026 overviews appear on most keywords of every class measured, including branded ones, and "price" queries were already at 83% early in the year. No 2026 breakdown by intent after the expansion, and none for games, was found.

**Grade: B**, with conflicting sources and nothing specific to our queries. **Verdict: supports the ordering, contradicts "low" risk.**

**Probability:** 55 to 75 percent that item, tool and index pages keep a higher click-through rate than glossary pages at the same position; 15 to 35 percent that overviews appear on fewer than 30 percent of item price queries in 2027. Reasoning: three trackers show prevalence above 70 percent by September 2026.

---

## 6. Free tools and calculators attract links and rank more easily than articles

**Claim:** playbook 1.1 and section 9; the high case needs one tool in the top five.

**Evidence.** No systematic study of links by content format was found; the Ahrefs article on linkable assets (2018, updated 2020) is examples only: CoSchedule Headline Analyzer 3,600 referring domains, Coolors 5,000, Brewer's Friend calculator 190, Adobe Shortcut Mapper 130. Ahrefs' own studies earned 250 to 470 each. All are chosen winners. Zyppy's task-completion correlation (0.381) supports tools ranking well on existing sites. Against: reference tools fell in the May 2026 update and language tools fell in Germany in March 2026. In our niche tradeupspy.com ranks first or second with authority score 32 (earlier research).

**Grade: C** (survivorship-biased examples plus one correlational study). **Verdict: weakly supports.**

**Probability:** 30 to 50 percent that one tool earns 50 or more referring domains in its first 12 months; 15 to 30 percent that one reaches the top five for its head term in that time. Reasoning: the incumbent is weak, but no base rate exists.

---

## 7. Product markup with aggregate offers produces price rich results

**Claim:** SEO-4: `Product` with `AggregateOffer` on item pages; test cases first because of the gambling exclusion.

**Evidence.** Google's product snippet documentation (last updated 8 September 2026, fetched): product snippets are for "product reviews and aggregator sites"; `AggregateOffer` requires `lowPrice` and `priceCurrency`; "**Don't use AggregateOffer to describe a set of product variants**"; the price-drop enhancement needs `Offer`; appearance is not guaranteed. Content restriction: no "content related to **firearms and weapons**, recreational drugs, tobacco and vaping products, and gambling-related products". No test of rich results on aggregator pages was found.

**Assessment.** Eligibility is confirmed. The plan has missed two points. The item page carries several exteriors on one URL (URL-2); an aggregate offer spanning them describes variants, which is forbidden, so the markup must describe one named variant across marketplaces. And the restricted list names weapons as well as gambling: skins are not weapons, but page titles say "AK-47" and "knife" and the filter is automated.

**Grade: A** for eligibility; **D** for whether results will show on our pages. **Verdict: supports with two corrections.**

**Probability:** 35 to 60 percent that a price shows in the snippet for at least 30 percent of indexed item pages within six months. Reasoning: eligible by the rules, but new domains often wait and the weapons wording is an unknown.

---

## 8. Translation into German, Polish, Brazilian Portuguese, Turkish and Russian adds proportionate traffic

**Claim:** phase 4 "first translated languages", phase 5 Russian.

**Evidence**

- Steam survey, October 2026 (via ixbt.games): English 39.04%, Simplified Chinese 21.98%, Russian 10.14%, Spanish 4.83%. The other target languages are each below Spanish.
- Leetify, July 2022, more than 7 million matchmaking players of the previous game (via skin.club): Russia 11.51%, United States 10.71%, Brazil 5.32%, Poland just below Brazil.
- Competitor visits by country (earlier research, Semrush): Germany 4 to 9%, Poland 4 to 8%, Brazil 3 to 5%, Turkey about 5%. These visitors already reach English pages.
- Ahrefs multilingual article (2017, updated 2024): ten global brands average 37% of organic traffic from multilingual pages and a 58.7% "lift"; the author calls it "a small sample", the method is undefined and every example is a success.

**Assessment.** The four Google-market languages cover perhaps 15 to 25 percent of the audience by country, and item names are searched in English, so English pages already capture part of it. Translation multiplies page count on a domain whose main constraint is indexation. No evidence for "proportionate" was found.

**Grade: C to D.** **Verdict: weakens.**

**Probability:** 20 to 40 percent that four languages add 20 percent or more to organic visits within six months of release; 25 to 45 percent that Russian adds 10 percent or more. Reasoning: demand shares are small and partly served already; Russian is large but sits on another search engine.

---

## 9. Base rates for new content or data sites

**No survivorship-aware dataset was found** for the share of new sites reaching 10 thousand, 100 thousand or 1 million monthly organic visits, or the time taken. Published case studies are winners. The proxies are in section 1. The comparison sites in the plan took several years to reach 45,000 (tradeupspy.com) and 104,000 (pricempire.com).

**Grade: D.** My ranges, for this site with the plan executed competently: 10 thousand organic visits a month by month 12, 20 to 35 percent; 100 thousand by month 18, 2 to 6 percent; 1 million within three years, under 1 percent. The playbook's base case (15,000 at month 12) sits above my median; its low case (3,000) is nearer.

---

## 10. Findings the plan has not considered

1. **Overview prevalence roughly tripled during 2026** (section 5). The largest change to the odds, and negative.
2. **Desktop click-through collapsed while mobile held** (SE Ranking: position 1 desktop 16.7% to 2.1%, mobile 15.6% to 15.2%). Counter-Strike 2 is a desktop game; desktop data is unstable, so measure first.
3. **Search is shrinking as a share of traffic for existing sites** (34% to 19% in two years; direct up 45%). This supports POS-4.
4. **Visits may speed indexing** (one anecdote). Weak, positive, cheap to test.
5. Also new to the plan and covered above: first-party sites beat intermediaries in two 2026 core updates (section 2); Google advises against trickling (section 3); snippet rules on weapons and variants (section 7).

---

## (a) Verdict table

| # | Assumption | Grade | Probability | Verdict |
|---|---|---|---|---|
| 1 | Meaningful long-tail traffic in 4 to 9 months | B | 25 to 45% for 3,000 a month by month 9; 10 to 25% for 8,000 | Change (lower the base case, fix the citation) |
| 2 | Data pages treated as valuable | C | 60 to 80% no demotion; 30 to 50% stable page one against marketplaces | Keep the rule; test before investing in scale |
| 3 | Cohorts improve indexation | D | 15 to 35% for timing; 65 to 85% for the quality rule | Change (keep quality gate, test timing) |
| 4 | Item queries winnable at positions 3 to 8 | D (rates B) | 15 to 35% | Test before investing |
| 5 | Price, tool and navigational queries less affected | B, conflicting | 55 to 75% ordering; 15 to 35% low prevalence | Change (risk ratings) |
| 6 | Tools earn links and rank more easily | C | 30 to 50% for 50 domains; 15 to 30% top five | Keep; test |
| 7 | Aggregate offer markup gives price results | A eligibility, D display | 35 to 60% | Keep with two corrections; test |
| 8 | Translation adds proportionate traffic | C to D | 20 to 40% | Change (defer, test one language) |
| 9 | Base rates support the forecast | D | 20 to 35% for 10 thousand by month 12; 2 to 6% for 100 thousand by month 18 | Change (re-base) |

## (b) Cheapest experiments for assumptions graded C or D

| # | Experiment | Measurement | Size or duration | Pass | Fail |
|---|---|---|---|---|---|
| 2 | In cohort 1, randomise the 165 item pages into the full template and one without the cross-market and history modules | Indexed share per arm, from two sitemap files | 28 days | Full arm at least 15 points higher, or both arms at 70% or more | Both arms under 40% |
| 3 | Split cohort 3 at random: 2,500 pages on day 0; 2,500 at 500 a week | Indexed share 28 days after each URL's release | 9 weeks | Drip arm at least 10 points higher: keep timed cohorts | Under 10 points: drop the waiting rules, keep the quality rule. (Arms share one site; this tests timing only.) |
| 4a | Before building: result-page audit of 200 item queries stratified by demand score (tens of dollars) | Overview present; whether a non-marketplace site with authority 40 or less sits at 3 to 10 | One day | At least 40% of result pages have such a site | Under 20% |
| 4b | Cohort 1 item pages | Share with average position 10 or better for the item's name and at least 10 impressions in 28 days | 90 days after indexation | At least 20% | Under 8% |
| 5 | Same audit, 50 queries each for item price, tool, index, glossary, monthly; then Search Console click-through by page type and device | Overview share by class; click-through at positions 1 to 5 after 5,000 impressions per class | 60 days | Item-price overview share at most half the glossary share; item click-through at least 3% | Item click-through under 1.5%, or desktop under 1% |
| 6 | Release the trade-up calculator and one data article of equal effort with the same outreach | New referring domains to each | 90 days | Tool has at least 10 and at least three times the article | Tool under 5 |
| 7 | Mark up 50 skin item pages (single-variant aggregate offer) and 20 case pages | Search Console product snippets report; manual check of all 70 live snippets | 60 days after indexation | Price shown for at least 30% of indexed pages | Under 10%, or any weapons or gambling policy warning |
| 8 | Translate the 300 pages of cohort 1 into German only | German clicks as a share of the English counterparts' clicks; indexed share of both | 90 days | At least 15% of English clicks, at least 60% indexed, English indexed share not down more than 5 points | Under 5% of English clicks |
| 9 | Cannot be settled by experiment; set decision points | Organic visits a month and referring domains | Month 6 and month 9 | Month 6: at least 1,000 visits and 40 referring domains. Month 9: at least 3,000 | Below either: re-plan before adding games |

## (c) Recommended changes to the plan

1. **Re-base the forecast (playbook 1.3).** Use the click-through table in section 4 and the Ahrefs and SE Ranking ranking rates. Suggested base: 1,000 at month 6, 3,000 at month 9, 6,000 to 8,000 at month 12, 20,000 at month 18; keep the low case; the current base becomes the high case. Evidence: sections 1, 4, 9.
2. **Correct SEO-3's citation.** SE Ranking: domains under two years hold 2.03% of top-10 positions; "under one year, 0.5 to 0.7%" was not found. Add Ahrefs 1.74 to 6.11%.
3. **Rewrite the overview risk column (playbook 1.1) and SEO-7.** Remove "informational 36%, commercial 8%, transactional 5%". Rate item price queries medium to high, tools and indexes medium, brand low to medium. Keep the priority order. Evidence: section 5.
4. **Separate the two halves of SEO-2.** Keep the data-quality rule, per-cohort sitemaps, weekly check, stall procedure and pruning. Treat the 70% threshold, 14-day minimum and cohort sizes as a hypothesis; run experiment 3; if timing shows no benefit, release every page that passes the quality rule. Evidence: section 3.
5. **Amend SEO-4.** Aggregate offers must describe one named variant across marketplaces, never a range across exteriors. Extend the small-batch test from cases to skins because of the weapons wording. Evidence: Google documentation, 8 September 2026.
6. **Add device to measurement (playbook section 10).** Report click-through by device and page type from week one. Evidence: SE Ranking.
7. **Put link counts in the forecast.** State the referring-domain count each case assumes and review it monthly. Evidence: SE Ranking; Ahrefs 1 in 6,671.
8. **Defer translation and remove it from the phase 4 exit condition** until experiment 8 passes with German. Evidence: section 8.
9. **Extend the keyword purchase (playbook 10.4) to a result-page audit** (experiment 4a) before cohort 1 is chosen; it is the cheapest way to reduce the largest uncertainty.
10. **Do not move retention work later.** Task completion, proprietary assets and brand mark 2026 winners, and search share is falling. Evidence: Zyppy; Usermaven.

---

## Sources

Fetched (30):

1. https://ahrefs.com/blog/how-long-does-it-take-to-rank/
2. https://seranking.com/blog/domain-age-ranking-factor/
3. https://seranking.com/blog/google-organic-ctr-benchmarks/
4. https://sparktoro.com/blog/in-2026-less-than-one-third-of-google-searches-still-send-a-click/
5. https://ahrefs.com/blog/ai-overview-triggers/
6. https://searchengineland.com/google-ai-overviews-nearly-double-commercial-keywords-498078
7. https://www.seerinteractive.com/blog/aio-impact-on-google-ctr-2026-update
8. https://www.searchenginejournal.com/googles-march-core-update-shifted-visibility-away-from-aggregators/573621/
9. https://www.aleydasolis.com/en/ai-search/google-may-2026-core-update-analysis-intent-market-fit-and-source-type-drove-the-biggest-visibility-shifts
10. https://ahrefs.com/blog/ai-search-trends/ (nothing new)
11. https://community.skin.club/en/articles/cs2-audience
12. https://ahrefs.com/blog/link-building-with-tools/
13. https://developers.google.com/search/docs/appearance/structured-data/product-snippet
14. https://anicca.co.uk/blog/organic-ctr-by-position-in-2026/
15. https://www.seroundtable.com/google-delay-release-of-thousands-of-pages-35200.html
16. https://searchenginejournal.com/google-explains-seo-connection-of-site-quality-to-non-indexed-pages/582683
17. https://signal.zyppy.com/p/winning-google
18. https://ahrefs.com/blog/multilingual-seo
19. https://ahrefs.com/blog/search-traffic-study/
20. https://www.searchenginejournal.com/google-march-core-update-left-4-losers-for-every-winner-in-germany/571639/
21. https://www.advancedwebranking.com/ctrstudy (text only; position curves are in charts and were not readable)
22. https://ipullrank.com/zero-click-behavior-analysis-q3-2026
23. https://ahrefs.com/blog/ai-overviews-on-branded-searches/
24. https://translated.com/resources/organic-traffic-new-language (vendor; not relied on)
25. https://dev.to/gaspricecheck/templating-got-me-to-33620-pages-indexing-them-was-the-hard-part-kem
26. https://searchlab.nl/de/statistiken/ctr-nach-position-statistiken-2026 (secondary compilation; source of the First Page Sage, Advanced Web Ranking, Sistrix and Pew figures, not checked at source)
27. https://ixbt.games/en/news/2026/11/02/valve-nazvala-samye-populiarnye-videokarty-steam-v-oktiabre-2026-goda-i-podtverdila-vaznost-russkoi-lokalizacii.html
28. https://imasters.com/seo/search-traffic-fell-at-71-of-sites-but-total-traffic-grew-at-nearly-half-of-them (report of the Usermaven study covered by Search Engine Journal)
29. https://ahrefs.com/blog/ai-overviews-reduce-clicks-update/
30. https://community.skin.club/en/news/top-countries-by-new-cs2-players-two-year-statistics (nothing usable)

Seen only as search result titles (not opened, not relied on for numbers):

- https://www.gsqi.com/marketing-blog/august-2026-google-spam-update-case-studies/ (read in the earlier research, `02-seo.md`)
- https://www.amsive.com/insights/seo/google-march-2026-core-update/
- https://www.sistrix.com/blog/google-december-2025-core-update-information-and-analysis/
- https://www.seroundtable.com/google-crawled-discovered-currently-not-indexed-42507.html
- https://www.semrush.com/blog/ai-overviews-commercial-search-study/
- https://dev.to/kavelaltd/how-we-recovered-from-a-30000-to-5-google-deindex-on-a-programmatic-seo-site-40io

Not obtained: overview prevalence by intent after the mid-2026 expansion; overview or click-through data for item-price queries; visibility data for skin price sites or game databases; a controlled test of drip release; a base-rate dataset for new sites; current country shares of Counter-Strike 2 players; a tested price rich result on an aggregator page.
