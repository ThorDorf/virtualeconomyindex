# Evidence review: demand and bottom-up traffic model

Research date: 2026-12-16. Web research only. Replaces the forecasts in section 1.3 of the search playbook and section 1.2 of the traffic playbook, which were planning guesses.

## How to read this report

- **Evidence grades.** A: primary measurement (Steam player counts, Chrome Web Store counters, item counts). B: third-party estimate from a traffic tool (Semrush, Similarweb). C: extrapolated from A or B by a stated method. D: judgement.
- **Coverage limit.** 35 page fetches were allowed; 21 returned content. Several Semrush pages failed again (list under Sources). Ahrefs free pages redirected to a host I could not verify and were not followed. Search results came back as titles only.
- **The main gap remains.** Public tool pages show five keywords per site and those are mostly brand names. This review adds only six new non-brand volumes. Class volumes in section 1 are therefore built mainly top-down from measured organic traffic of search-led sites (grade C), not from keyword lists. Section 7 says what to buy to close this.
- Semrush and Similarweb differ by up to two times on one site (csfloat.com: 16.0M against 7.9M visits).

## 0. Headline

| Monthly visits | Month 6 | Month 12 | Month 18 | Month 24 |
|---|---|---|---|---|
| Organic, low (10th percentile) | 700 | 2,600 | 5,400 | 8,500 |
| Organic, base (median) | 2,800 | 9,300 | 19,700 | 31,400 |
| Organic, high (90th percentile) | 7,400 | 21,800 | 43,900 | 70,500 |
| Total, low | 1,800 | 5,400 | 12,700 | 20,800 |
| Total, base | 7,000 | 20,200 | 46,600 | 77,600 |
| Total, high | 19,900 | 51,800 | 112,900 | 193,000 |
| Plan: organic base | 3,000 | 15,000 | 40,000 | not stated |
| Plan: total base | 15,000 | 80,000 | 200,000 | 400,000 |

**Verdict.** The plan's organic forecast is mildly optimistic (its base sits near the model's 75th to 90th percentile). The plan's total-visits forecast is optimistic by about four times at months 12 to 24: its base is above the model's 90th percentile at every horizon from month 12. The cause is one input, the ratio of total to organic visits, which the plan sets at about 5 and competitor data puts at 1.2 to 4.

## 1. Counter-Strike 2 demand by query class

### 1.1 Measured anchors

Organic search visits of the sites that rank for non-brand Counter-Strike 2 terms (Similarweb, November 2026, global, grade B; organic visits = total visits x organic share, grade C):

| Site | Total visits | Organic share | Organic visits | United States share | Authority score (Semrush) |
|---|---|---|---|---|---|
| csgoskins.gg | 1.9M | 62.5% | 1.19M | 26.1% | not obtained |
| stash.clash.gg (former csgostash) | 527K | 72.4% | 382K | 14.4% | parent clash.gg 55 (April 2025) |
| csgodatabase.com | 164K | 84.5% | 139K | 24.3% | not obtained |
| tradeupspy.com | 238K (Similarweb; label ambiguous) to 400K (Semrush) | 50.2% | 40K to 100K | 17.4% | 32 |
| pricempire.com | 679K | direct 50.7%; organic second, share hidden | 104K (Semrush, US-weighted) to about 200K | 6.8% | 39 |

The three databases together receive about 1.71M organic visits a month. Removing an assumed 25 percent brand share (D) leaves about 1.3M non-brand clicks. This is the firmest number in the review.

**Global multiplier.** United States share of visits on ten Counter-Strike 2 sites ranges from 6.8% to 27.1%, median 17.3%; for the three search-led databases the mean is 21.6%. Global volume = United States volume x 4.6 (1 / 0.216), range 3.7 to 6.9. Grade C. The earlier research assumed 3 to 5.

### 1.2 Demand table

Volumes are monthly searches. "US" figures are Semrush United States volumes read from public pages in October and November 2026 (B). Class totals are global.

| Class | Example keywords with measured volume | Data points | Class total, global (low / base / high) | Method | Who ranks now | Difficulty |
|---|---|---|---|---|---|---|
| A. Single item names, with "price" variants | "butterfly knife fade" 2,900 US | 1 | 0.8M / 1.8M / 3.0M | Top-down: 1.3M non-brand database clicks x 55% landing on item pages (D) / 40 to 60% database share of item clicks (D) / 0.6 clicks per search = 2.0M to 2.9M; base set lower because the organic share is a desktop estimate. Cross-check by rank-size extrapolation: 2,125 base skins, knives and gloves (A, steamdb.com), one measured point, exponent 0.8 to 1.0, gives 0.7M to 5.5M. The cross-check spans a factor of eight and proves little. | csgoskins.gg, stash.clash.gg, pricempire.com (39, position 2 on the one measured term), marketplaces (48 to 55), Steam | Low to medium per term; long tail |
| B. Weapon and category terms | "cs2 skins", "cs skins", "csgo skins", "cs2 weapon skins", "cs2 skin prices" are the top keywords of csgoskins.gg, stash.clash.gg, csgodatabase.com and pricempire.com (Similarweb shows no volumes) | 0 with volume | 0.5M / 1.0M / 1.8M | Remainder of database clicks (about 25%) plus marketplace head-term clicks; D | Same databases plus cs.money (55), skinport (49), tradeit.gg (48) | High for head terms, medium for "{weapon} skins" |
| C. Cases and capsules | none obtained | 0 | 0.2M / 0.45M / 0.9M | About 20% of database clicks (D); 46 containers tracked (A), top two sell about 30,000 units a day each | Databases, csgocasetracker.com, hobby sites | Low to medium |
| D. Tools | "trade up calculator" 6,600 US; "trade up calculator cs2" 2,900 US; "floatdb" 12,100 US (half brand) | 3 | 0.18M / 0.32M / 0.55M | Measured terms sum to 21,600 US; assumed three times that for variants, float checker, inventory value and fee calculator = 70,000 US x 4.6; C | tradeupspy.com (32), csfloat.com (51); for inventory value at least eight sites (steamanalyst, steaminventory.gg, steamprice, cs2hype, steamcalculator.gg, montuga, csmarketcap, sih.app) | Low for trade-up; medium and crowding for inventory value |
| E. Marketplace brand and comparison | "csfloat" 110,000; "skinport" 60,500; "cs money" 33,100; "cs float" 33,100; "csmoney" 27,100; "tradeit" 18,100; "skinsmonkey" 18,100; "skin port" 12,100; "trade it" 12,100; "price empire cs" 5,400 (all US) | 10 | Brand: about 1.5M (C). Reachable part (reviews, fees, "X vs Y"): 0.04M / 0.08M / 0.15M | Brand = 334,000 US x 4.6; reachable = 3 to 10% of brand (D) | The brands themselves at position 1; skinsmonkey ranks 1 for "cs money" | Brand: not winnable. Comparisons: medium, high artificial intelligence overview risk |
| F. Investing and market | "cs2 market cap" 2,400 US | 1 | 0.03M / 0.055M / 0.115M | Assumed five times the one measured term x 4.6; D | pricempire.com (39, position 1), steamanalyst.com, csdb.gg, steamdb.com | Low; small |
| G. Updates and releases | none obtained | 0 | 0.05M / 0.15M / 0.4M (monthly average of spikes) | D | csgoskins.gg updates pages, news sites | Low in the first days |
| H. Glossary and how-to | "cs2 ranks" 8,100 US (gameplay, shown for scale; tradeit.gg position 2) | 1 | 0.1M / 0.25M / 0.5M | D | tradeit.gg, cs.money and skinport blogs, totalcsgo.com | Medium; clicks eroded by generated answers |
| **All classes** | | **16** | **1.9M / 4.1M / 7.4M** | | | |

Consistency check: 1.3M non-brand clicks against 4.1M base searches means the three databases capture about 31 percent of class demand, which is what holding positions 1 to 3 broadly would produce. The base total is the right order of magnitude; it is not precise.

The field is also crowded: search results in this session and the earlier research surfaced twelve further data sites aimed at the same terms (csdb.gg, steamdb.com skins section, cs2-skins.net, skins.cash, skinpulse.pro, steamprice.com, cs2hype.com, steamcalculator.gg, steaminventory.gg, montuga.com, csmarketcap.com, cs2cap.com); their ages and traffic were not checked. The incumbents' authority is modest, but the number of entrants is not.

**Trend risk (A).** Counter-Strike 2 averaged 758,821 concurrent players in November 2026, down 22.7% on November 2025 and down for nine straight months. Pricempire's market value figure was 5.19 billion United States dollars on 23 November 2026, about half the October 2025 record. Volumes measured now sit on a falling trend that the model does not apply; a continued 20 percent yearly decline would cut the month-24 outputs by about a third.

## 2. Expansion verticals

Reachable demand = incumbent organic visits (the demand proxy) x a capture rate set by incumbent authority (below 35: 10%; 35 to 50: 4%; 50 to 60: 2%; above 65: 0.5%). Capture rates are grade D.

| Rank | Vertical | Demand evidence (B unless marked) | Incumbent and authority | Reachable organic visits a month |
|---|---|---|---|---|
| 1 | Pokémon and Magic cards | pricecharting.com 6.81M organic of 27.3M visits; tcgplayer.com 11.41M of 37.1M; single product names 60,000 to 90,500 US | 68 and 80 | about 90,000 |
| 2 | EA FC | futbin.com 3.24M organic of 33.0M; fut.gg 35.9M visits; one player term 22,200 US | 72 | 30,000 to 65,000; halves between October and November |
| 3 | Roblox | rolimons.com 1.04M organic of 13.1M; "roblox faces" 18,100 US | 54 | about 20,000 |
| 4 | Path of Exile | poe.ninja 956K organic of 8.7M; brand term 135,000 US | 52 | about 19,000; league-driven |
| 5 | Warframe | warframe.market 7.99M visits; organic not read | 51 | about 16,000 (C, assumes 10% organic) |
| 6 | Old School RuneScape and RuneScape 3 | ge-tracker.com 564K visits; the official wiki's price pages hold item terms (not measured) | Wiki: very high | 10,000 to 20,000 (D) |
| 7 | Team Fortress 2, Rust, Dota 2 | backpack.tf 136K organic of 1.69M, 73.5% direct; scmm.app 48K visits, 4.9K organic, "rust market" 880 US, "rust shop" 880 US; rustexplore.com 131K visits; Dota 2 not obtained | 42; 30 | about 5,000 to 8,000 |
| 8 | Game currencies | "wow token price" 5,400 US, "wow token prices" 1,900, "wowtoken prices" 720; wowauction.us ranks 2 to 4 with 83K visits and 10K organic; United States share 41.8%, so global is about 2.4 times | 31 | 2,000 to 3,000 |
| 9 | EVE Online | evetycoon.com 171K visits, 10.3K organic, 56% direct; "eve market" 4,400 US; eveworkbench.com 223K visits | 23 | 1,000 to 2,000 |
| not ranked | Guild Wars 2, Final Fantasy XIV | Semrush pages failed | unknown | not obtained |

**Should the order change?** Partly.

- The plan's order (other Steam games, RuneScape, currency board, EVE, Guild Wars 2, Final Fantasy XIV, cards last) is ordered by ease, and it is close to the reverse of the demand order. The first four steps together offer perhaps 15,000 to 30,000 reachable organic visits a month. They will not move the totals in section 4.
- Keep other Steam games next only because the marginal cost is near zero, and the currency board for its press value. Do not forecast traffic from either.
- Bring a **trading-card pilot** forward to phase 4: 200 to 500 pages on new Pokémon sealed products and set releases, the class where the plan itself says speed beats authority. Even 0.5 percent of the measured incumbent organic traffic exceeds every other vertical combined. Cards need new data sources and their own compliance review, so run it as a measured pilot, not a reorder.
- Roblox, Path of Exile, Warframe and EA FC each have a strong, habit-forming incumbent (authority above 50). Enter them only as rows in cross-game index pages.

## 3. Audience cross-checks

| Measure | Value | Grade |
|---|---|---|
| Counter-Strike 2 average concurrent players, November 2026 | 758,821 (peak 1,300,237) | A |
| Monthly active players | about 24M (mid-2025, unsourced third-party page); perhaps 18M to 20M now given the decline | D |
| CSFloat Market Checker, Chrome users | 1,000,000 (store counter, October 2026) | A |
| Steam Inventory Helper, Chrome users | 1,000,000 (store counter, October 2026) | A |
| Players who actively trade or track inventory value | 1M to 2M, inferred from the two extension counters, which overlap | C |
| Items tracked | 14,183 items and 18,401 listing variants (steamdb.com); 37,567 on Pricempire's market cap table | A |
| Visits to measured marketplaces (csfloat, cs.money, lis-skins, tradeit.gg, skinport, skinsmonkey, dmarket) | 38M to 46M a month | B |
| Visits to neutral data sites (csgoskins.gg, pricempire, stash.clash.gg, csgodatabase, tradeupspy, sih.app) | 3.9M to 4.2M a month | B |

No published count of players who trade or hold inventories of value was found.

What the plan's targets imply:

| Plan target | Share of neutral data segment (about 4M visits) | Compared with |
|---|---|---|
| Month 12 base, 80,000 | 2% | 12% of Pricempire |
| Month 24 base, 400,000 | 10% | 59% of Pricempire, 21% of csgoskins.gg |
| Month 24 high, 1,000,000 | 25% | 1.5 times Pricempire |

At three to four visits per user a month (D), 400,000 visits is 100,000 to 130,000 monthly users: 5 to 13 percent of the engaged trader population. The direct part of the plan's month-24 mix (38 percent direct plus 7 percent extension, about 180,000 visits) needs roughly 12,000 to 18,000 habitual users, or 1 to 2 percent of the extension-installing population. That is what Pricempire achieved after several years with portfolio, alerts and inventory features (about 345,000 direct visits). It is not plausible as a 24-month base case for a new brand in a shrinking player base. The modelled base of 78,000 visits is 2 percent of the neutral segment and about 20,000 to 25,000 monthly users.

## 4. Bottom-up traffic model

### 4.1 Formula and inputs

Organic visits = sum over classes of (global class volume x language reach x rank share x click-through rate) x (1 + expansion add-on). Total visits = organic x total-to-organic multiple.

- **Rank share**: the volume-weighted share of a class's searches for which the site holds a top-ten position.
- **Click-through rate**: at the expected position. Positions 7 to 10 earn roughly 2 to 3 percent and position 5 about 5 percent in published curves; these were recalled, not fetched in this session (D), and are reduced for generated answers in classes E and H.
- **Language reach**: 0.6 / 0.75 / 0.9 to month 12 (English only), 0.7 / 0.85 / 0.95 afterwards (D).
- **Expansion add-on**: 0 at month 6; 0 / 5 / 15% at month 12; 3 / 10 / 30% at month 18; 5 / 15 / 50% at month 24 (D, from section 2).

Rank share and click-through rate, low / base / high:

| Class | Rank share month 6 | Month 12 | Month 18 | Month 24 | Click-through rate, month 6 to month 24 (base) |
|---|---|---|---|---|---|
| A items | 1 / 4 / 10% | 4 / 12 / 25% | 7 / 20 / 35% | 10 / 27 / 45% | 2.0% to 3.5% (low 1.0 to 2.0, high 3.5 to 6.0) |
| B weapon and category | 0.5 / 2 / 5% | 2 / 6 / 15% | 4 / 10 / 22% | 5 / 14 / 30% | 1.8% to 2.5% |
| C cases | 2 / 6 / 15% | 5 / 15 / 30% | 8 / 22 / 40% | 10 / 28 / 45% | as A |
| D tools | 1 / 5 / 12% | 4 / 12 / 30% | 8 / 20 / 40% | 10 / 28 / 50% | as A |
| E marketplace | 5 / 15 / 30% | 10 / 30 / 50% | 15 / 35 / 60% | 15 / 40 / 65% | 1.5% (0.8 to 3.0) |
| F investing | 2 / 10 / 25% | 10 / 30 / 60% | 15 / 40 / 70% | 20 / 50 / 80% | 3.0% to 5.0% |
| G updates | 2 / 8 / 20% | 5 / 15 / 35% | 8 / 20 / 40% | 10 / 25 / 45% | 3.5% (2.0 to 6.0) |
| H glossary | 2 / 6 / 15% | 5 / 15 / 30% | 8 / 20 / 40% | 10 / 25 / 45% | 1.5% (0.8 to 3.0) |

All rank shares are grade D. They are bounded above by the finding that domains under a year old hold 0.5 to 0.7 percent of top-ten positions (search playbook), and by the indexation gate, which releases 300 pages first and about 20,000 by month 12.

### 4.2 Worked example: class A at month 12

- Base: 1,800,000 x 0.75 x 0.12 x 0.025 = **4,050** visits
- Low: 800,000 x 0.60 x 0.04 x 0.015 = **288**
- High: 3,000,000 x 0.90 x 0.25 x 0.045 = **30,375**

### 4.3 Base organic visits by class

| Class | Month 6 | Month 12 | Month 18 | Month 24 |
|---|---|---|---|---|
| A items | 1,080 | 4,050 | 9,180 | 14,459 |
| B weapon and category | 270 | 900 | 1,870 | 2,975 |
| C cases | 405 | 1,266 | 2,524 | 3,749 |
| D tools | 240 | 720 | 1,632 | 2,666 |
| E marketplace | 135 | 270 | 357 | 408 |
| F investing | 124 | 495 | 842 | 1,169 |
| G updates | 315 | 591 | 893 | 1,116 |
| H glossary | 169 | 422 | 638 | 797 |
| Sum | 2,738 | 8,714 | 17,936 | 27,339 |
| With expansion add-on | 2,738 | 9,149 | 19,728 | 31,437 |

### 4.4 Total-to-organic multiple

| Comparable | Type | Organic share of visits | Implied multiple |
|---|---|---|---|
| csgodatabase.com | database, no accounts | 84.5% (Similarweb) | 1.2 |
| stash.clash.gg | database | 72.4% | 1.4 |
| csgoskins.gg | price comparison | 62.5% | 1.6 |
| tradeupspy.com | tool | 50.2% | 2.0 |
| pricempire.com | aggregator with portfolio and alerts | direct 50.7%, organic hidden, at most 49% | 2.5 to 4 (C) |
| skinsmonkey, skinport, tradeit.gg, cs.money | marketplaces | google.com 24.2%, 13.4%, 12.4%, 17.8% (Semrush) | 4 to 8 |

Inputs used: 1.5 / 2.5 / 4.0 at month 6 (early non-search visits are founder-driven community and press, not habit), 1.4 / 2.2 / 3.5 at month 12, 1.5 / 2.4 / 3.8 at month 18, 1.5 / 2.5 / 4.0 at month 24.

This corrects decision POS-4 (comparable sites get 6 to 14 percent of visits from search). That range came from Semrush's United States-weighted organic figure divided by global visits, mostly for marketplaces. For the neutral databases, search is 50 to 85 percent of visits.

The plan's own two forecasts imply a multiple of 5.0 to 5.3 (15,000 / 3,000; 80,000 / 15,000; 200,000 / 40,000), which also contradicts its channel table (organic 28 to 34 percent, a multiple of 2.9 to 3.6).

**Sensitivity to the multiple.** At month 24 with base organic of 31,400, each 1.0 added to the multiple adds 31,400 visits (40 percent of the base total): 47,000 at 1.5, 78,600 at 2.5, 126,000 at 4.0. Reaching the plan's 400,000 on base organic would need a multiple of 12.7, which no comparable outside the marketplaces shows.

### 4.5 Outputs

The headline table in section 0 comes from a simulation of 40,000 draws: each input is lognormal with its median at the base value and low and high at the 5th and 95th percentiles; rank shares and click-through rates are correlated across classes; a 15 percent chance (D) is added that indexation stalls or the domain is demoted, cutting rank share to one fifth.

| | Month 6 | Month 12 | Month 18 | Month 24 |
|---|---|---|---|---|
| Organic, every input low | 134 | 612 | 1,622 | 2,266 |
| Organic, every input base | 2,738 | 9,149 | 19,728 | 31,437 |
| Organic, every input high | 27,324 | 86,366 | 161,828 | 250,479 |
| Total, every input low | 202 | 857 | 2,433 | 3,399 |
| Total, every input base | 6,844 | 20,127 | 47,348 | 78,593 |
| Total, every input high | 109,296 | 302,280 | 614,947 | 1,001,918 |

These rows are outer bounds, not forecasts. The plan's month-24 high of 1,000,000 equals the all-high bound.

### 4.6 The five most sensitive inputs

Month-24 total visits when one input group moves from low to high and the rest stay at base (base 78,600):

| Input | Low to high | How to measure in the first three months |
|---|---|---|
| 1. Rank share | 29,000 to 136,000 | Search Console on cohort 1 (300 pages): share of pages indexed, share with impressions, share with average position 10 or better, at days 30, 60 and 90 |
| 2. Class volumes (item class alone: 55,500 to 106,000) | 36,000 to 142,000 | The keyword export in section 7; Search Console impressions per ranking page as a floor |
| 3. Click-through rate at position | 44,000 to 137,000 | Search Console click-through rate by position bucket and page type, split by whether a generated overview appears |
| 4. Total-to-organic multiple | 47,000 to 126,000 | Analytics: direct and returning sessions divided by organic sessions; 7-day and 30-day return rate of visitors who used a tool or created a watchlist |
| 5. Expansion add-on | 72,000 to 103,000 | Publish 50 to 100 pilot pages in one second vertical and compare impressions per indexed page with Counter-Strike 2 |

## 5. Reality check

| Comparison | Measured | Model, month 24 base | Reading |
|---|---|---|---|
| csgoskins.gg organic | 1.19M | 31,400 = 2.6% | Far below the leader, as expected at two years |
| csgodatabase.com organic (thin content, dated) | 139K | 23%; 90th percentile is 51% | Plausible and perhaps cautious |
| pricempire.com total visits (several years, authority 39) | 679K to 759K | total 77,600 = 11%; 90th percentile is 27% | Consistent with the earlier finding that a focused aggregator reaches under 1M after years |
| tradeupspy.com (one tool, authority 32) | 40K to 100K organic | Class D base 2,700 | Cautious: one tool that wins its head term could alone add 10,000 to 30,000 |

Against the plan:

- **Organic forecast (search playbook 1.3): mildly optimistic.** Month 6 (3,000) matches the model median. Month 12 (15,000) is near the 75th percentile. Month 18 (40,000) is near the 90th percentile.
- **Total forecast (traffic playbook 1.2): optimistic, by about four times.** Month 12 base 80,000 against 20,200; month 18 base 200,000 against 46,600; month 24 base 400,000 against 77,600. Each plan base figure exceeds the model's 90th percentile. The plan's low case at month 24 (150,000) is above the model's median.

Realistic expectation: about 10,000 organic and 20,000 total monthly visits after one year, and about 30,000 organic and 80,000 total after two, with a one-in-ten chance of staying under 21,000 total and a one-in-ten chance of passing 190,000. Passing 200,000 requires at least two of: a tool that ranks top three for its head term, a retention product that lifts the multiple to 4, a card pilot that works, or a market-moving event in which the index is cited. The evidence supports the plan's levers as the route to the high case, not as part of the base case.

## 6. Evidence grades for the major numbers

| Number | Grade | Note |
|---|---|---|
| Player counts, extension user counters, item counts | A | Steamcharts via steamdb.com; Chrome Web Store (rounded); steamdb.com |
| Competitor visits, organic shares, country shares, authority scores | B | Similarweb and Semrush; tools differ by up to 2 times |
| Sixteen keyword volumes | B | Semrush, United States only |
| Organic visits per site (visits x share); 1.3M non-brand database clicks | C | Rests on three sites and an assumed 25% brand share |
| Global multiplier 4.6 | C | Three sites; range 3.7 to 6.9 |
| Class volume totals | C for A and D; D for B, C, E to H | Split between classes is judgement |
| Rank shares, click-through rates, language reach, failure probability | D | To be replaced by Search Console data |
| Total-to-organic multiple | C | Five comparables; Pricempire's organic share hidden |
| Expansion reachable demand | C for demand proxy, D for capture rates | Guild Wars 2, Final Fantasy XIV, Dota 2 not measured |
| Model outputs | C/D | No better than the weakest inputs; ranges matter more than medians |

## 7. Data to buy or pull before committing months of work

One month of Semrush or Ahrefs (about 140 United States dollars) plus free tools. One working day.

| Export | Size | Updates |
|---|---|---|
| 1. Organic keywords with volume, position and landing page for csgoskins.gg, stash.clash.gg, csgodatabase.com, pricempire.com, tradeupspy.com, steamanalyst.com, csfloat.com (database section) and cs.money (wiki and blog); United States and global databases | top 5,000 each, about 40,000 rows | Class volumes A to H (classify by landing-page pattern); brand share; replaces the top-down estimate |
| 2. Volume and difficulty for a seeded list: 2,125 item names x (bare, "price") + 46 containers x 3 modifiers + 60 tool terms + 150 marketplace and comparison terms + 100 glossary terms + the 13 head terms the earlier research could not get | about 4,700 terms; add Germany, Poland, Brazil and Turkey for the top 500 | The measured volume distribution for class A (replaces one data point with thousands); the global multiplier; language reach |
| 3. For the same seeded terms, the top-ten results with each domain's authority and age | 500 sampled terms | Rank share: the fraction of top-ten places held by sites with authority under 40 or under two years old |
| 4. Results-page features (generated overview, price boxes) for the sampled terms | 500 terms | Click-through rate by class |
| 5. Referring domains for the six neutral sites | 6 summaries | Link targets needed for the base and high rank shares |
| 6. Similarweb trial: channel mix for the six neutral sites and Pricempire's organic share | 7 sites | The multiple |
| 7. Top 1,000 organic keywords for pricecharting.com, tcgplayer.com (price guide), ge-tracker.com, the RuneScape wiki price pages, wowauction.us, evetycoon.com, universalis.app, gw2bltc.com, backpack.tf, scmm.app, rolimons.com, poe.ninja, warframe.market, futbin.com | about 14,000 rows | Section 2 ranking; the expansion add-on; the two verticals not measured |
| 8. Google Trends, five years, for ten head terms; Google Keyword Planner ranges for the seeded list (free) | 10 terms | Trend decay; a second source for volumes |

Decision rule: if export 2 puts the item-class global volume under 0.8M, or export 3 shows sites under two years old holding under 2 percent of top-ten places, the low case becomes the base case and the Counter-Strike 2 search plan alone does not justify the build; the retention product or the card pilot must carry it.

## Sources

Fetched in this session (content returned):

- https://www.similarweb.com/website/csgoskins.gg/
- https://www.similarweb.com/website/pricempire.com/
- https://www.similarweb.com/website/stash.clash.gg/
- https://www.similarweb.com/website/csgodatabase.com/
- https://www.similarweb.com/website/csfloat.com/
- https://www.similarweb.com/website/tradeupspy.com/
- https://www.semrush.com/website/tradeit.gg/overview/
- https://www.semrush.com/website/skinsmonkey.com/overview/
- https://www.semrush.com/website/cs.money/overview/
- https://www.semrush.com/website/skinport.com/overview/
- https://www.semrush.com/website/scmm.app/overview/
- https://semrush.com/website/evetycoon.com/overview/
- https://sv.semrush.com/website/wowauction.us/overview
- https://tr.semrush.com/website/csgoskins.gg/competitors (April 2025 competitor data only)
- https://www.semrush.com/website/ge-tracker.com/overview/ (visits only)
- https://www.semrush.com/website/csgostash.com/overview/ (visits only)
- https://www.steamdb.com/en/skins/cs2/statistics
- https://steamdb.com/en/cs2/cs2-november-2026-lowest-average
- https://levvvel.com/statistics/counter-strike/
- https://chromewebstore.google.com/detail/csfloat-market-checker/jjicbefpemnphinccgikpdaagjebbnhg
- https://chromewebstore.google.com/detail/steam-inventory-helper/cmeakgjggjdlcpncigglobpjbkabhmjl

Attempted, not retrieved:

- Semrush overview pages for csgoskins.gg (two hosts), csgodatabase.com (two hosts, three tries), csgo-skins.com, csgocasetracker.com, steamanalyst.com, universalis.app, gw2bltc.com
- https://ahrefs.com/websites/pricempire.com and https://ahrefs.com/websites/cs.money/competitors (redirect to an unverified host, not followed)

Seen only as search result titles (existence of the page, no content read):

- https://www.steamanalyst.com/cs2-market-cap
- https://csdb.gg/cs2-market-cap/
- https://cs2-skins.net/skins/best/
- https://skins.cash/cs2-skins/
- https://skinpulse.pro/compare/
- https://steaminventory.gg/cs2-inventory-value
- https://steamprice.com/cs2/inventory
- https://cs2hype.com/inventory
- https://steamcalculator.gg/cs2
- https://montuga.com/
- https://csmarketcap.com/
- https://www.steamanalyst.com/tools/cs2-inventory-value
- https://pley.gg/cs2/cs2-heads-for-a-ninth-straight-monthly-player-drop-as-the-major-begins/

Carried over from docs/research/01-competitors.md and 02-seo.md, not re-fetched: Semrush figures for pricecharting.com, tcgplayer.com, futbin.com, fut.gg, rolimons.com, poe.ninja, warframe.market, backpack.tf, csfloat.com, pricempire.com, tradeupspy.com, lis-skins.com, dmarket.com, sih.app.
